/// <summary>
/// Picasso in Sandbox's C menu: a PICASSO heading in the bar along its top (the strip Sandbox fills from
/// <c>IMenuBarEvent</c>, a <see cref="Sandbox.UI.MenuBar"/>), dropping down Open Picasso and Rebind key…, which opens
/// a Sandbox window: "Menu key: P", Change, Unbind, Go back. Only where Sandbox's spawn menu is (a
/// <c>SpawnMenuHost</c> in the scene, its inspect mode built); anywhere else nothing is added.
///
/// Added to the bar Sandbox already built, not through <c>IMenuBarEvent</c>: Sandbox builds the bar once, often before
/// our scripts are up, and never again, so a listener would miss it; and the bar's own rebuilds (a Sandbox reload)
/// would leave us out. Checked when the C menu opens and every half second while it is up, never otherwise: a missing
/// heading comes back, a heading of an earlier version of this script (a reload) is replaced, never two.
/// <see cref="Remove"/> takes it out (the system going away).
/// </summary>
public sealed class PicassoMenuSandboxEntry
{
	const string EntryClass = "picasso-entry";
	const string ModalClass = "picasso-key-modal";
	const string StyleSheetPath = "/Code/Features/Menu/PicassoMenuSandbox.scss";
	// Seconds between looks for Sandbox's menu while there is none, and between checks while the C menu is up
	const float FindEvery = 2f;
	const float CheckEvery = 0.5f;

	System.Action _openPicasso;
	string _tag;
	SpawnMenuHost _host;
	Sandbox.UI.Menu _heading;
	Sandbox.UI.Menu _openRow;
	Sandbox.UI.Menu _rebindRow;
	string _keyShown = "-";
	bool _wasOpen;
	float _lookedAt = -100f;
	float _checkedAt = -100f;

	// The key window while it is up
	UIModal _modal;
	PicassoMenuKeyField _field;
	Sandbox.UI.Label _keyLine;
	Sandbox.UI.Label _message;
	UIButton _unbind;
	bool _waitingShown;

	/// <param name="openPicasso">Opens the Picasso menu.</param>
	public PicassoMenuSandboxEntry( System.Action openPicasso )
	{
		_openPicasso = openPicasso;
		// Marks this version's heading: one left by an earlier version (a reload) has another and is replaced
		_tag = "picasso-entry-" + System.Guid.NewGuid().ToString( "N" ).Substring( 0, 8 );
	}

	/// <summary>Is the heading in Sandbox's bar now (probes)?</summary>
	public bool IsAttached => _heading.IsValid() && !_heading.IsDeleting && _heading.Parent is Sandbox.UI.MenuBar;

	/// <summary>Called every frame: one bool read unless the C menu just opened or is up.</summary>
	public void Follow( Scene scene )
	{
		if ( !_host.IsValid() )
		{
			if ( RealTime.Now - _lookedAt < FindEvery ) return;
			_lookedAt = RealTime.Now;
			_host = scene.GetAllComponents<SpawnMenuHost>().FirstOrDefault();
			if ( !_host.IsValid() ) return;
		}

		var open = SpawnMenuHost.IsOpen;
		var opened = open && !_wasOpen;
		_wasOpen = open;
		if ( !open ) return;
		if ( !opened && RealTime.Now - _checkedAt < CheckEvery )
		{
			FollowModal();
			return;
		}
		_checkedAt = RealTime.Now;
		Attach();
		ShowKey();
		FollowModal();
	}

	/// <summary>Takes the heading (and the key window) out of Sandbox's menu.</summary>
	public void Remove()
	{
		CloseModal();
		if ( _heading.IsValid() )
		{
			_heading.Close();
			_heading.Delete( true );
		}
		_heading = null;
		_openRow = null;
		_rebindRow = null;
		_keyShown = "-";
	}

	// Puts the heading at the end of the bar unless it is there; drops a heading of an earlier version
	void Attach()
	{
		var bar = FindBar();
		if ( bar is null ) return;

		var ours = false;
		foreach ( var child in bar.Children.ToList() )
		{
			if ( !child.HasClass( EntryClass ) ) continue;
			if ( child.HasClass( _tag ) && !ours && !child.IsDeleting ) ours = true;
			else child.Delete( true );
		}
		if ( ours && IsAttached ) return;

		_heading = new Sandbox.UI.Menu( "Picasso", null );
		_heading.AddClass( EntryClass );
		_heading.AddClass( _tag );

		_openRow = new Sandbox.UI.Menu( "Open Picasso", null );
		System.Action open = OpenPicasso;
		_openRow.Clicked = open;
		_heading.AddOption( _openRow );

		_rebindRow = new Sandbox.UI.Menu( "Rebind key…", null );
		System.Action rebind = OpenKeyWindow;
		_rebindRow.Clicked = rebind;
		_heading.AddOption( _rebindRow );

		bar.AddMenu( _heading );
		_keyShown = "-";
	}

	// The bar of Sandbox's inspect (C) menu: a MenuBar in its "settings-bar" (null until Sandbox built it)
	Sandbox.UI.MenuBar FindBar()
	{
		var root = _host.Panel;
		if ( !root.IsValid() ) return null;
		foreach ( var panel in root.Descendants )
		{
			if ( !panel.HasClass( "settings-bar" ) ) continue;
			foreach ( var child in panel.Children )
				if ( child is Sandbox.UI.MenuBar bar && !bar.IsDeleting ) return bar;
		}
		return null;
	}

	// The key beside each row: "P" (nothing when unbound) on Open Picasso, "P" or "Unbound" on Rebind key…
	void ShowKey()
	{
		if ( !IsAttached ) return;
		var key = PicassoMenuKeyBinding.Key();
		if ( key == _keyShown ) return;
		_keyShown = key;
		_openRow.Shortcut = key == "" ? "" : PicassoMenuKeyName.Label( key );
		_rebindRow.Shortcut = PicassoMenuKeyName.Label( key );
	}

	void OpenPicasso()
	{
		CloseModal();
		var open = _openPicasso;
		if ( open is not null ) open();
	}

	// ------------------------------------------------------------------ the key window

	// Sandbox's own window, over its menu: the key, what else it does, Change, Unbind, Go back
	void OpenKeyWindow()
	{
		if ( !_host.IsValid() || !_host.Panel.IsValid() ) return;
		CloseModal();

		_modal = UIModal.Show( _host.Panel, "Picasso menu key", null );
		if ( _modal is null ) return;
		_modal.AddClass( ModalClass );
		_modal.AddClass( "confirm" );
		_modal.StyleSheet.Load( StyleSheetPath );
		var body = _modal.Body;
		body.DeleteChildren( true );

		var line = body.AddChild<Sandbox.UI.Panel>( "key-line" );
		_keyLine = line.AddChild( new Sandbox.UI.Label( "Menu key:" ) );
		_keyLine.AddClass( "key-name" );
		_field = line.AddChild( new PicassoMenuKeyField() );
		_field.AddClass( "menu-control" );
		System.Action changed = KeyChanged;
		_field.KeyChanged = changed;

		_message = body.AddChild( new Sandbox.UI.Label( "" ) );
		_message.AddClass( "message" );
		body.AddChild<UISeparator>();

		var buttons = body.AddChild<Sandbox.UI.Panel>( "buttons" );
		System.Action change = () => _field.Begin();
		AddButton( buttons, "Change", change );
		System.Action unbind = Unbind;
		_unbind = AddButton( buttons, "Unbind", unbind );
		System.Action goBack = CloseModal;
		AddButton( buttons, "Go back", goBack );

		_waitingShown = false;
		ShowModalState();
	}

	UIButton AddButton( Sandbox.UI.Panel row, string text, System.Action action )
	{
		var button = row.AddChild( new UIButton() );
		button.Text = text;
		button.AddEventListener( "onclick", action );
		return button;
	}

	void Unbind()
	{
		PicassoMenuKeyBinding.Set( "" );
		KeyChanged();
	}

	void KeyChanged()
	{
		if ( _field.IsValid() ) _field.Reread();
		ShowKey();
		ShowModalState();
	}

	void ShowModalState()
	{
		if ( !_modal.IsValid() ) return;
		var bound = PicassoMenuKeyBinding.IsBound();
		_unbind.Disabled = !bound;
		if ( _field.IsWaiting )
		{
			_message.Text = "Press the key for Picasso's menu. Escape cancels, Backspace unbinds.";
			return;
		}
		var conflicts = PicassoMenuKeyBinding.Conflicts( PicassoMenuKeyBinding.Key() );
		_message.Text = conflicts != "" ? conflicts
			: bound ? "Opens and closes Picasso's menu."
			: "No key: open Picasso from this menu (Picasso, then Open Picasso).";
		_message.SetClass( "warned", conflicts != "" );
	}

	// Waiting for a key or not: the line under the key says what to do
	void FollowModal()
	{
		if ( !_modal.IsValid() || _modal.IsDeleting )
		{
			_modal = null;
			return;
		}
		if ( _field.IsWaiting == _waitingShown ) return;
		_waitingShown = _field.IsWaiting;
		ShowModalState();
	}

	void CloseModal()
	{
		if ( _modal.IsValid() ) _modal.Close();
		_modal = null;
	}
}
