/// <summary>
/// Turning another player's effect sounds down in play, without opening the menu: look at a player within reach whose
/// effects made a sound lately and a small chip over them says "Hold Alt for their sound"; hold Alt while looking at
/// any player and the chip opens on them, taking the mouse, with their volume and an on switch (off mutes them). The
/// player stays picked while Alt is held, so the mouse can move to the chip. The menu's settings list every player too
/// (<see cref="PicassoEffectsSoundSettings"/>). Only while you hold a tool (<see cref="PicassoWorldHints"/>), never a gun;
/// looked for ten times a second; hidden while the menu is open.
/// </summary>
public sealed class PicassoEffectsSoundChip
{
	/// <summary>The hint key, as the engine names it and as the chip says it.</summary>
	public const string HintKey = "alt";
	public const string HintWords = "Alt";
	const float Reach = 1000f;
	const float LookSeconds = 0.1f;

	PicassoEffectsSystem _system;
	PicassoEffectsSoundChipPanel _panel;
	PicassoMenu _menu;
	float _menuLookedAt = -10f;
	float _lookedAt = -10f;
	GameObject _target;
	string _who = "";
	string _name = "";
	bool _held;

	public PicassoEffectsSoundChip( PicassoEffectsSystem system )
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
		// Only while you hold a tool (physgun, toolgun), never a gun: no chips over people in a fight
		if ( open || camera is null || !camera.IsValid() || Connection.Local is null || !PicassoWorldHints.Allowed( _system.Scene ) )
		{
			Drop();
			return;
		}

		var held = Input.Keyboard.Down( HintKey );
		// Nobody heard lately and Alt up: nothing to offer, no looking
		if ( !held && now - _system.Sounds.LastHeardAt > PicassoFxSoundPlayer.HeardSeconds )
		{
			Drop();
			return;
		}
		// Held: the player picked when Alt went down stays picked (the mouse is on the chip, not aiming)
		if ( (!held || !_held || _target is null) && now - _lookedAt >= LookSeconds )
		{
			_lookedAt = now;
			Look( camera );
		}
		_held = held;
		if ( _target is null || !_target.IsValid() )
		{
			Hide();
			return;
		}
		// Not held: only a player whose effects were heard lately gets the hint
		var heardAt = _system.Sounds.HeardAt( _who );
		if ( !held && (heardAt < 0f || now - heardAt > PicassoFxSoundPlayer.HeardSeconds) )
		{
			Hide();
			return;
		}

		var at = _target.WorldPosition + Vector3.Up * 48f;
		var renderer = _target.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		if ( renderer is not null ) at = renderer.Bounds.Center;
		var screen = camera.PointToScreenPixels( at );
		var panel = Panel();
		panel.Show( screen, _name, _who, held );
		// What was changed is written once it settles (the menu, which usually writes it, is closed)
		if ( held ) PicassoUiMemory.Flush( false );
	}

	// The other player the crosshair is on, within reach
	void Look( CameraComponent camera )
	{
		_target = null;
		var from = camera.WorldPosition;
		GameObject mine = null;
		foreach ( var p in _system.Scene.GetAllComponents<PlayerController>() )
		{
			if ( !p.IsProxy ) mine = p.GameObject.Root;
		}
		var to = from + camera.WorldRotation.Forward * Reach;
		var trace = mine is null
			? _system.Scene.Trace.Ray( from, to ).WithoutTags( "trigger" ).Run()
			: _system.Scene.Trace.Ray( from, to ).WithoutTags( "trigger" ).IgnoreGameObjectHierarchy( mine ).Run();
		if ( !trace.Hit || trace.GameObject is null ) return;
		var root = trace.GameObject.Root;
		if ( root is null || !root.IsValid() ) return;
		if ( root.Components.Get<PlayerController>( FindMode.EverythingInSelfAndDescendants ) is null ) return;
		var owner = root.Network.Owner;
		if ( owner is null || owner.Id == Connection.Local.Id ) return;
		_target = root;
		_who = owner.SteamId.ToString();
		_name = owner.DisplayName ?? "";
	}

	void Hide()
	{
		if ( _panel is not null && _panel.IsValid() ) _panel.Hide();
	}

	void Drop()
	{
		_target = null;
		_held = false;
		Hide();
	}

	PicassoEffectsSoundChipPanel Panel()
	{
		if ( _panel is not null && _panel.IsValid() ) return _panel;
		_panel = _system.Scene.GetAllComponents<PicassoEffectsSoundChipPanel>().FirstOrDefault();
		if ( _panel is not null ) return _panel;
		var screen = new GameObject( true, "Picasso sound chip" );
		screen.Flags = screen.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		screen.NetworkMode = NetworkMode.Never;
		var panel = screen.AddComponent<ScreenPanel>();
		panel.ZIndex = 149;
		_panel = screen.AddComponent<PicassoEffectsSoundChipPanel>();
		return _panel;
	}
}
