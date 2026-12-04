/// <summary>
/// Toasts at the bottom centre of the menu: 400 wide in an even hairline frame (no rule down a side), a 4px square in
/// the status colour before the message in caption capitals, and an optional action (Undo) inside. At most three
/// stacked; each stays 4s, 8s with an action, and slides up 16px as it enters (250ms) and fades out (200ms). While a
/// workspace is open they stand 16px above what it keeps along the bottom (its bottom dock, a page's own strip:
/// <see cref="KeepClear"/>).
/// </summary>
public sealed class PicassoToasts : Sandbox.UI.Panel
{
	const int MostShown = 3;
	const float Seconds = 4f;
	const float ActionSeconds = 8f;
	const float ExitSeconds = 0.2f;

	// The toasts' own gap above the screen's bottom (PicassoControls.scss) and above a workspace's bottom things
	const float Bottom = 24f;
	const float Gap = 16f;

	List<Sandbox.UI.Panel> _toasts = new List<Sandbox.UI.Panel>();
	List<float> _until = new List<float>();
	// The workspace whose bottom the toasts keep clear of, and the lift (pixels) last set
	Sandbox.UI.Panel _clearOf;
	float _lift;

	/// <summary>
	/// Shows a toast over the menu that <paramref name="anyPanel"/> is in. Does nothing when that panel has left the
	/// tree (an answer that arrives after its page closed).
	/// </summary>
	/// <param name="kind">"info", "ok" or "error": the status mark's colour.</param>
	/// <param name="actionLabel">The action's words ("Undo"), or "" for none; ignored without an action.</param>
	public static void Show( Sandbox.UI.Panel anyPanel, string text, string kind, string actionLabel, System.Action action )
	{
		ShowReplacing( anyPanel, "", text, kind, actionLabel, action );
	}

	/// <summary>
	/// As <see cref="Show"/>, but a toast of the same <paramref name="slot"/> still shown leaves first: a feature's new
	/// answer replaces its last (one Undo offered at a time) instead of stacking. "" replaces nothing.
	/// </summary>
	public static void ShowReplacing( Sandbox.UI.Panel anyPanel, string slot, string text, string kind, string actionLabel, System.Action action )
	{
		if ( anyPanel is null || !anyPanel.IsValid() ) return;
		var root = PicassoLayer.Host( anyPanel );
		if ( root is null || !root.IsValid() ) return;
		PicassoToasts host = null;
		foreach ( var child in root.Children )
		{
			if ( child is PicassoToasts found ) host = found;
		}
		if ( host is null ) host = root.AddChild( new PicassoToasts() );
		var tag = (slot ?? "") == "" ? "" : "slot-" + slot;
		if ( tag != "" ) host.LeaveTagged( tag );
		var toast = host.Add( text ?? "", kind ?? "info", action is null ? "" : actionLabel ?? "", action );
		if ( tag != "" ) toast.AddClass( tag );
	}

	// Every toast still shown with class tag leaves
	void LeaveTagged( string tag )
	{
		for ( int i = 0; i < _toasts.Count; i++ )
			if ( _toasts[i].HasClass( tag ) ) Leave( _toasts[i] );
	}

	/// <summary>
	/// Keeps the toasts of the menu <paramref name="owner"/> is in clear of the bottom <paramref name="taken"/> screen
	/// pixels of <paramref name="owner"/> (a workspace, each frame it is open: its bottom dock, a page's strip; 0 for
	/// nothing). The lift goes once <paramref name="owner"/> leaves. Nothing before the menu's first toast.
	/// </summary>
	public static void KeepClear( Sandbox.UI.Panel owner, float taken )
	{
		if ( owner is null || !owner.IsValid() ) return;
		var root = PicassoLayer.Host( owner );
		if ( root is null || !root.IsValid() ) return;
		foreach ( var child in root.Children )
		{
			if ( child is PicassoToasts host )
			{
				host.Follow( owner, taken * host.ScaleFromScreen );
				return;
			}
		}
	}

	void Follow( Sandbox.UI.Panel owner, float taken )
	{
		_clearOf = owner;
		Lift( taken );
	}

	// Stands the toasts `taken` pixels plus the gap above the bottom they are measured from (the workspace's bottom is
	// the menu's, or both are raised the same by the service notice)
	void Lift( float taken )
	{
		var lift = taken > 0f ? MathF.Max( taken + Gap - Bottom, 0f ) : 0f;
		if ( MathF.Abs( lift - _lift ) < 0.5f ) return;
		_lift = lift;
		Style.PaddingBottom = Sandbox.UI.Length.Pixels( lift );
	}

	public PicassoToasts()
	{
		AddClass( "picasso-toasts" );
	}

	Sandbox.UI.Panel Add( string text, string kind, string actionLabel, System.Action action )
	{
		var toast = AddChild<Sandbox.UI.Panel>( "picasso-toast" );
		toast.AddClass( kind );
		toast.AddChild<Sandbox.UI.Panel>( "toast-mark" );
		toast.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "toast-text" );
		if ( actionLabel != "" && action is not null )
		{
			System.Action run = () =>
			{
				action();
				Leave( toast );
			};
			toast.AddChild( new PicassoButton( actionLabel, "ghost", run ) );
		}
		_toasts.Add( toast );
		_until.Add( RealTime.Now + (actionLabel != "" ? ActionSeconds : Seconds) );

		// The oldest goes when a fourth comes
		while ( Live() > MostShown )
		{
			for ( int i = 0; i < _toasts.Count; i++ )
			{
				if ( _toasts[i].HasClass( "leaving" ) ) continue;
				Leave( _toasts[i] );
				break;
			}
		}
		return toast;
	}

	int Live()
	{
		var live = 0;
		foreach ( var toast in _toasts ) if ( !toast.HasClass( "leaving" ) ) live++;
		return live;
	}

	void Leave( Sandbox.UI.Panel toast )
	{
		var i = _toasts.IndexOf( toast );
		if ( i < 0 || toast.HasClass( "leaving" ) ) return;
		toast.AddClass( "leaving" );
		_until[i] = RealTime.Now + ExitSeconds;
	}

	public override void Tick()
	{
		base.Tick();
		// The workspace closed (or hid): back down
		if ( _clearOf is not null && (!_clearOf.IsValid() || !_clearOf.IsVisible) )
		{
			_clearOf = null;
			Lift( 0f );
		}
		for ( int i = _toasts.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now < _until[i] ) continue;
			// Hovered toasts wait
			if ( !_toasts[i].HasClass( "leaving" ) && _toasts[i].HasHovered ) continue;

			if ( _toasts[i].HasClass( "leaving" ) )
			{
				_toasts[i].Delete( false );
				_toasts.RemoveAt( i );
				_until.RemoveAt( i );
			}
			else Leave( _toasts[i] );
		}
	}
}
