/// <summary>
/// Toasts at the bottom centre of the menu: 480×56, a 3px accent on the left in the status colour, the message in
/// caption capitals and an optional action (Undo) inside. At most three stacked; each stays 4s, 8s with an action,
/// and slides up 16px as it enters (250ms) and fades out (200ms).
/// </summary>
public sealed class PicassoToasts : Sandbox.UI.Panel
{
	const int MostShown = 3;
	const float Seconds = 4f;
	const float ActionSeconds = 8f;
	const float ExitSeconds = 0.2f;

	List<Sandbox.UI.Panel> _toasts = new List<Sandbox.UI.Panel>();
	List<float> _until = new List<float>();

	/// <summary>
	/// Shows a toast over the menu that <paramref name="anyPanel"/> is in. Does nothing when that panel has left the
	/// tree (an answer that arrives after its page closed).
	/// </summary>
	/// <param name="kind">"info", "ok" or "error": the accent's colour.</param>
	/// <param name="actionLabel">The action's words ("Undo"), or "" for none; ignored without an action.</param>
	public static void Show( Sandbox.UI.Panel anyPanel, string text, string kind, string actionLabel, System.Action action )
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
		host.Add( text ?? "", kind ?? "info", action is null ? "" : actionLabel ?? "", action );
	}

	public PicassoToasts()
	{
		AddClass( "picasso-toasts" );
	}

	void Add( string text, string kind, string actionLabel, System.Action action )
	{
		var toast = AddChild<Sandbox.UI.Panel>( "picasso-toast" );
		toast.AddClass( kind );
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
