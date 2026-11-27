/// <summary>
/// Holds your character in a preset pose while the Dresser is open: the animation graph steps aside and the pose's own
/// still sequence plays (the T-pose also raises the upper arms level with bone overrides, which their forearms and hands
/// follow). The weapon in your hands is put away meanwhile (its world model's object switched off: the model, its glow
/// and all). Releasing puts the graph, the bones and the weapon back.
/// </summary>
public sealed class PicassoPoser
{
	// How often, in frames, it looks again for a weapon to put away (one drawn after the pose began)
	const int WeaponCheckFrames = 30;

	SkinnedModelRenderer _body;
	string _shown = "";
	bool _holding;
	int _sinceWeaponCheck;
	List<GameObject> _hidden = new List<GameObject>();

	public bool Holding => _holding;

	/// <summary>Holds <paramref name="body"/> in <paramref name="pose"/>, every frame while the Dresser is open.</summary>
	public void Hold( SkinnedModelRenderer body, PicassoPose pose )
	{
		if ( _holding && _body != body ) Release();
		_body = body;

		if ( !_holding )
		{
			_holding = true;
			_shown = "";
			_sinceWeaponCheck = WeaponCheckFrames;
		}

		if ( _body.UseAnimGraph ) _body.UseAnimGraph = false;
		if ( _shown != pose.Name )
		{
			_shown = pose.Name;
			_body.Sequence.Name = pose.Sequence;
			_body.Sequence.Looping = true;
			_body.SceneModel.ClearBoneOverrides();
			if ( pose.ArmsLevel ) LevelArms();
		}

		if ( ++_sinceWeaponCheck >= WeaponCheckFrames )
		{
			_sinceWeaponCheck = 0;
			PutWeaponsAway();
		}
	}

	/// <summary>Lets go: the animation graph, the bones and the weapon as they were.</summary>
	public void Release()
	{
		if ( !_holding ) return;
		_holding = false;
		_shown = "";

		if ( _body is not null && _body.IsValid() )
		{
			_body.SceneModel.ClearBoneOverrides();
			_body.UseAnimGraph = true;
		}

		foreach ( var weapon in _hidden )
			if ( weapon is not null && weapon.IsValid() ) weapon.Enabled = true;
		_hidden.Clear();
	}

	// The upper arms turned from the bind pose (an A-pose) to point straight out to the sides; the rest of each arm
	// follows its upper arm
	void LevelArms()
	{
		var model = _body.Model;
		Level( model, "arm_upper_L", "arm_lower_L" );
		Level( model, "arm_upper_R", "arm_lower_R" );
	}

	void Level( Model model, string upperName, string lowerName )
	{
		var upper = model.Bones.GetBone( upperName );
		var lower = model.Bones.GetBone( lowerName );
		if ( upper is null || lower is null ) return;

		var from = upper.LocalTransform;
		var along = (lower.LocalTransform.Position - from.Position).Normal;
		var level = new Vector3( 0f, along.y >= 0f ? 1f : -1f, 0f );
		var axis = Vector3.Cross( along, level );
		if ( axis.Length < 0.0001f ) return;

		var degrees = MathF.Acos( Math.Clamp( Vector3.Dot( along, level ), -1f, 1f ) ) * 180f / MathF.PI;
		var turn = Rotation.FromAxis( axis.Normal, degrees );
		_body.SceneModel.SetBoneOverride( upper.Index, new Transform( from.Position, turn * from.Rotation ) );
	}

	// Switches off the world model of any weapon held: its object (or the "_wm" object holding it), not seen in first
	// person anyway
	void PutWeaponsAway()
	{
		foreach ( var renderer in _body.GameObject.Root.GetComponentsInChildren<ModelRenderer>( false ) )
		{
			var path = renderer.Model?.ResourcePath ?? "";
			if ( !path.Contains( "weapons/" ) || renderer.GameObject.Tags.Has( "viewmodel" ) ) continue;

			var holder = renderer.GameObject.Parent;
			var weapon = holder is not null && holder.Name.EndsWith( "_wm" ) ? holder : renderer.GameObject;
			if ( !weapon.Enabled ) continue;

			weapon.Enabled = false;
			_hidden.Add( weapon );
		}
	}
}
