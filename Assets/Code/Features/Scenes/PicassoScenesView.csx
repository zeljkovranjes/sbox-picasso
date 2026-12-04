/// <summary>
/// What every machine shows of each Picasso object, from its synced state only (the host spawns and moves; this
/// dresses): a prop's tint and material, or its skin (the weapon skin language, finishes, motions such as Cycle) and
/// the skin's script and worn effects (the effects runtime), cosmetics standing on it; a character's look, cosmetics,
/// paint and effects (the network's stand-in path, as another player's), the weapon in its hand with its skin, and its
/// emote, pose or animation; a paint stroke's or sticker's decals. Work happens only when an object's
/// <see cref="PicassoSceneObject.Revision"/> or texts change; a frame otherwise compares and steps players and skins.
/// Everything made here is local (never networked or saved) and is taken away with the object.
/// </summary>
public sealed class PicassoScenesView
{
	PicassoScenesSystem _system;
	List<PicassoScenesShown> _shown = new List<PicassoScenesShown>();
	Dictionary<string, PicassoScenesShown> _byKey = new Dictionary<string, PicassoScenesShown>();
	PicassoItemSkinSource _source = new PicassoItemSkinSource();
	List<DecalDefinition> _dab;
	int _seen = -1;

	public PicassoScenesView( PicassoScenesSystem system )
	{
		_system = system;
	}

	Scene Scene => _system.Scene;

	public static Color ColourOf( string hex, Color fallback )
	{
		if ( !PicassoSceneRules.SafeColour( hex ) ) return fallback;
		var parsed = Color.Parse( hex );
		return parsed.HasValue ? parsed.Value : fallback;
	}

	/// <summary>A material by path, only when it is a safe path to a material installed here.</summary>
	public static Material MaterialOf( string path )
	{
		if ( !PicassoSceneRules.SafePath( path, ".vmat" ) || !FileSystem.Mounted.FileExists( path + "_c" ) ) return null;
		return Material.Load( path );
	}

	public void Tick()
	{
		if ( _system.Changes != _seen )
		{
			_seen = _system.Changes;
			Match();
		}
		var delta = Time.Delta;
		for ( int i = _shown.Count - 1; i >= 0; i-- )
		{
			var s = _shown[i];
			if ( s.Object is null || !s.Object.IsValid() )
			{
				Drop( s );
				_shown.RemoveAt( i );
				_byKey.Remove( s.Key );
				continue;
			}
			if ( s.Object.Revision != s.Revision || (s.Object.PaintCode ?? "") != s.PaintShown || s.Object.Look != s.LookShown || s.Object.Animation != s.AnimationShown || s.Object.AnimStart != s.AnimStartShown || s.Object.Dabs != s.DabsShown ) Show( s );
			Step( s, delta );
		}
	}

	void Match()
	{
		var objects = _system.Objects;
		for ( int i = 0; i < objects.Count; i++ )
		{
			var o = objects[i];
			if ( !o.IsValid() || _byKey.ContainsKey( o.Key ) ) continue;
			var s = new PicassoScenesShown();
			s.Key = o.Key;
			s.Object = o;
			_shown.Add( s );
			_byKey[s.Key] = s;
		}
	}

	/// <summary>What this machine shows of object <paramref name="key"/> (the editor's live edits go through it), or null.</summary>
	public PicassoScenesShown Of( string key ) => key is not null && _byKey.ContainsKey( key ) ? _byKey[key] : null;

	/// <summary>Shows <paramref name="skin"/> on the object in place of its own while it is typed ("" ends it).</summary>
	public void Preview( string key, string skin )
	{
		var s = Of( key );
		if ( s is null ) return;
		s.Preview = skin ?? "";
		s.Revision = -1;
	}

	void Show( PicassoScenesShown s )
	{
		var o = s.Object;
		var go = o.GameObject;
		s.Revision = o.Revision;
		var item = o.Item();
		s.Item = item;
		var character = PicassoSceneRules.IsCharacter( item.Kind ) || item.Kind == PicassoSceneRules.Entity;
		if ( s.Renderers.Count == 0 ) Collect( s, go );

		// A prop wears its skin (or its tint and material); a character's skin dresses its weapon
		var skin = s.Preview != "" ? s.Preview : item.Skin;
		var ownSkin = item.Weapon == "" && !PicassoSceneRules.IsCharacter( item.Kind ) ? skin : "";
		for ( int i = 0; i < s.Renderers.Count; i++ )
		{
			var r = s.Renderers[i];
			if ( !r.IsValid() ) continue;
			r.Tint = ownSkin == "" ? ColourOf( item.Tint, s.Tints[i] ) : s.Tints[i];
			// Only touched when there is one to show or one to take off (a look's own material targets stay)
			var material = ownSkin == "" ? (item.Finish != "" ? PicassoFinishMaterials.Get( item.Finish ) : MaterialOf( item.Material )) : null;
			if ( material is not null || r.MaterialOverride != s.Materials[i] ) r.MaterialOverride = material ?? s.Materials[i];
		}
		if ( ownSkin != (s.SkinShown ?? "") )
		{
			if ( s.Skin is not null ) s.Skin.Clear();
			s.SkinShown = ownSkin;
			s.SkinLook = null;
			var weapons = Scene.GetSystem<PicassoWeaponSystem>();
			if ( ownSkin != "" && weapons is not null )
			{
				if ( s.Skin is null ) s.Skin = weapons.NewDresser();
				s.Skin.Rigid = true;
				s.SkinLook = weapons.LookFor( ownSkin );
			}
		}

		if ( character )
		{
			s.Body = go.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
			// Its body didn't load on this machine (a package or a game missing here): the citizen stands in, so its look
			// and effects never float in the air with no one under them
			if ( s.Body is not null && s.Body.IsValid() && (s.Body.Model is null || s.Body.Model.IsError) ) s.Body.Model = Model.Load( PicassoSceneCatalog.Citizen );
			if ( o.Look != s.LookShown ) Dress( s, o.Look );
			Hold( s, item.Weapon, item.Weapon != "" ? skin : "" );
			if ( o.Animation != s.AnimationShown || o.AnimStart != s.AnimStartShown ) Animate( s, o.Animation );
			Aim( s, item.Weapon, o.Animation ?? "" );
		}
		if ( o.Dabs != s.DabsShown ) Stamp( s, item );

		// Worn effects and the skin's script run on the object (the effects runtime's remote budget)
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		var script = ownSkin == "" ? "" : _source.ScriptOf( ownSkin );
		var fx = (o.Effects ?? "") + "\n" + script;
		if ( effects is not null && fx != s.FxShown )
		{
			s.FxShown = fx;
			effects.ShowOnObject( "scene-" + s.Key, go, o.Effects ?? "", script );
			// The script knows the thing it runs on (Thing.Speed, Thing.Active, its own actions) and whose it is
			effects.ObjectThing( "scene-" + s.Key, go, o.Spawner ?? "" );
		}
		// Its own effects (a thruster's flame): recoloured, off or replaced (WeaponRuntime's entity effects); "" as made
		if ( effects is not null && item.OwnFx != s.OwnFxShown )
		{
			s.OwnFxShown = item.OwnFx;
			effects.ShowEntityFx( go, "scene-" + s.Key, item.OwnFx, o.Spawner ?? "" );
		}

		// Paint on the prop's own surface (Paint's raster strokes), on its first renderer
		var painter = Scene.GetSystem<PicassoBodyPaintSystem>();
		if ( painter is not null && (o.PaintCode ?? "") != s.PaintShown && s.Renderers.Count > 0 && s.Renderers[0].IsValid() )
		{
			s.PaintShown = o.PaintCode ?? "";
			if ( s.PaintShown == "" ) painter.ForgetObjectPaint( s.Renderers[0] );
			else painter.ShowObjectPaint( s.Renderers[0], s.PaintShown );
		}

		if ( (o.Cosmetics ?? "") != s.CosmeticsShown )
		{
			s.CosmeticsShown = o.Cosmetics ?? "";
			s.Cosmetics = ReadCosmetics( s.CosmeticsShown );
			var dresser = Scene.GetSystem<PicassoDresserSystem>();
			if ( dresser is not null ) dresser.ShowOnObject( "scene-" + s.Key, go, s.Cosmetics );
		}
	}

	/// <summary>An object's event the host relayed (use, touch): handed to its script on this machine.</summary>
	public void Heard( Connection from, string key, string kind, string who )
	{
		if ( from is not null && !from.IsHost ) return;
		if ( kind != "use" && kind != "touch" && kind != "shot" ) return;
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null || Of( key ) is null ) return;
		effects.ObjectEvent( "scene-" + key, kind, PicassoSceneRules.CleanName( who ) );
	}

	/// <summary>The cosmetics standing on object <paramref name="key"/> as shown here (the editor moves them in place).</summary>
	public List<PicassoCosmetic> CosmeticsOf( string key )
	{
		var s = Of( key );
		return s is null ? null : s.Cosmetics;
	}

	/// <summary>Shows a changed cosmetics list on object <paramref name="key"/> at once (before the host's answer).</summary>
	public void ShowCosmetics( string key, List<PicassoCosmetic> list )
	{
		var s = Of( key );
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		if ( s is null || dresser is null ) return;
		s.Cosmetics = list;
		dresser.ShowOnObject( "scene-" + s.Key, s.Object.GameObject, list );
	}

	static List<PicassoCosmetic> ReadCosmetics( string text )
	{
		if ( text == "" ) return new List<PicassoCosmetic>();
		List<PicassoCosmetic> list = null;
		try
		{
			list = Json.Deserialize<List<PicassoCosmetic>>( text );
		}
		catch ( Exception )
		{
			list = null;
		}
		return list ?? new List<PicassoCosmetic>();
	}

	// The renderers it tints (the object's own, before anything of ours stands under it) and what they had
	void Collect( PicassoScenesShown s, GameObject go )
	{
		foreach ( var r in go.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( r.GameObject.NetworkMode == NetworkMode.Never && r.GameObject != go ) continue;
			s.Renderers.Add( r );
			s.Tints.Add( r.Tint );
			s.Materials.Add( r.MaterialOverride );
		}
	}

	// Every frame: skins (they work only on a change), the pose or animation
	void Step( PicassoScenesShown s, float delta )
	{
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		if ( s.Skin is not null && s.SkinLook is not null && s.Renderers.Count > 0 && s.Renderers[0].IsValid() && weapons is not null )
			s.Skin.Show( s.Renderers[0], s.SkinLook, s.SkinShown, weapons.FinishesVersion );
		if ( s.WeaponSkin is not null && s.WeaponRenderer is not null && s.WeaponRenderer.IsValid() && weapons is not null )
			s.WeaponSkin.Show( s.WeaponRenderer, weapons.LookFor( s.Preview != "" ? s.Preview : s.Item.Skin ), s.Preview != "" ? s.Preview : s.Item.Skin, weapons.FinishesVersion );
		// A weapon still waiting for its hand's bone object
		if ( s.Item is not null && s.Item.Weapon != "" && (s.WeaponRenderer is null || !s.WeaponRenderer.IsValid()) && s.Body is not null && s.Body.IsValid() )
			Hold( s, s.Item.Weapon, s.Preview != "" ? s.Preview : s.Item.Skin );
		if ( s.Pose is not null && s.Pose.Active ) s.Pose.Update( delta );
		if ( s.Animation is not null && s.Animation.Active ) s.Animation.Update( delta );
		if ( s.AimPlayer is not null && s.AimPlayer.Active ) s.AimPlayer.Update( delta );
		// Its head kept as its look asks (whatever else sets the body's groups)
		if ( s.HeadWant != 0UL && s.Body is not null && s.Body.IsValid() )
		{
			var groups = (s.Body.BodyGroups & ~s.HeadAll) | s.HeadWant;
			if ( groups != s.Body.BodyGroups ) s.Body.BodyGroups = groups;
		}
		// Someone is editing it: a game NPC's animation holds still with its AI (off on the host), on every machine
		HoldStill( s, s.Object is not null && s.Object.IsValid() && s.Object.LockedBy != "" && s.Item is not null && s.Item.Kind == PicassoSceneRules.Entity );
	}

	// Holds (or lets go) the thing's animated bodies, keeping each one's own playback rate to give back
	void HoldStill( PicassoScenesShown s, bool held )
	{
		if ( held == s.Held ) return;
		s.Held = held;
		if ( held )
		{
			s.HeldBodies.Clear();
			s.HeldRates.Clear();
			if ( s.Object is null || !s.Object.IsValid() ) return;
			foreach ( var body in s.Object.GameObject.Components.GetAll<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
			{
				s.HeldBodies.Add( body );
				s.HeldRates.Add( body.PlaybackRate );
				body.PlaybackRate = 0f;
			}
			return;
		}
		for ( int i = 0; i < s.HeldBodies.Count; i++ )
			if ( s.HeldBodies[i].IsValid() ) s.HeldBodies[i].PlaybackRate = s.HeldRates[i];
		s.HeldBodies.Clear();
		s.HeldRates.Clear();
	}

	// A character's look: the network's sections on its body, as another player's would show
	void Dress( PicassoScenesShown s, string look )
	{
		s.LookShown = look ?? "";
		var appearance = Scene.GetSystem<PicassoAppearanceSystem>();
		if ( appearance is null ) return;
		if ( s.LookShown == "" || s.Body is null || !s.Body.IsValid() )
		{
			if ( s.StandIn != "" ) appearance.DropStandIn( s.StandIn );
			s.StandIn = "";
			return;
		}
		s.StandIn = "scene-" + s.Key;
		var peer = appearance.StandIn( s.StandIn, s.Body, null );
		var f = PicassoSceneText.Fields( s.LookShown );
		Head( s, PicassoSceneText.Get( f, "head" ) );
		peer.Incoming[PicassoAppearanceSystem.LookSection] = PicassoSceneText.Get( f, "look" );
		peer.Incoming[PicassoAppearanceSystem.CosmeticsSection] = PicassoSceneText.Get( f, "cos" );
		peer.Incoming[PicassoAppearanceSystem.PaintSection] = PicassoSceneText.Get( f, "paint" );
		peer.Incoming[PicassoAppearanceSystem.EffectsSection] = PicassoSceneText.Get( f, "fx" );
	}

	// A body whose animation doesn't pose its arms for the weapon (every model but the game's own citizen and human, which
	// the citizen's graph and its hold types pose) aims with Poses' aim pose, held over its animgraph; not while it plays
	// an animation of its own
	void Aim( PicassoScenesShown s, string weapon, string animation )
	{
		var body = s.Body;
		var own = body is null || !body.IsValid() || body.Model is null || PicassoSceneCatalog.IndexOf( PicassoSceneCatalog.Bodies(), body.Model.ResourcePath ?? "" ) >= 0;
		var want = weapon != "" && animation == "" && !own ? PicassoSceneCatalog.AimOf( weapon ) : "";
		if ( want == s.AimShown ) return;
		s.AimShown = want;
		if ( s.AimPlayer is not null && s.AimPlayer.Active ) s.AimPlayer.Release();
		if ( want == "" ) return;
		var poses = Scene.GetSystem<PicassoPoseSystem>();
		var pose = poses is null ? null : poses.AimPose( body.Model, want );
		if ( pose is null ) return;
		if ( s.AimPlayer is null ) s.AimPlayer = new PicassoPosePlayer();
		s.AimPlayer.HoldOver( body, poses.RigOf( body.Model ), pose );
	}

	bool _gripRead;
	Transform _grip = Transform.Zero;
	Dictionary<string, Transform> _grips = new Dictionary<string, Transform>();

	/// <summary>The choice <paramref name="body"/>'s Head body group shows ("" for none, or a model without one).</summary>
	public static string HeadOf( SkinnedModelRenderer body )
	{
		if ( body is null || !body.IsValid() || body.Model is null ) return "";
		foreach ( var group in body.Model.BodyParts )
		{
			if ( (group.Name ?? "").ToLowerInvariant() != "head" ) continue;
			foreach ( var choice in group.Choices )
				if ( choice.Mask != 0UL && (body.BodyGroups & choice.Mask) == choice.Mask ) return choice.Name ?? "";
		}
		return "";
	}

	// The head a look asks for, by its choice's name on this body's Head group (none, or one this model hasn't: as it is)
	void Head( PicassoScenesShown s, string head )
	{
		s.HeadAll = 0UL;
		s.HeadWant = 0UL;
		if ( head == "" || s.Body is null || s.Body.Model is null ) return;
		foreach ( var group in s.Body.Model.BodyParts )
		{
			if ( (group.Name ?? "").ToLowerInvariant() != "head" ) continue;
			foreach ( var choice in group.Choices )
			{
				s.HeadAll |= choice.Mask;
				if ( (choice.Name ?? "") == head ) s.HeadWant = choice.Mask;
			}
		}
		if ( s.HeadWant == 0UL ) s.HeadAll = 0UL;
	}

	/// <summary>The right hand's bone on <paramref name="body"/>'s model, by its role (the pose system's armature), "" for none.</summary>
	string HandBoneOf( SkinnedModelRenderer body )
	{
		var poses = Scene.GetSystem<PicassoPoseSystem>();
		var rig = poses is null || body.Model is null ? null : poses.RigOf( body.Model );
		var name = rig is null || rig.BoneForRole is null ? "" : rig.BoneForRole( "hand_R" ) ?? "";
		if ( name != "" ) return name;
		if ( body.Model is null ) return "";
		string[] names = new string[] { "hand_R", "hand_r", "RightHand", "ValveBiped.Bip01_R_Hand", "bip01_r_hand", "mixamorig:RightHand" };
		for ( int i = 0; i < names.Length; i++ )
			if ( body.Model.Bones.HasBone( names[i] ) ) return names[i];
		return "";
	}

	/// <summary>The citizen's hold_R as it sits on its hand_R (bind pose): where a weapon goes on a hand that has no working hold bone.</summary>
	public Transform CitizenGrip()
	{
		if ( _gripRead ) return _grip;
		_gripRead = true;
		var citizen = Model.Load( PicassoSceneCatalog.Citizen );
		if ( citizen is null || citizen.IsError ) return _grip;
		// Bone.LocalTransform is relative to the root bone (model space), so the grip is hold_R as hand_R sees it
		var hold = citizen.Bones.GetBone( "hold_R" );
		var hand = citizen.Bones.GetBone( "hand_R" );
		if ( hold is null || hand is null ) return _grip;
		var rel = hand.LocalTransform.ToLocal( hold.LocalTransform );
		_grip = new Transform( rel.Position, rel.Rotation );
		return _grip;
	}

	/// <summary>
	/// The citizen's grip on <paramref name="model"/>'s hand bone <paramref name="handBone"/>: turned by how that hand
	/// faces against the citizen's hand_R in their bind poses, so the weapon lies in the palm pointing where the
	/// citizen's does, whichever way the model's bone axes run. Read once per model.
	/// </summary>
	public Transform GripOn( Model model, string handBone )
	{
		var grip = CitizenGrip();
		if ( model is null || handBone == "" ) return grip;
		var key = (model.ResourcePath ?? "") + "|" + handBone;
		if ( _grips.ContainsKey( key ) ) return _grips[key];
		var citizen = Model.Load( PicassoSceneCatalog.Citizen );
		var theirs = citizen is null || citizen.IsError ? null : citizen.Bones.GetBone( "hand_R" );
		var ours = model.Bones.GetBone( handBone );
		var on = grip;
		if ( theirs is not null && ours is not null )
		{
			var turn = ours.LocalTransform.Rotation.Inverse * theirs.LocalTransform.Rotation;
			on = new Transform( turn * grip.Position, turn * grip.Rotation );
		}
		_grips[key] = on;
		return on;
	}

	// The weapon in a character's hand: its world model merged onto the hand's bones, the citizen holding it so
	void Hold( PicassoScenesShown s, string path, string skin )
	{
		var body = s.Body;
		var shown = s.WeaponRenderer is not null && s.WeaponRenderer.IsValid() && s.WeaponRenderer.Model is not null ? s.WeaponRenderer.Model.ResourcePath ?? "" : "";
		if ( shown != path )
		{
			if ( s.WeaponSkin is not null ) s.WeaponSkin.Clear();
			if ( s.Weapon is not null && s.Weapon.IsValid() ) s.Weapon.Destroy();
			s.Weapon = null;
			s.WeaponRenderer = null;
			s.WeaponOn = "";
			if ( path == "" ) s.WeaponTries = 0;
			if ( path != "" && PicassoSceneCatalog.IsWeapon( path ) && body is not null && body.IsValid() )
			{
				// In the hand as Sandbox holds a weapon: on the body's hold bone, at its origin. A body without bone objects
				// gets them, and the weapon waits two frames for them to be posed (Step tries again). Player models ported
				// from elsewhere often have a hold bone their animation never moves (6 to 14 in from the hand, the weapon
				// floated or sat on the head): there, and on models without one, it goes on the hand bone (found by role:
				// hand_R, RightHand, ValveBiped's …) with the citizen's grip, hold_R as it sits on hand_R
				if ( !body.CreateBoneObjects ) body.CreateBoneObjects = true;
				var handBone = HandBoneOf( body );
				var hold = body.GetBoneObject( "hold_r" );
				var palm = handBone == "" ? null : body.GetBoneObject( handBone );
				if ( (hold is null || palm is null || s.WeaponTries < 2) && s.WeaponTries < 4 )
				{
					s.WeaponTries++;
					return;
				}
				GameObject hand = null;
				var on = "body";
				// The game's own bodies hold on hold_R, which their graph moves with the hold type (it sits 6 to 8 in out
				// from the wrist, and wanders 3 in or more with the pose). Any other model holds on its hand with the
				// citizen's grip: a port's hold bone is wherever its maker left it
				var grip = GripOn( body.Model, handBone );
				var gameBody = body.Model is not null && PicassoSceneCatalog.IndexOf( PicassoSceneCatalog.Bodies(), body.Model.ResourcePath ?? "" ) >= 0;
				if ( hold is not null && (palm is null || gameBody) )
				{
					hand = hold;
					on = "hold";
				}
				else if ( palm is not null )
				{
					hand = palm;
					on = "hand";
				}
				var held = new GameObject( hand is not null ? hand : body.GameObject, true, "Picasso weapon" );
				held.NetworkMode = NetworkMode.Never;
				held.Flags = held.Flags | GameObjectFlags.NotSaved;
				held.LocalPosition = on == "hand" ? grip.Position : Vector3.Zero;
				held.LocalRotation = on == "hand" ? grip.Rotation : Rotation.Identity;
				var r = held.Components.Create<SkinnedModelRenderer>();
				r.Model = Model.Load( path );
				if ( hand is null )
				{
					r.BoneMergeTarget = body;
					on = "body";
				}
				s.WeaponOn = on;
				s.Weapon = held;
				s.WeaponRenderer = r;
			}
			if ( body is not null && body.IsValid() ) body.Set( "holdtype", PicassoSceneCatalog.HoldTypeOf( path ) );
		}
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		if ( skin != "" && s.WeaponRenderer is not null && weapons is not null )
		{
			if ( s.WeaponSkin is null ) s.WeaponSkin = weapons.NewDresser();
			s.WeaponSkin.Rigid = true;
		}
		else if ( s.WeaponSkin is not null )
		{
			s.WeaponSkin.Clear();
			s.WeaponSkin = null;
		}
	}

	// An emote from the catalog, a held pose, or an animation's code; "" gives the body back to its own animation
	void Animate( PicassoScenesShown s, string text )
	{
		s.AnimationShown = text ?? "";
		s.AnimStartShown = s.Object is not null ? s.Object.AnimStart : 0;
		if ( s.Pose is not null && s.Pose.Active ) s.Pose.Release();
		if ( s.Animation is not null && s.Animation.Active ) s.Animation.Release();
		var body = s.Body;
		if ( s.AnimationShown == "" || body is null || !body.IsValid() || body.Model is null ) return;
		var poses = Scene.GetSystem<PicassoPoseSystem>();
		if ( s.AnimationShown.StartsWith( "emote:" ) || s.AnimationShown.StartsWith( "pose:" ) )
		{
			if ( poses is null ) return;
			if ( s.Pose is null ) s.Pose = new PicassoPosePlayer();
			var rig = poses.RigOf( body.Model );
			if ( s.AnimationShown.StartsWith( "emote:" ) )
			{
				var emote = poses.Catalog.Find( s.AnimationShown.Substring( 6 ) );
				if ( emote is not null ) s.Pose.PlayEmote( body, rig, emote, poses.TrackOf( emote.Track ), -1f );
				return;
			}
			var pose = ReadPose( s.AnimationShown.Substring( 5 ) );
			if ( pose is not null ) s.Pose.HoldPose( body, rig, pose );
			return;
		}
		if ( s.Animation is null ) s.Animation = new PicassoAnimationPlayer();
		s.Animation.Play( body, s.AnimationShown );
		// On the shared beat: late joiners, a hotload and characters started together land on the same frame
		if ( s.AnimStartShown > 0 ) s.Animation.Jump( MathF.Max( 0f, (_system.HostMs - s.AnimStartShown) / 1000f ) );
	}

	static PicassoPoseFile ReadPose( string text )
	{
		PicassoPoseFile pose = null;
		try
		{
			pose = Json.Deserialize<PicassoPoseFile>( text );
		}
		catch ( Exception )
		{
			pose = null;
		}
		return pose;
	}

	// A stroke's dabs (or a sticker's) as decals riding the stroke's object
	void Stamp( PicassoScenesShown s, PicassoSceneItem item )
	{
		s.DabsShown = s.Object.Dabs ?? "";
		if ( s.Decals is not null && s.Decals.IsValid() ) s.Decals.Destroy();
		s.Decals = null;
		if ( s.DabsShown == "" ) return;
		List<DecalDefinition> definitions = null;
		var scale = 1f;
		if ( item.Kind == PicassoSceneRules.Sticker )
		{
			var tool = ToolDecalDefinition.Find( PicassoSceneCatalog.StickerPath( item.Decal ) );
			if ( tool is null || tool.Decal is null ) return;
			definitions = new List<DecalDefinition> { tool.Decal };
			scale = item.Size / 16f;
		}
		else definitions = Dab();
		var go = s.Object.GameObject;
		var root = new GameObject( go, true, "Picasso dabs" );
		root.NetworkMode = NetworkMode.Never;
		root.Flags = root.Flags | GameObjectFlags.NotSaved;
		s.Decals = root;
		var tint = ColourOf( item.Colour, Color.White );
		var dabs = s.DabsShown.Split( '|' );
		for ( int i = 0; i < dabs.Length; i++ )
		{
			var d = PicassoSceneText.Numbers( dabs[i], 1f, 6, 0f );
			var at = new Vector3( d[0], d[1], d[2] ) * 0.1f;
			var normal = new Vector3( d[3], d[4], d[5] ) * 0.001f;
			if ( normal.LengthSquared < 0.01f ) normal = Vector3.Up;
			normal = normal.Normal;
			var dab = new GameObject( root, true, "dab" );
			dab.NetworkMode = NetworkMode.Never;
			dab.LocalPosition = at + normal;
			dab.LocalRotation = Rotation.LookAt( -normal );
			var decal = dab.Components.Create<Decal>();
			decal.Decals = definitions;
			decal.LifeTime = 0f;
			decal.ColorTint = tint;
			if ( item.Kind == PicassoSceneRules.Sticker ) decal.Scale = scale;
			else decal.Size = new Vector2( item.Size, item.Size );
		}
	}

	/// <summary>The round dab every paint stroke stamps, drawn once (the editor's live stroke uses it too).</summary>
	public List<DecalDefinition> Dab()
	{
		if ( _dab is not null ) return _dab;
		var bitmap = new Bitmap( 64, 64 );
		bitmap.Clear( Color.Transparent );
		bitmap.SetAntialias( true );
		bitmap.SetFill( Color.White );
		bitmap.DrawCircle( new Vector2( 32f, 32f ), 30f );
		var definition = new DecalDefinition();
		definition.ColorTexture = bitmap.ToTexture( false );
		definition.Width = 1f;
		definition.Height = 1f;
		_dab = new List<DecalDefinition> { definition };
		return _dab;
	}

	void Drop( PicassoScenesShown s )
	{
		for ( int i = 0; i < s.Renderers.Count; i++ )
		{
			var r = s.Renderers[i];
			if ( !r.IsValid() ) continue;
			r.Tint = s.Tints[i];
			r.MaterialOverride = s.Materials[i];
		}
		if ( s.Skin is not null ) s.Skin.Clear();
		if ( s.WeaponSkin is not null ) s.WeaponSkin.Clear();
		if ( s.Weapon is not null && s.Weapon.IsValid() ) s.Weapon.Destroy();
		if ( s.Decals is not null && s.Decals.IsValid() ) s.Decals.Destroy();
		if ( s.Pose is not null && s.Pose.Active ) s.Pose.Release();
		if ( s.Animation is not null && s.Animation.Active ) s.Animation.Release();
		if ( s.AimPlayer is not null && s.AimPlayer.Active ) s.AimPlayer.Release();
		var appearance = Scene.GetSystem<PicassoAppearanceSystem>();
		if ( s.StandIn != "" && appearance is not null ) appearance.DropStandIn( s.StandIn );
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is not null ) effects.StopOnObject( "scene-" + s.Key );
		if ( effects is not null && s.OwnFxShown != "" ) effects.ForgetEntityFx( "scene-" + s.Key );
		HoldStill( s, false );
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		if ( dresser is not null ) dresser.ForgetObject( "scene-" + s.Key );
		var painter = Scene.GetSystem<PicassoBodyPaintSystem>();
		if ( painter is not null )
		{
			painter.StopPaintingObject( "scene-" + s.Key );
			if ( s.Renderers.Count > 0 && s.Renderers[0].IsValid() ) painter.ForgetObjectPaint( s.Renderers[0] );
		}
	}
}
