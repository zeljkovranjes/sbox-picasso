/// <summary>
/// <see cref="PicassoFxWorld"/> in a scene: traces through the scene's physics (world statics only: no players,
/// props or hitboxes), and decals as <see cref="Decal"/> components on local objects (never networked or saved), one
/// per slot of a <see cref="PicassoFxDecalBook"/>, with a definition per built-in kind made once from Picasso's own
/// texture. A decal fades over its last second, then its object goes.
/// </summary>
public sealed class PicassoFxSceneWorld : PicassoFxWorld
{
	Scene _scene;
	string[] _skip = new string[] { "player", "playercontroller", "ragdoll", "trigger", "viewer" };
	PicassoFxDecalBook _book = new PicassoFxDecalBook();
	GameObject[] _objects;
	Decal[] _decals;
	Color[] _tints;
	List<List<DecalDefinition>> _kinds = new List<List<DecalDefinition>>();
	GameObject _root;
	// The trace with its filters, built once: Scene.Trace makes a new builder each read and every chained call copied
	// it onto the heap (2.8 KB a trace); rays from a kept builder cost nothing
	SceneTrace _trace;
	bool _traceMade;

	public PicassoFxSceneWorld( Scene scene )
	{
		_scene = scene;
		_objects = new GameObject[PicassoFxDecalBook.Slots];
		_decals = new Decal[PicassoFxDecalBook.Slots];
		_tints = new Color[PicassoFxDecalBook.Slots];
	}

	/// <summary>The decals' book, for checks.</summary>
	public PicassoFxDecalBook Book => _book;

	public override bool Cast( float fromX, float fromY, float fromZ, float toX, float toY, float toZ )
	{
		var from = new Vector3( fromX, fromY, fromZ );
		var to = new Vector3( toX, toY, toZ );
		if ( !PicassoFxCaps.Finite( from ) || !PicassoFxCaps.Finite( to ) || _scene is null || !_scene.IsValid() ) return false;
		var way = to - from;
		var length = way.Length;
		if ( length < 0.001f ) return false;
		if ( length > PicassoFxCaps.TraceMostLength ) to = from + way * (PicassoFxCaps.TraceMostLength / length);
		if ( !_traceMade ) MakeTrace();
		var trace = _trace.Ray( from, to ).Run();
		if ( !trace.Hit || trace.StartedSolid ) return false;
		var at = trace.HitPosition;
		var normal = trace.Normal;
		HitX = at.x;
		HitY = at.y;
		HitZ = at.z;
		NormalX = normal.x;
		NormalY = normal.y;
		NormalZ = normal.z;
		return true;
	}

	public override bool CastSurface( float fromX, float fromY, float fromZ, float toX, float toY, float toZ )
	{
		var from = new Vector3( fromX, fromY, fromZ );
		var to = new Vector3( toX, toY, toZ );
		if ( !PicassoFxCaps.Finite( from ) || !PicassoFxCaps.Finite( to ) || _scene is null || !_scene.IsValid() ) return false;
		var way = to - from;
		var length = way.Length;
		if ( length < 0.001f ) return false;
		if ( length > PicassoFxCaps.TraceMostLength ) to = from + way * (PicassoFxCaps.TraceMostLength / length);
		if ( !_traceMade ) MakeTrace();
		var trace = _trace.Ray( from, to ).Run();
		if ( !trace.Hit || trace.StartedSolid ) return false;
		HitX = trace.HitPosition.x;
		HitY = trace.HitPosition.y;
		HitZ = trace.HitPosition.z;
		NormalX = trace.Normal.x;
		NormalY = trace.Normal.y;
		NormalZ = trace.Normal.z;
		// Only the fixed words: never a material's path
		HitSurface = trace.Surface is null ? "" : PicassoFxStep.SurfaceOf( trace.Surface.ResourceName );
		return true;
	}

	/// <summary>The first world surface from <paramref name="from"/> along <paramref name="direction"/> (statics only, no players), within <see cref="PicassoFxCaps.AimMostReach"/>; that far along when nothing is hit.</summary>
	public Vector3 Aim( Vector3 from, Vector3 direction )
	{
		if ( !PicassoFxCaps.Finite( from ) || !PicassoFxCaps.Finite( direction ) || direction.LengthSquared < 0.0001f || _scene is null || !_scene.IsValid() ) return from;
		var to = from + direction.Normal * PicassoFxCaps.AimMostReach;
		if ( !_traceMade ) MakeTrace();
		var trace = _trace.Ray( from, to ).Run();
		return trace.Hit && !trace.StartedSolid ? trace.HitPosition : to;
	}

	/// <summary>
	/// Whether world statics stand between <paramref name="from"/> and <paramref name="to"/> (within
	/// <see cref="PicassoFxCaps.AimMostReach"/>; no players or props): one trace from the current owner's budget. None
	/// left: false (seen).
	/// </summary>
	public bool Blocked( Vector3 from, Vector3 to )
	{
		if ( OwnerTracesLeft <= 0 || !PicassoFxCaps.Finite( from ) || !PicassoFxCaps.Finite( to ) || _scene is null || !_scene.IsValid() ) return false;
		var way = to - from;
		var length = way.Length;
		if ( length < 1f ) return false;
		TracesLeft--;
		TraceOwnerLeft[TraceOwner]--;
		TracesMade++;
		// Short of the place itself, so the body or a wall it touches doesn't count
		var end = from + way * (MathF.Min( length - 2f, PicassoFxCaps.AimMostReach ) / length);
		if ( !_traceMade ) MakeTrace();
		var trace = _trace.Ray( from, end ).Run();
		return trace.Hit && !trace.StartedSolid;
	}

	// Rays through world statics only (no players, ragdolls, triggers or the viewer's own model). The result is read
	// where it is run: a script method returning a trace result copies it onto the heap
	void MakeTrace()
	{
		_trace = _scene.Trace.IgnoreDynamic().WithoutTags( _skip );
		_traceMade = true;
	}

	public override bool Decal( string owner, int kind, Vector3 at, Vector3 normal, float size, Color tint, float seconds )
	{
		if ( kind < 0 || kind >= PicassoFxDecalKinds.Count || !PicassoFxCaps.Finite( at ) || !PicassoFxCaps.Finite( normal ) ) return false;
		if ( _scene is null || !_scene.IsValid() ) return false;
		var now = Time.Now;
		if ( !_book.Admit( owner, seconds, now ) ) return false;
		var slot = _book.Slot;
		var decal = DecalIn( slot );
		if ( decal is null ) return false;

		// Flat on what is there: a script's normal is often only roughly out (a shot's way back), and a decal projected
		// at a slant fades by its angle (the engine's attenuation) and smears, so a scorch from a shot at the floor
		// never showed. A short ray across the place along that normal finds the surface and its own way out (world
		// statics only: on a prop, or with nothing there, the given normal stays)
		if ( !_traceMade ) MakeTrace();
		var across = _trace.Ray( at + normal * 4f, at - normal * 6f ).Run();
		if ( across.Hit && !across.StartedSolid && Vector3.Dot( across.Normal, normal ) > 0f )
		{
			at = across.HitPosition;
			normal = across.Normal;
		}

		var o = _objects[slot];
		o.WorldPosition = at + normal * 1f;
		o.WorldRotation = Rotation.LookAt( -normal ) * Rotation.FromRoll( PicassoFxRandom.Hash( now * 7.31 + slot ) * 360f );
		decal.Decals = DefinitionsOf( kind );
		decal.Size = new Vector2( size, size );
		decal.Depth = 8f;
		tint = PicassoFxLayer.CleanColour( tint );
		_tints[slot] = tint;
		decal.ColorTint = tint;
		if ( !o.Enabled ) o.Enabled = true;
		return true;
	}

	/// <summary>Ages the decals: those in their last second fade, those done go.</summary>
	public void StepDecals()
	{
		var now = Time.Now;
		_book.Step( now );
		for ( int i = 0; i < PicassoFxDecalBook.Slots; i++ )
		{
			var o = _objects[i];
			if ( o is null || !o.IsValid() || !o.Enabled ) continue;
			if ( !_book.Alive[i] )
			{
				o.Enabled = false;
				continue;
			}
			var fade = _book.Opacity( i, now );
			if ( fade >= 1f ) continue;
			var t = _tints[i];
			_decals[i].ColorTint = new Color( t.r, t.g, t.b, t.a * fade );
		}
	}

	// The slot's decal object, made the first time (disabled between uses)
	Decal DecalIn( int slot )
	{
		var o = _objects[slot];
		if ( o is not null && o.IsValid() ) return _decals[slot];
		if ( _root is null || !_root.IsValid() )
		{
			_root = _scene.CreateObject( true );
			_root.Name = "Picasso effect decals";
			_root.NetworkMode = NetworkMode.Never;
			_root.Flags = _root.Flags | GameObjectFlags.NotSaved;
		}
		o = new GameObject( _root, false, "Picasso effect decal" );
		o.NetworkMode = NetworkMode.Never;
		o.Flags = o.Flags | GameObjectFlags.NotSaved;
		var decal = o.Components.Create<Decal>();
		decal.LifeTime = 0f;
		_objects[slot] = o;
		_decals[slot] = decal;
		return decal;
	}

	// One definition list per kind, made once from the kind's built-in texture
	List<DecalDefinition> DefinitionsOf( int kind )
	{
		while ( _kinds.Count < PicassoFxDecalKinds.Count ) _kinds.Add( null );
		if ( _kinds[kind] is null )
		{
			var definition = new DecalDefinition();
			definition.ColorTexture = Texture.Load( PicassoFxDecalKinds.TextureOf( kind ) );
			definition.Width = 1f;
			definition.Height = 1f;
			_kinds[kind] = new List<DecalDefinition> { definition };
		}
		return _kinds[kind];
	}
}
