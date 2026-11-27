/// <summary>
/// Where the effects' joints are on a character this frame (see <see cref="PicassoFxJoints"/>): each joint's
/// attachment or bone is looked up once per model, then read from the posed body; the weapon and its muzzle from the
/// held weapon (<see cref="UseWeapon"/>). Also the body's size against the citizen (effects are in citizen inches) and
/// the way it faces. When the body goes (a death), the joints stay where they last were for <see cref="HoldSeconds"/>,
/// so what an effect does as you die plays out where you fell.
/// </summary>
public sealed class PicassoFxBody
{
	// The citizen's height, in inches
	const float CitizenHeight = 72f;
	/// <summary>How long joints stay where they were after the body goes.</summary>
	public const float HoldSeconds = 3f;
	const int MostJoints = 32;

	PicassoFxJoints _joints = new PicassoFxJoints();
	string _model;
	List<string> _names = new List<string>();
	List<bool> _onAttachment = new List<bool>();

	// Each joint where it was last asked for, to hold after the body goes
	Vector3[] _last = new Vector3[MostJoints];
	Vector3 _lastRoot;
	bool _had;
	float _lostAt = -1f;

	bool _hasWeapon;
	Vector3 _weaponAt;
	Vector3 _muzzleAt;

	public SkinnedModelRenderer Renderer { get; private set; }

	/// <summary>The body's size against the citizen's.</summary>
	public float Scale { get; private set; } = 1f;

	/// <summary>The way the body faces (its yaw only).</summary>
	public Rotation Facing { get; private set; } = Rotation.Identity;

	/// <summary>Whether the body has gone and the joints are held where they were.</summary>
	public bool Holding { get; private set; }

	/// <summary>Reads <paramref name="renderer"/> for this frame; false when there is nothing to put effects on (no body, or one gone longer than <see cref="HoldSeconds"/>).</summary>
	public bool Use( SkinnedModelRenderer renderer )
	{
		Renderer = renderer;
		if ( !renderer.IsValid() || renderer.Model is null )
		{
			if ( !_had ) return false;
			if ( _lostAt < 0f ) _lostAt = Time.Now;
			Holding = Time.Now - _lostAt < HoldSeconds;
			if ( !Holding ) _had = false;
			return Holding;
		}

		_had = true;
		_lostAt = -1f;
		Holding = false;
		var path = renderer.Model.ResourcePath ?? "";
		if ( path != _model ) Resolve( renderer, path );
		Facing = Rotation.FromYaw( renderer.WorldRotation.Yaw() );
		_lastRoot = renderer.WorldPosition;
		return true;
	}

	/// <summary>The held weapon this frame: where it is and its muzzle (world); without one, both are the right hand.</summary>
	public void UseWeapon( bool has, Vector3 at, Vector3 muzzle )
	{
		_hasWeapon = has;
		_weaponAt = at;
		_muzzleAt = muzzle;
	}

	// Finds each joint's point on this model, once
	void Resolve( SkinnedModelRenderer renderer, string path )
	{
		_model = path;
		_names.Clear();
		_onAttachment.Clear();

		var model = renderer.Model;
		var bones = new HashSet<string>();
		for ( int i = 0; i < model.BoneCount; i++ ) bones.Add( model.GetBoneName( i ) );

		var height = model.Bounds.Size.z;
		Scale = height > 1f ? height / CitizenHeight : 1f;

		foreach ( var candidates in _joints.Points )
		{
			var found = "";
			var attachment = false;
			foreach ( var name in candidates )
			{
				if ( renderer.GetAttachment( name ).HasValue )
				{
					found = name;
					attachment = true;
					break;
				}

				if ( bones.Contains( name ) )
				{
					found = name;
					break;
				}
			}

			_names.Add( found );
			_onAttachment.Add( attachment );
		}
	}

	/// <summary>Where <paramref name="joint"/> is in the world now. A joint the model lacks is at the middle of the body.</summary>
	public Vector3 Place( int joint )
	{
		var known = joint >= 0 && joint < MostJoints;
		if ( Holding ) return known ? _last[joint] : _lastRoot;

		var at = Find( joint );
		if ( known ) _last[joint] = at;
		return at;
	}

	Vector3 Find( int joint )
	{
		if ( _hasWeapon && joint == PicassoFxJoints.Weapon ) return _weaponAt;
		if ( _hasWeapon && joint == PicassoFxJoints.Muzzle ) return _muzzleAt;

		var r = Renderer;
		if ( joint == PicassoFxJoints.Ground || joint < 0 || joint >= _names.Count ) return r.WorldPosition;

		var name = _names[joint];
		if ( name == "" ) return r.WorldPosition + Vector3.Up * (CitizenHeight * 0.5f * Scale);

		Vector3 at;
		if ( _onAttachment[joint] )
		{
			var attachment = r.GetAttachment( name );
			at = attachment.HasValue ? attachment.Value.Position : r.WorldPosition;
		}
		else
		{
			at = r.SceneModel is null ? r.WorldPosition : r.SceneModel.GetBoneWorldTransform( name ).Position;
		}

		if ( joint == PicassoFxJoints.Crown ) at += Vector3.Up * (PicassoFxJoints.CrownRise * Scale);
		return at;
	}
}
