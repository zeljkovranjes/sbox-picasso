/// <summary>
/// Picasso in Sandbox's C menu: a PICASSO heading in the bar along its top (the strip Sandbox fills from
/// <c>IMenuBarEvent</c>, a <see cref="Sandbox.UI.MenuBar"/>), dropping down Open Picasso and Rebind key…, which opens
/// the Picasso menu on its Menu settings (the menu key's row is there). Only where Sandbox's spawn menu is (a
/// <c>SpawnMenuHost</c> in the scene, its inspect mode built); anywhere else nothing is added. Names no Sandbox widget
/// beyond the host: Sandbox's own windows (UIModal) are gone on s&box's staging branch, and a script naming a missing
/// type takes the whole menu down with it.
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
	// Seconds between looks for Sandbox's menu while there is none, and between checks while the C menu is up
	const float FindEvery = 2f;
	const float CheckEvery = 0.5f;

	System.Action _openPicasso;
	System.Action _openSettings;
	string _tag;
	SpawnMenuHost _host;
	Sandbox.UI.Menu _heading;
	Sandbox.UI.Menu _openRow;
	Sandbox.UI.Menu _rebindRow;
	string _keyShown = "-";
	bool _wasOpen;
	float _lookedAt = -100f;
	float _checkedAt = -100f;

	/// <param name="openPicasso">Opens the Picasso menu.</param>
	/// <param name="openSettings">Opens the Picasso menu on its Menu settings.</param>
	public PicassoMenuSandboxEntry( System.Action openPicasso, System.Action openSettings )
	{
		_openPicasso = openPicasso;
		_openSettings = openSettings;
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
		if ( !opened && RealTime.Now - _checkedAt < CheckEvery ) return;
		_checkedAt = RealTime.Now;
		Attach();
		ShowKey();
	}

	/// <summary>Takes the heading out of Sandbox's menu.</summary>
	public void Remove()
	{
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
		System.Action rebind = OpenSettings;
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
		var open = _openPicasso;
		if ( open is not null ) open();
	}

	void OpenSettings()
	{
		var open = _openSettings;
		if ( open is not null ) open();
	}
}
