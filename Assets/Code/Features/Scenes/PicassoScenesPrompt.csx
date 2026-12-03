/// <summary>
/// "Modify with Picasso" in play: while the menu is closed, what you look at within reach (a prop or NPC spawned in the
/// game, a Picasso object) gets a small prompt; Shift with the menu key opens the Scenes editor on it at once
/// (<see cref="PicassoScenesSystem.OpenOn"/>). Looking at another player as the host (or a Sandbox admin) offers their
/// Picasso controls instead (limits, their scenes: the Server window's player page). Looked for ten times a second.
/// </summary>
public sealed class PicassoScenesPrompt
{
	const float Reach = 320f;
	const float LookSeconds = 0.1f;

	PicassoScenesSystem _system;
	PicassoScenesPromptPanel _panel;
	PicassoMenu _menu;
	float _menuLookedAt = -10f;
	float _lookedAt = -10f;
	GameObject _target;
	string _player = "";
	string _name = "";

	public PicassoScenesPrompt( PicassoScenesSystem system )
	{
		_system = system;
	}

	public void Tick()
	{
		var now = RealTime.Now;
		if ( now - _menuLookedAt > 1f )
		{
			_menuLookedAt = now;
			_menu = _system.Scene.GetAllComponents<PicassoMenu>().FirstOrDefault();
		}
		var open = _menu is not null && _menu.IsValid() && _menu.GameObject.Enabled && _menu.Enabled;
		var camera = _system.Scene.Camera;
		if ( open || camera is null || !camera.IsValid() )
		{
			_target = null;
			if ( _panel is not null && _panel.IsValid() ) _panel.Hide();
			return;
		}
		if ( now - _lookedAt >= LookSeconds )
		{
			_lookedAt = now;
			Look( camera );
		}
		if ( _target is null || !_target.IsValid() )
		{
			if ( _panel is not null && _panel.IsValid() ) _panel.Hide();
			return;
		}

		// Use on a Picasso object with code: its script's OnUse, everywhere
		var picasso = _player == "" ? _target.Components.Get<PicassoSceneObject>() : null;
		if ( picasso is not null && (picasso.Skin ?? "") != "" && Input.Pressed( "use" ) && (_target.WorldPosition - camera.WorldPosition).Length < 200f )
		{
			var net = _system.Net;
			if ( net is not null && _system.IsHost ) _system.Host.Act( net, Connection.Local, picasso.Key, "use" );
			else if ( net is not null ) net.Act( picasso.Key, "use" );
		}

		// The hint and its keys only while a tool is in hand (physgun, toolgun), never a gun; using things stays
		if ( !PicassoWorldHints.Allowed( _system.Scene ) )
		{
			if ( _panel is not null && _panel.IsValid() ) _panel.Hide();
			return;
		}

		var key = PicassoMenuKeyBinding.Label();
		var top = _target.WorldPosition + Vector3.Up * 8f;
		var renderer = _target.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		if ( renderer is not null ) top = renderer.Bounds.Center + Vector3.Up * (renderer.Bounds.Size.z * 0.5f);
		var screen = camera.PointToScreenPixels( top );
		var panel = Panel();
		panel.Show( screen, _name, _player != "" ? "Picasso controls" : "Modify with Picasso", "Shift + " + key );
		// A changed thing also offers Back to original (Shift + Backspace), with Undo in a toast
		var changed = picasso is not null && PicassoScenesSystem.IsChanged( picasso );
		panel.ShowSecond( changed ? "Back to original" : "", "Shift + Backspace" );
		if ( changed && Input.Keyboard.Down( "shift" ) && Input.Keyboard.Pressed( "backspace" ) )
		{
			var step = _system.Restore( picasso );
			if ( step is not null && panel.Panel is not null )
			{
				System.Action undo = () => { _system.Replay( step, true ); };
				PicassoToasts.Show( panel.Panel, "Back to original", "info", "Undo", undo );
			}
		}

		if ( !Input.Keyboard.Down( "shift" ) || !PicassoMenuKeyBinding.Pressed() ) return;
		if ( _player != "" )
		{
			var rules = _system.Scene.GetSystem<PicassoServerRulesSystem>();
			if ( rules is not null ) rules.OpenPlayerControls( _player );
		}
		else _system.OpenOn( _target.Id.ToString() );
		_target = null;
	}

	// What the crosshair is on: a networked prop or NPC, or (for the host) a player
	void Look( CameraComponent camera )
	{
		_target = null;
		_player = "";
		var from = camera.WorldPosition;
		// From the eyes, past your own body (a third-person camera sits behind it)
		GameObject mine = null;
		foreach ( var p in _system.Scene.GetAllComponents<PlayerController>() )
			if ( !p.IsProxy ) mine = p.GameObject.Root;
		var trace = mine is null
			? _system.Scene.Trace.Ray( from, from + camera.WorldRotation.Forward * Reach ).WithoutTags( "trigger" ).Run()
			: _system.Scene.Trace.Ray( from, from + camera.WorldRotation.Forward * Reach ).WithoutTags( "trigger" ).IgnoreGameObjectHierarchy( mine ).Run();
		if ( !trace.Hit || trace.GameObject is null ) return;
		var root = trace.GameObject.Root;
		if ( root is null || !root.IsValid() ) return;
		var player = root.Components.Get<PlayerController>( FindMode.EverythingInSelfAndDescendants );
		if ( player is not null )
		{
			var owner = root.Network.Owner;
			if ( owner is null || Connection.Local is null || owner.Id == Connection.Local.Id || !PicassoScenesHost.IsUnlimited( Connection.Local ) ) return;
			_target = root;
			_player = owner.SteamId.ToString();
			_name = owner.DisplayName ?? "";
			return;
		}
		if ( !root.Network.Active || _system.Refusal() != "" ) return;
		var picasso = root.Components.Get<PicassoSceneObject>();
		if ( picasso is null && root.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) is null ) return;
		_target = root;
		_name = picasso is not null ? PicassoScenesHost.NameOf( picasso ) : root.Name;
	}

	PicassoScenesPromptPanel Panel()
	{
		if ( _panel is not null && _panel.IsValid() ) return _panel;
		_panel = _system.Scene.GetAllComponents<PicassoScenesPromptPanel>().FirstOrDefault();
		if ( _panel is not null ) return _panel;
		var screen = new GameObject( true, "Picasso prompt" );
		screen.Flags = screen.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		screen.NetworkMode = NetworkMode.Never;
		var panel = screen.AddComponent<ScreenPanel>();
		panel.ZIndex = 150;
		_panel = screen.AddComponent<PicassoScenesPromptPanel>();
		return _panel;
	}
}
