/// <summary>
/// One of the skin's stickers for the Weapons window's gizmo, on the held weapon's world model (the stickers' own
/// space). Its frame sits on the sticker with the surface's axes: X out of the surface (its normal), Y and Z along it,
/// so the Y and Z arrows slide it over the weapon and the X ring turns it. A moved sticker lands back on the weapon:
/// a ray in along its normal (or, off an edge, from the camera through it) finds the surface and its normal there.
/// Turning keeps only the turn round the normal; sizing sets its width (inches). G puts it back where it started, R
/// unturned, S at the size the Stickers tool starts with.
/// </summary>
public sealed class PicassoWeaponStickerTarget
{
	// How far off the surface the ray that lands a moved sticker starts, and how far it looks (inches)
	const float Lift = 2f;
	const float Reach = 6f;
	const float StartSize = 3f;
	// A face a ray meets at less than this cosine (about 70 degrees off square) is grazed, not stuck to; how far past
	// it the ray goes on, and how many such faces it passes
	const float MostGraze = 0.35f;
	const float GrazeStep = 0.05f;
	const int GrazeTries = 8;

	PicassoWeaponSystem _system;
	Scene _scene;
	PicassoItemLook _look;
	float[] _start;
	bool _held;
	Rotation _surface = Rotation.Identity;

	public PicassoWeaponStickerTarget( PicassoWeaponSystem system, Scene scene, PicassoItemLook look, int index )
	{
		_system = system;
		_scene = scene;
		_look = look;
		Index = index;
		_start = Save();
	}

	/// <summary>The sticker's place in the skin's list.</summary>
	public int Index { get; private set; }

	PicassoStickerPlacement Sticker => Index >= 0 && Index < _look.Stickers.Count ? _look.Stickers[Index] : null;

	public string Key() => "sticker#" + Index;

	// The world model the skin's stickers are placed on, while the weapon is held
	SkinnedModelRenderer Renderer
	{
		get
		{
			var dresser = _system.HeldDresser;
			return dresser is null ? null : dresser.Renderer;
		}
	}

	public bool Frame( PicassoGizmoFrame frame )
	{
		var p = Sticker;
		var renderer = Renderer;
		if ( p is null || renderer is null || !renderer.Enabled ) return false;
		if ( !_held ) _surface = SurfaceOf( new Vector3( p.Nx, p.Ny, p.Nz ) );
		var at = renderer.WorldTransform;
		frame.Pivot = at.PointToWorld( new Vector3( p.Px, p.Py, p.Pz ) );
		frame.Axes = at.Rotation * _surface;
		frame.Scale = MathF.Max( at.Scale.x, 0.01f );
		return true;
	}

	// The surface's axes in the model's space: X its normal, Y and Z along it
	static Rotation SurfaceOf( Vector3 normal )
	{
		var n = normal.Normal;
		var up = MathF.Abs( Vector3.Dot( n, Vector3.Up ) ) > 0.95f ? Vector3.Forward : Vector3.Up;
		return Rotation.LookAt( n, up );
	}

	public void Hold( bool held ) => _held = held;

	public PicassoGizmoPose Pose()
	{
		var p = Sticker;
		var pose = new PicassoGizmoPose();
		if ( p is null ) return pose;
		pose.Offset = _surface.Inverse * new Vector3( p.Px, p.Py, p.Pz );
		pose.Turn = Rotation.FromAxis( Vector3.Forward, p.Turn );
		pose.Size = p.Size;
		return pose;
	}

	public void Write( PicassoGizmoPose pose )
	{
		var p = Sticker;
		if ( p is null ) return;
		var point = _surface * pose.Offset;
		var normal = _surface.Forward;
		if ( point.Distance( new Vector3( p.Px, p.Py, p.Pz ) ) > 0.001f ) Land( p, point, normal );

		// Only the turn round the normal: where the surface's Y axis goes, seen in its Y-Z plane (signed as
		// Rotation.FromAxis turns, so a pose read and written back keeps its turn)
		var turned = pose.Turn * Vector3.Left;
		var sense = (Rotation.FromAxis( Vector3.Forward, 90f ) * Vector3.Left).z < 0f ? -1f : 1f;
		var degrees = MathF.Atan2( turned.z * sense, turned.y ) * 180f / MathF.PI;
		p.Turn = MathF.Round( degrees * 10f ) / 10f;
		p.Size = Math.Clamp( PicassoWeaponGizmoNumbers.Round( pose.Size ), PicassoStickerPlacement.MinSize, PicassoStickerPlacement.MaxSize );
	}

	// Puts the sticker on the weapon's surface nearest to where the gizmo moved it
	void Land( PicassoStickerPlacement p, Vector3 point, Vector3 normal )
	{
		var renderer = Renderer;
		var shape = _system.HeldDresser is null ? null : _system.HeldDresser.Shape;
		PicassoItemShapeHit hit = null;
		if ( renderer is not null && shape is not null && shape.Ready )
		{
			hit = FacingHit( shape, point + normal * Lift, -normal, renderer.BodyGroups );
			if ( hit is not null && hit.Distance > Reach ) hit = null;
			var camera = _scene.Camera;
			if ( hit is null && camera is not null && camera.IsValid() )
			{
				// Off an edge: where the camera sees it, on whatever of the weapon lies under it
				var at = renderer.WorldTransform;
				var eye = at.PointToLocal( camera.WorldPosition );
				hit = FacingHit( shape, eye, point - eye, renderer.BodyGroups );
			}
		}

		if ( hit is null )
		{
			Put( p, point, normal );
			return;
		}
		Put( p, hit.Point, FacingOf( shape, hit.Triangle, normal ) );
	}

	static void Put( PicassoStickerPlacement p, Vector3 point, Vector3 normal )
	{
		var most = 2000f;
		p.Px = Math.Clamp( PicassoWeaponGizmoNumbers.Round( point.x ), -most, most );
		p.Py = Math.Clamp( PicassoWeaponGizmoNumbers.Round( point.y ), -most, most );
		p.Pz = Math.Clamp( PicassoWeaponGizmoNumbers.Round( point.z ), -most, most );
		p.Nx = PicassoWeaponGizmoNumbers.Round( normal.x );
		p.Ny = PicassoWeaponGizmoNumbers.Round( normal.y );
		p.Nz = PicassoWeaponGizmoNumbers.Round( normal.z );
		if ( p.Nx == 0f && p.Ny == 0f && p.Nz == 0f ) p.Nz = 1f;
	}

	public void Reset( string what )
	{
		var p = Sticker;
		if ( p is null ) return;
		if ( (what == "g" || what == "") && _start is not null && _start.Length == 8 )
		{
			p.Px = _start[0];
			p.Py = _start[1];
			p.Pz = _start[2];
			p.Nx = _start[3];
			p.Ny = _start[4];
			p.Nz = _start[5];
		}
		if ( what == "r" || what == "" ) p.Turn = 0f;
		if ( what == "s" || what == "" ) p.Size = StartSize;
	}

	public float[] Save()
	{
		var p = Sticker;
		if ( p is null ) return new float[0];
		return new float[] { p.Px, p.Py, p.Pz, p.Nx, p.Ny, p.Nz, p.Turn, p.Size };
	}

	public void Load( float[] saved )
	{
		var p = Sticker;
		if ( p is null || saved is null || saved.Length != 8 ) return;
		p.Px = saved[0];
		p.Py = saved[1];
		p.Pz = saved[2];
		p.Nx = saved[3];
		p.Ny = saved[4];
		p.Nz = saved[5];
		p.Turn = saved[6];
		p.Size = saved[7];
	}

	/// <summary>
	/// A new sticker <paramref name="name"/> on the side of the held weapon facing the camera (its left or right flank,
	/// where a ray across the weapon's middle meets it; the camera's own ray when that misses), at the size the Stickers
	/// tool starts with; null while the weapon isn't held or its shape isn't ready.
	/// </summary>
	public static PicassoStickerPlacement FacingCamera( PicassoWeaponSystem system, Scene scene, string name )
	{
		var dresser = system.HeldDresser;
		var renderer = dresser is null ? null : dresser.Renderer;
		var shape = dresser is null ? null : dresser.Shape;
		var camera = scene.Camera;
		if ( renderer is null || !renderer.Enabled || shape is null || !shape.Ready || camera is null || !camera.IsValid() ) return null;
		var at = renderer.WorldTransform;
		var eye = at.PointToLocal( camera.WorldPosition );
		var middle = at.PointToLocal( renderer.Bounds.Center );
		// The flank the camera sees (the model's left, Y, or right): rays across the weapon from that side, through the
		// middle and points round it (the middle may lie in a face's plane, as the M4's magazine well's), the first that
		// meets a face turned to that side sticks; else the camera's own ray
		var side = Vector3.Dot( eye - middle, Vector3.Left ) >= 0f ? Vector3.Left : Vector3.Right;
		var size = renderer.Model is null ? new Vector3( 32f, 4f, 12f ) : renderer.Model.Bounds.Size;
		var reach = size.Length + 8f;
		// Where they go, as shares of the model's length (x) and height (z) from its middle: the middle first, then round
		// it (made here: it runs once a sticker added, and static arrays threw on hotload)
		var flank = new float[] { 0f, 0f, 0.08f, 0f, -0.08f, 0f, 0f, 0.12f, 0f, -0.12f, 0.16f, 0.08f, -0.16f, 0.08f, 0.16f, -0.08f, -0.16f, -0.08f, 0.25f, 0f, -0.25f, 0f };
		PicassoItemShapeHit hit = null;
		for ( var i = 0; i < flank.Length / 2 && hit is null; i++ )
		{
			var across = middle + new Vector3( size.x * flank[i * 2], 0f, size.z * flank[i * 2 + 1] );
			var found = FacingHit( shape, across + side * reach, -side, renderer.BodyGroups );
			if ( found is not null && FacesSide( shape, found.Triangle, side ) ) hit = found;
		}
		if ( hit is null ) hit = FacingHit( shape, eye, middle - eye, renderer.BodyGroups );
		var p = new PicassoStickerPlacement();
		p.Sticker = name;
		p.Target = PicassoStickerPlacement.TargetWeapon;
		p.Key = "";
		p.Size = StartSize;
		var toward = side;
		if ( hit is null ) Put( p, middle, toward );
		else Put( p, hit.Point, FacingOf( shape, hit.Triangle, toward ) );
		return p;
	}

	/// <summary>The skin's sticker under <paramref name="ray"/> on the held weapon (the nearest whose middle is within its width of where the ray meets it); -1 for none.</summary>
	public static int StickerAt( PicassoWeaponSystem system, PicassoItemLook look, Ray ray )
	{
		var dresser = system.HeldDresser;
		var renderer = dresser is null ? null : dresser.Renderer;
		var shape = dresser is null ? null : dresser.Shape;
		if ( look is null || look.Stickers.Count == 0 || renderer is null || !renderer.Enabled || shape is null || !shape.Ready ) return -1;
		var at = renderer.WorldTransform;
		var hit = FacingHit( shape, at.PointToLocal( ray.Position ), at.Rotation.Inverse * ray.Forward, renderer.BodyGroups );
		if ( hit is null ) return -1;
		var found = -1;
		var nearest = float.MaxValue;
		for ( var i = 0; i < look.Stickers.Count; i++ )
		{
			var p = look.Stickers[i];
			var d = new Vector3( p.Px, p.Py, p.Pz ).Distance( hit.Point );
			if ( d > p.Size * 0.6f || d >= nearest ) continue;
			nearest = d;
			found = i;
		}

		return found;
	}

	// Whether a triangle faces mostly to the given side (its normal within about 45 degrees of it)
	static bool FacesSide( PicassoItemShape shape, int triangle, Vector3 side )
	{
		var a = shape.CornerAt( triangle, 0 );
		var faces = Vector3.Cross( shape.CornerAt( triangle, 1 ) - a, shape.CornerAt( triangle, 2 ) - a );
		return faces.LengthSquared > 0.0000001f && MathF.Abs( Vector3.Dot( faces.Normal, side ) ) >= 0.7f;
	}

	// A ray's first hit on a face it meets squarely enough to stick to: a face the ray only grazes (one lying in the
	// ray's plane, as the M4's magazine well along the barrel is to a ray across the weapon's middle) is passed
	// through and the ray goes on behind it. Null when it meets none in a few tries.
	static PicassoItemShapeHit FacingHit( PicassoItemShape shape, Vector3 from, Vector3 along, ulong groups )
	{
		var d = along.Normal;
		var start = from;
		for ( var i = 0; i < GrazeTries; i++ )
		{
			var hit = shape.HitAt( start, d, groups );
			if ( hit is null ) return null;
			var a = shape.CornerAt( hit.Triangle, 0 );
			var faces = Vector3.Cross( shape.CornerAt( hit.Triangle, 1 ) - a, shape.CornerAt( hit.Triangle, 2 ) - a );
			if ( faces.LengthSquared > 0.0000001f && MathF.Abs( Vector3.Dot( faces.Normal, d ) ) >= MostGraze )
			{
				hit.Distance = (hit.Point - from).Length;
				return hit;
			}
			start = hit.Point + d * GrazeStep;
		}

		return null;
	}

	// A triangle's normal, turned to face the way given
	static Vector3 FacingOf( PicassoItemShape shape, int triangle, Vector3 toward )
	{
		var a = shape.CornerAt( triangle, 0 );
		var b = shape.CornerAt( triangle, 1 );
		var c = shape.CornerAt( triangle, 2 );
		var faces = Vector3.Cross( b - a, c - a );
		if ( faces.LengthSquared < 0.0000001f ) return toward;
		faces = faces.Normal;
		return Vector3.Dot( faces, toward ) < 0f ? -faces : faces;
	}
}
