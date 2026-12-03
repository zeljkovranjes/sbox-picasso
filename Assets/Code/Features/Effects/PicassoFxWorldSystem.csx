/// <summary>
/// The world every worn effect in the scene shares (<see cref="PicassoFxWorld"/> for the engine): colliding sprites'
/// traces (world statics only, no players, at most <see cref="PicassoFxCaps.TraceMostLength"/> long, held to the
/// budgets a frame), effect decals (built-in kinds only, held to <see cref="PicassoFxDecalBook"/>'s caps, faded over
/// their last second, then removed), and the mesh particles shown this frame (<see cref="TakeModels"/>). Local only:
/// nothing here is networked or saved. A frame refills the budgets at its start.
/// </summary>
public sealed class PicassoFxWorldSystem : GameObjectSystem
{
	public PicassoFxWorldSystem( Scene scene ) : base( scene )
	{
		World = new PicassoFxSceneWorld( scene );
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Step, "PicassoFxWorld" );
	}

	/// <summary>The world effects trace and leave decals in.</summary>
	public PicassoFxSceneWorld World { get; private set; }

	/// <summary>What each player's effects may draw a frame of trails, lines, chains and texts (refilled each frame at the host's level).</summary>
	public PicassoFxShares Shares { get; private set; } = new PicassoFxShares();

	/// <summary>Every player's place, read about ten times a second, for <c>Players</c> (counts and distances only).</summary>
	public PicassoFxCrowd Crowd { get; private set; } = new PicassoFxCrowd();

	/// <summary>The points sampled on each model's surface, for <c>ComesFrom.Body</c>, <c>Cosmetics</c> and <c>Weapon</c>, kept per model.</summary>
	public PicassoFxSurfaceSets Surfaces { get; private set; } = new PicassoFxSurfaceSets();

	PicassoFxTextGate _gate;
	// The gate's word check, and the version of the words cloud staff allowed it has let through
	PicassoProfanity _profanity;
	int _allowShown;
	float _crowdAt = -1000f;

	/// <summary>
	/// The local word and link check for 3D texts, shared by every effect (made the first time a text is shown): the
	/// workshop's word check (<see cref="PicassoWorkshopSystem.NewProfanity"/>), so words cloud staff allowed pass here
	/// as they do on the server, taken again whenever the cloud brings them.
	/// </summary>
	public PicassoFxTextGate Gate
	{
		get
		{
			var workshop = Scene.GetSystem<PicassoWorkshopSystem>();
			if ( _gate is null )
			{
				_profanity = workshop is not null ? workshop.NewProfanity() : new PicassoProfanity( new PicassoProfanityWords() );
				_allowShown = workshop is not null ? workshop.CloudAllowVersion : 0;
				_gate = new PicassoFxTextGate( _profanity, new PicassoLinks( null ) );
			}
			else if ( workshop is not null && _allowShown != workshop.CloudAllowVersion )
			{
				_allowShown = workshop.CloudAllowVersion;
				_profanity.Allow( workshop.CloudAllow );
			}
			return _gate;
		}
	}

	PicassoFxCaps _caps;
	int _models;
	string[] _modelOwners = new string[64];
	int[] _modelCounts = new int[64];
	int _modelOwnerCount;

	/// <summary>Mesh particles left to show this frame for every effect together.</summary>
	public int ModelsLeft => Scaled( PicassoFxCaps.ModelsInWorld ) - _models;

	/// <summary>Takes up to <paramref name="count"/> mesh particles for <paramref name="owner"/> this frame (the player's and the world's caps); returns how many.</summary>
	public int TakeModels( string owner, int count )
	{
		var o = -1;
		for ( int i = 0; i < _modelOwnerCount; i++ ) if ( _modelOwners[i] == owner ) o = i;
		if ( o < 0 )
		{
			if ( _modelOwnerCount == _modelOwners.Length ) return 0;
			o = _modelOwnerCount++;
			_modelOwners[o] = owner;
			_modelCounts[o] = 0;
		}
		var given = Math.Clamp( count, 0, Math.Min( Scaled( PicassoFxCaps.ModelsInWorld ) - _models, Scaled( PicassoFxCaps.ModelsPerPlayer ) - _modelCounts[o] ) );
		_models += given;
		_modelCounts[o] += given;
		return given;
	}

	int Scaled( int cap ) => _caps is null ? cap : _caps.Scaled( cap );

	// Player.AimPoint: each player's last look and when it was made; how many of other players' looks are left this frame
	Dictionary<string, Vector3> _aimAt = new Dictionary<string, Vector3>();
	Dictionary<string, float> _aimWhen = new Dictionary<string, float>();
	int _aimsLeft = PicassoFxCaps.AimRemotePerFrame;

	/// <summary>
	/// Where <paramref name="owner"/> aims from <paramref name="from"/> along <paramref name="direction"/>: the first
	/// world surface (statics only, no players), else the farthest point. Yours is looked at once a frame, shared by your
	/// effects; another player's ten times a second, with a few of everyone's a frame; between looks the last one is kept.
	/// </summary>
	public Vector3 AimPoint( string owner, bool local, Vector3 from, Vector3 direction )
	{
		owner = owner ?? "";
		var now = Time.Now;
		var known = _aimWhen.ContainsKey( owner );
		if ( known )
		{
			var when = _aimWhen[owner];
			if ( local ? when == now : now - when < PicassoFxCaps.AimRemoteSeconds && now >= when ) return _aimAt[owner];
		}
		if ( !local )
		{
			if ( _aimsLeft <= 0 ) return known ? _aimAt[owner] : from;
			_aimsLeft--;
		}
		if ( _aimAt.Count > 128 )
		{
			_aimAt.Clear();
			_aimWhen.Clear();
		}
		var point = World.Aim( from, direction );
		_aimAt[owner] = point;
		_aimWhen[owner] = now;
		return point;
	}

	// Pixel pictures (layer.Picture = Pixels( ... )): one texture per different picture, the oldest let go past the cap;
	// a few made a frame for the scene, and each player's no faster than twice a second
	List<string> _pixelKeys = new List<string>();
	List<Texture> _pixelTextures = new List<Texture>();
	Dictionary<string, float> _pixelsMadeAt = new Dictionary<string, float>();
	int _pixelsLeft = PicassoFxCaps.PixelsMadePerFrame;

	/// <summary>The texture of <paramref name="pixels"/> for <paramref name="owner"/>'s effect; null while it waits its turn to be made.</summary>
	public Texture PixelTexture( PicassoFxPixels pixels, string owner )
	{
		if ( pixels is null ) return null;
		var at = _pixelKeys.IndexOf( pixels.Key );
		if ( at >= 0 ) return _pixelTextures[at];
		owner = owner ?? "";
		var now = Time.Now;
		if ( _pixelsLeft <= 0 ) return null;
		if ( _pixelsMadeAt.ContainsKey( owner ) && now - _pixelsMadeAt[owner] < 1f / PicassoFxCaps.PixelsMadePerSecond && now >= _pixelsMadeAt[owner] ) return null;
		_pixelsLeft--;
		_pixelsMadeAt[owner] = now;
		if ( _pixelsMadeAt.Count > 128 ) _pixelsMadeAt.Clear();
		var bitmap = new Bitmap( pixels.Width, pixels.Height );
		bitmap.Clear( Color.Transparent );
		for ( int y = 0; y < pixels.Height; y++ )
		{
			for ( int x = 0; x < pixels.Width; x++ )
			{
				var colour = pixels.Cells[y * pixels.Width + x];
				if ( colour >= 0 ) bitmap.SetPixel( x, y, PicassoFxPixels.Palette( colour ) );
			}
		}
		var texture = bitmap.ToTexture( false );
		bitmap.Dispose();
		if ( _pixelKeys.Count >= PicassoFxCaps.PixelsKept )
		{
			_pixelKeys.RemoveAt( 0 );
			_pixelTextures.RemoveAt( 0 );
		}
		_pixelKeys.Add( pixels.Key );
		_pixelTextures.Add( texture );
		return texture;
	}

	// ---- Batch 4: the wearer's outfit palette and the light level, gathered a few times a second and shared by their effects

	Dictionary<string, PicassoFxPalette> _palettes = new Dictionary<string, PicassoFxPalette>();
	Dictionary<string, float> _paletteAt = new Dictionary<string, float>();
	PicassoFaceColours _faceColours = new PicassoFaceColours();
	PicassoFinishes _finishes;

	/// <summary>
	/// Fills <paramref name="into"/> with <paramref name="owner"/>'s outfit colours ("" yours): the look's part paints
	/// (face, chest, legs, hands, feet), then each worn cosmetic's paint and its parts' paints, as every machine knows
	/// them. Gathered again at most once a second for each player.
	/// </summary>
	public void PaletteOf( string owner, PicassoFxPalette into )
	{
		owner = owner ?? "";
		var now = Time.Now;
		if ( !_palettes.ContainsKey( owner ) || now - _paletteAt[owner] >= PicassoFxCaps.PaletteSeconds || now < _paletteAt[owner] )
		{
			if ( _palettes.Count > 64 )
			{
				_palettes.Clear();
				_paletteAt.Clear();
			}
			var palette = _palettes.ContainsKey( owner ) ? _palettes[owner] : new PicassoFxPalette();
			_palettes[owner] = palette;
			_paletteAt[owner] = now;
			Gather( owner, palette );
		}
		into.CopyFrom( _palettes[owner] );
	}

	void Gather( string owner, PicassoFxPalette palette )
	{
		palette.Clear();
		if ( _finishes is null ) _finishes = new PicassoFinishes();
		var looks = Scene.GetSystem<PicassoLookSystem>();
		var look = looks is null ? null : looks.LookOf( owner );
		if ( look is not null )
		{
			foreach ( var part in Parts ) AddPaint( palette, look.FindPaint( part ) );
		}
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		var worn = dresser is null ? null : dresser.WornOf( owner );
		if ( worn is null ) return;
		foreach ( var cosmetic in worn )
		{
			if ( cosmetic is null ) continue;
			AddPaint( palette, cosmetic.Paint );
			foreach ( var paint in cosmetic.Parts ) AddPaint( palette, paint );
		}
	}

	List<string> Parts { get; set; } = new List<string> { "face", "chest", "legs", "hands", "feet" };

	void AddPaint( PicassoFxPalette palette, PicassoPaint paint )
	{
		if ( paint is null || !paint.IsSet() ) return;
		var colour = _faceColours.Of( _finishes.Find( paint.Finish ), paint.Hue, paint.Tint );
		palette.Add( colour.r, colour.g, colour.b );
	}

	Dictionary<string, float> _lightAt = new Dictionary<string, float>();
	Dictionary<string, float> _lightOf = new Dictionary<string, float>();
	List<Light> _lights = new List<Light>();
	float _lightsAt = -100f;

	/// <summary>
	/// The light level at <paramref name="at"/> for <paramref name="owner"/> (0 dark to 1 bright), measured at most
	/// <see cref="PicassoFxCaps.LightLevelSeconds"/> apart for each player: the scene's lights (at most
	/// <see cref="PicassoFxCaps.LightLevelLights"/>, found again as often) by their colour and how near they are, a sun
	/// counted only when one trace towards it (from the player's trace budget) is clear.
	/// </summary>
	public float LightAt( string owner, Vector3 at )
	{
		owner = owner ?? "";
		var now = Time.Now;
		if ( _lightOf.ContainsKey( owner ) && now - _lightAt[owner] < PicassoFxCaps.LightLevelSeconds && now >= _lightAt[owner] ) return _lightOf[owner];
		if ( now - _lightsAt >= PicassoFxCaps.LightLevelSeconds || now < _lightsAt )
		{
			_lightsAt = now;
			_lights.Clear();
			foreach ( var light in Scene.GetAllComponents<Light>() )
			{
				if ( _lights.Count >= PicassoFxCaps.LightLevelLights ) break;
				if ( light.Active && light.GameObject.Name.IndexOf( "Picasso effect", StringComparison.Ordinal ) < 0 ) _lights.Add( light );
			}
		}
		if ( _lightOf.Count > 128 )
		{
			_lightOf.Clear();
			_lightAt.Clear();
		}
		var sum = 0f;
		foreach ( var light in _lights )
		{
			if ( !light.IsValid() ) continue;
			var c = light.LightColor;
			var bright = MathF.Max( 0f, 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b );
			if ( light is DirectionalLight )
			{
				var toward = -light.WorldRotation.Forward;
				if ( World.OwnerTracesLeft > 0 && World.Blocked( at, at + toward * PicassoFxCaps.AimMostReach ) ) bright *= 0.1f;
				sum += bright;
				continue;
			}
			var point = light as PointLight;
			var spot = light as SpotLight;
			var radius = point is not null ? point.Radius : spot is not null ? spot.Radius : 0f;
			if ( radius <= 0f ) continue;
			var near = 1f - (light.WorldPosition - at).Length / radius;
			if ( near > 0f ) sum += bright * near * near;
		}
		var level = 1f - MathF.Exp( -sum * 1.5f );
		_lightOf[owner] = level;
		_lightAt[owner] = now;
		return level;
	}

	/// <summary>The code window's overlay button (the authoring overlay for your own effects while the code window is open).</summary>
	public bool OverlayOn { get; set; }

	void Step()
	{
		// The host's effects level scales every count cap
		if ( _caps is null )
		{
			var effects = Scene.GetSystem<PicassoEffectsSystem>();
			_caps = effects is null ? new PicassoFxCaps() : effects.Caps;
			World.Book.Caps = _caps;
		}
		World.NewFrame( _caps.Scaled( PicassoFxCaps.TracesPerFrame ), _caps.Scaled( PicassoFxCaps.TracesPerPlayer ) );
		World.StepDecals();
		_models = 0;
		_modelOwnerCount = 0;
		Shares.NewFrame( _caps.Factor );
		_aimsLeft = _caps.Scaled( PicassoFxCaps.AimRemotePerFrame );
		_pixelsLeft = PicassoFxCaps.PixelsMadePerFrame;
		var now = Time.Now;
		if ( now - _crowdAt >= PicassoFxCaps.NearSeconds || now < _crowdAt )
		{
			_crowdAt = now;
			Crowd.Clear();
			foreach ( var player in Scene.GetAllComponents<PlayerController>() ) Crowd.Add( player.WorldPosition );
		}
	}

	// ---- Batch 7: light patterns (one texture per different pattern, kept for the scene) and the held weapon's skin colours

	PicassoFxCraftPatternBook _patterns;
	Texture[] _patternTextures;
	float _patternFrame = -1f;

	/// <summary>
	/// The texture of the pattern <paramref name="craft"/> shows (<see cref="PicassoFxCraftLayer.ShownKey"/>) for
	/// <paramref name="owner"/>'s light: the scene's when it has it (one per different pattern), else made now (a shape
	/// white on black, a picture pixel for pixel) at the book's pace; null while it waits its turn.
	/// </summary>
	public Texture PatternTexture( PicassoFxCraftLayer craft, string owner )
	{
		if ( craft is null || craft.ShownKey == "" ) return null;
		if ( _patterns is null )
		{
			_patterns = new PicassoFxCraftPatternBook();
			_patternTextures = new Texture[PicassoFxCraftPatternBook.Most];
		}
		var now = Time.Now;
		if ( now != _patternFrame )
		{
			_patternFrame = now;
			_patterns.NewFrame();
		}
		var slot = _patterns.Find( craft.ShownKey, now );
		if ( slot >= 0 ) return _patternTextures[slot];
		// A shape changed since its key was made: its texture waits for the next key
		if ( !craft.ShownIsCurrent ) return null;
		slot = _patterns.Add( craft.ShownKey, owner, now );
		if ( slot < 0 ) return null;
		_patternTextures[slot] = craft.PatternPixels is not null ? PixelPattern( craft.PatternPixels.Frame( craft.Frame ) ) : PicassoFxPictures.Draw( craft.PatternShape );
		return _patternTextures[slot];
	}

	// A pixel picture as a pattern: each pixel a square of its colour, centred on black (clear lets no light through)
	static Texture PixelPattern( PicassoFxPixels pixels )
	{
		var side = PicassoFxCaps.PatternSide;
		var cell = Math.Max( 1, side / Math.Max( 1, Math.Max( pixels.Width, pixels.Height ) ) );
		var left = (side - cell * pixels.Width) / 2;
		var top = (side - cell * pixels.Height) / 2;
		var bitmap = new Bitmap( side, side );
		bitmap.Clear( Color.Black );
		for ( int y = 0; y < pixels.Height; y++ )
		{
			for ( int x = 0; x < pixels.Width; x++ )
			{
				var colour = pixels.Cells[y * pixels.Width + x];
				if ( colour < 0 ) continue;
				var c = PicassoFxPixels.Palette( colour );
				for ( int dy = 0; dy < cell; dy++ )
					for ( int dx = 0; dx < cell; dx++ ) bitmap.SetPixel( left + x * cell + dx, top + y * cell + dy, c );
			}
		}
		var texture = bitmap.ToTexture( false );
		bitmap.Dispose();
		return texture;
	}

	Dictionary<string, PicassoFxPalette> _skinPalettes = new Dictionary<string, PicassoFxPalette>();
	Dictionary<string, float> _skinPaletteAt = new Dictionary<string, float>();
	PicassoFxCraftSkinColours _skinColours;
	PicassoFxCraftWeaponFinishes _weaponFinishes;

	/// <summary>
	/// Fills <paramref name="into"/> with the colours of the skin on the weapon <paramref name="owner"/> holds ("" yours):
	/// yours from your own skins (a try-on too), another player's from the weapons section they sent, as it shows here
	/// (their own finishes only while the server shows them). Gathered again at most once a second for each player.
	/// </summary>
	public void SkinPaletteOf( string owner, GameObject player, bool local, PicassoFxPalette into )
	{
		owner = owner ?? "";
		var now = Time.Now;
		if ( !_skinPalettes.ContainsKey( owner ) || now - _skinPaletteAt[owner] >= PicassoFxCaps.SkinPaletteSeconds || now < _skinPaletteAt[owner] )
		{
			if ( _skinPalettes.Count > 64 )
			{
				_skinPalettes.Clear();
				_skinPaletteAt.Clear();
			}
			var palette = _skinPalettes.ContainsKey( owner ) ? _skinPalettes[owner] : new PicassoFxPalette();
			_skinPalettes[owner] = palette;
			_skinPaletteAt[owner] = now;
			GatherSkin( player, local, palette );
		}
		into.CopyFrom( _skinPalettes[owner] );
	}

	void GatherSkin( GameObject player, bool local, PicassoFxPalette palette )
	{
		palette.Clear();
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null || (!local && !player.IsValid()) ) return;
		var source = local ? weapons.ShownSource( weapons.Held ) : weapons.RemoteHeldSource( player );
		if ( _skinColours is null )
		{
			_skinColours = new PicassoFxCraftSkinColours();
			_weaponFinishes = new PicassoFxCraftWeaponFinishes();
		}
		_weaponFinishes.Weapons = weapons;
		_weaponFinishes.Player = local ? null : player;
		_skinColours.Gather( weapons.LookFor( source ), _weaponFinishes, palette );
	}
}
