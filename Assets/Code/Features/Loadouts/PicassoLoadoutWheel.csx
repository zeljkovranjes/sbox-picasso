/// <summary>
/// The quick-switch screen in play (its own <c>ScreenPanel</c>, over the game): while the quick-switch key is held, a
/// ring of your first loadouts (picture and name) round the middle of the screen, plus Undo when the last switch can be
/// undone; moving the mouse aims at one (the view doesn't turn meanwhile), letting go puts it on, letting go without
/// aiming does nothing. Toasts in play show here too.
/// </summary>
public sealed class PicassoLoadoutWheel : PanelComponent
{
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string StyleSheetPath = "/Code/Features/Loadouts/PicassoLoadouts.scss";
	/// <summary>How many loadouts the ring holds.</summary>
	public const int MostSlots = 8;
	// Ring radius in px (1080p), and how far the mouse moves (look degrees) before a slot is aimed at
	const float Radius = 200f;
	const float DeadZone = 1.5f;
	const float MostAim = 6f;

	Sandbox.UI.Panel _ring;
	Sandbox.UI.Label _middle;
	List<Sandbox.UI.Panel> _slots;
	List<string> _ids;
	Vector2 _aim;
	int _aimed = -1;
	int _versionShown = -1;

	/// <summary>Whether the ring is up.</summary>
	public bool IsShown { get; private set; }

	/// <summary>The id aimed at ("undo" for Undo), "" for none.</summary>
	public string Picked => _aimed >= 0 && _aimed < _ids.Count ? _ids[_aimed] : "";

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		Panel.AddClass( "picasso-loadout-hud" );
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );
		_ring = Panel.AddChild<Sandbox.UI.Panel>( "loadout-ring" );
		_slots = new List<Sandbox.UI.Panel>();
		_ids = new List<string>();
	}

	/// <summary>Shows the ring (built on the first frame, again when the loadouts change) and follows the mouse; call every frame while the key is held.</summary>
	public void Show( PicassoLoadoutSystem system )
	{
		if ( _ring is null ) return;
		if ( !IsShown || _versionShown != system.Version ) Build( system );
		if ( !IsShown )
		{
			_aim = Vector2.Zero;
			_aimed = -1;
		}
		IsShown = true;
		_ring.SetClass( "shown", true );

		// The mouse aims instead of turning the view
		var look = Input.AnalogLook;
		_aim += new Vector2( look.yaw * -1f, look.pitch * -1f );
		if ( _aim.Length > MostAim ) _aim = _aim.Normal * MostAim;
		Input.AnalogLook = Angles.Zero;

		var aimed = -1;
		if ( _aim.Length >= DeadZone && _slots.Count > 0 )
		{
			// Slot 0 is straight up, then clockwise
			var angle = MathF.Atan2( _aim.x, _aim.y ) * 180f / MathF.PI;
			if ( angle < 0f ) angle += 360f;
			var step = 360f / _slots.Count;
			aimed = (int)MathF.Floor( (angle + step * 0.5f) / step ) % _slots.Count;
		}
		if ( aimed != _aimed )
		{
			_aimed = aimed;
			for ( int i = 0; i < _slots.Count; i++ ) _slots[i].SetClass( "aimed", i == aimed );
			_middle.Text = aimed < 0 ? "Aim, then let go" : NameOf( system, _ids[aimed] );
			if ( aimed >= 0 ) PicassoUiSound.Hover();
		}
	}

	/// <summary>Takes the ring down.</summary>
	public void Hide()
	{
		IsShown = false;
		_ring?.SetClass( "shown", false );
	}

	/// <summary>
	/// Lets go of the ring's cards while it is down (their pictures are about to be freed); it builds them again when it
	/// next shows, as it always does.
	/// </summary>
	public void Release()
	{
		if ( IsShown || _ring is null ) return;
		_ring.DeleteChildren( true );
		_slots.Clear();
		_ids.Clear();
		_aimed = -1;
		_versionShown = -1;
	}

	void Build( PicassoLoadoutSystem system )
	{
		_versionShown = system.Version;
		_ring.DeleteChildren( true );
		_slots.Clear();
		_ids.Clear();
		_aimed = -1;

		var loadouts = system.Loadouts;
		var count = Math.Min( loadouts.Count, MostSlots );
		for ( int i = 0; i < count; i++ ) _ids.Add( loadouts[i].Id );
		if ( system.CanUndo ) _ids.Add( "undo" );

		for ( int i = 0; i < _ids.Count; i++ )
		{
			var angle = i * MathF.PI * 2f / _ids.Count;
			var slot = _ring.AddChild<Sandbox.UI.Panel>( "loadout-slot" );
			slot.Style.Left = Sandbox.UI.Length.Pixels( MathF.Sin( angle ) * Radius - 48f );
			slot.Style.Top = Sandbox.UI.Length.Pixels( -MathF.Cos( angle ) * Radius - 64f );
			var picture = slot.AddChild<Sandbox.UI.Panel>( "loadout-slot-picture" );
			if ( _ids[i] == "undo" )
			{
				picture.AddClass( "undo" );
				PicassoIcons.Add( picture, "undo" ).AddClass( "loadout-slot-icon" );
			}
			else
			{
				var texture = system.Picture( _ids[i] );
				if ( texture is not null ) picture.Style.SetBackgroundImage( texture );
				slot.AddChild( new Sandbox.UI.Label( (i + 1).ToString() ) ).AddClass( "loadout-slot-key" );
			}
			slot.AddChild( new Sandbox.UI.Label( NameOf( system, _ids[i] ) ) ).AddClass( "loadout-slot-name" );
			_slots.Add( slot );
		}

		_middle = _ring.AddChild( new Sandbox.UI.Label( _ids.Count == 0 ? "No loadouts yet: keep one in the Picasso menu" : "Aim, then let go" ) );
		_middle.AddClass( "loadout-ring-middle" );
	}

	static string NameOf( PicassoLoadoutSystem system, string id )
	{
		if ( id == "undo" ) return "Undo the last switch";
		var loadout = system.Find( id );
		return loadout is null ? "" : loadout.Name;
	}
}
