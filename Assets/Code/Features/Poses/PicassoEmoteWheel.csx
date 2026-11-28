/// <summary>
/// The emote wheel over the game while its key is held: your eight wheel slots round the middle of the screen (mono
/// capitals, the picked one full white with a line under it, the rest dimmer), the picked one's name in the middle,
/// and how it works under it. Its own screen, made the first time and kept; no input of its own (the mouse's
/// direction picks, see <see cref="PicassoEmoteWheelInput"/>).
/// </summary>
public sealed class PicassoEmoteWheel : PanelComponent
{
	const string StyleSheetPath = "/Code/Features/Poses/PicassoEmoteWheel.scss";
	const string ControlsStyleSheetPath = "/Code/Core/Controls/PicassoControls.scss";
	// Slot centres on a circle, in percent of the wheel's size from its middle
	const float Radius = 40f;

	List<Sandbox.UI.Panel> _slots;
	List<Sandbox.UI.Label> _names;
	Sandbox.UI.Label _middle;
	Sandbox.UI.Label _hint;
	int _picked = -2;
	int _changes = -1;

	/// <summary>Shows or hides the wheel in <paramref name="scene"/> (made the first time).</summary>
	public static void Show( Scene scene, bool on )
	{
		GameObject found = null;
		foreach ( var go in scene.GetAllObjects( false ) )
			if ( go.GetComponent<PicassoEmoteWheel>( true ) is not null ) found = go;
		if ( found is null )
		{
			if ( !on ) return;
			found = new GameObject( true, "Picasso Emote Wheel" );
			found.Flags = found.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			found.NetworkMode = NetworkMode.Never;
			found.AddComponent<ScreenPanel>();
			found.AddComponent<PicassoEmoteWheel>();
		}
		found.Enabled = on;
	}

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsStyleSheetPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		// The theme's class goes on the root, the wheel's rules on a child (themed rules match under the theme class)
		var root = Panel.AddChild<Sandbox.UI.Panel>( "picasso-emote-wheel" );
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );

		var wheel = root.AddChild<Sandbox.UI.Panel>( "wheel" );
		wheel.AddChild<Sandbox.UI.Panel>( "wheel-ring" );
		_slots = new List<Sandbox.UI.Panel>();
		_names = new List<Sandbox.UI.Label>();
		for ( int i = 0; i < PicassoPosePrefs.WheelSlots; i++ )
		{
			var slot = wheel.AddChild<Sandbox.UI.Panel>( "wheel-slot" );
			var radians = (i * 45f - 90f) * MathF.PI / 180f;
			slot.Style.Left = Length.Percent( 50f + MathF.Cos( radians ) * Radius );
			slot.Style.Top = Length.Percent( 50f + MathF.Sin( radians ) * Radius );
			slot.AddChild( new Sandbox.UI.Label( (i + 1).ToString() ) ).AddClass( "wheel-number" );
			var name = slot.AddChild( new Sandbox.UI.Label( "" ) );
			name.AddClass( "wheel-name" );
			slot.AddChild<Sandbox.UI.Panel>( "wheel-line" );
			_slots.Add( slot );
			_names.Add( name );
		}
		var middle = wheel.AddChild<Sandbox.UI.Panel>( "wheel-middle" );
		middle.AddChild( new Sandbox.UI.Label( "Emotes" ) ).AddClass( "wheel-type" );
		_middle = middle.AddChild( new Sandbox.UI.Label( "" ) );
		_middle.AddClass( "wheel-picked" );
		_hint = root.AddChild( new Sandbox.UI.Label( "" ) );
		_hint.AddClass( "wheel-hint" );
	}

	protected override void OnUpdate()
	{
		if ( _slots is null ) return;
		var poses = Scene.GetSystem<PicassoPoseSystem>();
		if ( poses is null ) return;
		if ( poses.Changes != _changes )
		{
			_changes = poses.Changes;
			for ( int i = 0; i < _slots.Count; i++ )
			{
				var id = poses.Prefs.Wheel[i];
				_names[i].Text = SlotName( poses, id );
				_slots[i].SetClass( "empty", id == "" );
			}
			_hint.Text = "Move the mouse to pick, let go to play. Tap " + PicassoMenuKeyName.Label( poses.Prefs.WheelKey ) + (poses.State.IsActive ? " to stop." : " to play the last again.");
		}
		var picked = poses.Wheel.Picked;
		if ( picked == _picked ) return;
		_picked = picked;
		for ( int i = 0; i < _slots.Count; i++ ) _slots[i].SetClass( "picked", i == picked );
		_middle.Text = picked >= 0 ? _names[picked].Text : "";
	}

	/// <summary>A slot's name: the emote's, the saved pose's, or "Empty".</summary>
	public static string SlotName( PicassoPoseSystem poses, string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return "Empty";
		var saved = PicassoPosePrefs.SavedName( id );
		if ( saved != "" ) return saved;
		var emote = poses.Catalog.Find( id );
		return emote is null ? "Empty" : emote.Name;
	}
}
