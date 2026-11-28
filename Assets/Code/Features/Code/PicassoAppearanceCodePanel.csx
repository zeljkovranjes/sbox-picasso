/// <summary>
/// Appearance code in the menu: the IDE's floating window (<see cref="PicassoCodeEditor"/> in document mode) over the
/// 3D view, so your character stays in sight beside it and shows the code as you type
/// (<see cref="PicassoAppearanceCodeSession.Preview"/>, 0.4 s after the last key). The window can be moved, sized and
/// maximised like every code window (its place is shared and kept). Title bar: "Appearance code", what it edits, the
/// status chip, the green Save (only while something isn't saved; disabled with a reason on mistakes; Ctrl+S does the
/// same; it stays open) and Go back (Escape does the same: puts back what you wore since the last Save). Under the
/// toolbar the session's subtitle; in the footer the first mistake in plain words with its line and column. F1 opens
/// the reference pane on the appearance entries.
/// </summary>
public sealed class PicassoAppearanceCodePanel : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Code/PicassoAppearanceCodePanel.scss";

	PicassoAppearanceCodeSession _session;
	PicassoCodeEditor _editor;
	bool _saved;
	bool _done;

	/// <summary>Told once when it has closed (saved or put back).</summary>
	public System.Action Finished { get; set; }

	/// <summary>The session it shows (probes read it).</summary>
	public PicassoAppearanceCodeSession Session => _session;

	/// <summary>The IDE window (probes type into it, move and size it).</summary>
	public PicassoCodeEditor Editor => _editor;

	public PicassoAppearanceCodePanel( PicassoAppearanceCodeSession session, PicassoEffectsSystem effects )
	{
		_session = session;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-appearance-code" );

		_editor = AddChild( new PicassoCodeEditor( effects ) );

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

	/// <summary>Whether the mouse is over the window (the camera leaves it alone then).</summary>
	public bool Hovered => _editor.HasHovered;

	/// <summary>The panel the mouse belongs to: the window (its reference pane included).</summary>
	public Sandbox.UI.Panel MouseOwner => _editor;

	/// <summary>
	/// How far (screen pixels) the menu shifts your character from the screen's middle: into the middle of the wider
	/// free side beside the window, from <paramref name="from"/> (the right of the menu's buttons) on a screen
	/// <paramref name="width"/> pixels wide.
	/// </summary>
	public float CharacterShift( float from, float width ) => _editor.FreeMiddle( from ) - width * 0.5f;

	/// <summary>Escape: closes the reference, else goes back (puts back what you wore). Always true.</summary>
	public bool Back()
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
	public void GoBack()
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
