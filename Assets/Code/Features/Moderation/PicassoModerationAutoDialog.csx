/// <summary>
/// The workshop's automatic rules, a modal over the moderation window (the cog in Queue): how new display names are
/// decided (the word filter then the automatic check, at once when the word filter passes them, or every one by staff),
/// how new publishes are (the automatic check, or every one by staff), and the words the word filter must let through
/// (one per line). Read from <c>mod do=auto</c>; "Save rules" sends <c>mod do=setauto</c>, which only the admin may
/// (the server refuses everyone else; moderators see the rules read only).
/// </summary>
public sealed class PicassoModerationAutoDialog
{
	PicassoModerationWindow _window;
	PicassoModal _modal;
	PicassoSegmented _names;
	PicassoSegmented _shares;
	Sandbox.UI.TextEntry _allow;
	Sandbox.UI.Label _state;
	PicassoButton _save;

	/// <summary>Opens the rules over <paramref name="anyPanel"/>'s menu.</summary>
	public static PicassoModerationAutoDialog Open( Sandbox.UI.Panel anyPanel, PicassoModerationWindow window )
	{
		var dialog = new PicassoModerationAutoDialog();
		dialog._window = window;
		dialog.Build( anyPanel );
		return dialog;
	}

	void Build( Sandbox.UI.Panel anyPanel )
	{
		var admin = _window.Client.IsAdmin;
		_modal = PicassoModal.Open( anyPanel, "m", "Automatic rules", admin ? "How new names and publishes are decided before anyone sees them." : "Only the admin can change these." );
		_modal.AddClass( "mod-auto" );
		// The modal lives in its own layer, outside the window's stylesheet
		_modal.StyleSheet.Load( "/Code/Features/Moderation/PicassoModeration.scss" );
		var body = _modal.Body;

		var namesRow = body.AddChild( new PicassoPropertyRow( "New display names", "names" ) );
		namesRow.AddClass( "stacked" );
		_names = namesRow.AddChild( new PicassoSegmented() );
		_names.Add( PicassoModerationAuto.Check, "Check", "", PicassoModerationAuto.NamesWords( PicassoModerationAuto.Check ) );
		_names.Add( PicassoModerationAuto.Filter, "Word filter only", "", PicassoModerationAuto.NamesWords( PicassoModerationAuto.Filter ) );
		_names.Add( PicassoModerationAuto.Manual, "I approve each", "", PicassoModerationAuto.NamesWords( PicassoModerationAuto.Manual ) );
		_names.Set( PicassoModerationAuto.Check, false );

		var sharesRow = body.AddChild( new PicassoPropertyRow( "New publishes", "shares" ) );
		sharesRow.AddClass( "stacked" );
		_shares = sharesRow.AddChild( new PicassoSegmented() );
		_shares.Add( PicassoModerationAuto.Check, "Check", "", PicassoModerationAuto.SharesWords( PicassoModerationAuto.Check ) );
		_shares.Add( PicassoModerationAuto.Manual, "I approve each", "", PicassoModerationAuto.SharesWords( PicassoModerationAuto.Manual ) );
		_shares.Set( PicassoModerationAuto.Check, false );

		var allowRow = body.AddChild( new PicassoPropertyRow( "Words the filter lets through", "allow" ) );
		allowRow.AddClass( "stacked" );
		allowRow.SetTip( "One per line: words the word filter caught by mistake. It stops catching them in names, shares, reviews and messages." );
		_allow = allowRow.AddChild( new Sandbox.UI.TextEntry() );
		_allow.AddClass( "picasso-field" );
		_allow.AddClass( "mod-field" );
		_allow.AddClass( "mod-allow-field" );
		_allow.Multiline = true;
		_allow.Placeholder = "One word per line";

		_state = body.AddChild( new Sandbox.UI.Label( "Asking the server" ) );
		_state.AddClass( "detail-text" );

		System.Action close = () => _modal.Close();
		_modal.AddAction( "Close", "ghost", close );
		System.Action save = Save;
		_save = _modal.AddAction( "Save rules", "primary", save );
		_save.SetEnabled( false, "Loading the rules" );

		Ask( admin, true );
	}

	// Reads the rules; an answer that didn't come (the link drops one now and then) is asked once more
	void Ask( bool admin, bool again )
	{
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( !_modal.IsValid() ) return;
			if ( !reply.Ok || reply.Auto is null )
			{
				var nothing = !reply.Ok && reply.Error == PicassoModerationWords.Refusal( false, "", 0 );
				if ( nothing && again )
				{
					Ask( admin, false );
					return;
				}
				_state.Text = reply.Ok ? PicassoModerationWords.NotUpdated : PicassoModerationWords.QueueRefusal( reply.Error );
				return;
			}
			_names.Set( reply.Auto.Names, false );
			_shares.Set( reply.Auto.Shares, false );
			_allow.Text = PicassoModerationAuto.AllowText( reply.Auto.Allow );
			_state.Text = admin ? "Saved on the server: every staff member's queue follows them." : "Read only: the admin sets these.";
			_save.SetEnabled( admin, "Only the admin can change these" );
		};
		_window.Client.Ask( "auto", "", heard );
	}

	void Save()
	{
		var words = PicassoModerationAuto.ParseAllow( _allow.Text );
		var query = "nm=" + _names.Value + "&sh=" + _shares.Value + "&al=" + _window.Client.Text( PicassoModerationAuto.AllowText( words ) );
		_save.SetEnabled( false, "Saving" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( !_modal.IsValid() ) return;
			_save.SetEnabled( true, "" );
			if ( !reply.Ok )
			{
				_state.Text = reply.Error;
				return;
			}
			PicassoModerationUi.Toast( _window, string.IsNullOrEmpty( reply.Answer ) ? "Automatic rules saved." : reply.Answer, "ok", null );
			PicassoMotion.Sweep( _window );
			_modal.Close();
		};
		_window.Client.Ask( "setauto", query, heard );
	}

	/// <summary>
	/// Adds <paramref name="word"/> to the words the filter lets through (the admin's: the server refuses everyone
	/// else), keeping the rest; the toast says what happened.
	/// </summary>
	public static void AllowWord( Sandbox.UI.Panel from, PicassoModerationWindow window, string word )
	{
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( !from.IsValid() ) return;
			if ( !reply.Ok || reply.Auto is null )
			{
				PicassoModerationUi.Toast( from, reply.Ok ? "The server sent no rules." : reply.Error, "error", null );
				return;
			}
			var words = reply.Auto.Allow ?? new List<string>();
			var lower = (word ?? "").Trim().ToLowerInvariant();
			if ( !words.Contains( lower ) ) words.Add( lower );
			var query = "al=" + window.Client.Text( PicassoModerationAuto.AllowText( PicassoModerationAuto.ParseAllow( PicassoModerationAuto.AllowText( words ) ) ) );
			PicassoModerationActions.Send( window, from, "setauto", query, null );
		};
		window.Client.Ask( "auto", "", heard );
	}
}
