/// <summary>
/// Where the effects' joints are on a character this frame (see <see cref="PicassoFxJoints"/>): each joint's
/// attachment or bone is looked up once per model, then read from the posed body; the weapon and its muzzle from the
/// held weapon (<see cref="UseWeapon"/>). Also the body's size against the citizen (effects are in citizen inches) and
/// the way it faces. When the body goes (a death), the joints stay where they last were for <see cref="HoldSeconds"/>,
/// so what an effect does as you die plays out where you fell.
/// Joints are read where the body draws this frame: the pose in the model's space, put through the renderer's own
/// transform (a body moved after it was animated, like a view model placed by the camera, has a scene model a frame
/// behind until the engine catches it up). <see cref="Locate"/> also gives the joint's own turn, for bolted layers.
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
	// Each joint's turn in the model's rest pose (its attachment's or bone's), so a bolted frame at rest is the body's own
	List<Rotation> _rest = new List<Rotation>();
	// The model's bones as Resolve last read them (see BoneOf)
	HashSet<string> _bones = new HashSet<string>();
	Dictionary<string, string> _plain = new Dictionary<string, string>();
	List<string> _boneNames = new List<string>();
	List<float> _boneHeights = new List<float>();
	PicassoFxBoneRoles _roles = new PicassoFxBoneRoles();
	// Whether the role reader has read this model's names (only once a joint's names find nothing)
	bool _rolesRead;

	// Each joint where it was last asked for (unbolted and bolted) and its turn, to hold after the body goes
	Vector3[] _last = new Vector3[MostJoints];
	Vector3[] _lastBolted = new Vector3[MostJoints];
	Rotation[] _lastTurn = new Rotation[MostJoints];
	Vector3 _lastRoot;
	bool _had;
	float _lostAt = -1f;

	bool _hasWeapon;
	Vector3 _weaponAt;
	Vector3 _muzzleAt;

	// How deep the body is in front of and behind each joint against the citizen's (an offset forward or back is
	// stretched by these, so it stays as far off the skin on a stockier body); the body's Scale where not measured
	float[] _front = new float[MostJoints];
	float[] _back = new float[MostJoints];
	// The citizen's depth at the head, neck, chest and hips, in front of and behind each joint's bone (inches, from
	// models/citizen_human/human.vmdl's mesh in its bind pose, measured the way Measure does)
	const float HeadFront = 5.2f;
	const float HeadBack = 4.5f;
	const float NeckFront = 5.6f;
	const float NeckBack = 4.5f;
	const float ChestFront = 4.8f;
	const float ChestBack = 5.4f;
	const float HipsFront = 5.0f;
	const float HipsBack = 5.6f;
	// The slice of the mesh a joint's depth is read from (inches, times the body's Scale): this far above and below
	// the bone and this far to either side of it; at most this many vertices looked at, evenly spread (a dense mesh
	// would run past the script's budget), and fewer than this found says nothing
	const float SliceHeight = 3f;
	const float SliceWidth = 4f;
	const int MostVertices = 6000;
	const int LeastVertices = 6;
	// How far one depth may stray from the body's Scale: a coat or a tail swept into the slice mustn't throw an effect off
	const float LeastDepth = 0.6f;
	const float MostDepth = 2.2f;

	public SkinnedModelRenderer Renderer { get; private set; }

	/// <summary>The body's size against the citizen's.</summary>
	public float Scale { get; private set; } = 1f;

	/// <summary>
	/// <paramref name="offset"/> (forward, left, up citizen inches from <paramref name="joint"/>) on this body: up and
	/// sideways by its <see cref="Scale"/>, forward and back by how deep the body is there against the citizen, so an
	/// effect set just off the citizen's back stays just off a stockier back instead of inside it.
	/// </summary>
	public Vector3 Fit( int joint, Vector3 offset )
	{
		var known = !_pinned && joint >= 0 && joint < MostJoints;
		var depth = !known ? Scale : offset.x < 0f ? _back[joint] : _front[joint];
		return new Vector3( offset.x * depth, offset.y * Scale, offset.z * Scale );
	}

	/// <summary>The way the body faces (its yaw only).</summary>
	public Rotation Facing { get; private set; } = Rotation.Identity;

	/// <summary>Whether the body has gone and the joints are held where they were.</summary>
	public bool Holding { get; private set; }

	/// <summary>Where the joint last <see cref="Locate"/>d is: the crown straight above the head.</summary>
	public Vector3 At { get; private set; }

	/// <summary>Where the joint last <see cref="Locate"/>d is for a bolted layer: the crown above the head along the head's own up.</summary>
	public Vector3 BoltedAt { get; private set; }

	/// <summary>
	/// The joint last <see cref="Locate"/>d's own turn: its bone's (or attachment's) rotation now against its rest
	/// pose, times the body's, so it is the body's facing while the joint is at rest and leans, nods and turns with it.
	/// The body's facing for joints without one (the ground, the weapon, a missing joint, a pinned effect).
	/// </summary>
	public Rotation Turn { get; private set; } = Rotation.Identity;

	/// <summary>The running effect's own anchors (a chain's tip, ...): joint values from <see cref="PicassoFxAnchors.First"/> on are found there. Set by the run each frame.</summary>
	public PicassoFxAnchors Anchors { get; set; }

	// Pinned (an effect worn on a sticker): every joint is one point, the body's facing and size the sticker's
	bool _pinned;
	Vector3 _pinAt;

	/// <summary>
	/// Puts every joint at <paramref name="at"/>, facing <paramref name="facing"/> (forward out of the sticker, up its
	/// up), <paramref name="scale"/> times the citizen's size: how an effect is worn on a sticker
	/// (<see cref="PicassoStickerEffects"/>). Call each frame before ticking the run; <see cref="Unpin"/> lets go.
	/// </summary>
	public void Pin( Vector3 at, Rotation facing, float scale )
	{
		_pinned = true;
		_pinAt = at;
		_had = true;
		_lostAt = -1f;
		Holding = false;
		Facing = facing;
		// A sticker may be small (under the body's least scale), never bigger than the most
		Scale = float.IsFinite( scale ) && scale > 0f ? MathF.Min( scale, PicassoFxCaps.MostScale ) : 1f;
		_lastRoot = at;
	}

	public void Unpin() => _pinned = false;

	public bool Pinned => _pinned;

	/// <summary>Reads <paramref name="renderer"/> for this frame; false when there is nothing to put effects on (no body, or one gone longer than <see cref="HoldSeconds"/>).</summary>
	public bool Use( SkinnedModelRenderer renderer )
	{
		if ( _pinned ) return true;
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

	// Finds each joint's point on this model, and its rest turn, once
	void Resolve( SkinnedModelRenderer renderer, string path )
	{
		_model = path;
		_names.Clear();
		_onAttachment.Clear();
		_rest.Clear();

		var model = renderer.Model;
		// The model's bones: by name, by plain name (see PicassoFxJoints.Plain; the first of a name kept), and in order
		// with their rest heights for the role reader, so a rig that spells its bones its own way ("bip_spine_2",
		// "J_Bip_C_Chest") still gives each joint its bone
		_bones.Clear();
		_plain.Clear();
		_boneNames.Clear();
		_boneHeights.Clear();
		for ( int i = 0; i < model.BoneCount; i++ )
		{
			var bone = model.GetBoneName( i );
			_bones.Add( bone );
			_boneNames.Add( bone );
			_boneHeights.Add( model.GetBoneTransform( i ).Position.z );
			var key = PicassoFxJoints.Plain( bone );
			if ( !_plain.ContainsKey( key ) ) _plain[key] = bone;
		}
		_rolesRead = false;

		var height = model.Bounds.Size.z;
		// Held to 0.25-2.5: a giant model mustn't make every size, light and offset giant with it
		Scale = PicassoFxCaps.CleanScale( height > 1f ? height / CitizenHeight : 1f );

		for ( int joint = 0; joint < _joints.Points.Count; joint++ )
		{
			var candidates = _joints.Points[joint];
			var found = "";
			var attachment = false;
			var rest = Rotation.Identity;
			foreach ( var name in candidates )
			{
				if ( renderer.GetAttachment( name ).HasValue )
				{
					found = name;
					attachment = true;
					var bind = model.GetAttachment( name );
					if ( bind.HasValue ) rest = AttachmentRest( renderer, model, name, bind.Value.Position, bind.Value.Rotation );
					break;
				}

				if ( _bones.Contains( name ) )
				{
					found = name;
					rest = model.GetBoneTransform( name ).Rotation;
					break;
				}
			}
			if ( found == "" )
			{
				found = BoneOf( joint );
				if ( found != "" ) rest = model.GetBoneTransform( found ).Rotation;
			}

			_names.Add( found );
			_onAttachment.Add( attachment );
			_rest.Add( rest );
		}
		Measure( model );
	}

	// The bone joint's names find: one named exactly, else one of the same plain name, else the one the role reader
	// finds by the words in its name; "" for none
	string BoneOf( int joint )
	{
		var candidates = _joints.Points[joint];
		if ( candidates.Count == 0 ) return "";
		foreach ( var name in candidates )
			if ( _bones.Contains( name ) ) return name;
		foreach ( var name in candidates )
		{
			var key = PicassoFxJoints.Plain( name );
			if ( _plain.ContainsKey( key ) ) return _plain[key];
		}
		if ( !_rolesRead )
		{
			_roles.Read( _boneNames );
			_rolesRead = true;
		}
		var found = _roles.Find( _boneHeights, joint );
		return found < 0 ? "" : _boneNames[found];
	}

	// Each torso joint's depth against the citizen's, from the model's own mesh in its bind pose (forward is +x): the
	// farthest vertex in front of and behind the joint's bone within a slice round it. Joints not measured (limbs, the
	// ground, a model whose mesh says nothing there) keep the body's Scale
	void Measure( Model model )
	{
		for ( int j = 0; j < MostJoints; j++ )
		{
			_front[j] = Scale;
			_back[j] = Scale;
		}
		var vertices = model.GetVertices();
		if ( vertices is null || vertices.Length == 0 ) return;
		var step = Math.Max( 1, vertices.Length / MostVertices );
		Depth( model, vertices, step, PicassoFxJoints.Head, HeadFront, HeadBack );
		Depth( model, vertices, step, PicassoFxJoints.Neck, NeckFront, NeckBack );
		Depth( model, vertices, step, PicassoFxJoints.Chest, ChestFront, ChestBack );
		Depth( model, vertices, step, PicassoFxJoints.Hips, HipsFront, HipsBack );
		// The eyes and the crown sit on the head
		_front[PicassoFxJoints.Eyes] = _front[PicassoFxJoints.Head];
		_back[PicassoFxJoints.Eyes] = _back[PicassoFxJoints.Head];
		_front[PicassoFxJoints.Crown] = _front[PicassoFxJoints.Head];
		_back[PicassoFxJoints.Crown] = _back[PicassoFxJoints.Head];
	}

	void Depth( Model model, Vertex[] vertices, int step, int joint, float citizenFront, float citizenBack )
	{
		var bone = BoneOf( joint );
		if ( bone == "" ) return;

		var at = model.GetBoneTransform( bone ).Position;
		var height = SliceHeight * Scale;
		var width = SliceWidth * Scale;
		var front = 0f;
		var back = 0f;
		var found = 0;
		for ( int i = 0; i < vertices.Length; i += step )
		{
			var d = vertices[i].Position - at;
			if ( MathF.Abs( d.z ) > height || MathF.Abs( d.y ) > width ) continue;
			found++;
			if ( d.x > front ) front = d.x;
			if ( -d.x > back ) back = -d.x;
		}
		if ( found < LeastVertices ) return;
		if ( front > 0f ) _front[joint] = Held( front / citizenFront );
		if ( back > 0f ) _back[joint] = Held( back / citizenBack );
	}

	float Held( float depth ) => PicassoFxCaps.CleanScale( Math.Clamp( depth, Scale * LeastDepth, Scale * MostDepth ) );

	// An attachment's turn in the model at rest. Model.GetAttachment gives it in its bone's space (the eyes 4 in in
	// front of the head bone, turned with it): taken as the rest, a bolted layer on the eyes turned with the head bone
	// (its forward up) and Glowing eyes' glows floated over the head. Its bone is the one whose transform as posed now
	// carries it onto the attachment as posed now; that bone's rest turn times the attachment's own is the rest.
	static Rotation AttachmentRest( SkinnedModelRenderer renderer, Model model, string name, Vector3 localAt, Rotation localTurn )
	{
		var posed = renderer.GetAttachment( name );
		var scene = renderer.SceneModel;
		if ( !posed.HasValue || scene is null ) return localTurn;
		var at = posed.Value.Position;
		var forward = posed.Value.Rotation.Forward;
		var up = posed.Value.Rotation.Up;
		var best = -1;
		var bestMiss = float.MaxValue;
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			var bone = scene.GetBoneWorldTransform( b );
			var turned = bone.Rotation * localTurn;
			var miss = (bone.PointToWorld( localAt ) - at).LengthSquared + 4f * (2f - Vector3.Dot( turned.Forward, forward ) - Vector3.Dot( turned.Up, up ));
			if ( miss >= bestMiss ) continue;
			bestMiss = miss;
			best = b;
		}
		return best < 0 ? localTurn : model.GetBoneTransform( best ).Rotation * localTurn;
	}

	/// <summary>Where <paramref name="joint"/> is in the world now (<see cref="Locate"/>'s <see cref="At"/>).</summary>
	public Vector3 Place( int joint )
	{
		Locate( joint );
		return At;
	}

	/// <summary>
	/// Finds <paramref name="joint"/> this frame: <see cref="At"/>, <see cref="BoltedAt"/> and <see cref="Turn"/>. A joint
	/// the model lacks is at the middle of the body; held joints stay where they were.
	/// </summary>
	public void Locate( int joint )
	{
		var known = joint >= 0 && joint < MostJoints;
		if ( Holding )
		{
			At = known ? _last[joint] : _lastRoot;
			BoltedAt = known ? _lastBolted[joint] : _lastRoot;
			Turn = known ? _lastTurn[joint] : Facing;
			return;
		}

		Find( joint );
		if ( !known ) return;
		_last[joint] = At;
		_lastBolted[joint] = BoltedAt;
		_lastTurn[joint] = Turn;
	}

	void Find( int joint )
	{
		Turn = Facing;
		if ( _pinned )
		{
			Put( _pinAt );
			return;
		}

		if ( _hasWeapon && joint == PicassoFxJoints.Weapon )
		{
			Put( _weaponAt );
			return;
		}

		if ( _hasWeapon && joint == PicassoFxJoints.Muzzle )
		{
			Put( _muzzleAt );
			return;
		}

		if ( PicassoFxAnchors.Is( joint ) )
		{
			if ( Anchors is not null && Anchors.Locate( joint ) && PicassoFxCaps.Finite( Anchors.At ) )
			{
				Turn = Anchors.Turn;
				Put( Anchors.At );
				return;
			}
			Put( Renderer.IsValid() ? Renderer.WorldPosition + Vector3.Up * (CitizenHeight * 0.5f * Scale) : _lastRoot );
			return;
		}

		var r = Renderer;
		if ( joint == PicassoFxJoints.Ground || joint < 0 || joint >= _names.Count )
		{
			Put( r.WorldPosition );
			return;
		}

		var name = _names[joint];
		if ( name == "" )
		{
			Put( r.WorldPosition + Vector3.Up * (CitizenHeight * 0.5f * Scale) );
			return;
		}

		var model = r.SceneModel;
		if ( model is null )
		{
			Put( r.WorldPosition );
			return;
		}

		// Through the model's space onto the renderer as it is now (the same when the scene model is up to date). By
		// places and turns: every Transform a script reads or makes (WorldTransform, ToLocal, ToWorld) is a heap copy in
		// Breen, about 512 bytes a call with them. The model's scale is the renderer's (only its place can lag).
		if ( _onAttachment[joint] )
		{
			var attachment = r.GetAttachment( name );
			if ( !attachment.HasValue )
			{
				Put( r.WorldPosition );
				return;
			}
			var held = attachment.Value;
			Onto( r, model, held.Position, held.Rotation, joint );
			return;
		}
		var bone = model.GetBoneWorldTransform( name );
		Onto( r, model, bone.Position, bone.Rotation, joint );
	}

	// A place and turn in the scene model's world, moved onto the renderer as it is now
	void Onto( SkinnedModelRenderer r, SceneModel model, Vector3 at, Rotation turn, int joint )
	{
		var back = model.Rotation.Inverse;
		var rendered = r.WorldRotation;
		Drawn( r.WorldPosition + rendered * (back * (at - model.Position)), rendered * (back * turn), joint );
	}

	void Drawn( Vector3 at, Rotation turn, int joint )
	{
		Turn = turn * _rest[joint].Inverse;
		Put( at );
		if ( joint != PicassoFxJoints.Crown ) return;
		var rise = PicassoFxJoints.CrownRise * Scale;
		At = at + Vector3.Up * rise;
		BoltedAt = at + Turn.Up * rise;
	}

	void Put( Vector3 at )
	{
		At = at;
		BoltedAt = at;
	}
}
