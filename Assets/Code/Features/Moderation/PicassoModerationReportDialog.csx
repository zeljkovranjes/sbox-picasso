/// <summary>
/// The report dialog: what is wrong with a share, a review or a player, picked from five reasons (Spam, Offensive,
/// Stolen work, Broken, Other), with the player's own words (optional, needed for Other). Report hands the choice to
/// <c>send</c> (the caller sends <c>r=</c> and <c>tx=</c>); Cancel or Escape closes it. A modal over the menu, so any
/// page can open it: <c>PicassoModerationReportDialog.Open( panel, "Report “Glow”", send )</c>.
/// </summary>
public sealed class PicassoModerationReportDialog
{
	PicassoModal _modal;
	Sandbox.UI.TextEntry _note;
	PicassoButton _report;
	Sandbox.UI.Label _count;
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	string _reason = "";
	System.Action<PicassoModerationReportChoice> _send;

	/// <summary>Opens the dialog titled <paramref name="title"/> over <paramref name="anyPanel"/>'s menu.</summary>
	public static PicassoModerationReportDialog Open( Sandbox.UI.Panel anyPanel, string title, System.Action<PicassoModerationReportChoice> send )
	{
		var dialog = new PicassoModerationReportDialog();
		dialog._send = send;
		dialog.Build( anyPanel, title );
		return dialog;
	}

	/// <summary>Whether it is still open.</summary>
	public bool IsOpen => _modal is not null && _modal.IsValid();

	void Build( Sandbox.UI.Panel anyPanel, string title )
	{
		_modal = PicassoModal.Open( anyPanel, "m", title, "The workshop's staff read it. The player never sees who reported them." );
		_modal.AddClass( "mod-report" );
		// The modal lives in its own layer, outside the window's stylesheet
		_modal.StyleSheet.Load( "/Code/Features/Moderation/PicassoModeration.scss" );
		var body = _modal.Body;

		var list = body.AddChild( new Sandbox.UI.Panel() );
		list.AddClass( "report-reasons" );
		foreach ( var reason in PicassoModerationReportChoice.Reasons() )
		{
			var row = list.AddChild( new Sandbox.UI.Panel() );
			row.AddClass( "report-reason" );
			var name = row.AddChild( new Sandbox.UI.Label( PicassoModerationReportChoice.Label( reason ) ) );
			name.AddClass( "reason-name" );
			var hint = row.AddChild( new Sandbox.UI.Label( PicassoModerationReportChoice.Hint( reason ) ) );
			hint.AddClass( "reason-hint" );
			PicassoText.Clip( hint );
			var picked = reason;
			System.Action pick = () => Pick( picked );
			row.AddEventListener( "onclick", pick );
			_rows.Add( row );
		}

		var noteHead = body.AddChild( new Sandbox.UI.Panel() );
		noteHead.AddClass( "report-note-head" );
		var noteLabel = noteHead.AddChild( new Sandbox.UI.Label( "In your words" ) );
		noteLabel.AddClass( "section-title" );
		_count = noteHead.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "report-count" );
		_note = body.AddChild( new Sandbox.UI.TextEntry() );
		_note.AddClass( "picasso-field" );
		_note.AddClass( "mod-field" );
		_note.AddClass( "report-note" );
		_note.Multiline = true;
		_note.MaxLength = PicassoModerationReportChoice.MostNote;
		_note.Placeholder = "Optional. What did you see?";
		System.Action<string> typed = text => Changed();
		_note.OnTextEdited = typed;

		System.Action cancel = () => _modal.Close();
		_modal.AddAction( "Cancel", "ghost", cancel );
		System.Action report = Send;
		_report = _modal.AddAction( "Report", "primary", report );
		Changed();
	}

	void Pick( string reason )
	{
		_reason = reason;
		var reasons = PicassoModerationReportChoice.Reasons();
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "picked", reasons[i] == reason );
		_note.Placeholder = reason == PicassoModerationReportChoice.Other ? "Needed for Other. What is wrong?" : "Optional. What did you see?";
		Changed();
	}

	void Changed()
	{
		if ( !IsOpen ) return;
		var text = _note.Text ?? "";
		_count.Text = text.Length + " of " + PicassoModerationReportChoice.MostNote;
		var missing = PicassoModerationReportChoice.Missing( _reason, text );
		_report.SetEnabled( missing == "", missing );
	}

	void Send()
	{
		var choice = PicassoModerationReportChoice.Of( _reason, _note.Text ?? "" );
		if ( choice is null ) return;
		_modal.Close();
		_send?.Invoke( choice );
	}
}
