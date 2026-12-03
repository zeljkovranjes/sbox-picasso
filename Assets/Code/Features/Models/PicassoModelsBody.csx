/// <summary>
/// A picked model shown in place of a player's citizen (yours or another player's): a child object "Player Model" of
/// the citizen's renderer, tagged <see cref="BodyTag"/>, the way the Player Model Selector shows its picks, so
/// <see cref="PicassoCharacterWatch"/> and the network find it as the body drawn. The citizen keeps animating (the
/// game moves, aims, hits and ragdolls it) but is hidden with its clothes, and the model moves by its plan
/// (<see cref="PicassoModelAnimation"/>):
/// - <b>Merge</b>: the citizen's skeleton by name, bone-merged onto it (the engine poses it, like clothing);
/// - <b>Retarget</b>: a human with its own skeleton; its mapped bones are procedural bone objects set from the
///   citizen's pose each frame (rotation deltas from the bind poses, limbs aligned at bind, the pelvis's height scaled,
///   then the whole body lifted so its lower foot is as high off the floor as the citizen's), so the engine poses the
///   rest and anything bone-merged onto it;
/// - <b>Graph</b>: its own animation graph, given the citizen graph's movement parameters each frame;
/// - <b>Sequences</b>: its own idle/walk/run/jump/fly sequences by speed and ground (<see cref="PicassoModelMotion"/>);
/// - <b>Still</b>: as made, bobbing gently while moving.
/// The game's view hides it in first person with the rest of the body (the engine's viewer tag reaches children). When
/// the game shows your body in first person instead (<c>HideBodyInFirstPerson</c> off: its headless copy, folded at the
/// citizen's chest by bone name), a model whose bones aren't the citizen's can't be folded and would wrap round the
/// camera: your own model then takes the engine's <c>firstperson-hidden</c> tag (its copy isn't drawn; its shadow stays).
/// Nothing is allocated per frame.
/// </summary>
public sealed class PicassoModelsBody : Component
{
	/// <summary>The body object's name and tag (the watch takes a bone-merged child with this tag as a body too).</summary>
	public const string ObjectName = "Player Model";
	public const string BodyTag = "playerbody";
	const string OwnPrefix = "Picasso";
	// How often the citizen's renderers are looked through again anyway (clothing put on later)
	const float HideSeconds = 5f;
	// The bob of a still model while it moves: a share of its height, and how fast
	const float BobShare = 0.015f;
	const float BobPerSecond = 9f;
	// The engine leaves anything under this tag out of your first-person body copy
	const string FirstPersonHiddenTag = "firstperson-hidden";

	/// <summary>The citizen renderer it stands in for.</summary>
	public SkinnedModelRenderer Source { get; private set; }

	/// <summary>The model's renderer.</summary>
	public SkinnedModelRenderer Renderer { get; private set; }

	/// <summary>The player whose speed and ground drive it (null: none, it idles).</summary>
	public PlayerController Controller { get; private set; }

	/// <summary>How it moves.</summary>
	public PicassoModelAnimation Animation { get; private set; }

	/// <summary>The model's key (<see cref="PicassoModelChoice.Key"/>).</summary>
	public string Key { get; private set; } = "";

	/// <summary>Whether it is a bird (it flies, rather than falls, in the air).</summary>
	public bool Bird { get; private set; }

	/// <summary>The armature read from its model (roles by citizen bone name).</summary>
	public PicassoArmature Armature { get; private set; }

	// The citizen's renderers it hid, with the shadows they had
	List<ModelRenderer> _hidden = new List<ModelRenderer>();
	List<ModelRenderer.ShadowRenderType> _shadows = new List<ModelRenderer.ShadowRenderType>();
	int _sourceChildren = -1;
	float _hiddenAt;

	// Sequences
	PicassoModelMotion _motion = new PicassoModelMotion();
	List<string> _sequenceNames = new List<string>();
	int _playing = -1;

	// Still
	float _bob;
	bool _firstPersonHidden;
	float _height = 72f;

	// Retarget, per bone of the model in bone order: its parent, its bind (model space) and bind offset from its
	// parent, the citizen bone it follows (-1: none) and that bone's bind, the turn that lines its bind limb up with the
	// citizen's, its bone object (only followed bones have one in use), and this frame's world transform
	int[] _parents;
	Vector3[] _bindLocalPosition;
	Rotation[] _bindLocalRotation;
	Rotation[] _bindRotation;
	int[] _follows;
	Rotation[] _followBind;
	Rotation[] _align;
	GameObject[] _boneObjects;
	Vector3[] _worldPosition;
	Rotation[] _worldRotation;
	int _pelvis = -1;
	int _sourcePelvis = -1;
	float _pelvisScale = 1f;
	Vector3 _targetPelvisBind;

	// Feet planted: per side (left, right) the model's ankle and the citizen's with their bind heights, and this frame's
	// lift (world) of the whole body that puts the model's lower ankle as far above its bind height as the citizen's
	int[] _modelAnkle = new int[] { -1, -1 };
	int[] _citizenAnkle = new int[] { -1, -1 };
	float[] _modelAnkleBind = new float[2];
	float[] _citizenAnkleBind = new float[2];
	Vector3 _lift;

	// What the game hangs on the citizen's hold bones (a held weapon's world model, on hold_R) goes where the model's
	// hand is: per side (right, left) the model's hand bone and the citizen's, and each carried object with the local
	// place the game gave it (put back when it comes off)
	int[] _modelHand = new int[] { -1, -1 };
	int[] _citizenHand = new int[] { -1, -1 };
	List<GameObject> _carried;
	List<Vector3> _carriedHome;

	// The citizen graph's movement parameters copied to a model's own graph each frame
	string[] _floats = new string[] { "move_speed", "move_groundspeed", "move_x", "move_y", "move_z", "move_direction", "wish_speed", "wish_groundspeed", "wish_x", "wish_y", "wish_z", "duck", "aim_body_pitch", "aim_body_yaw", "aim_head_pitch", "aim_head_yaw" };
	string[] _bools = new string[] { "b_grounded", "b_swim", "b_climbing", "b_noclip", "b_sit" };

	/// <summary>
	/// Puts <paramref name="model"/> on <paramref name="source"/>'s body (hiding the citizen), moved as
	/// <paramref name="reader"/> planned, by <paramref name="controller"/>'s speed and ground.
	/// </summary>
	public static PicassoModelsBody Attach( SkinnedModelRenderer source, PlayerController controller, Model model, PicassoModelsReader reader, string key )
	{
		var holder = new GameObject( true, ObjectName );
		holder.NetworkMode = NetworkMode.Never;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		holder.Tags.Add( BodyTag );
		holder.SetParent( source.GameObject, false );
		holder.LocalPosition = Vector3.Zero;
		holder.LocalRotation = Rotation.Identity;
		holder.LocalScale = Vector3.One;

		var renderer = holder.Components.Create<SkinnedModelRenderer>();
		renderer.Model = model;
		var body = holder.Components.Create<PicassoModelsBody>();
		body.Source = source;
		body.Controller = controller;
		body.Renderer = renderer;
		body.Key = key ?? "";
		body.Armature = reader.Armature;
		body.Animation = reader.Animation;
		body.Bird = reader.Kind == PicassoModelKind.Bird;
		body._height = Math.Max( model.Bounds.Size.z, 8f );
		body.Plan( model );
		body.HideSource();
		return body;
	}

	/// <summary>The model body on <paramref name="source"/>, or null.</summary>
	public static PicassoModelsBody On( SkinnedModelRenderer source )
	{
		if ( source is null || !source.IsValid() ) return null;
		foreach ( var child in source.GameObject.Children )
		{
			if ( child is null || !child.IsValid() || child.Name != ObjectName || !child.Tags.Has( BodyTag ) ) continue;
			var body = child.Components.Get<PicassoModelsBody>();
			if ( body is not null && body.IsValid() ) return body;
		}
		return null;
	}

	/// <summary>Takes the model off now: the citizen and its clothes show again this frame.</summary>
	public void TakeOff()
	{
		ShowSource();
		PutDown();
		GameObject.Enabled = false;
		GameObject.Destroy();
	}

	protected override void OnDestroy()
	{
		ShowSource();
		PutDown();
	}

	void Plan( Model model )
	{
		var renderer = Renderer;
		if ( Animation == PicassoModelAnimation.Merge )
		{
			renderer.UseAnimGraph = false;
			renderer.BoneMergeTarget = Source;
			return;
		}
		if ( Animation == PicassoModelAnimation.Graph )
		{
			renderer.UseAnimGraph = true;
			return;
		}
		renderer.UseAnimGraph = false;
		if ( Animation == PicassoModelAnimation.Sequences )
		{
			_sequenceNames.Clear();
			for ( int i = 0; i < model.AnimationCount; i++ ) _sequenceNames.Add( model.GetAnimationName( i ) );
			_motion.Read( _sequenceNames );
			return;
		}
		if ( Animation == PicassoModelAnimation.Retarget ) PlanRetarget( model );
	}

	// ------------------------------------------------------------------ hiding the citizen

	// Hides the citizen and what is bone-merged onto it (its clothes), keeping it animating; Picasso's own objects and
	// this body are left alone
	void HideSource()
	{
		_hiddenAt = RealTime.Now;
		_sourceChildren = Source.GameObject.Children.Count;
		Hide( Source );
		foreach ( var child in Source.GameObject.Children )
		{
			if ( child is null || !child.IsValid() || child == GameObject || child.Name.StartsWith( OwnPrefix ) ) continue;
			foreach ( var renderer in child.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
			{
				var skinned = renderer as SkinnedModelRenderer;
				if ( skinned is not null && skinned.BoneMergeTarget == Source ) Hide( renderer );
			}
		}
	}

	void Hide( ModelRenderer renderer )
	{
		if ( renderer is null || !renderer.IsValid() ) return;
		for ( int i = 0; i < _hidden.Count; i++ )
		{
			if ( _hidden[i] != renderer ) continue;
			// The game set its shadows again since: that is what it wants cast when shown
			if ( renderer.RenderType != ModelRenderer.ShadowRenderType.Off )
			{
				_shadows[i] = renderer.RenderType;
				renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
			}
			renderer.RenderOptions.Game = false;
			return;
		}
		if ( !renderer.RenderOptions.Game ) return;
		_hidden.Add( renderer );
		_shadows.Add( renderer.RenderType );
		renderer.RenderOptions.Game = false;
		renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
	}

	void ShowSource()
	{
		for ( int i = 0; i < _hidden.Count; i++ )
		{
			var renderer = _hidden[i];
			if ( renderer is null || !renderer.IsValid() ) continue;
			renderer.RenderOptions.Game = true;
			renderer.RenderType = _shadows[i];
		}
		_hidden.Clear();
		_shadows.Clear();
	}

	// ------------------------------------------------------------------ every frame

	protected override void OnUpdate()
	{
		if ( Source is null || !Source.IsValid() || Renderer is null || !Renderer.IsValid() )
		{
			TakeOff();
			return;
		}

		// Clothing put on the citizen since: hidden too; the model casts the shadows the game wants from the citizen
		if ( Source.GameObject.Children.Count != _sourceChildren || RealTime.Now - _hiddenAt > HideSeconds ) HideSource();
		else Hide( Source );
		var shadows = _shadows.Count > 0 ? _shadows[0] : ModelRenderer.ShadowRenderType.On;
		if ( Renderer.RenderType != shadows ) Renderer.RenderType = shadows;

		// Shown in the game's own first-person body (not hidden), only a model with the citizen's bones folds away
		var unfoldable = Animation != PicassoModelAnimation.Merge && Controller is not null && Controller.IsValid() && !Controller.IsProxy
			&& !Controller.HideBodyInFirstPerson;
		if ( unfoldable != _firstPersonHidden )
		{
			_firstPersonHidden = unfoldable;
			GameObject.Tags.Set( FirstPersonHiddenTag, unfoldable );
		}

		if ( Animation == PicassoModelAnimation.Graph ) Drive();
		else if ( Animation == PicassoModelAnimation.Sequences ) Play();
		else if ( Animation == PicassoModelAnimation.Still ) Bob();
	}

	protected override void OnPreRender()
	{
		if ( Animation == PicassoModelAnimation.Retarget ) Pose();
	}

	float Speed => Controller is not null && Controller.IsValid() ? Controller.Velocity.WithZ( 0f ).Length : 0f;
	bool Grounded => Controller is null || !Controller.IsValid() || Controller.IsOnGround;

	// The citizen graph's movement, given to the model's own graph
	void Drive()
	{
		for ( int i = 0; i < _floats.Length; i++ ) Renderer.Set( _floats[i], Source.GetFloat( _floats[i] ) );
		for ( int i = 0; i < _bools.Length; i++ ) Renderer.Set( _bools[i], Source.GetBool( _bools[i] ) );
	}

	void Play()
	{
		var pick = _motion.Pick( Speed, Grounded, Bird );
		if ( pick >= 0 && pick != _playing && pick < _sequenceNames.Count )
		{
			_playing = pick;
			Renderer.Sequence.Name = _sequenceNames[pick];
			Renderer.Sequence.Looping = true;
		}
		Renderer.PlaybackRate = _motion.Rate;
	}

	void Bob()
	{
		var speed = Speed;
		if ( speed < PicassoModelMotion.IdleSpeed && _bob == 0f ) return;
		_bob = speed < PicassoModelMotion.IdleSpeed ? 0f : _bob + Time.Delta * BobPerSecond * Math.Clamp( speed / PicassoModelMotion.WalkMadeFor, 0.5f, 2f );
		GameObject.LocalPosition = new Vector3( 0f, 0f, MathF.Abs( MathF.Sin( _bob ) ) * _height * BobShare );
	}

	// ------------------------------------------------------------------ retargeting

	void PlanRetarget( Model model )
	{
		var source = Source.Model;
		var bones = model.Bones.AllBones.ToList();
		var count = bones.Count;
		_parents = new int[count];
		_bindLocalPosition = new Vector3[count];
		_bindLocalRotation = new Rotation[count];
		_bindRotation = new Rotation[count];
		_follows = new int[count];
		_followBind = new Rotation[count];
		_align = new Rotation[count];
		_boneObjects = new GameObject[count];
		_worldPosition = new Vector3[count];
		_worldRotation = new Rotation[count];

		var binds = new Transform[count];
		for ( int i = 0; i < count; i++ )
		{
			var bone = bones[i];
			binds[i] = bone.LocalTransform;
			_parents[i] = bone.Parent is null ? -1 : bone.Parent.Index;
			_bindRotation[i] = binds[i].Rotation;
			_follows[i] = -1;
		}
		// A model may face along another axis than the citizen (Half-Life 2's face -y): every followed bone is turned by
		// the facing first, and a limb then lined up from there, so the body faces where the citizen does
		var facing = Facing( Armature, model, source );
		for ( int i = 0; i < count; i++ )
		{
			var parent = _parents[i];
			var parentBind = parent >= 0 ? binds[parent] : new Transform( Vector3.Zero, Rotation.Identity, 1f );
			_bindLocalPosition[i] = parentBind.Rotation.Inverse * (binds[i].Position - parentBind.Position);
			_bindLocalRotation[i] = parentBind.Rotation.Inverse * binds[i].Rotation;
			_align[i] = facing;
		}

		// Each citizen role the armature found, followed by the model's bone that plays it
		foreach ( var role in PicassoModelMotion.CitizenKeyBones() )
		{
			if ( !Armature.Has( role ) ) continue;
			var target = model.Bones.GetBone( Armature.Roles[role] );
			var follow = source.Bones.GetBone( role );
			if ( target is null || follow is null ) continue;
			var t = target.Index;
			_follows[t] = follow.Index;
			_followBind[t] = follow.LocalTransform.Rotation;

			// Limbs: the model's bind direction to its next mapped joint turned onto the citizen's (A pose against T pose)
			var next = NextRole( role );
			if ( next != "" && Armature.Has( next ) )
			{
				var targetNext = model.Bones.GetBone( Armature.Roles[next] );
				var followNext = source.Bones.GetBone( next );
				if ( targetNext is not null && followNext is not null )
				{
					var from = (targetNext.LocalTransform.Position - target.LocalTransform.Position).Normal;
					var to = (followNext.LocalTransform.Position - follow.LocalTransform.Position).Normal;
					if ( from.Length > 0.5f && to.Length > 0.5f ) _align[t] = Turn( (facing * from).Normal, to ) * facing;
				}
			}
		}

		var pelvisName = Armature.BoneFor( "pelvis" );
		var pelvis = pelvisName == "" ? null : model.Bones.GetBone( pelvisName );
		var sourcePelvis = source.Bones.GetBone( "pelvis" );
		if ( pelvis is not null && sourcePelvis is not null )
		{
			_pelvis = pelvis.Index;
			_sourcePelvis = sourcePelvis.Index;
			_targetPelvisBind = pelvis.LocalTransform.Position;
			var sourceHeight = sourcePelvis.LocalTransform.Position.z;
			_pelvisScale = sourceHeight > 1f ? Math.Clamp( _targetPelvisBind.z / sourceHeight, 0.1f, 10f ) : 1f;
		}
		PlanAnkle( 0, "ankle_L", model, source );
		PlanAnkle( 1, "ankle_R", model, source );

		_carried = new List<GameObject>();
		_carriedHome = new List<Vector3>();
		PlanHand( 0, "hand_R", model, source );
		PlanHand( 1, "hand_L", model, source );
		PlanFingers( bones, binds, source, facing );

		// The followed bones, the pelvis and the top bones (they carry the lift) are set by hand; the engine poses every
		// other bone from its parent
		Renderer.CreateBoneObjects = true;
		for ( int i = 0; i < count; i++ )
		{
			if ( _follows[i] < 0 && i != _pelvis && _parents[i] >= 0 ) continue;
			var bone = Renderer.GetBoneObject( i );
			if ( bone is null ) continue;
			bone.Flags = bone.Flags | GameObjectFlags.ProceduralBone;
			_boneObjects[i] = bone;
		}
	}

	// The shortest turn taking direction a onto b (both unit length)
	static Rotation Turn( Vector3 a, Vector3 b )
	{
		var axis = new Vector3( a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x );
		var dot = Math.Clamp( a.x * b.x + a.y * b.y + a.z * b.z, -1f, 1f );
		if ( axis.Length < 0.0001f ) return Rotation.Identity;
		return Rotation.FromAxis( axis.Normal, MathF.Acos( dot ) * 180f / MathF.PI );
	}

	// Fingers: the model's finger bones, named as the citizen's (PicassoViewModelFingers: citizen names, Valve's
	// Finger0-4, Mixamo's), follow the citizen's, so the hand closes round what it holds. Each is lined up with the
	// citizen's along its segment, or as the bone before it on the last one. A model without finger bones (or a
	// citizen without the finger named) keeps its fingers as made.
	void PlanFingers( List<BoneCollection.Bone> bones, Transform[] binds, Model source, Rotation facing )
	{
		var names = new List<string>();
		var parents = new List<int>();
		for ( int i = 0; i < bones.Count; i++ )
		{
			names.Add( bones[i].Name );
			parents.Add( _parents[i] );
		}
		var matcher = new PicassoViewModelFingers();
		for ( int side = 0; side < 2; side++ )
		{
			if ( _modelHand[side] < 0 ) continue;
			var found = matcher.Match( names, parents, _modelHand[side], side == 0 ? "R" : "L" );
			var citizen = new BoneCollection.Bone[found.Count];
			for ( int i = 0; i < found.Count; i++ )
			{
				if ( found[i] == "" ) continue;
				var follow = source.Bones.GetBone( found[i] );
				if ( follow is null ) continue;
				citizen[i] = follow;
				_follows[i] = follow.Index;
				_followBind[i] = follow.LocalTransform.Rotation;
			}
			// Bones come after their parents, so a finger's bone before it is lined up first
			for ( int i = 0; i < found.Count; i++ )
			{
				if ( citizen[i] is null ) continue;
				var next = -1;
				for ( int j = i + 1; j < found.Count && next < 0; j++ )
					if ( parents[j] == i && citizen[j] is not null ) next = j;
				if ( next >= 0 )
				{
					var from = (binds[next].Position - binds[i].Position).Normal;
					var to = (citizen[next].LocalTransform.Position - citizen[i].LocalTransform.Position).Normal;
					if ( from.Length > 0.5f && to.Length > 0.5f ) _align[i] = Turn( (facing * from).Normal, to ) * facing;
				}
				else if ( parents[i] >= 0 && citizen[parents[i]] is not null ) _align[i] = _align[parents[i]];
			}
		}
	}

	/// <summary>
	/// The turn taking <paramref name="model"/>'s bind facing onto <paramref name="citizen"/>'s: right from the left to
	/// the right upper arm, up from the pelvis to the head (by <paramref name="armature"/>'s roles); none without them.
	/// </summary>
	public static Rotation Facing( PicassoArmature armature, Model model, Model citizen )
	{
		var right = Between( armature, model, "arm_upper_L", "arm_upper_R" );
		var up = Between( armature, model, "pelvis", "head" );
		var citizenRight = Between( null, citizen, "arm_upper_L", "arm_upper_R" );
		var citizenUp = Between( null, citizen, "pelvis", "head" );
		if ( right.Length < 0.01f || up.Length < 0.01f || citizenRight.Length < 0.01f || citizenUp.Length < 0.01f ) return Rotation.Identity;
		var forward = Vector3.Cross( up.Normal, right.Normal );
		var citizenForward = Vector3.Cross( citizenUp.Normal, citizenRight.Normal );
		if ( forward.Length < 0.1f || citizenForward.Length < 0.1f ) return Rotation.Identity;
		return Rotation.LookAt( citizenForward.Normal, citizenUp.Normal ) * Rotation.LookAt( forward.Normal, up.Normal ).Inverse;
	}

	// From one role's bind position to another's (the citizen's own names without an armature); zero when one is missing
	static Vector3 Between( PicassoArmature armature, Model model, string from, string to )
	{
		if ( model is null ) return Vector3.Zero;
		var a = armature is null ? model.Bones.GetBone( from ) : armature.Has( from ) ? model.Bones.GetBone( armature.Roles[from] ) : null;
		var b = armature is null ? model.Bones.GetBone( to ) : armature.Has( to ) ? model.Bones.GetBone( armature.Roles[to] ) : null;
		return a is null || b is null ? Vector3.Zero : b.LocalTransform.Position - a.LocalTransform.Position;
	}

	// The citizen joint after this one down its limb ("" past the end)
	static string NextRole( string role )
	{
		switch ( role )
		{
			case "arm_upper_L": return "arm_lower_L";
			case "arm_lower_L": return "hand_L";
			case "arm_upper_R": return "arm_lower_R";
			case "arm_lower_R": return "hand_R";
			case "leg_upper_L": return "leg_lower_L";
			case "leg_lower_L": return "ankle_L";
			case "leg_upper_R": return "leg_lower_R";
			case "leg_lower_R": return "ankle_R";
		}
		return "";
	}

	// The citizen's pose now onto the model's followed bones (world rotation = the citizen bone's turn from its bind,
	// applied to the model's bind lined up with it), every other bone carried by its parent at its bind offset
	void Pose()
	{
		if ( _parents is null || Source.SceneModel is null ) return;
		var root = GameObject.WorldTransform;
		var sourceModel = Source.SceneModel;
		var count = _parents.Length;
		for ( int i = 0; i < count; i++ )
		{
			var parent = _parents[i];
			var parentPosition = parent >= 0 ? _worldPosition[parent] : root.Position;
			var parentRotation = parent >= 0 ? _worldRotation[parent] : root.Rotation;

			var follow = _follows[i];
			if ( follow >= 0 )
			{
				var now = sourceModel.GetBoneWorldTransform( follow ).Rotation;
				_worldRotation[i] = now * _followBind[i].Inverse * _align[i] * _bindRotation[i];
			}
			else _worldRotation[i] = parentRotation * _bindLocalRotation[i];

			if ( i == _pelvis && _sourcePelvis >= 0 )
			{
				// The pelvis goes where the citizen's does, its height scaled to the model's legs
				var local = root.PointToLocal( sourceModel.GetBoneWorldTransform( _sourcePelvis ).Position );
				_worldPosition[i] = root.PointToWorld( new Vector3( local.x, local.y, local.z * _pelvisScale ) );
			}
			else _worldPosition[i] = parentPosition + parentRotation * _bindLocalPosition[i];

			var bone = _boneObjects[i];
			if ( bone is null ) continue;
			bone.LocalPosition = parentRotation.Inverse * (_worldPosition[i] - parentPosition);
			bone.LocalRotation = parentRotation.Inverse * _worldRotation[i];
		}

		Plant( root, sourceModel );
		Carry( 0, "hold_R", sourceModel );
		Carry( 1, "hold_L", sourceModel );
	}

	// The model's bone playing the citizen's <paramref name="ankle"/>, and the citizen's own, with their bind heights
	void PlanAnkle( int side, string ankle, Model model, Model source )
	{
		if ( !Armature.Has( ankle ) ) return;
		var target = model.Bones.GetBone( Armature.Roles[ankle] );
		var follow = source.Bones.GetBone( ankle );
		if ( target is null || follow is null ) return;
		_modelAnkle[side] = target.Index;
		_citizenAnkle[side] = follow.Index;
		_modelAnkleBind[side] = target.LocalTransform.Position.z;
		_citizenAnkleBind[side] = follow.LocalTransform.Position.z;
	}

	// The pelvis's height is only the citizen's scaled, and legs differ in length and bind pose (the citizen stands
	// taller in its idle than in its bind), so the feet floated 5 to 6" (bot_demo, HL2's humans, the hazmat,
	// 2026-11-28). The whole body moves up or down until its lower ankle is as far above its bind height as the
	// citizen's lower ankle is above its own: planted when the citizen's is, as high as the citizen's in a jump.
	void Plant( Transform root, SceneModel sourceModel )
	{
		var modelLift = float.MaxValue;
		var citizenLift = float.MaxValue;
		for ( int side = 0; side < 2; side++ )
		{
			if ( _modelAnkle[side] < 0 ) continue;
			modelLift = Math.Min( modelLift, root.PointToLocal( _worldPosition[_modelAnkle[side]] ).z - _modelAnkleBind[side] );
			citizenLift = Math.Min( citizenLift, root.PointToLocal( sourceModel.GetBoneWorldTransform( _citizenAnkle[side] ).Position ).z - _citizenAnkleBind[side] );
		}
		var lift = modelLift == float.MaxValue ? 0f : citizenLift - modelLift;
		_lift = root.Rotation * new Vector3( 0f, 0f, lift );
		for ( int i = 0; i < _parents.Length; i++ )
		{
			var bone = _boneObjects[i];
			if ( _parents[i] < 0 && bone is not null ) bone.LocalPosition = bone.LocalPosition + new Vector3( 0f, 0f, lift );
		}
	}

	// The model's bone playing the citizen's <paramref name="hand"/>, and the citizen's own
	void PlanHand( int side, string hand, Model model, Model source )
	{
		if ( !Armature.Has( hand ) ) return;
		var target = model.Bones.GetBone( Armature.Roles[hand] );
		var follow = source.Bones.GetBone( hand );
		if ( target is null || follow is null ) return;
		_modelHand[side] = target.Index;
		_citizenHand[side] = follow.Index;
	}

	// The game parents a held weapon's world model to the hidden citizen's hold bone, so it stays in the citizen's
	// hand while the model's own hand, on its own arm lengths, is inches away (worst with the arm raised, as in a
	// melee idle). Each object on that bone moves by the hand's offset, from the place the game gave it. The model's
	// hand turns with the citizen's, so the weapon keeps the game's turn. Set from scratch each frame.
	void Carry( int side, string hold, SceneModel sourceModel )
	{
		var hand = _modelHand[side];
		if ( hand < 0 ) return;
		var bone = Source.GetBoneObject( hold );
		if ( bone is null || !bone.IsValid() ) return;
		// The hand as drawn this frame (with Customize's proportions, which pose the model after the retarget), else
		// where the retarget put it
		var drawn = Renderer.SceneModel;
		var handAt = drawn is not null && hand < Renderer.Model.BoneCount ? drawn.GetBoneWorldTransform( hand ).Position : _worldPosition[hand] + _lift;
		var shift = handAt - sourceModel.GetBoneWorldTransform( _citizenHand[side] ).Position;
		var at = bone.WorldTransform;
		var children = bone.Children;
		for ( int i = 0; i < children.Count; i++ )
		{
			var child = children[i];
			if ( child is null || !child.IsValid() || (child.Flags & GameObjectFlags.Bone) == GameObjectFlags.Bone ) continue;
			var index = _carried.IndexOf( child );
			if ( index < 0 )
			{
				// Dropped or destroyed ones go first
				for ( int j = _carried.Count - 1; j >= 0; j-- )
				{
					if ( _carried[j] is not null && _carried[j].IsValid() ) continue;
					_carried.RemoveAt( j );
					_carriedHome.RemoveAt( j );
				}
				_carried.Add( child );
				_carriedHome.Add( child.LocalPosition );
				index = _carried.Count - 1;
			}
			child.LocalPosition = at.PointToLocal( at.PointToWorld( _carriedHome[index] ) + shift );
		}
	}

	// Everything carried back where the game put it
	void PutDown()
	{
		if ( _carried is null ) return;
		for ( int i = 0; i < _carried.Count; i++ )
		{
			var carried = _carried[i];
			if ( carried is not null && carried.IsValid() ) carried.LocalPosition = _carriedHome[i];
		}
		_carried.Clear();
		_carriedHome.Clear();
	}
}
