/// <summary>
/// Poses one body's bones to its look's proportions (<see cref="PicassoLook.Body"/>, sized by
/// <see cref="PicassoBodyDials"/>), every frame right after the animation (UpdateBones), so it moves as it always does:
/// - each bone keeps its animated turn; where it is is worked out again down the skeleton from its parent's new place,
///   its offset stretched by the parent's length and girth and grown by everything above it; its size is the growth
///   above it, stretched along its own line and fattened across it. The skeleton's roots grow from the body's feet;
/// - the body is lifted (or lowered) by what the proportions do to its feet at rest (the lowest foot or toe bone; a
///   skeleton's root and IK bones sit at the origin and never move, so measuring every bone left short legs floating),
///   so it stands on the floor;
/// - what is bone merged onto the body (clothing, cosmetics, paint copies) merges again from the posed bones, and the
///   body's bone objects (what a held weapon hangs from) move to the posed places.
/// A frame the animation didn't run (its bones still as posed here) is left alone, so nothing grows twice. With no
/// proportions it does nothing: the animation puts every bone back. One per body (see <see cref="PicassoLookWearer"/>).
/// </summary>
public sealed class PicassoBodyMorpher
{
	// What is merged onto the body is looked for again this often (cosmetics come and go), in seconds
	const float FollowersSeconds = 0.5f;
	const float Tiny = 0.0001f;

	PicassoBodyDials _dials;
	PicassoBodyRig _rig;
	SkinnedModelRenderer _body;

	// The look's amounts the factors were worked out from (one per dial), and the factors
	float[] _amounts;
	bool _active;
	float[] _grow;
	float[] _length;
	float[] _girth;
	// Whether each bone is posed here (moved or sized), and whether it is read (posed, or a parent of one posed)
	bool[] _posed;
	bool[] _read;
	float _lift;
	// This frame's lift in the world (what Pose added to every posed bone)
	Vector3 _liftNow;

	// This frame's bones: as animated, and where they go
	Vector3[] _at;
	Rotation[] _turn;
	Vector3[] _size;
	Vector3[] _to;
	float[] _grown;

	// The bone last posed that moved or changed size, and how: still so next frame means the animation didn't run
	int _check = -1;
	Vector3 _checkAt;
	Vector3 _checkSize;

	// Renderers merged onto the body, each after the one it merges onto; the bones with objects
	List<SkinnedModelRenderer> _followers = new List<SkinnedModelRenderer>();
	List<int> _boneObjects = new List<int>();
	float _followersAt = -100f;

	public PicassoBodyMorpher( PicassoBodyDials dials )
	{
		_dials = dials;
		_amounts = new float[dials.All.Count];
	}

	/// <summary>Whether the last <see cref="Apply"/> posed anything.</summary>
	public bool Active => _active;

	/// <summary>
	/// How much taller the proportions make the body at rest (the top of its mesh, feet on the floor): 1 as made, 1.4 for
	/// two fifths taller. What the camera frames by.
	/// </summary>
	public float Growth { get; private set; } = 1f;

	/// <summary>
	/// Poses <paramref name="body"/> to <paramref name="look"/>'s proportions for this frame (after its animation).
	/// <paramref name="rig"/> is the body's model read (see <see cref="PicassoLookSystem.RigOf"/>); null does nothing.
	/// </summary>
	public void Apply( SkinnedModelRenderer body, PicassoLook look, PicassoBodyRig rig )
	{
		if ( rig is null || body is null || !body.IsValid() || body.SceneModel is null || look is null ) return;
		if ( rig != _rig || body != _body ) Start( body, rig );
		if ( Changed( look ) ) Work( look );
		if ( !_active ) return;

		var model = body.SceneModel;
		// The animation didn't run since the last pose (the bones are still ours): leave them
		if ( _check >= 0 )
		{
			var now = model.GetBoneWorldTransform( _check );
			if ( (now.Position - _checkAt).LengthSquared < Tiny && (now.Scale - _checkSize).LengthSquared < Tiny ) return;
		}

		if ( RealTime.Now - _followersAt > FollowersSeconds ) FindFollowers();
		Pose( body, model );

		// Clothing and the rest merged onto the body take the posed bones (each after the one it merges onto)
		for ( int i = 0; i < _followers.Count; i++ )
		{
			var follower = _followers[i];
			if ( !follower.IsValid() || follower.SceneModel is null ) continue;
			var target = follower.BoneMergeTarget;
			if ( !target.IsValid() || target.SceneModel is null ) continue;
			follower.SceneModel.MergeBones( target.SceneModel );
		}
	}

	/// <summary>Forgets the body (its look left it): the animation puts its bones back by itself.</summary>
	public void Forget()
	{
		_body = null;
		_rig = null;
		_active = false;
		Growth = 1f;
		_check = -1;
		_followers.Clear();
		_boneObjects.Clear();
	}

	void Start( SkinnedModelRenderer body, PicassoBodyRig rig )
	{
		_body = body;
		_rig = rig;
		var count = rig.Count;
		_grow = new float[count];
		_length = new float[count];
		_girth = new float[count];
		_posed = new bool[count];
		_read = new bool[count];
		_at = new Vector3[count];
		_turn = new Rotation[count];
		_size = new Vector3[count];
		_to = new Vector3[count];
		_grown = new float[count];
		_followersAt = -100f;
		_check = -1;
		// The factors are worked out again for this rig
		for ( int d = 0; d < _amounts.Length; d++ ) _amounts[d] = float.NaN;
	}

	// Whether the look's amounts differ from the ones the factors were worked out from
	bool Changed( PicassoLook look )
	{
		var all = _dials.All;
		var changed = false;
		for ( int d = 0; d < all.Count; d++ )
		{
			var amount = look.BodyAmount( all[d].Name );
			if ( amount == _amounts[d] ) continue;
			_amounts[d] = amount;
			changed = true;
		}
		return changed;
	}

	// The factors, which bones they pose, and the lift that keeps the feet on the floor
	void Work( PicassoLook look )
	{
		var rig = _rig;
		var count = rig.Count;
		_check = -1;
		Growth = 1f;
		_active = count > 0 && _dials.Factors( rig.Segments, rig.Parents, look, _grow, _length, _girth );
		if ( !_active ) return;

		// At rest: grow, stretch and fatten the bind pose the same way, and see how far its feet moved
		var before = float.MaxValue;
		var after = float.MaxValue;
		var ground = Ground( rig );
		for ( int k = 0; k < count; k++ )
		{
			var i = rig.Order[k];
			var parent = rig.Parents[i];
			var at = rig.BindPositions[i];
			if ( parent < 0 )
			{
				_grown[i] = _grow[i];
				_to[i] = at * _grow[i];
			}
			else
			{
				_grown[i] = _grown[parent] * _grow[i];
				_to[i] = _to[parent] + Offset( parent, rig.BindRotations[parent], at - rig.BindPositions[parent] );
			}
			if ( (int)rig.Segments[i] < (int)ground ) continue;
			before = MathF.Min( before, at.z );
			after = MathF.Min( after, _to[i].z );
		}
		_lift = before == float.MaxValue ? 0f : before - after;

		// The top of the mesh: above the highest bone at rest, the skull reaches on by the bone's own growth
		var highest = -1;
		for ( int i = 0; i < count; i++ )
			if ( highest < 0 || rig.BindPositions[i].z > rig.BindPositions[highest].z ) highest = i;
		var reach = MathF.Max( rig.Top - rig.BindPositions[highest].z, 0f );
		var topNow = _to[highest].z + _lift + reach * _grown[highest];
		Growth = rig.Top > 1f ? Math.Clamp( topNow / rig.Top, 0.25f, 4f ) : 1f;

		// Posed: a bone with a factor of its own, one under a grown, stretched or fattened bone, every bone when lifted
		for ( int k = 0; k < count; k++ )
		{
			var i = rig.Order[k];
			var parent = rig.Parents[i];
			var own = _grow[i] != 1f || _length[i] != 1f || _girth[i] != 1f;
			var carried = parent >= 0 && (_posed[parent] || _grown[parent] != 1f || _length[parent] != 1f || _girth[parent] != 1f);
			_posed[i] = own || carried || MathF.Abs( _lift ) > Tiny;
			_read[i] = _posed[i];
		}
		for ( int i = 0; i < count; i++ )
		{
			var parent = rig.Parents[i];
			if ( _posed[i] && parent >= 0 ) _read[parent] = true;
		}
	}

	// The stretches the feet are measured on: feet and toes, else the lower legs, else every bone with a stretch past
	// the root (a model named otherwise)
	static PicassoBodySegment Ground( PicassoBodyRig rig )
	{
		var hasFeet = false;
		var hasLegs = false;
		for ( int i = 0; i < rig.Count; i++ )
		{
			var segment = rig.Segments[i];
			if ( segment == PicassoBodySegment.Foot || segment == PicassoBodySegment.Toe ) hasFeet = true;
			if ( segment == PicassoBodySegment.LowerLeg ) hasLegs = true;
		}
		return hasFeet ? PicassoBodySegment.Foot : hasLegs ? PicassoBodySegment.LowerLeg : PicassoBodySegment.Pelvis;
	}

	// A child's offset from <paramref name="parent"/> (in the world, the parent turned by <paramref name="turn"/>),
	// stretched along the parent's line, fattened across it and grown by everything above the child
	Vector3 Offset( int parent, Rotation turn, Vector3 offset )
	{
		var local = turn.Inverse * offset;
		var axis = _rig.Axes[parent];
		var along = _length[parent];
		var across = _girth[parent];
		local = new Vector3(
			local.x * (axis == 0 ? along : across),
			local.y * (axis == 1 ? along : across),
			local.z * (axis == 2 ? along : across) );
		return turn * (local * _grown[parent]);
	}

	void Pose( SkinnedModelRenderer body, SceneModel model )
	{
		var rig = _rig;
		var count = rig.Count;
		var origin = body.WorldPosition;
		var lift = body.WorldRotation.Up * (_lift * body.WorldScale.z);
		_liftNow = lift;

		for ( int i = 0; i < count; i++ )
		{
			if ( !_read[i] ) continue;
			var bone = model.GetBoneWorldTransform( i );
			_at[i] = bone.Position;
			_turn[i] = bone.Rotation;
			_size[i] = bone.Scale;
		}

		_check = -1;
		for ( int k = 0; k < count; k++ )
		{
			var i = rig.Order[k];
			if ( !_posed[i] )
			{
				_to[i] = _at[i];
				_grown[i] = 1f;
				continue;
			}

			var parent = rig.Parents[i];
			if ( parent < 0 )
			{
				_grown[i] = _grow[i];
				_to[i] = origin + (_at[i] - origin) * _grow[i];
			}
			else
			{
				_grown[i] = _grown[parent] * _grow[i];
				_to[i] = _to[parent] + Offset( parent, _turn[parent], _at[i] - _at[parent] );
			}

			var axis = rig.Axes[i];
			var along = _length[i];
			var across = _girth[i];
			var grown = _grown[i];
			var size = new Vector3(
				_size[i].x * grown * (axis == 0 ? along : across),
				_size[i].y * grown * (axis == 1 ? along : across),
				_size[i].z * grown * (axis == 2 ? along : across) );
			var to = _to[i] + lift;
			model.SetBoneWorldTransform( i, new Transform( to, _turn[i], size ) );

			if ( _check < 0 && ((to - _at[i]).LengthSquared > Tiny || (size - _size[i]).LengthSquared > Tiny) )
			{
				_check = i;
				_checkAt = to;
				_checkSize = size;
			}
		}

		// What hangs from the body's bone objects (a held weapon) goes with the posed bones; their size stays
		for ( int b = 0; b < _boneObjects.Count; b++ )
		{
			var i = _boneObjects[b];
			if ( !_posed[i] ) continue;
			var bone = body.GetBoneObject( i );
			if ( bone.IsValid() ) bone.WorldPosition = _to[i] + lift;
		}
	}

	/// <summary>
	/// Where a point of <paramref name="body"/>'s animated pose is on the body as posed here: the engine works a
	/// model's attachments out from the animated pose, before the proportions, so an attachment read from the
	/// renderer stands where the unshaped body would (the citizen's hand_R attachment rode 6 inches above the drawn
	/// hand with Leg length 82%). The point goes with the bone it is nearest as animated, moved, turned and sized as
	/// that bone was. Unchanged when nothing is posed.
	/// </summary>
	public Vector3 PosedPoint( SkinnedModelRenderer body, Vector3 animated )
	{
		var bone = CarrierOf( body, animated );
		if ( bone < 0 ) return animated;
		var turn = _turn[bone];
		var local = turn.Inverse * (animated - _at[bone]);
		var axis = _rig.Axes[bone];
		var along = _length[bone];
		var across = _girth[bone];
		var grown = _grown[bone];
		local = new Vector3(
			local.x * grown * (axis == 0 ? along : across),
			local.y * grown * (axis == 1 ? along : across),
			local.z * grown * (axis == 2 ? along : across) );
		return _to[bone] + _liftNow + turn * local;
	}

	/// <summary>How much the bone carrying a point of the animated pose is grown (1 when nothing is posed): a head grown by its dial and what is above it.</summary>
	public float GrowthAt( SkinnedModelRenderer body, Vector3 animated )
	{
		var bone = CarrierOf( body, animated );
		return bone < 0 ? 1f : _grown[bone];
	}

	// The posed bone nearest a point of this frame's animated pose; -1 when this body isn't posed or the nearest bone
	// isn't (it stands as animated). Bones not read here are as the animation left them.
	int CarrierOf( SkinnedModelRenderer body, Vector3 animated )
	{
		if ( !_active || _rig is null || body is null || body != _body || body.SceneModel is null ) return -1;
		var model = body.SceneModel;
		var best = -1;
		var nearest = float.MaxValue;
		for ( int i = 0; i < _rig.Count; i++ )
		{
			var at = _read[i] ? _at[i] : model.GetBoneWorldTransform( i ).Position;
			var distance = (at - animated).LengthSquared;
			if ( distance >= nearest ) continue;
			nearest = distance;
			best = i;
		}
		return best >= 0 && _posed[best] ? best : -1;
	}

	// The renderers merged onto the body (directly, or onto one merged onto it), each after the one it merges onto, and
	// the body's bones that have objects
	void FindFollowers()
	{
		_followersAt = RealTime.Now;
		_followers.Clear();
		_boneObjects.Clear();
		var body = _body;
		var root = body.GameObject.Root;
		if ( root is null || !root.IsValid() ) root = body.GameObject;

		var found = root.GetComponentsInChildren<SkinnedModelRenderer>( false, true );
		var pending = new List<SkinnedModelRenderer>();
		foreach ( var renderer in found )
			if ( renderer != body && renderer.BoneMergeTarget.IsValid() ) pending.Add( renderer );

		// Onto the body first, then onto those, a few levels down
		for ( int depth = 0; depth < 4 && pending.Count > 0; depth++ )
		{
			for ( int p = pending.Count - 1; p >= 0; p-- )
			{
				var target = pending[p].BoneMergeTarget;
				if ( target != body && !_followers.Contains( target ) ) continue;
				_followers.Add( pending[p] );
				pending.RemoveAt( p );
			}
		}

		// Only bones the animation writes into their objects: a procedural bone object (another system poses the body
		// through it, as a worn Picasso model's retarget does) is that system's input, and moving it would feed this
		// frame's proportions into the next frame's pose, compounding
		for ( int i = 0; i < _rig.Count; i++ )
		{
			var bone = body.GetBoneObject( i );
			if ( !bone.IsValid() ) continue;
			if ( bone.Flags.Contains( GameObjectFlags.ProceduralBone ) || bone.Flags.Contains( GameObjectFlags.Absolute ) ) continue;
			_boneObjects.Add( i );
		}
	}
}
