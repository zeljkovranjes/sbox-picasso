/// <summary>
/// Appearance code in the menu: the IDE (<see cref="PicassoCodeEditor"/> in document mode, docked) in the menu's one
/// window template (<see cref="PicassoWindow"/>: title bar with Minimise, Maximise/Restore and Close, moved by its
/// title, sized by its edges, its place kept in <c>picasso/code-window.json</c>) over the 3D view, so your character
/// stays in sight beside it and shows the code as you type (<see cref="PicassoAppearanceCodeSession.Preview"/>, 0.4 s
/// after the last key). The window's title is "Appearance code", its chip what it edits; the IDE's toolbar has the
/// green Save (only while something isn't saved; disabled with a reason on mistakes; Ctrl+S does the same; it stays
/// open). Close (or Escape) goes back: puts back what you wore since the last Save. In the footer the first mistake in
/// plain words with its line and column. F1 opens the reference pane on the appearance entries.
/// </summary>
public sealed class PicassoAppearanceCodePanel : PicassoCodeWindowPanel
{
	const string StyleSheetPath = "/Code/Features/Code/PicassoAppearanceCodePanel.scss";
	// The code window's place (shared by every code window) and its sizes, in the UI's units
	const string WindowPath = "picasso/code-window.json";
	const float LeastWidth = 520f;
	const float LeastHeight = 340f;
	const float StartWidth = 880f;
	const float StartHeight = 640f;

	PicassoAppearanceCodeSession _session;
	PicassoWindow _window;
	PicassoCodeEditor _editor;
	bool _saved;
	bool _done;

	/// <summary>The session it shows (probes read it).</summary>
	public PicassoAppearanceCodeSession Session => _session;

	/// <summary>The IDE (probes type into it).</summary>
	public PicassoCodeEditor Editor => _editor;

	/// <summary>The window holding the IDE (probes move and size it).</summary>
	public PicassoWindow Window => _window;

	public PicassoAppearanceCodePanel( PicassoAppearanceCodeSession session, PicassoEffectsSystem effects )
	{
		_session = session;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-appearance-code" );

		_window = AddChild( new PicassoWindow( "Appearance code", WindowPath, LeastWidth, LeastHeight, StartWidth, StartHeight, true ) );
		_window.AddClass( "code-window-host" );
		_window.Body.AddClass( "flush" );
		System.Action close = GoBack;
		_window.AddClose( close );
		_editor = _window.Body.AddChild( new PicassoCodeEditor( effects ) );
		_editor.Dock();

		var document = new PicassoCodeDocument();
		document.Title = session.Title;
		document.Source = session.Source;
		System.Func<string, PicassoFxError> check = Check;
		document.Check = check;
		System.Action<string> changed = Preview;
		document.Changed = changed;
		System.Action<string> keep = SaveAndStay;
		document.Save = keep;
		System.Action closed = EditorClosed;
		document.Closed = closed;
		document.Docs = session.Docs;
		document.MostLength = PicassoAppearanceReader.MostLength;
		_editor.OpenDocument( document );
		_editor.Describe( "Appearance code", session.Subtitle, "Appearance code" );
		if ( session.FocusLine > 0 ) _editor.GoToLine( session.FocusLine );
		Show( session.Read( session.Source ) );
	}

	public override bool Hovered => _window.HasHovered;

	public override Sandbox.UI.Panel MouseOwner => _window;

	public override float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Escape: closes the reference, else goes back (puts back what you wore). Always true.</summary>
	public override bool Back()
	{
		if ( _editor.Reference.IsOpen )
		{
			_editor.Reference.Hide();
			return true;
		}

		GoBack();
		return true;
	}

	/// <summary>Goes back: what you wore shows again, nothing saved since the last Save is kept.</summary>
	public override void GoBack()
	{
		if ( _editor.IsOpen ) _editor.Close();
		else EditorClosed();
	}

	/// <summary>Saves the code as it is now and closes; false (staying open, the reason in the footer) on mistakes.</summary>
	public bool SaveAndClose()
	{
		if ( !Keep( _editor.Text ) ) return false;
		_saved = true;
		GoBack();
		return true;
	}

	void SaveAndStay( string text )
	{
		if ( !Keep( text ) ) return;
		_editor.MarkSaved();
		System.Action none = null;
		PicassoToasts.Show( this, _session.Note != "" ? _session.Note : "Saved", "info", "", none );
	}

	bool Keep( string text )
	{
		if ( _session.Save( text ) ) return true;
		_editor.ShowNote( _session.Note, true );
		return false;
	}

	PicassoFxError Check( string text )
	{
		var result = _session.Read( text );
		Show( result );
		return result.FirstError();
	}

	void Preview( string text )
	{
		_session.Preview( text );
		Show( _session.Read( text ) );
	}

	// The footer's note: the first mistake in plain words, else how it works; Save only without mistakes
	void Show( PicassoAppearanceResult result )
	{
		var good = result.IsGood;
		_editor.ShowNote( good ? "Shows on you as you type. Save keeps it; Go back puts back what you wore." : PicassoAppearanceSections.Summary( result.Errors ), !good );
		_editor.SetSaveEnabled( good, good ? "" : "Fix the mistakes first" );
	}

	void EditorClosed()
	{
		if ( _done ) return;
		_done = true;
		if ( !_saved ) _session.Revert();
		Delete( true );
		var finished = Finished;
		if ( finished is not null ) finished();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		// Taken away with the menu (closing it, a reload): nothing unsaved stays on
		if ( _done ) return;
		_done = true;
		if ( !_saved ) _session.Revert();
	}
}
