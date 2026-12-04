/// <summary>
/// Turns a body's eyes to look at a point (photo mode's "eyes follow the camera"), after its animation and any pose's
/// bone overrides: each eye bone (a child of "head" whose name has "eye") turns from where it looks now to the point,
/// kept within <see cref="MostDegrees"/> of where the head faces so the eyes never roll back. Read once per model.
/// </summary>
public sealed class PicassoEyesFollow
{
	/// <summary>How far the eyes turn from where the head faces, at most, in degrees.</summary>
	public const float MostDegrees = 35f;

	Model _model;
	int _head = -1;
	List<int> _eyes = new List<int>();
	// Each eye's looking direction in its own space (the model's forward at its bind pose), and the head's
	List<Vector3> _eyeLook = new List<Vector3>();
	Vector3 _headLook;

	/// <summary>Turns <paramref name="body"/>'s eyes to <paramref name="point"/> (world) for this frame.</summary>
	public void Look( SkinnedModelRenderer body, Vector3 point )
	{
		var model = body.Model;
		if ( model is null || body.SceneModel is null ) return;
		if ( model != _model ) Read( model );
		if ( _head < 0 || _eyes.Count == 0 ) return;

		var scene = body.SceneModel;
		var head = scene.GetBoneWorldTransform( _head );
		var facing = (head.Rotation * _headLook).Normal;
		var limit = MathF.Cos( MostDegrees * MathF.PI / 180f );
		for ( int i = 0; i < _eyes.Count; i++ )
		{
			var eye = scene.GetBoneWorldTransform( _eyes[i] );
			var wanted = (point - eye.Position).Normal;
			// Past the limit: as far towards the point as the limit lets
			var cos = Vector3.Dot( wanted, facing );
			if ( cos < limit )
			{
				var side = (wanted - facing * cos).Normal;
				var sin = MathF.Sqrt( MathF.Max( 0f, 1f - limit * limit ) );
				wanted = (facing * limit + side * sin).Normal;
			}
			var now = (eye.Rotation * _eyeLook[i]).Normal;
			var turned = Turn( now, wanted ) * eye.Rotation;
			scene.SetBoneWorldTransform( _eyes[i], new Transform( eye.Position, turned, eye.Scale ) );
		}
	}

	void Read( Model model )
	{
		_model = model;
		_head = -1;
		_eyes.Clear();
		_eyeLook.Clear();
		for ( int b = 0; b < model.BoneCount; b++ )
			if ( model.GetBoneName( b ).ToLowerInvariant() == "head" ) _head = b;
		if ( _head < 0 ) return;

		// The model faces +x at its bind pose
		var forward = new Vector3( 1f, 0f, 0f );
		_headLook = model.GetBoneTransform( _head ).Rotation.Inverse * forward;
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			if ( !IsEyeBone( model, b, _head ) ) continue;
			_eyes.Add( b );
			_eyeLook.Add( model.GetBoneTransform( b ).Rotation.Inverse * forward );
		}
	}

	/// <summary>How many eye bones the last body read has (for checks).</summary>
	public int EyeCount => _eyes.Count;

	/// <summary>
	/// Whether <paramref name="bone"/> is an eyeball's bone: below <paramref name="head"/> (at any depth), its name has
	/// "eye" but not lid, brow, lash or socket, and no bone between it and the head is one already (an eye's own
	/// children turn with it).
	/// </summary>
	public static bool IsEyeBone( Model model, int bone, int head )
	{
		if ( !IsEyeName( model.GetBoneName( bone ) ) ) return false;
		var parent = model.GetBoneParent( bone );
		while ( parent >= 0 && parent != head )
		{
			if ( IsEyeName( model.GetBoneName( parent ) ) ) return false;
			parent = model.GetBoneParent( parent );
		}
		return parent == head;
	}

	/// <summary>
	/// The eyeball's centre at the bind pose, in the model's own space: <paramref name="side"/> 0 the left eye (+y), 1
	/// the right; zero when the model has no such eye bone.
	/// </summary>
	public static Vector3 EyeCentreOf( Model model, int side )
	{
		var bone = EyeBoneOf( model, side );
		return bone < 0 ? Vector3.Zero : model.GetBoneTransform( bone ).Position;
	}

	/// <summary>
	/// The eyeball's bone: <paramref name="side"/> 0 the left eye (+y at the bind pose), 1 the right; -1 when the model
	/// has none. Looks every bone's name up: keep the answer per model.
	/// </summary>
	public static int EyeBoneOf( Model model, int side )
	{
		if ( model is null ) return -1;
		var head = -1;
		for ( int b = 0; b < model.BoneCount; b++ )
			if ( model.GetBoneName( b ).ToLowerInvariant() == "head" ) head = b;
		if ( head < 0 ) return -1;
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			if ( !IsEyeBone( model, b, head ) ) continue;
			if ( (side == 0) == (model.GetBoneTransform( b ).Position.y > 0f) ) return b;
		}
		return -1;
	}

	/// <summary>
	/// Where <paramref name="bone"/> (an eye's, see <see cref="EyeBoneOf"/>) is drawn now, in the world (xyz), and its
	/// scale (w): the posed bone (after the animation, the proportions and the follow), else its bind pose under the
	/// renderer. Zero for no bone.
	/// </summary>
	public static Vector4 EyeWorldOf( SkinnedModelRenderer body, int bone )
	{
		if ( bone < 0 || body is null || body.Model is null || bone >= body.Model.BoneCount ) return Vector4.Zero;
		if ( body.SceneModel is null )
		{
			var bind = body.WorldTransform.PointToWorld( body.Model.GetBoneTransform( bone ).Position );
			return new Vector4( bind.x, bind.y, bind.z, body.WorldScale.x );
		}
		var posed = body.SceneModel.GetBoneWorldTransform( bone );
		return new Vector4( posed.Position.x, posed.Position.y, posed.Position.z, posed.UniformScale );
	}

	static bool IsEyeName( string name )
	{
		var low = (name ?? "").ToLowerInvariant();
		return low.Contains( "eye" ) && !low.Contains( "lid" ) && !low.Contains( "brow" ) && !low.Contains( "lash" ) && !low.Contains( "socket" );
	}

	// The shortest turn taking direction a onto b (both unit length)
	static Rotation Turn( Vector3 a, Vector3 b )
	{
		var axis = Vector3.Cross( a, b );
		var dot = Math.Clamp( Vector3.Dot( a, b ), -1f, 1f );
		if ( axis.Length < 0.0001f ) return Rotation.Identity;
		return Rotation.FromAxis( axis.Normal, MathF.Acos( dot ) * 180f / MathF.PI );
	}
}
