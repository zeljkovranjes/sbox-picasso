/// <summary>
/// Draws a sprite layer's swarm (<see cref="PicassoFxSwarm"/>): a particle effect whose particles are made as needed
/// (in steps of 32, up to one per sprite the swarm and its copies can hold) and never simulated by the engine (no
/// emitter, no velocity, a lifetime longer than any session); each frame the drawn ones are placed and coloured from
/// the swarm, and those drawn last frame and not now are hidden. A layer with a stock shader (<c>layer.Shader</c>,
/// not Default) is drawn by a <see cref="PicassoFxShaderRenderer"/> instead, made the first time one is asked for.
/// Mirror and radial copies (<see cref="PicassoFxCopies"/>) draw each sprite again from the same pool. Nothing is
/// allocated per frame.
/// </summary>
public sealed class PicassoFxSpriteDrawer
{
	// Long enough that the engine never ages a particle out: the swarm decides each sprite's life
	const float NeverDies = 1000000f;

	/// <summary>
	/// What each Picture below Heart is drawn with, by Picture value (Ember: a hot point with a glow round it, since the
	/// engine's flame/ember.vtex is a faint 6-pixel speck in a 32-pixel square; Soft: the round smoke puff the Soft
	/// shader uses too). Loaded by <see cref="PicassoFxResources"/>.
	/// </summary>
	public static string PicturePath( int picture ) => picture == 1 ? "textures/fx/fx_ember.png" : picture == 2 ? "textures/fx/fx_puff.png" : "textures/particles/base_sprite.vtex";

	ParticleEffect _particles;
	ParticleSpriteRenderer _renderer;
	List<Particle> _pool = new List<Particle>();
	int _picture = -1;
	int _additive = -1;
	int _opaque = -1;
	// A pixel picture (layer.Picture = Pixels( ... )): the key of the one shown, its texture made by the world system
	string _pixelsKey = "";
	PicassoFxWorldSystem _world;
	// The effects system's loaded files (the pictures)
	PicassoFxResources _files;
	// Batch 7: a flipbook (Pixels.Frames): the frame shown, and each frame's sprite made once and kept (made the first
	// time a flipbook shows), so turning a page makes nothing
	PicassoFxPixels _frameShown;
	PicassoFxPixels[] _framePictures;
	Sprite[] _frameSprites;
	int _frameNext;
	GameObject _root;
	PicassoFxShaderRenderer _shaded;
	bool _engineHidden;
	// Pool sprites drawn last frame (those past it are hidden)
	int _drawnBefore;
	bool _hiddenFromViewer;
	// A drawn picture (Heart and on, or a shape): what it was made from, when, and the engine's own alignment to go back to
	int _pictureShape = -1;
	float _pictureArc = -1f;
	float _pictureWidth = -1f;
	float _pictureMadeAt = -100f;
	int _align = -1;
	ParticleSpriteRenderer.BillboardAlignment _cameraAlignment;
	FilterMode _filter;

	/// <summary>Whose effect it is (the wearer's id, "" for you): a pixel picture is made at that player's pace.</summary>
	public string Owner { get; set; } = "";

	/// <summary>Where the camera is this frame (FadeNear and FadeFar fade each sprite by its distance from it).</summary>
	public Vector3 CameraAt { get; set; }

	public PicassoFxSpriteDrawer( GameObject root )
	{
		_root = root;
		var effects = root.Scene.GetSystem<PicassoEffectsSystem>();
		_files = effects is null ? null : effects.Files;
		_particles = root.Components.Create<ParticleEffect>();
		_particles.MaxParticles = PicassoFxSwarm.Most * PicassoFxCaps.MostCopies;
		_particles.Lifetime = NeverDies;
		_particles.ApplyColor = false;
		_particles.ApplyAlpha = false;
		_particles.ApplyShape = false;
		_particles.ApplyRotation = false;
		_particles.StartVelocity = 0f;
		_renderer = root.Components.Create<ParticleSpriteRenderer>();
		_renderer.Lighting = false;
		_renderer.Shadows = false;
		_renderer.Opaque = false;
		_cameraAlignment = _renderer.Alignment;
		_filter = _renderer.TextureFilter;
	}

	/// <summary>Places the sprites of <paramref name="layer"/>, the first <paramref name="most"/> at most (a budget thins them; a hidden effect's kept sprites draw none), each with its mirror and radial copies: local ones from <paramref name="place"/> in <paramref name="facing"/>'s frame.</summary>
	public void Draw( PicassoFxLayer layer, Vector3 place, Rotation facing, int most )
	{
		if ( layer.ShaderId != PicassoFxShaders.Default )
		{
			if ( _shaded is null )
			{
				_shaded = _root.Components.Create<PicassoFxShaderRenderer>();
				_shaded.HideFromViewer( _hiddenFromViewer );
			}
			_shaded.CameraAt = CameraAt;
			_shaded.DrawSwarm( layer, place, facing, most );
			if ( !_engineHidden ) HideEngineSprites();
			return;
		}

		if ( _shaded is not null ) _shaded.Hide();
		_engineHidden = false;

		Picture( layer );
		var align = layer.AlignId;
		if ( _align != align )
		{
			_align = align;
			_renderer.Alignment = align == PicassoFxLibrary.AlignCamera ? _cameraAlignment : ParticleSpriteRenderer.BillboardAlignment.Particle;
		}

		var extras = layer.Extras;
		var additive = extras.Adds( layer.Solid ) ? 1 : 0;
		if ( _additive != additive )
		{
			_additive = additive;
			_renderer.Additive = additive == 1;
		}
		var opaque = extras.Blend == PicassoFxExtraNames.BlendOpaque ? 1 : 0;
		if ( _opaque != opaque )
		{
			_opaque = opaque;
			_renderer.Opaque = opaque == 1;
		}

		var s = layer.Swarm;
		var count = Math.Min( s.Count, most );
		var copies = extras.CopyCount;
		var mirror = extras.Mirror;
		var turns = extras.Turns;
		// Fading by distance from the camera (per sprite) and behind walls (the whole layer)
		var fades = extras.Fades;
		// The pool grows (in steps) to what is drawn; the sprites drawn last frame and not now are hidden, the rest
		// already are: hiding the whole pool each frame cost a host call per sprite the layer could ever hold
		var drawn = count * copies;
		var wanted = Math.Min( (drawn + 31) / 32 * 32, PicassoFxSwarm.Most * PicassoFxCaps.MostCopies );
		while ( _pool.Count < wanted )
		{
			var made = _particles.Emit( place, 0f );
			made.Alpha = 0f;
			made.Size = Vector3.Zero;
			_pool.Add( made );
		}

		for ( int j = drawn; j < _drawnBefore && j < _pool.Count; j++ )
		{
			var hidden = _pool[j];
			hidden.Alpha = 0f;
			hidden.Size = Vector3.Zero;
		}
		_drawnBefore = drawn;

		for ( int j = 0; j < drawn; j++ )
		{
			var p = _pool[j];

			var copy = j / count;
			var i = j - copy * count;
			var at = s.Local ? place + facing * new Vector3( s.Pz[i], -s.Px[i], s.Py[i] ) : new Vector3( s.Px[i], s.Py[i], s.Pz[i] );
			at = at + facing * new Vector3( s.OutZ[i], -s.OutX[i], s.OutY[i] );
			p.Position = copy == 0 ? at : PicassoFxCopies.Place( at, place, facing, copy, mirror, turns );
			p.Velocity = Vector3.Zero;
			var size = s.OutSize[i];
			p.Size = new Vector3( size, size, size );
			p.Color = new Color( s.OutR[i], s.OutG[i], s.OutB[i], 1f );
			p.Alpha = s.OutAlpha[i] * (fades ? extras.Shows( (p.Position - CameraAt).Length ) : extras.Seen);
			var roll = copy == 0 ? s.OutRoll[i] : PicassoFxCopies.Roll( s.OutRoll[i], copy, mirror, turns );
			p.Angles = align == PicassoFxLibrary.AlignCamera ? new Angles( 0f, 0f, roll ) : Aligned( layer, align, p.Position, place, facing, roll );
		}
	}

	// A sprite's turn when it doesn't face the camera: lying on the ground, facing the layer's way, standing along the
	// joint's swing, or facing out from the layer's place; its own roll on top
	static Angles Aligned( PicassoFxLayer layer, int align, Vector3 at, Vector3 place, Rotation facing, float roll )
	{
		Rotation turn;
		if ( align == PicassoFxLibrary.AlignGround ) turn = Rotation.FromPitch( -90f );
		else if ( align == PicassoFxLibrary.AlignSwing )
		{
			var way = layer.PlaceWay;
			var side = way.Cross( Vector3.Up );
			turn = side.LengthSquared > 0.0001f ? Rotation.LookAt( side.Normal, way ) : facing;
		}
		else if ( align == PicassoFxLibrary.AlignOutward )
		{
			var out1 = at - place;
			turn = out1.LengthSquared > 0.0001f ? Rotation.LookAt( out1.Normal, Vector3.Up ) : facing;
		}
		else turn = facing;
		return (turn * Rotation.FromRoll( roll )).Angles();
	}

	// The engine's pictures by name, the drawn ones (Heart and on) made into a texture from their shape: once, again
	// when their shape changes, at most twice a second
	void Picture( PicassoFxLayer layer )
	{
		var picture = layer.Picture;
		var pixels = layer.Extras.Pixels;
		if ( pixels is not null )
		{
			if ( pixels.Frames is not null )
			{
				Flipbook( layer, pixels );
				return;
			}
			if ( _pixelsKey == pixels.Key && _frameShown is null ) return;
			if ( _world is null ) _world = _root.Scene.GetSystem<PicassoFxWorldSystem>();
			// Not made yet (the scene's turn or the player's pace): the old picture stays, asked again next frame
			Texture texture = _world is null ? null : _world.PixelTexture( pixels, Owner );
			if ( texture is null ) return;
			_pixelsKey = pixels.Key;
			_frameShown = null;
			_picture = -1;
			_renderer.TextureFilter = FilterMode.Point;
			_renderer.Sprite = Sprite.FromTexture( texture );
			return;
		}
		if ( _pixelsKey != "" )
		{
			_pixelsKey = "";
			_frameShown = null;
			_picture = -1;
			_renderer.TextureFilter = _filter;
		}

		if ( picture < PicassoFxLibrary.PictureHeart )
		{
			if ( _picture == picture ) return;
			// Still loading: the picture shown stays, asked again next frame
			var texture = _files is null ? null : _files.TextureAt( PicturePath( picture ) );
			if ( texture is null ) return;
			_picture = picture;
			_renderer.Sprite = Sprite.FromTexture( texture );
			return;
		}

		var shape = picture == PicassoFxLibrary.PictureOfShape && layer.PictureShape is not null ? layer.PictureShape.Version * 131 + layer.PictureShape.Id : -1;
		if ( _picture == picture && _pictureShape == shape && _pictureArc == layer.SlashArc && _pictureWidth == layer.SlashWidth ) return;
		var now = RealTime.Now;
		if ( _picture >= 0 && now - _pictureMadeAt < 0.5f ) return;
		_pictureMadeAt = now;
		_picture = picture;
		_pictureShape = shape;
		_pictureArc = layer.SlashArc;
		_pictureWidth = layer.SlashWidth;
		var drawn = new PicassoFxShape();
		if ( picture == PicassoFxLibrary.PictureOfShape && layer.PictureShape is not null ) drawn = layer.PictureShape;
		else new PicassoFxStockShapes().Picture( picture, layer.SlashArc, layer.SlashWidth, drawn );
		_renderer.Sprite = Sprite.FromTexture( PicassoFxPictures.Draw( drawn ) );
	}

	// The flipbook's frame the run picked (from the shared clock); a frame not made yet keeps the page shown
	void Flipbook( PicassoFxLayer layer, PicassoFxPixels book )
	{
		var craft = layer.Extras.Craft;
		var frame = book.Frame( craft is null ? 0 : craft.Frame );
		if ( frame == _frameShown ) return;
		if ( _frameSprites is null )
		{
			_framePictures = new PicassoFxPixels[PicassoFxCaps.FramesMost];
			_frameSprites = new Sprite[PicassoFxCaps.FramesMost];
		}
		Sprite sprite = null;
		for ( int k = 0; k < _frameSprites.Length && sprite is null; k++ )
			if ( _framePictures[k] == frame ) sprite = _frameSprites[k];
		if ( sprite is null )
		{
			if ( _world is null ) _world = _root.Scene.GetSystem<PicassoFxWorldSystem>();
			Texture texture = _world is null ? null : _world.PixelTexture( frame, Owner );
			if ( texture is null ) return;
			sprite = Sprite.FromTexture( texture );
			var slot = _frameNext;
			_frameNext = (_frameNext + 1) % _frameSprites.Length;
			_framePictures[slot] = frame;
			_frameSprites[slot] = sprite;
		}
		_frameShown = frame;
		_pixelsKey = frame.Key;
		_picture = -1;
		_renderer.TextureFilter = FilterMode.Point;
		_renderer.Sprite = sprite;
	}

	/// <summary>Hides it from your own first-person camera, the shader's drawing too.</summary>
	public void HideFromViewer( bool hide )
	{
		_hiddenFromViewer = hide;
		_shaded?.HideFromViewer( hide );
	}

	// The engine's sprites step aside while a shader draws the layer
	void HideEngineSprites()
	{
		_engineHidden = true;
		_drawnBefore = 0;
		for ( int i = 0; i < _pool.Count; i++ )
		{
			var p = _pool[i];
			p.Alpha = 0f;
			p.Size = Vector3.Zero;
		}
	}
}
