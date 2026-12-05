/// <summary>
/// Draws a sprite or trail layer with one of Picasso's stock particle shaders (<see cref="PicassoFxShaders"/>, the
/// layer's <c>Shader</c>; Default is the engine's sprite, drawn by <see cref="PicassoFxSpriteDrawer"/> and the trail
/// renderer instead). Quads and ribbons are one mesh a layer whose vertices are made once (six a particle or ribbon
/// segment, each pointing at its record); a frame writes one record a particle or ribbon point into a GPU buffer
/// (centre, size, velocity, roll, colour, age, seed), which the shader builds into camera-facing quads, streaks or a
/// strip (picasso_fx_vs.hlsl). The mesh is drawn by a model renderer on a child object, not by a raw scene object, so
/// it carries the effect's tags: the menu studio's camera draws only tagged things, and the viewer tag hides it from
/// your own first-person camera (scripts can't reach a raw scene object's tags). The child is moved and scaled round
/// what is drawn, which only places its culling box (the shader reads world positions from the records). Cloth
/// banners (Shader.Flag) are small meshes, one model renderer each, moved by the vertex animation texture. The level
/// of detail (D_PICASSO_LOD) follows <see cref="PicassoShaderLodSystem.LevelFor"/> at the layer's place and is written
/// only when it changes. Nothing is allocated per frame; the child and the buffer go with the component. The materials
/// come from the effects system's <see cref="PicassoFxResources"/>: until the layer's has loaded, it draws nothing.
/// </summary>
public sealed class PicassoFxShaderRenderer : Component
{
	// The engine's tag for your own body in first person (see PicassoFxLayerObject)
	const string ViewerTag = "viewer";
	// Most points a trail keeps for a shader
	const int MostTrailPoints = 48;
	// The baked cloth (Assets/textures/fx/fx_vat_flag.json): grid, frames, frames a second and bounds
	const int FlagColumns = 16;
	const int FlagRows = 8;
	const float FlagFrames = 64f;
	const float FlagFps = 24f;

	// The quads and ribbons: the child object and its model renderer (the mesh is made in Make)
	GameObject _holder;
	ModelRenderer _quads;
	int _shader = -1;
	int _level = -1;
	float _amount = -1f;
	float _additive = -1f;
	float _softness = -1f;
	float _nearFade = -1f;
	float _stretch = -1f;
	float _width = -1f;
	bool _hidden;
	bool _shown;
	PicassoShaderLodSystem _lod;
	// The effects system's loaded files, and the material of the shader last asked for (null while it loads)
	PicassoFxResources _files;
	int _materialShader = -1;
	string _materialPath = "";
	Material _material;
	int[] _order = new int[PicassoFxSwarm.Most];

	// A trail's points for a shader: where, when laid (seconds of this component's clock), oldest first
	Vector3[] _trailAt = new Vector3[MostTrailPoints];
	float[] _trailBorn = new float[MostTrailPoints];
	int _trailCount;
	float _clock;

	// Cloth banners: the shared grid model, the wave's running time, a renderer each with the LOD each was last given
	Model _flagModel;
	float _flagPhase;
	List<ModelRenderer> _flags = new List<ModelRenderer>();
	List<int> _flagLevels = new List<int>();

	/// <summary>The look's numbers (read live).</summary>
	public PicassoFxShaderSettings Settings { get; set; } = new PicassoFxShaderSettings();

	protected override void OnEnabled()
	{
		_holder = new GameObject( GameObject, true, "Picasso effect shader" );
		_holder.NetworkMode = NetworkMode.Never;
		_holder.Flags = _holder.Flags | GameObjectFlags.NotSaved;
		if ( _hidden ) _holder.Tags.Add( ViewerTag );
		_quads = _holder.Components.Create<ModelRenderer>();
		_quads.RenderType = ModelRenderer.ShadowRenderType.Off;
		_quads.Enabled = false;
		Forget();
		_lod = Scene.GetSystem<PicassoShaderLodSystem>();
		_post = Scene.GetSystem<PicassoPostFxSystem>();
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		_files = effects is null ? null : effects.Files;
		// A new renderer: its vertices are made again
		_capacity = 0;
	}

	protected override void OnDisabled()
	{
		if ( _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_quads = null;
		_records?.Dispose();
		_records = null;
		_capacity = 0;
		_shown = false;
	}

	// The shader and its knobs are written again on the next draw
	void Forget()
	{
		_shader = -1;
		_level = -1;
		_amount = -1f;
		_additive = -1f;
		_softness = -1f;
		_nearFade = -1f;
		_stretch = -1f;
		_width = -1f;
	}

	/// <summary>Hides it from your own first-person camera, or shows it again (Sandbox's <c>viewer</c> tag).</summary>
	public void HideFromViewer( bool hide )
	{
		if ( hide == _hidden ) return;
		_hidden = hide;
		if ( !_holder.IsValid() ) return;
		if ( hide ) _holder.Tags.Add( ViewerTag );
		else _holder.Tags.Remove( ViewerTag );
	}

	/// <summary>Where the camera is this frame (FadeNear and FadeFar fade each sprite by its distance from it).</summary>
	public Vector3 CameraAt { get; set; }

	// A heat layer copies the frame to bend it: at most PicassoFxCaps.HeatLayers draw at once, everyone's effects together
	bool HeatAllowed( PicassoFxLayer layer )
	{
		if ( layer.ShaderId != PicassoFxShaders.Heat ) return true;
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		return effects is null || effects.Caps.TakeHeat();
	}

	/// <summary>Draws nothing (the layer went back to Default, or is hidden).</summary>
	public void Hide()
	{
		// The kept vertices stay; it just stops drawing
		EmptyObject();
		HideFlags( 0 );
	}

	/// <summary>
	/// Draws the first <paramref name="most"/> sprites of a sprite layer, each with its mirror and radial copies: local
	/// ones from <paramref name="place"/> in <paramref name="facing"/>'s frame (as <see cref="PicassoFxSpriteDrawer"/> places them).
	/// </summary>
	public void DrawSwarm( PicassoFxLayer layer, Vector3 place, Rotation facing, int most )
	{
		var s = layer.Swarm;
		var count = Math.Min( s.Count, most );
		if ( _quads is null || count <= 0 || !Ready( layer ) || !HeatAllowed( layer ) )
		{
			Hide();
			return;
		}

		// Records first (a bigger buffer makes a new model, whose knobs Prepare then writes)
		var draw = PicassoFxShaders.DrawOf( layer.ShaderId );
		var copies = layer.Extras.CopyCount;
		var heat = layer.ShaderId == PicassoFxShaders.Heat;
		if ( draw == PicassoFxShaders.DrawStrip ) Begin( true, count, heat );
		else if ( draw == PicassoFxShaders.DrawQuads ) Begin( false, count * copies, heat );
		Prepare( layer, place );
		if ( draw == PicassoFxShaders.DrawMesh )
		{
			EmptyObject();
			DrawFlags( layer, place, facing, count );
			return;
		}

		HideFlags( 0 );
		if ( draw == PicassoFxShaders.DrawStrip ) SwarmStrip( layer, place, facing, count );
		else
		{
			var mirror = layer.Extras.Mirror;
			var turns = layer.Extras.Turns;
			for ( int i = 0; i < count; i++ )
			{
				var at = SpriteAt( s, i, place, facing );
				var velocity = VelocityOf( s, i, facing );
				var colour = new Color( s.OutR[i], s.OutG[i], s.OutB[i], s.OutAlpha[i] * (layer.Extras.Fades ? layer.Extras.Shows( (at - CameraAt).Length ) : layer.Extras.Seen) );
				var age = s.LifeOf( i, layer );
				for ( int copy = 0; copy < copies; copy++ )
				{
					// A copy's velocity turns with it, so streaks point the copy's way
					var copyAt = copy == 0 ? at : PicassoFxCopies.Place( at, place, facing, copy, mirror, turns );
					var copyVelocity = copy == 0 ? velocity : PicassoFxCopies.Place( place + velocity, place, facing, copy, mirror, turns ) - place;
					var roll = copy == 0 ? s.OutRoll[i] : PicassoFxCopies.Roll( s.OutRoll[i], copy, mirror, turns );
					Record( copyAt, s.OutSize[i], copyVelocity, roll * MathF.PI / 180f, colour, age, s.Seed[i] );
				}
			}
		}
		End();
	}

	/// <summary>
	/// Draws a trail layer through the points it laid behind <paramref name="place"/> over its lifetime: a ribbon
	/// (Shader.Ribbon), else a particle of the shader at each point (a smoke or spark trail). <paramref name="scale"/>
	/// is the body's size.
	/// </summary>
	public void DrawTrail( PicassoFxLayer layer, Vector3 place, float scale )
	{
		_clock += Time.Delta;
		LayPoint( place, layer.Lifetime );
		if ( _quads is null || _trailCount < 2 || !Ready( layer ) || !HeatAllowed( layer ) )
		{
			Hide();
			return;
		}

		// Banners need a sprite layer's particles: a trail draws them as soft puffs
		var draw = PicassoFxShaders.DrawOf( layer.ShaderId );
		if ( draw == PicassoFxShaders.DrawMesh ) draw = PicassoFxShaders.DrawQuads;
		Begin( draw != PicassoFxShaders.DrawQuads, _trailCount, layer.ShaderId == PicassoFxShaders.Heat );
		Prepare( layer, place );
		var start = layer.Colour;
		var end = layer.HasColourEnd ? layer.ColourEnd : start;
		var size = layer.Size * scale * 0.5f;
		HideFlags( 0 );
		var along = 0f;
		for ( int i = 0; i < _trailCount; i++ )
		{
			var age = Math.Clamp( (_clock - _trailBorn[i]) / Math.Max( layer.Lifetime, 0.01f ), 0f, 1f );
			var colour = Color.Lerp( start, end, age );
			colour = new Color( colour.r, colour.g, colour.b, start.a * (1f - age) );
			if ( draw == PicassoFxShaders.DrawQuads )
			{
				var velocity = i + 1 < _trailCount ? (_trailAt[i + 1] - _trailAt[i]) / Math.Max( _trailBorn[i + 1] - _trailBorn[i], 0.001f ) : Vector3.Zero;
				Record( _trailAt[i], size * (1f + age), velocity, 0f, colour, age, (i * 0.618034f) % 1f );
				continue;
			}

			// A ribbon point: its direction from the point before to the one after, how far along, its half width
			if ( i > 0 ) along += _trailAt[i - 1].Distance( _trailAt[i] ) / Math.Max( size * Settings.RibbonRepeatWidths * 2f, 0.01f );
			Record( _trailAt[i], size, NextOf( i ) - PrevOf( i ), along, colour, age, 0f );
		}
		End();
	}

	// This player's quality switch: high quality draws LitSmoke, Fire and Ribbon with their better stand-ins
	PicassoPostFxSystem _post;

	// The shader the layer draws with: its high quality stand-in when this player asks for them
	int ShaderFor( PicassoFxLayer layer ) => _post is not null && _post.HighQualityEffects ? PicassoFxShaders.Upgraded( layer.ShaderId ) : layer.ShaderId;

	// Whether the layer's material has loaded (into _material); while it loads the layer waits, drawing nothing. The
	// path is made only when the shader changes
	bool Ready( PicassoFxLayer layer )
	{
		var shader = ShaderFor( layer );
		if ( shader != _materialShader )
		{
			_materialShader = shader;
			_materialPath = PicassoFxShaders.MaterialOf( shader );
			_material = null;
		}
		if ( _material is null && _files is not null && _materialPath != "" ) _material = _files.MaterialAt( _materialPath );
		return _material is not null;
	}

	// The layer's shader (Ready's material), its knobs and the level of detail, each written only when it changes
	void Prepare( PicassoFxLayer layer, Vector3 place )
	{
		var shader = ShaderFor( layer );
		if ( _shader != shader )
		{
			_shader = shader;
			_quads.MaterialOverride = _material;
			if ( _flagModel is not null && _shader == PicassoFxShaders.Flag ) foreach ( var flag in _flags ) flag.Model = _flagModel;
		}

		var a = _quads.Attributes;
		var amount = layer.ShaderAmount;
		if ( amount != _amount )
		{
			_amount = amount;
			a.Set( "FxAmount", amount );
		}

		// Blend set: additive or not; unset, the layer's own way (Solid covers, and only the shaders that add glow)
		var blend = layer.Extras.Blend;
		var additive = blend >= 0 ? (blend == PicassoFxExtraNames.BlendAdditive ? 1f : 0f) : layer.Solid || !PicassoFxShaders.Adds( layer.ShaderId ) ? 0f : 1f;
		if ( additive != _additive )
		{
			_additive = additive;
			a.Set( "FxAdditive", additive );
		}

		var softness = Settings.Softness * (0.5f + amount);
		if ( softness != _softness )
		{
			_softness = softness;
			a.Set( "FxSoftness", softness );
		}

		if ( Settings.NearFade != _nearFade )
		{
			_nearFade = Settings.NearFade;
			a.Set( "FxNearFade", _nearFade );
		}

		if ( Settings.StretchSeconds != _stretch || Settings.StreakWidth != _width )
		{
			_stretch = Settings.StretchSeconds;
			_width = Settings.StreakWidth;
			a.Set( "StretchSeconds", _stretch );
			a.Set( "StreakWidth", _width );
		}

		var level = _lod is null ? 0 : _lod.LevelFor( place );
		if ( level != _level )
		{
			_level = level;
			a.SetCombo( PicassoShaderLodSystem.Combo, level );
		}
	}

	// Records: four float4s a particle (or ribbon point) in a GPU buffer the vertex shader reads (FxRecords, see
	// picasso_fx_vs.hlsl). The vertices are made once a size and kind and kept: six a record pointing at it, or six a
	// ribbon segment pointing at both its ends. A frame writes the records it draws and marks those after them not
	// drawn: a script-made Vertex costs 96 bytes of heap each time, a record nothing.
	const int RecordStep = 64;
	// A heat layer's mask cube round the camera (inches from its middle to a face; past the camera's near plane)
	const float HeatMaskInches = 3f;
	// A heat layer's mesh bounds (inches): it stands at the camera, so it is never culled
	const float HeatBounds = 65536f;
	GpuBuffer<Vector4> _records;
	List<Vector4> _data = new List<Vector4>();
	int _capacity;
	bool _strip;
	bool _heatMesh;
	int _written;
	int _drawnBefore;
	// The bounds grow round what is drawn
	Vector3 _min;
	Vector3 _max;

	// A frame of records: wanted of them, ribbon points when strip (else quads); heat for a heat layer's mesh
	void Begin( bool strip, int wanted, bool heat )
	{
		if ( wanted > _capacity || strip != _strip || heat != _heatMesh ) Make( strip, wanted, heat );
		_written = 0;
		_min = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		_max = new Vector3( float.MinValue, float.MinValue, float.MinValue );
	}

	// The buffer and the kept vertices for at least wanted records (grown in steps, made again when the kind changes):
	// a new mesh and model, so the buffer and the shader's knobs are written to it again. The shader ignores vertex
	// positions, but the engine's refraction mask (the depth pass that decides what of the frame copy a heat layer may
	// read: only what lies behind the mask) draws positions only: with them all at zero it masked nothing in, and the
	// copy read black wherever there was geometry. So a heat mesh's first six quads are the faces of a small cube that
	// stands round the camera (End), masking in everything past the near plane.
	void Make( bool strip, int wanted, bool heat )
	{
		var capacity = strip == _strip ? Math.Max( _capacity, wanted ) : wanted;
		capacity = Math.Max( (capacity + RecordStep - 1) / RecordStep * RecordStep, RecordStep );
		_strip = strip;
		_heatMesh = heat;
		_capacity = capacity;
		_records?.Dispose();
		_records = new GpuBuffer<Vector4>( capacity * 4, GpuBuffer.UsageFlags.Structured, "Picasso fx records" );
		_data.Clear();
		for ( int i = 0; i < capacity * 4; i++ ) _data.Add( Vector4.Zero );
		_drawnBefore = 0;

		var vertices = new List<Vertex>();
		if ( strip )
		{
			// Segment k from point k (a) to k + 1 (b): (a,-1) (b,-1) (b,1) / (a,-1) (b,1) (a,1)
			for ( int k = 0; k + 1 < capacity; k++ )
			{
				vertices.Add( Corner( k, k + 1, -1f, 0f, Vector3.Zero ) );
				vertices.Add( Corner( k + 1, k, -1f, 0f, Vector3.Zero ) );
				vertices.Add( Corner( k + 1, k, 1f, 0f, Vector3.Zero ) );
				vertices.Add( Corner( k, k + 1, -1f, 0f, Vector3.Zero ) );
				vertices.Add( Corner( k + 1, k, 1f, 0f, Vector3.Zero ) );
				vertices.Add( Corner( k, k + 1, 1f, 0f, Vector3.Zero ) );
			}
		}
		else
		{
			// Corners (-1,-1) (1,-1) (1,1) / (-1,-1) (1,1) (-1,1)
			for ( int r = 0; r < capacity; r++ )
			{
				vertices.Add( Corner( r, r, -1f, -1f, MaskAt( heat, r, -1f, -1f ) ) );
				vertices.Add( Corner( r, r, 1f, -1f, MaskAt( heat, r, 1f, -1f ) ) );
				vertices.Add( Corner( r, r, 1f, 1f, MaskAt( heat, r, 1f, 1f ) ) );
				vertices.Add( Corner( r, r, -1f, -1f, MaskAt( heat, r, -1f, -1f ) ) );
				vertices.Add( Corner( r, r, 1f, 1f, MaskAt( heat, r, 1f, 1f ) ) );
				vertices.Add( Corner( r, r, -1f, 1f, MaskAt( heat, r, -1f, 1f ) ) );
			}
		}

		// The mesh's own material is never drawn: the model renderer's override (the layer's shader) is
		var mesh = new Mesh( _material );
		mesh.CreateVertexBuffer<Vertex>( vertices.Count, Vertex.Layout, vertices );
		// A unit box: the child's scale makes it the box round what is drawn (a heat mesh: everywhere)
		var bounds = heat ? HeatBounds : 1f;
		mesh.Bounds = new BBox( new Vector3( -bounds, -bounds, -bounds ), new Vector3( bounds, bounds, bounds ) );
		_quads.Model = new ModelBuilder().AddMesh( mesh ).Create();
		_quads.Attributes.Set( "FxRecords", _records );
		Forget();
	}

	// One kept vertex: its record, the other end's (a ribbon segment), its corner and its place (the refraction mask's)
	static Vertex Corner( int record, int other, float x, float y, Vector3 at )
	{
		var v = new Vertex();
		v.Position = at;
		v.TexCoord0 = new Vector4( x, y, 0f, 0f );
		v.TexCoord1 = new Vector4( record, other, 0f, 0f );
		return v;
	}

	// A heat mesh's mask cube: record r < 6 is face r (axis r / 2, side + or -), its corner (x, y) on that face
	static Vector3 MaskAt( bool heat, int r, float x, float y )
	{
		if ( !heat || r >= 6 ) return Vector3.Zero;
		var side = r % 2 == 0 ? HeatMaskInches : -HeatMaskInches;
		x *= HeatMaskInches;
		y *= HeatMaskInches;
		var axis = r / 2;
		return axis == 0 ? new Vector3( side, x, y ) : axis == 1 ? new Vector3( x, side, y ) : new Vector3( x, y, side );
	}

	void End()
	{
		// Records drawn last frame and not now
		for ( int i = _written; i < _drawnBefore; i++ ) _data[i * 4 + 3] = Vector4.Zero;
		_drawnBefore = _written;
		_records.SetData( _data, 0 );
		if ( _written == 0 )
		{
			EmptyObject();
			return;
		}

		// The culling box: round what is drawn, with room for the quads round their centres and the longest streak. A
		// cube as big as the drawn box's half diagonal holds it however the parent turns it (and a whole Transform
		// would cost a script heap copy each frame). A heat mesh stands at the camera instead (its mask cube, see Make)
		var camera = Scene.Camera;
		if ( _heatMesh && camera is not null && camera.IsValid() )
		{
			_holder.WorldPosition = camera.WorldPosition;
			_holder.WorldScale = Vector3.One;
		}
		else
		{
			var half = (_max - _min) * 0.5f + new Vector3( 64f, 64f, 64f );
			var reach = half.Length;
			_holder.WorldPosition = (_min + _max) * 0.5f;
			_holder.WorldScale = new Vector3( reach, reach, reach );
		}
		if ( !_shown ) _quads.Enabled = true;
		_shown = true;
	}

	void EmptyObject()
	{
		if ( _quads is null || !_shown ) return;
		_quads.Enabled = false;
		_shown = false;
	}

	// One record (a particle, or a ribbon point: then velocity is its direction along, roll how far along, size its
	// half width); records past the capacity are dropped
	void Record( Vector3 at, float halfSize, Vector3 velocity, float roll, Color colour, float age, float seed )
	{
		if ( _written >= _capacity ) return;
		_min = new Vector3( Math.Min( _min.x, at.x ), Math.Min( _min.y, at.y ), Math.Min( _min.z, at.z ) );
		_max = new Vector3( Math.Max( _max.x, at.x ), Math.Max( _max.y, at.y ), Math.Max( _max.z, at.z ) );
		var i = _written * 4;
		_written++;
		_data[i] = new Vector4( at.x, at.y, at.z, halfSize );
		_data[i + 1] = new Vector4( velocity.x, velocity.y, velocity.z, roll );
		_data[i + 2] = new Vector4( colour.r, colour.g, colour.b, colour.a );
		_data[i + 3] = new Vector4( age, seed, 0f, 1f );
	}

	// A ribbon through a sprite layer's sprites: kept ones in their formation's order, flowing ones oldest first
	void SwarmStrip( PicassoFxLayer layer, Vector3 place, Rotation facing, int count )
	{
		var s = layer.Swarm;
		for ( int i = 0; i < count; i++ ) _order[i] = i;
		if ( layer.Keep <= 0 )
		{
			// Insertion sort by age, oldest first (64 at most)
			for ( int i = 1; i < count; i++ )
			{
				var k = _order[i];
				var j = i - 1;
				while ( j >= 0 && s.Age[_order[j]] < s.Age[k] )
				{
					_order[j + 1] = _order[j];
					j--;
				}
				_order[j + 1] = k;
			}
		}

		// A point each sprite: its direction from the point before to the one after, how far along, its half width
		var along = 0f;
		for ( int n = 0; n < count; n++ )
		{
			var i = _order[n];
			var at = SpriteAt( s, i, place, facing );
			if ( n > 0 )
			{
				var last = _order[n - 1];
				var width = Math.Max( (s.OutSize[last] + s.OutSize[i]) * 0.5f, 0.01f );
				along += SpriteAt( s, last, place, facing ).Distance( at ) / Math.Max( width * Settings.RibbonRepeatWidths * 2f, 0.01f );
			}
			var before = SpriteAt( s, _order[Math.Max( n - 1, 0 )], place, facing );
			var after = SpriteAt( s, _order[Math.Min( n + 1, count - 1 )], place, facing );
			var colour = new Color( s.OutR[i], s.OutG[i], s.OutB[i], s.OutAlpha[i] );
			Record( at, s.OutSize[i], after - before, along, colour, s.LifeOf( i, layer ), 0f );
		}
	}

	static Vector3 SpriteAt( PicassoFxSwarm s, int i, Vector3 place, Rotation facing )
	{
		var at = s.Local ? place + facing * new Vector3( s.Pz[i], -s.Px[i], s.Py[i] ) : new Vector3( s.Px[i], s.Py[i], s.Pz[i] );
		return at + facing * new Vector3( s.OutZ[i], -s.OutX[i], s.OutY[i] );
	}

	static Vector3 VelocityOf( PicassoFxSwarm s, int i, Rotation facing )
	{
		return s.Local ? facing * new Vector3( s.Vz[i], -s.Vx[i], s.Vy[i] ) : new Vector3( s.Vx[i], s.Vy[i], s.Vz[i] );
	}

	// A trail lays a point each spacing it moves (the newest point follows the place between), dropping old ones
	void LayPoint( Vector3 place, float lifetime )
	{
		var drop = 0;
		while ( drop < _trailCount && _clock - _trailBorn[drop] > lifetime ) drop++;
		if ( drop > 0 )
		{
			for ( int i = drop; i < _trailCount; i++ )
			{
				_trailAt[i - drop] = _trailAt[i];
				_trailBorn[i - drop] = _trailBorn[i];
			}
			_trailCount -= drop;
		}

		if ( _trailCount >= 2 && _trailAt[_trailCount - 2].Distance( place ) < Settings.TrailSpacing )
		{
			_trailAt[_trailCount - 1] = place;
			_trailBorn[_trailCount - 1] = _clock;
			return;
		}

		if ( _trailCount == MostTrailPoints )
		{
			for ( int i = 1; i < _trailCount; i++ )
			{
				_trailAt[i - 1] = _trailAt[i];
				_trailBorn[i - 1] = _trailBorn[i];
			}
			_trailCount--;
		}

		_trailAt[_trailCount] = place;
		_trailBorn[_trailCount] = _clock;
		_trailCount++;
	}

	Vector3 PrevOf( int i ) => _trailAt[Math.Max( i - 1, 0 )];

	Vector3 NextOf( int i ) => _trailAt[Math.Min( i + 1, _trailCount - 1 )];

	// Cloth banners: one model renderer a sprite (up to MostFlags), turned to face the camera round the up axis
	void DrawFlags( PicassoFxLayer layer, Vector3 place, Rotation facing, int count )
	{
		if ( _flagModel is null ) _flagModel = BuildFlag();
		var shown = Math.Min( count, Settings.MostFlags );
		while ( _flags.Count < shown )
		{
			var go = new GameObject( GameObject, true, "Picasso effect banner" );
			go.NetworkMode = NetworkMode.Never;
			go.Flags = go.Flags | GameObjectFlags.NotSaved;
			if ( _hidden ) go.Tags.Add( ViewerTag );
			var r = go.Components.Create<ModelRenderer>();
			r.Model = _flagModel;
			r.RenderType = ModelRenderer.ShadowRenderType.Off;
			_flags.Add( r );
			_flagLevels.Add( -1 );
		}

		var s = layer.Swarm;
		var camera = Scene.Camera;
		var eye = camera is not null && camera.IsValid() ? camera.WorldPosition : place;
		var speed = Settings.FlagSlowSpeed + (Settings.FlagFastSpeed - Settings.FlagSlowSpeed) * layer.ShaderAmount;
		var loop = FlagFrames / FlagFps;
		// One running time for the layer's banners, each offset by its seed: a kept sprite's Age starts again every
		// Lifetime, and the cloth jumped back with it
		_flagPhase = (_flagPhase + MathF.Max( Time.Delta, 0f ) * speed) % loop;
		for ( int i = 0; i < shown; i++ )
		{
			var r = _flags[i];
			var go = r.GameObject;
			if ( !go.Enabled ) go.Enabled = true;
			if ( go.Tags.Has( ViewerTag ) != _hidden )
			{
				if ( _hidden ) go.Tags.Add( ViewerTag );
				else go.Tags.Remove( ViewerTag );
			}

			// Upright (a sprite's random roll turned the cloth round its length, some banners edge-on), turned from
			// square-on to the camera by FlagTurn so the wave shows along its edges
			var at = SpriteAt( s, i, place, facing );
			var toEye = eye - at;
			var yaw = MathF.Atan2( toEye.y, toEye.x ) * 180f / MathF.PI;
			go.WorldPosition = at;
			go.WorldRotation = Rotation.FromYaw( yaw + 90f + Settings.FlagTurn );
			var height = s.OutSize[i] * Settings.FlagHeightPerSize;
			go.WorldScale = new Vector3( height, height, height );
			r.Tint = new Color( s.OutR[i], s.OutG[i], s.OutB[i], 1f );

			var so = r.SceneObject;
			if ( so is not null ) so.Attributes.Set( "VatTime", (_flagPhase + s.Seed[i] * loop) % loop );
			if ( _lod is not null ) _flagLevels[i] = _lod.Keep( r, _flagLevels[i] );
		}

		HideFlags( shown );
	}

	void HideFlags( int from )
	{
		for ( int i = from; i < _flags.Count; i++ )
		{
			var go = _flags[i].GameObject;
			if ( go.Enabled ) go.Enabled = false;
		}
	}

	// The banner's grid: 16 × 8 vertices, its second uv the column in the baked textures (vertex index + 0.5 over 128);
	// the shader moves each to its baked place, so the rest shape only matters for the bounds
	Model BuildFlag()
	{
		var material = _material;
		var vertices = new List<Vertex>();
		var total = FlagColumns * FlagRows;
		for ( int row = 0; row < FlagRows; row++ )
		{
			for ( int col = 0; col < FlagColumns; col++ )
			{
				var v = new Vertex();
				var u = (float)col / (FlagColumns - 1);
				var h = (float)row / (FlagRows - 1);
				v.Position = new Vector3( u * 2f, 0f, h );
				v.Normal = new Vector3( 0f, -1f, 0f );
				v.Tangent = new Vector4( 1f, 0f, 0f, 1f );
				v.Color = new Color( 1f, 1f, 1f, 1f ).ToColor32();
				v.TexCoord0 = new Vector4( u, h, 0f, 0f );
				v.TexCoord1 = new Vector4( (row * FlagColumns + col + 0.5f) / total, 0f, 0f, 0f );
				vertices.Add( v );
			}
		}

		var indices = new List<int>();
		for ( int row = 0; row < FlagRows - 1; row++ )
		{
			for ( int col = 0; col < FlagColumns - 1; col++ )
			{
				var a = row * FlagColumns + col;
				var b = a + 1;
				var c = a + FlagColumns;
				var d = c + 1;
				indices.Add( a );
				indices.Add( b );
				indices.Add( d );
				indices.Add( a );
				indices.Add( d );
				indices.Add( c );
			}
		}

		var mesh = new Mesh( material );
		mesh.CreateVertexBuffer<Vertex>( vertices.Count, Vertex.Layout, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );
		// The baked cloth's bounds over every frame, with room
		mesh.Bounds = new BBox( new Vector3( -0.2f, -0.8f, -0.5f ), new Vector3( 2.2f, 0.7f, 1.2f ) );
		return new ModelBuilder().AddMesh( mesh ).Create();
	}
}
