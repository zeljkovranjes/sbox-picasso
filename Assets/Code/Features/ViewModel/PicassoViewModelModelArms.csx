/// <summary>
/// Your picked model's own arms in first person, in place of the game's hands (the way the Player Model Selector
/// does it): the game's hands are bone-merged onto the weapon, whose skeleton has the citizen's arm and finger bones
/// that its animations move. The whole picked model goes on the weapon ("Picasso model arms", scaled so its arms are
/// as long as the weapon's), its arms posed from the weapon's bones every frame and everything else folded to nothing
/// between the shoulders; the game's hands are switched off meanwhile. Only for a human body Picasso shows (Merge or
/// Retarget) whose arms its armature found, on a weapon with those bones: anything else keeps the game's own hands
/// (the citizen's arms). Local only, like the view model. The body's look (body groups, skin, tint, material) is
/// copied on; your arms look goes on top. Nothing is allocated per frame.
/// </summary>
public sealed class PicassoViewModelModelArms
{
	public const string ObjectName = "Picasso model arms";
	// Folded bones shrink to this
	const float Folded = 0.001f;

	SkinnedModelRenderer _hands;
	SkinnedModelRenderer _weapon;
	PicassoModelsBody _body;
	Model _model;
	Model _weaponModel;
	GameObject _object;
	SkinnedModelRenderer _renderer;
	PicassoViewModelFingers _fingers = new PicassoViewModelFingers();
	// The last plan that found no arms to pose: the model and weapon it was for
	Model _refusedModel;
	Model _refusedWeapon;

	// Per bone of the model: its parent, whether it is part of an arm, the weapon bone it follows (-1: none), whether
	// it is moved onto that bone too, the turn from the weapon bone's rest to its own, its bind offset from its
	// parent, its bone object, and this frame's pose in the weapon's model space
	int[] _parents;
	bool[] _arm;
	int[] _follows;
	bool[] _pinned;
	Rotation[] _turn;
	Vector3[] _bindLocalPosition;
	Rotation[] _bindLocalRotation;
	GameObject[] _bones;
	Vector3[] _position;
	Rotation[] _rotation;
	float _scale = 1f;

	// Per bone of the weapon: its parent, whether a followed bone needs it, and this frame's pose in its model space
	int[] _weaponParents;
	bool[] _weaponNeeded;
	Vector3[] _weaponPosition;
	Rotation[] _weaponRotation;

	// The body's look as last copied
	ulong _groups;
	string _skin = "";
	Color _tint;
	Material _override;

	/// <summary>Whether the model's arms stand in for the hands now.</summary>
	public bool IsOn => _renderer is not null && _renderer.IsValid();

	/// <summary>The model the arms show ("" while the game's hands show).</summary>
	public string ModelPath => IsOn && _model is not null ? _model.ResourcePath ?? "" : "";

	/// <summary>Whether the last <see cref="Show"/> copied the body's look onto the arms (the arms look goes on again over it).</summary>
	public bool Redressed { get; private set; }

	/// <summary>
	/// Stands <paramref name="body"/>'s arms in for <paramref name="hands"/> (the game's, as the watch found them), or
	/// lets go when they can't; returns the arms that show: the model's, or the hands.
	/// </summary>
	public SkinnedModelRenderer Show( PicassoModelsBody body, SkinnedModelRenderer hands )
	{
		Redressed = false;
		var weapon = hands is not null && hands.IsValid() ? hands.BoneMergeTarget : null;
		var model = Wearable( body ) ? body.Renderer.Model : null;
		if ( weapon is null || !weapon.IsValid() || weapon.Model is null || model is null )
		{
			Release();
			return hands;
		}

		if ( hands != _hands || weapon != _weapon || body != _body || model != _model || weapon.Model != _weaponModel || !IsOn )
		{
			Release();
			if ( model == _refusedModel && weapon.Model == _refusedWeapon ) return hands;
			if ( !Plan( body, model, weapon.Model, hands.Model ) )
			{
				_refusedModel = model;
				_refusedWeapon = weapon.Model;
				return hands;
			}
			Attach( hands, weapon, body, model );
		}

		// The game may switch its hands back on (a new weapon): they stay off while these show
		if ( _hands.Enabled ) _hands.Enabled = false;
		Dress();
		return _renderer;
	}

	/// <summary>Takes the arms off and switches the game's hands back on.</summary>
	public void Release()
	{
		if ( _hands is not null && _hands.IsValid() && IsOn ) _hands.Enabled = true;
		if ( _object is not null && _object.IsValid() ) _object.Destroy();
		_object = null;
		_renderer = null;
		_hands = null;
		_weapon = null;
		_body = null;
		_model = null;
		_weaponModel = null;
	}

	// A human Picasso shows whose arms its armature found
	static bool Wearable( PicassoModelsBody body )
	{
		if ( body is null || !body.IsValid() || body.Renderer is null || !body.Renderer.IsValid() || body.Renderer.Model is null ) return false;
		if ( body.Armature is null || body.Source is null || !body.Source.IsValid() || body.Source.Model is null ) return false;
		if ( body.Animation != PicassoModelAnimation.Merge && body.Animation != PicassoModelAnimation.Retarget ) return false;
		var armature = body.Armature;
		return (armature.Has( "arm_upper_R" ) && armature.Has( "arm_lower_R" ) && armature.Has( "hand_R" ))
			|| (armature.Has( "arm_upper_L" ) && armature.Has( "arm_lower_L" ) && armature.Has( "hand_L" ));
	}

	// ------------------------------------------------------------------ planning

	// The model's arm and finger bones follow the weapon's citizen-named ones the way Picasso's Retarget body follows
	// the citizen: each turns from the game's hands' rest as the weapon bone does (the hands are bone-merged onto the
	// weapon, so their mesh moves by just that turn; the weapon's own rest for those bones is unrelated), its own bind
	// first lined up with the citizen's limb (A pose against T pose). The hands' rest is the citizen's arms (to a few
	// degrees of roll), so the citizen's bind stands in for its limb directions.
	bool Plan( PicassoModelsBody body, Model model, Model weapon, Model handsModel )
	{
		var citizen = body.Source.Model;
		var bones = model.Bones.AllBones.ToList();
		var count = bones.Count;
		_parents = new int[count];
		_arm = new bool[count];
		_follows = new int[count];
		_pinned = new bool[count];
		_turn = new Rotation[count];
		_bindLocalPosition = new Vector3[count];
		_bindLocalRotation = new Rotation[count];
		_bones = new GameObject[count];
		_position = new Vector3[count];
		_rotation = new Rotation[count];

		var binds = new Transform[count];
		var names = new List<string>();
		var parents = new List<int>();
		for ( int i = 0; i < count; i++ )
		{
			binds[i] = bones[i].LocalTransform;
			_parents[i] = bones[i].Parent is null ? -1 : bones[i].Parent.Index;
			_follows[i] = -1;
			names.Add( bones[i].Name );
			parents.Add( _parents[i] );
		}
		for ( int i = 0; i < count; i++ )
		{
			var parent = _parents[i];
			var parentBind = parent >= 0 ? binds[parent] : new Transform( Vector3.Zero, Rotation.Identity, 1f );
			_bindLocalPosition[i] = parentBind.Rotation.Inverse * (binds[i].Position - parentBind.Position);
			_bindLocalRotation[i] = parentBind.Rotation.Inverse * binds[i].Rotation;
		}

		var weaponBones = weapon.Bones.AllBones.ToList();
		_weaponParents = new int[weaponBones.Count];
		_weaponNeeded = new bool[weaponBones.Count];
		_weaponPosition = new Vector3[weaponBones.Count];
		_weaponRotation = new Rotation[weaponBones.Count];
		for ( int i = 0; i < weaponBones.Count; i++ ) _weaponParents[i] = weaponBones[i].Parent is null ? -1 : weaponBones[i].Parent.Index;

		var armature = body.Armature;
		var length = 0f;
		var weaponLength = 0f;
		var joints = new string[] { "clavicle_", "arm_upper_", "arm_lower_", "hand_" };
		// The turn from the model's facing to the citizen's (a mounted model may face along another axis): each limb's
		// line-up starts from it, so the hands keep their roll
		var facing = PicassoModelsBody.Facing( armature, model, citizen );
		foreach ( var side in new string[] { "L", "R" } )
		{
			// The arm's joints follow the weapon's and are moved onto them; the hand (and fingers) keep the forearm's line-up
			var align = facing;
			for ( int j = 0; j < joints.Length; j++ )
			{
				var role = joints[j] + side;
				var target = armature.Has( role ) ? model.Bones.GetBone( armature.Roles[role] ) : null;
				var follow = weapon.Bones.GetBone( role );
				if ( target is null || follow is null ) continue;
				if ( j < joints.Length - 1 )
				{
					var next = joints[j + 1] + side;
					var targetNext = armature.Has( next ) ? model.Bones.GetBone( armature.Roles[next] ) : null;
					var citizenBone = citizen.Bones.GetBone( role );
					var citizenNext = citizen.Bones.GetBone( next );
					var followNext = weapon.Bones.GetBone( next );
					if ( targetNext is not null && citizenBone is not null && citizenNext is not null )
					{
						var from = targetNext.LocalTransform.Position - target.LocalTransform.Position;
						var to = citizenNext.LocalTransform.Position - citizenBone.LocalTransform.Position;
						align = from.Length > 0.01f && to.Length > 0.01f ? Turn( (facing * from).Normal, to.Normal ) * facing : facing;
						if ( j > 0 && followNext is not null )
						{
							length += from.Length;
							weaponLength += (followNext.LocalTransform.Position - follow.LocalTransform.Position).Length;
						}
					}
				}
				Follow( target.Index, follow, RestOf( handsModel, follow ), align, binds[target.Index], true );
				if ( j < 2 ) _arm[target.Index] = true;
			}

			// The fingers follow the weapon's by the citizen's names
			var hand = armature.Has( "hand_" + side ) ? model.Bones.GetBone( armature.Roles["hand_" + side] ) : null;
			if ( hand is null ) continue;
			var fingers = _fingers.Match( names, parents, hand.Index, side );
			for ( int i = 0; i < count; i++ )
			{
				if ( fingers[i] == "" ) continue;
				var follow = weapon.Bones.GetBone( fingers[i] );
				if ( follow is not null ) Follow( i, follow, RestOf( handsModel, follow ), align, binds[i], false );
			}
		}
		if ( weaponLength <= 0f || length <= 0f ) return false;
		_scale = Math.Clamp( weaponLength / length, 0.2f, 5f );

		// An arm starts at its clavicle (or its upper arm without one) and takes everything under it (parents come first)
		var any = false;
		for ( int i = 0; i < count; i++ )
		{
			if ( !_arm[i] && _parents[i] >= 0 && _arm[_parents[i]] ) _arm[i] = true;
			if ( _arm[i] && _follows[i] >= 0 && _pinned[i] ) any = true;
		}

		// The weapon bones the followed ones hang from, down from their roots
		for ( int i = 0; i < count; i++ )
		{
			if ( !_arm[i] ) _follows[i] = -1;
			for ( var at = _follows[i]; at >= 0 && !_weaponNeeded[at]; at = _weaponParents[at] ) _weaponNeeded[at] = true;
		}
		return any;
	}

	void Follow( int bone, BoneCollection.Bone weaponBone, Rotation rest, Rotation align, Transform bind, bool pinned )
	{
		_follows[bone] = weaponBone.Index;
		_pinned[bone] = pinned;
		_turn[bone] = rest.Inverse * align * bind.Rotation;
	}

	// The game's hands' rest for a weapon bone of the same name (the weapon's own when the hands lack it)
	static Rotation RestOf( Model hands, BoneCollection.Bone weaponBone )
	{
		var own = hands is null ? null : hands.Bones.GetBone( weaponBone.Name );
		return own is not null ? own.LocalTransform.Rotation : weaponBone.LocalTransform.Rotation;
	}

	// The shortest turn taking direction a onto b (both unit length)
	static Rotation Turn( Vector3 a, Vector3 b )
	{
		var axis = new Vector3( a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x );
		var dot = Math.Clamp( a.x * b.x + a.y * b.y + a.z * b.z, -1f, 1f );
		if ( axis.Length < 0.0001f ) return Rotation.Identity;
		return Rotation.FromAxis( axis.Normal, MathF.Acos( dot ) * 180f / MathF.PI );
	}

	void Attach( SkinnedModelRenderer hands, SkinnedModelRenderer weapon, PicassoModelsBody body, Model model )
	{
		_hands = hands;
		_weapon = weapon;
		_body = body;
		_model = model;
		_weaponModel = weapon.Model;

		// On the weapon itself, so the arms share its space (and Picasso's placement of it)
		var holder = new GameObject( true, ObjectName );
		holder.NetworkMode = NetworkMode.Never;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.SetParent( weapon.GameObject, false );
		holder.LocalPosition = Vector3.Zero;
		holder.LocalRotation = Rotation.Identity;
		holder.LocalScale = new Vector3( _scale, _scale, _scale );

		var renderer = holder.Components.Create<SkinnedModelRenderer>();
		renderer.Model = model;
		renderer.UseAnimGraph = false;
		// Drawn the way the hands are: in the view model's layer, without shadows
		renderer.RenderType = hands.RenderType;
		renderer.RenderOptions.Game = hands.RenderOptions.Game;
		renderer.RenderOptions.Overlay = hands.RenderOptions.Overlay;
		renderer.RenderOptions.Bloom = hands.RenderOptions.Bloom;
		renderer.RenderOptions.AfterUI = hands.RenderOptions.AfterUI;
		renderer.CreateBoneObjects = true;
		_object = holder;
		_renderer = renderer;

		// Every bone is set by hand; those whose offset from their parent never changes are set once here (the
		// folded bones under a folded root, and the bind offsets of inner arm bones, which only some overwrite)
		for ( int i = 0; i < _parents.Length; i++ )
		{
			var bone = renderer.GetBoneObject( i );
			_bones[i] = bone;
			if ( bone is null ) continue;
			bone.Flags = bone.Flags | GameObjectFlags.ProceduralBone;
			var parent = _parents[i];
			if ( !_arm[i] && parent >= 0 )
			{
				bone.LocalPosition = Vector3.Zero;
				bone.LocalRotation = Rotation.Identity;
				bone.LocalScale = Vector3.One;
			}
			else if ( _arm[i] && parent >= 0 && _arm[parent] )
			{
				bone.LocalPosition = _bindLocalPosition[i];
				bone.LocalRotation = _bindLocalRotation[i];
				bone.LocalScale = Vector3.One;
			}
		}

		_groups = ulong.MaxValue;
		_skin = "";
		_override = null;
		_hands.Enabled = false;
		Pose();
	}

	// The body's look, copied when it changes
	void Dress()
	{
		var source = _body.Renderer;
		if ( source is null || !source.IsValid() ) return;
		var skin = source.MaterialGroup ?? "";
		if ( source.BodyGroups == _groups && skin == _skin && source.Tint == _tint && source.MaterialOverride == _override ) return;
		_groups = source.BodyGroups;
		_skin = skin;
		_tint = source.Tint;
		_override = source.MaterialOverride;
		_renderer.BodyGroups = _groups;
		_renderer.MaterialGroup = skin;
		_renderer.Tint = _tint;
		_renderer.MaterialOverride = _override;
		Redressed = true;
	}

	// ------------------------------------------------------------------ posing

	/// <summary>Poses the arms the way the weapon holds its arms now, in the weapon's own space (so they never trail it).</summary>
	public void Pose()
	{
		if ( !IsOn || _weapon is null || !_weapon.IsValid() ) return;
		var weapon = _weapon.SceneModel;
		if ( weapon is null ) return;

		// The weapon's bones in its model space, from their parent-space poses (parents come first)
		for ( int i = 0; i < _weaponParents.Length; i++ )
		{
			if ( !_weaponNeeded[i] ) continue;
			var local = weapon.GetParentSpaceBone( i );
			var parent = _weaponParents[i];
			if ( parent < 0 )
			{
				_weaponPosition[i] = local.Position;
				_weaponRotation[i] = local.Rotation;
				continue;
			}
			_weaponPosition[i] = _weaponPosition[parent] + _weaponRotation[parent] * local.Position;
			_weaponRotation[i] = _weaponRotation[parent] * local.Rotation;
		}

		var count = _parents.Length;
		var fold = Vector3.Zero;
		var roots = 0;
		for ( int i = 0; i < count; i++ )
		{
			if ( !_arm[i] ) continue;
			var parent = _parents[i];
			var armParent = parent >= 0 && _arm[parent];
			var parentPosition = armParent ? _position[parent] : Vector3.Zero;
			var parentRotation = armParent ? _rotation[parent] : Rotation.Identity;
			var follow = _follows[i];
			if ( follow >= 0 )
			{
				_rotation[i] = _weaponRotation[follow] * _turn[i];
				_position[i] = _pinned[i] ? _weaponPosition[follow] / _scale : parentPosition + parentRotation * _bindLocalPosition[i];
			}
			else
			{
				_rotation[i] = parentRotation * _bindLocalRotation[i];
				_position[i] = parentPosition + parentRotation * _bindLocalPosition[i];
			}
			if ( !armParent )
			{
				fold += _position[i];
				roots++;
			}
		}
		if ( roots > 0 ) fold = fold / roots;

		var folded = new Vector3( Folded, Folded, Folded );
		var unfolded = new Vector3( 1f / Folded, 1f / Folded, 1f / Folded );
		for ( int i = 0; i < count; i++ )
		{
			var bone = _bones[i];
			if ( bone is null ) continue;
			var parent = _parents[i];
			if ( !_arm[i] )
			{
				if ( parent >= 0 ) continue;
				// Everything that isn't an arm hangs off its root, folded to nothing between the shoulders
				bone.LocalPosition = fold;
				bone.LocalRotation = Rotation.Identity;
				bone.LocalScale = folded;
				continue;
			}
			if ( parent < 0 )
			{
				bone.LocalPosition = _position[i];
				bone.LocalRotation = _rotation[i];
				continue;
			}
			if ( !_arm[parent] )
			{
				// An arm's start, under the folded body (whose root is unturned): out of the fold again
				bone.LocalPosition = (_position[i] - fold) / Folded;
				bone.LocalRotation = _rotation[i];
				bone.LocalScale = unfolded;
				continue;
			}
			if ( _follows[i] < 0 ) continue;
			var parentRotation = _rotation[parent];
			bone.LocalRotation = parentRotation.Inverse * _rotation[i];
			if ( _pinned[i] ) bone.LocalPosition = parentRotation.Inverse * (_position[i] - _position[parent]);
		}
	}
}
