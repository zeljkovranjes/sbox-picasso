/// <summary>
/// The object one layer of a worn effect shows on, local only (never networked or saved), under its effect's root:
/// sprites (<see cref="PicassoFxSpriteDrawer"/>), a shadowless light, a trail, or a drawn shape
/// (<see cref="PicassoFxShapeDrawer"/>). Placed each frame where its layer says. On your own body in first person, a
/// layer on a joint that view can't see is hidden from your camera the way Sandbox hides your body (<see cref="HideFromViewer"/>).
/// </summary>
public sealed class PicassoFxLayerObject
{
	// Sandbox's tag for your own body in first person: your camera leaves out everything carrying it (and its children)
	const string ViewerTag = "viewer";

	GameObject _object;
	int _kind;
	PicassoFxSpriteDrawer _sprites;
	PicassoFxShapeDrawer _shape;
	PointLight _light;
	TrailRenderer _trail;
	PicassoFxShaderRenderer _trailShaded;
	PicassoFxBeamDrawer _beam;
	PicassoFxGhosts _ghosts;

	PicassoFxModelDrawer _models;

	/// <summary>Whose effect it is (the wearer's id, "" for you), for the mesh particles' per-player cap.</summary>
	public string Owner { get; set; } = "";

	/// <summary>Where the camera is this frame (FadeNear, FadeFar), set by the run before <see cref="Show"/>.</summary>
	public Vector3 CameraAt { get; set; }
	// How much of a non-sprite layer shows by its fades this frame
	float _fade = 1f;

	// The trail's colour as set last, so its gradient is only rebuilt when the colour changes
	Color _trailColour;
	Color _trailEnd;
	float _trailWidth = -1f;
	// The trail's Blend as set last (-1 the layer's own way), and the engine's blending to go back to
	int _trailBlend = -1;
	BlendMode _trailDefaultBlend;
	bool _hiddenFromViewer;
	// A light's brightness as shown, easing towards its Amount (no flashing); from 0 each time it shows
	float _brightness;
	// Lights riding a sprite layer's sprites (layer.Lights): made when first asked for, each easing on its own
	List<PointLight> _spriteLights;
	float[] _spriteBright;
	// Batch 7: a light's projected pattern (light.Pattern): a spot light throwing the pattern's texture, standing in for
	// the point light (still one light), made the first time a pattern shows; the pattern its cookie shows
	SpotLight _spot;
	string _cookieKey = "";
	PicassoFxWorldSystem _world;

	public PicassoFxLayerObject( GameObject root, PicassoFxLayer layer )
	{
		_kind = layer.Kind;
		_object = new GameObject( root, true, "Picasso effect " + layer.KindName.ToLowerInvariant() );
		_object.NetworkMode = NetworkMode.Never;
		_object.Flags = _object.Flags | GameObjectFlags.NotSaved;

		if ( _kind == PicassoFxLayer.KindSprite ) _sprites = new PicassoFxSpriteDrawer( _object );
		else if ( _kind == PicassoFxLayer.KindDraw ) _shape = new PicassoFxShapeDrawer( _object );
		else if ( _kind == PicassoFxLayer.KindBeam ) _beam = new PicassoFxBeamDrawer( _object );
		else if ( _kind == PicassoFxLayer.KindGhost ) _ghosts = new PicassoFxGhosts( _object );
		else if ( _kind == PicassoFxLayer.KindLight )
		{
			_light = _object.Components.Create<PointLight>();
			_light.Shadows = false;
		}
		else
		{
			_trail = _object.Components.Create<TrailRenderer>();
			_trail.MaxPoints = 32;
			_trail.PointDistance = 2f;
			_trailDefaultBlend = _trail.BlendMode;
		}
	}

	/// <summary>Hides it from your own first-person camera (<paramref name="hide"/>) or shows it to it again; others and the menu's camera always see it.</summary>
	public void HideFromViewer( bool hide )
	{
		if ( hide == _hiddenFromViewer ) return;
		_hiddenFromViewer = hide;
		if ( hide ) _object.Tags.Add( ViewerTag );
		else _object.Tags.Remove( ViewerTag );
		_sprites?.HideFromViewer( hide );
		_shape?.HideFromViewer( hide );
		_trailShaded?.HideFromViewer( hide );
		_beam?.HideFromViewer( hide );
		_models?.HideFromViewer( hide );
	}

	/// <summary>
	/// Shows <paramref name="layer"/> at <paramref name="place"/>: <paramref name="facing"/> is its facing's frame,
	/// <paramref name="turn"/> that with its rotation and spin (a drawn shape's), <paramref name="scale"/> the body's size.
	/// <paramref name="allowed"/> false hides it (a hidden effect, or past the budget); a sprite layer draws its first
	/// <paramref name="sprites"/> at most.
	/// </summary>
	public void Show( PicassoFxLayer layer, Vector3 place, Rotation facing, Rotation turn, float scale, bool allowed, int sprites )
	{
		if ( _kind == PicassoFxLayer.KindSprite )
		{
			_sprites.Owner = Owner;
			_sprites.CameraAt = CameraAt;
			// Mesh particles (layer.Model, a listed model): the sprites step aside
			if ( layer.Extras.ModelId >= 0 )
			{
				_sprites.Draw( layer, place, facing, 0 );
				if ( _models is null )
				{
					_models = _object.Components.Create<PicassoFxModelDrawer>();
					_models.HideFromViewer( _hiddenFromViewer );
				}
				_models.Draw( layer, place, facing, allowed ? sprites : 0, Owner, 0f );
				return;
			}

			_models?.Hide();
			_sprites.Draw( layer, place, facing, allowed ? sprites : 0 );
			return;
		}

		// Faded by distance from the camera and behind walls (by the layer's place): a light dims, a trail thins, a drawn
		// shape or a beam goes once nothing of it would show
		_fade = layer.Extras.Shows( (place - CameraAt).Length );
		var shown = !layer.Off && allowed && _fade > 0.01f;
		if ( _object.Enabled != shown ) _object.Enabled = shown;
		if ( !shown )
		{
			_brightness = 0f;
			return;
		}

		_object.WorldPosition = place;
		if ( _kind == PicassoFxLayer.KindDraw ) _shape.Draw( layer, place, turn, layer.Scale * scale, scale );
		else if ( _kind == PicassoFxLayer.KindBeam ) _beam.Draw( layer, place, facing, true );
		else if ( _kind == PicassoFxLayer.KindLight ) Light( layer, scale );
		else if ( layer.ShaderId != PicassoFxShaders.Default ) ShadedTrail( layer, place, scale );
		else Trail( layer, scale );
	}

	/// <summary>
	/// Moves a ghost layer's afterimages on (<see cref="PicassoFxGhosts"/>): <paramref name="shown"/> false makes no
	/// new ones. The copies showing are held to the shader level of detail, the player's
	/// <paramref name="allowance"/> and (another player's) everyone's <paramref name="caps"/>; a pretended
	/// <paramref name="drift"/> (inches a second) trails them back. Returns how many show.
	/// </summary>
	public int ShowGhost( PicassoFxLayer layer, PicassoFxEffect effect, PicassoFxBody body, PicassoFxActor actor, bool shown, PicassoFxAllowance allowance, PicassoFxCaps caps, PicassoAppearanceSystem heavy, Vector3 drift )
	{
		var most = layer.Copies;
		// The level of detail goes by the game camera's distance; a still (drift set) is far from it but framed up close
		// by its own camera, so it keeps every copy
		var lods = drift == Vector3.Zero ? _object.Scene.GetSystem<PicassoShaderLodSystem>() : null;
		var level = lods is null ? 0 : lods.LevelFor( _object.WorldPosition );
		if ( level == 1 ) most = Math.Max( 1, most / 2 );
		else if ( level >= 2 ) most = 1;
		most = allowance.TakeGhosts( most );
		if ( caps is not null ) most = caps.TakeGhosts( most );
		_ghosts.Drift = drift;
		var showing = _ghosts.Draw( layer, effect, body, actor, shown, most, heavy );
		// What wasn't shown goes back to the totals' next layers
		allowance.GiveGhosts( most - showing );
		return showing;
	}

	// A trail with a stock shader: the shader draws its path; the engine's trail stops laying points meanwhile
	void ShadedTrail( PicassoFxLayer layer, Vector3 place, float scale )
	{
		if ( _trailShaded is null )
		{
			_trailShaded = _object.Components.Create<PicassoFxShaderRenderer>();
			_trailShaded.HideFromViewer( _hiddenFromViewer );
		}
		if ( _trail.Emitting ) _trail.Emitting = false;
		_trailShaded.DrawTrail( layer, place, scale );
	}

	void Light( PicassoFxLayer layer, float scale )
	{
		// Eased (PicassoFxCaps.LightEaseSeconds): a script flipping Amount every frame can't strobe a light; its rhythm
		// and When dim it the same way
		var target = layer.Amount * layer.Shown * layer.LookBright * _fade;
		_brightness += (target - _brightness) * (1f - MathF.Exp( -Time.Delta / PicassoFxCaps.LightEaseSeconds ));
		var c = PicassoFxLook.Whole( layer, layer.LookTime );
		var craft = layer.Extras.Craft;
		if ( craft is not null && craft.HasPattern )
		{
			Pattern( layer, craft, c, scale );
			return;
		}
		if ( _spot is not null && _spot.GameObject.Enabled )
		{
			_spot.GameObject.Enabled = false;
			_light.Enabled = true;
		}
		_light.LightColor = new Color( c.r * _brightness, c.g * _brightness, c.b * _brightness, 1f );
		_light.Radius = layer.Size * scale * layer.LookSize;
	}

	// The pattern thrown along PatternAim, turned by PatternSpin; it changes at most three times a second and stays dark
	// until its first texture is made (one per different pattern, kept by the world system)
	void Pattern( PicassoFxLayer layer, PicassoFxCraftLayer craft, Color c, float scale )
	{
		if ( _spot is null )
		{
			var holder = new GameObject( _object, true, "Picasso effect pattern light" );
			holder.NetworkMode = NetworkMode.Never;
			holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
			_spot = holder.Components.Create<SpotLight>();
			_spot.Shadows = false;
			_spot.LightColor = Color.Black;
		}
		if ( _light.Enabled ) _light.Enabled = false;
		if ( !_spot.GameObject.Enabled ) _spot.GameObject.Enabled = true;

		craft.StepPattern( Time.Now );
		if ( _cookieKey != craft.ShownKey )
		{
			if ( _world is null ) _world = _object.Scene.GetSystem<PicassoFxWorldSystem>();
			var texture = _world is null ? null : _world.PatternTexture( craft, Owner );
			if ( texture is not null )
			{
				_spot.Cookie = texture;
				_cookieKey = craft.ShownKey;
			}
		}

		var b = _cookieKey == "" ? 0f : _brightness;
		_spot.LightColor = new Color( c.r * b, c.g * b, c.b * b, 1f );
		_spot.Radius = layer.Size * scale * layer.LookSize;
		_spot.ConeOuter = craft.PatternAngle;
		_spot.ConeInner = craft.PatternAngle * 0.85f;
		var aim = craft.PatternAim;
		var up = MathF.Abs( aim.z ) > 0.99f ? Vector3.Forward : Vector3.Up;
		_spot.GameObject.WorldRotation = Rotation.LookAt( aim, up ) * Rotation.FromRoll( craft.PatternTurn );
	}

	/// <summary>
	/// Hangs <paramref name="count"/> shadowless lights (the player's lights given, <see cref="PicassoFxCaps.SpriteLightsPerLayer"/>
	/// at most) on a sprite layer's sprites, spread over the swarm, in each sprite's colour; their brightness eases
	/// (<see cref="PicassoFxCaps.LightEaseSeconds"/>) so they can't strobe. The rest are switched off.
	/// </summary>
	public void ShowLights( PicassoFxLayer layer, Vector3 place, Rotation facing, float scale, int count )
	{
		if ( _kind != PicassoFxLayer.KindSprite ) return;
		var s = layer.Swarm;
		var n = Math.Min( Math.Min( count, PicassoFxCaps.SpriteLightsPerLayer ), s.Count );
		if ( _spriteLights is null )
		{
			if ( n <= 0 ) return;
			_spriteLights = new List<PointLight>();
			_spriteBright = new float[PicassoFxCaps.SpriteLightsPerLayer];
		}
		while ( _spriteLights.Count < n )
		{
			var holder = new GameObject( _object, true, "Picasso effect sprite light" );
			holder.NetworkMode = NetworkMode.Never;
			holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
			var made = holder.Components.Create<PointLight>();
			made.Shadows = false;
			made.LightColor = Color.Black;
			_spriteLights.Add( made );
		}

		var ease = 1f - MathF.Exp( -Time.Delta / PicassoFxCaps.LightEaseSeconds );
		for ( int k = 0; k < _spriteLights.Count; k++ )
		{
			var light = _spriteLights[k];
			if ( k >= n )
			{
				_spriteBright[k] = 0f;
				if ( light.GameObject.Enabled ) light.GameObject.Enabled = false;
				continue;
			}
			if ( !light.GameObject.Enabled ) light.GameObject.Enabled = true;

			var i = k * s.Count / n;
			var at = s.Local ? place + facing * new Vector3( s.Pz[i], -s.Px[i], s.Py[i] ) : new Vector3( s.Px[i], s.Py[i], s.Pz[i] );
			light.WorldPosition = at + facing * new Vector3( s.OutZ[i], -s.OutX[i], s.OutY[i] );
			var target = Math.Clamp( SpriteLightBrightness * s.OutAlpha[i] * layer.Shown * layer.LookBright * layer.Extras.Shows( (light.WorldPosition - CameraAt).Length ), 0f, PicassoFxCaps.SpriteLightMostBrightness );
			_spriteBright[k] += (target - _spriteBright[k]) * ease;
			var b = _spriteBright[k];
			light.LightColor = new Color( s.OutR[i] * b, s.OutG[i] * b, s.OutB[i] * b, 1f );
			// A sprite's size is already the body's size: only the cap scales with it
			light.Radius = Math.Min( s.OutSize[i] * SpriteLightReach, PicassoFxCaps.SpriteLightMostRadius * scale );
		}
	}

	// A sprite light at a sprite's full alpha is as bright as a light layer at Amount 2, and reaches 8 sprite sizes
	const float SpriteLightBrightness = 2f;
	const float SpriteLightReach = 8f;

	void Trail( PicassoFxLayer layer, float scale )
	{
		_trailShaded?.Hide();
		_trail.LifeTime = layer.Lifetime;
		_trail.Emitting = true;

		var width = layer.Size * scale * layer.LookSize;
		if ( width != _trailWidth )
		{
			_trailWidth = width;
			_trail.Width = width;
		}

		// Blend: the engine's trail has no additive mode, so Additive lightens and Alpha and Opaque cover
		var blend = layer.Extras.Blend;
		if ( blend != _trailBlend )
		{
			_trailBlend = blend;
			_trail.BlendMode = blend < 0 ? _trailDefaultBlend : blend == PicassoFxExtraNames.BlendAdditive ? BlendMode.Lighten : BlendMode.Normal;
		}

		// Its colour by its colour mode (in steps of 1/32, so a rainbow rebuilds the gradient a few times a second, not every frame)
		var whole = PicassoFxLook.Whole( layer, layer.LookTime );
		var c = new Color( Step( whole.r ), Step( whole.g ), Step( whole.b ), Step( whole.a * layer.LookBright * _fade ) );
		var end = layer.HasColourEnd ? layer.ColourEnd : c;
		if ( c.r == _trailColour.r && c.g == _trailColour.g && c.b == _trailColour.b && c.a == _trailColour.a
			&& end.r == _trailEnd.r && end.g == _trailEnd.g && end.b == _trailEnd.b ) return;

		_trailColour = c;
		_trailEnd = end;
		var gradient = new Gradient();
		gradient.AddColor( 0f, new Color( c.r, c.g, c.b, 1f ) );
		gradient.AddColor( 1f, new Color( end.r, end.g, end.b, 1f ) );
		gradient.AddAlpha( 0f, c.a );
		gradient.AddAlpha( 1f, 0f );
		_trail.Color = gradient;
	}

	static float Step( float v ) => MathF.Round( v * 32f ) / 32f;
}
