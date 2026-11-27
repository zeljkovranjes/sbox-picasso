/// <summary>
/// Appearance code in the menu: a sheet down the right edge (720px, the design system's sheet) holding the IDE
/// (<see cref="PicassoCodeEditor"/> in document mode) with the reference beside it when asked, so your character stays
/// in view on the left and shows the code as you type (<see cref="PicassoAppearanceCodeSession.Preview"/>, 0.4 s after
/// the last key). Header: what it is, the reference and "Go back" (Escape does the same: puts back what you wore).
/// Footer: the first mistake in plain words with its line and column, and Save (Ctrl+S keeps and stays open).
/// </summary>
public sealed class PicassoAppearanceCodePanel : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Code/PicassoAppearanceCodePanel.scss";
	const string EditorStyleSheetPath = "/Code/Features/Effects/PicassoEffectsPage.scss";
	// The sheet's width and the gaps round the reference beside it (UI units, as the stylesheet's)
	const float SheetWidth = 720f;
	const float ReferenceGap = 16f;
	const float ReferenceLeft = 128f;
	const float ReferenceWidth = 480f;

	PicassoAppearanceCodeSession _session;
	PicassoCodeEditor _editor;
	Sandbox.UI.Panel _sheet;
	Sandbox.UI.Label _problem;
	PicassoButton _save;
	PicassoIconButton _referenceButton;
	bool _saved;
	bool _done;
	float _referenceWidth = -1f;

	/// <summary>Told once when it has closed (saved or put back).</summary>
	public System.Action Finished { get; set; }

	/// <summary>The session it shows (probes read it).</summary>
	public PicassoAppearanceCodeSession Session => _session;

	/// <summary>The IDE (probes type into it).</summary>
	public PicassoCodeEditor Editor => _editor;

	public PicassoAppearanceCodePanel( PicassoAppearanceCodeSession session, PicassoEffectsSystem effects )
	{
		_session = session;
		StyleSheet.Load( EditorStyleSheetPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-appearance-code" );
		AddClass( "picasso-effects" );

		// The sheet: the design system's modal classes, without a layer, so the world beside it keeps the mouse
		_sheet = AddChild<Sandbox.UI.Panel>( "picasso-modal" );
		_sheet.AddClass( "size-sheet" );
		_sheet.AddClass( "code-sheet" );

		var header = _sheet.AddChild<Sandbox.UI.Panel>( "modal-header" );
		var titles = header.AddChild<Sandbox.UI.Panel>( "modal-titles" );
		titles.AddChild( new Sandbox.UI.Label( "Appearance code" ) ).AddClass( "code-type-line" );
		titles.AddChild( new Sandbox.UI.Label( session.Title ) ).AddClass( "modal-title" );
		var tools = header.AddChild<Sandbox.UI.Panel>( "modal-tools" );
		System.Action reference = ToggleReference;
		_referenceButton = tools.AddChild( new PicassoIconButton( "help", "Reference", "F1", reference ) );
		System.Action back = GoBack;
		header.AddChild( new PicassoButton( "Go back", "ghost", back ) );

		var subtitle = _sheet.AddChild( new Sandbox.UI.Label( session.Subtitle ) );
		subtitle.AddClass( "code-subtitle" );

		var body = _sheet.AddChild<Sandbox.UI.Panel>( "code-body" );
		_editor = body.AddChild( new PicassoCodeEditor( effects ) );
		AddChild( _editor.Reference );

		var footer = _sheet.AddChild<Sandbox.UI.Panel>( "modal-footer" );
		_problem = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_problem.AddClass( "code-problem" );
		System.Action save = () => { SaveAndClose(); };
		_save = footer.AddChild( new PicassoButton( "Save", "primary", save ) );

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
		if ( session.FocusLine > 0 ) _editor.GoToLine( session.FocusLine );
		Show( session.Read( session.Source ) );
	}

	/// <summary>Whether the mouse is over the sheet or the reference (the camera leaves it alone then).</summary>
	public bool Hovered => _sheet.HasHovered || (_editor.Reference.IsOpen && _editor.Reference.HasHovered);

	/// <summary>The sheet down the right edge (the menu centres your character in the space left of it).</summary>
	public Sandbox.UI.Panel Sheet => _sheet;

	/// <summary>The panel the mouse belongs to: the reference under it, else the sheet.</summary>
	public Sandbox.UI.Panel MouseOwner => _editor.Reference.IsOpen && _editor.Reference.HasHovered ? _editor.Reference : _sheet;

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
		System.Action none = null;
		PicassoToasts.Show( this, _session.Note != "" ? _session.Note : "Saved", "info", "", none );
	}

	bool Keep( string text )
	{
		if ( _session.Save( text ) ) return true;
		_problem.Text = _session.Note;
		_problem.SetClass( "error", true );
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

	// The footer: the first mistake in plain words, else how it works
	void Show( PicassoAppearanceResult result )
	{
		var good = result.IsGood;
		_problem.Text = good ? "Shows on you as you type. Save keeps it; Go back puts back what you wore." : PicassoAppearanceSections.Summary( result.Errors );
		_problem.SetClass( "error", !good );
		_save.SetEnabled( good, good ? "" : "Fix the mistakes first" );
	}

	void ToggleReference()
	{
		if ( _editor.Reference.IsOpen ) _editor.Reference.Hide();
		else _editor.Reference.Open( "Appearance code" );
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

	public override void Tick()
	{
		base.Tick();
		_referenceButton.Active = _editor.Reference.IsOpen;

		// The reference stands between the badges and the sheet, as wide as fits (480 at most)
		var width = Box.Rect.Width * ScaleFromScreen;
		var fits = MathF.Max( 0f, MathF.Min( ReferenceWidth, width - SheetWidth - ReferenceGap - ReferenceLeft ) );
		if ( fits != _referenceWidth )
		{
			_referenceWidth = fits;
			_editor.Reference.Style.Width = Sandbox.UI.Length.Pixels( fits );
			_editor.Reference.Style.Right = Sandbox.UI.Length.Pixels( SheetWidth + ReferenceGap );
		}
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
