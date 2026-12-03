/// <summary>
/// The IDE, a floating window over the 3D view (your character stays in sight beside it), for a library effect's
/// script or any other code (<see cref="OpenDocument"/>: appearance code, workshop forks), in the C#-style language.
/// - The window: a title bar (its title: what it edits, or an effect's name; a Close button at its right end, as
///   Escape) to drag it by (double-click: maximise or restore), edges and corners to size it (520 × 340 at least, the
///   screen at most), always whole on screen; where it stands and its size are kept on this machine
///   (<see cref="PicassoCodeEditorFrame"/>, <c>picasso/code-window.json</c>), shared by every place that opens code.
///   The toolbar under it holds the tools and the green Save (only while something isn't saved). Escape (or the menu's
///   back arrow, or Close) closes it, putting back what isn't saved.
/// - The code: line numbers, colours by kind (keywords, names, numbers, texts, comments, library names), a swatch
///   before every colour written (click it: a picker writes the colour back in the same form, live), the bracket
///   matching the one at the caret marked, smart editing (indents, pairs, Tab / Shift+Tab) and its own undo.
/// - Folding (<see cref="PicassoCodeFolds"/>, shown by <see cref="PicassoCodeEntry"/>): data (long texts, new[] { … }
///   of texts and numbers), { } blocks and // sections fold to a muted chip ("[ 74 KB data ]"); data starts folded.
///   Chevrons in the gutter, a click on a chip, Ctrl+Shift+[ / Ctrl+Shift+], Ctrl+K Ctrl+0 / Ctrl+K Ctrl+J and the
///   right-click menu fold and unfold; what is folded is kept per document while the game runs. Display only: the
///   text, saving, mistakes, find, undo and the clipboard are the full text's.
/// - Help while typing: completion (library names, members after a dot, your own names, keywords; each with its
///   signature and a doc line; Ctrl+Space asks), signature help inside a call, docs when the mouse rests on a word (an
///   error's message on an underlined one), the word at the caret's signature in the status bar, F1 / "More" for the
///   reference (<see cref="PicassoCodeReference"/>), a pane inside the window beside the code.
/// - Ctrl+F find (match case, whole word, next / previous, every match marked), Ctrl+H replace (one or all),
///   Ctrl+G go to line, Ctrl+/ comment lines, Alt+Shift+F format, F12 or Ctrl+click go to definition, Ctrl+S save.
/// - Compiles 0.4 s after the last key: a mistake is underlined with its message in the status bar (click: go there);
///   a good script runs on your character at once (the live preview; the worn copy steps aside). Everything typed is
///   saved at the same moment. An old-syntax script (opened or pasted) is upgraded in place.
/// </summary>
public sealed class PicassoCodeEditor : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Effects/PicassoCodeEditor.scss";
	const string FramePath = "picasso/code-window.json";
	const float CompileDelaySeconds = 0.4f;
	const float HoverAfter = 0.45f;
	const float HoverCloseAfter = 0.5f;
	// A swatch's size and the gap between swatches in the gutter, in the UI's units; a completion row's height (the stylesheet's)
	const float SwatchSize = 10f;
	const float SwatchGap = 4f;
	const float CompletionRowHeight = 28f;
	// A fold chevron's size in the gutter (the stylesheet's .fold-mark)
	const float ChevronSize = 16f;
	// Colours are painted over the shown lines in sight and this many characters each side (all of a shorter text)
	const int PaintMargin = 600;
	// The full read of the text (tokens, declarations, colour literals, folds) waits this long after the last key; until
	// then colours and folds follow the edits by shifting (no read a keystroke)
	const float RereadDelaySeconds = 0.25f;
	// The read of the text runs in one call up to this many characters, else one step a frame (lexer, declarations,
	// colours, colour literals, folds), so a long paste never runs past Breen's instruction limit in one call. Over the
	// most a document may hold (an effect's 16 KB) it isn't read at all: plain text
	const int StepsAbove = 8000;
	// The least room an error's words get beside their line before they go under it
	const float ErrorRoom = 200f;
	// The code's text size (UI px): as the stylesheet has it, and how small and big Ctrl+- / Ctrl+= take it
	const float DefaultCodeSize = 13f;
	const float LeastCodeSize = 9f;
	const float MostCodeSize = 28f;

	PicassoEffectsSystem _effects;
	PicassoFxLibrary _library;
	PicassoFxDocs _docs;
	PicassoFxHighlighter _highlighter;
	PicassoFxColourLiterals _colourFinder;
	PicassoFxCompleter _completer;
	PicassoFxOutline _outline = new PicassoFxOutline();
	// The read under way a step a frame (StepsAbove): the next step (0: none), the text it reads, and what it read so far
	int _step;
	string _stepSource = "";
	PicassoFxLexer _stepLexer = new PicassoFxLexer();
	PicassoFxOutline _stepOutline = new PicassoFxOutline();
	PicassoCodeColourRuns _stepRuns;
	List<PicassoFxColourLiteral> _stepColours;
	// The text is too long to read: shown plain
	bool _plain;
	PicassoFxLexer _lexer = new PicassoFxLexer();
	PicassoFxFormatter _formatter = new PicassoFxFormatter();
	PicassoCodeColourRuns _runs = new PicassoCodeColourRuns();
	// The shown places last painted, and frames left to hold the sideways scroll to the text (after edits and folds)
	int _paintFrom;
	int _paintTo;
	int _clampFrames;
	// A full read is owed (edits since the last one only shifted colours and folds)
	bool _reread;
	// Where the mouse was when the hover's place was last looked up
	Vector2 _hoverMouse = new Vector2( -1f, -1f );
	// The size the footer last showed (characters)
	int _sizeShown = -1;
	// A line kept where it stands on screen while folds change above or at it (the chevron clicked, the caret's line)
	int _anchorAt = -1;
	float _anchorTop;
	int _anchorFrames;
	List<PicassoFxColourLiteral> _colours = new List<PicassoFxColourLiteral>();
	// The parts that can fold (after each read) and the gutter's chevrons beside the shown ones
	List<PicassoCodeFold> _regions = new List<PicassoCodeFold>();
	List<Sandbox.UI.Panel> _chevrons = new List<Sandbox.UI.Panel>();
	List<PicassoCodeFold> _chevronFolds = new List<PicassoCodeFold>();
	// The fold version the numbers, colours and memory last followed
	int _foldsSeen = -1;
	int _numbersVersion = -1;
	// Ctrl+K was pressed: the next key finishes the chord (Ctrl+0 fold all data, Ctrl+J unfold all)
	bool _chord;
	// What is folded in each document (and which data was opened) lives on PicassoMenuSystem while the game runs

	int _index = -1;
	string _id = "";
	// The document open instead of a library effect (OpenDocument), or null
	PicassoCodeDocument _document;

	Sandbox.UI.TextEntry _name;
	Sandbox.UI.Label _kind;
	Sandbox.UI.Label _subtitle;
	Sandbox.UI.Label _note;
	PicassoIconButton _save;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	PicassoIconButton _referenceButton;
	PicassoIconButton _maximise;
	PicassoIconButton _overlayButton;
	bool _canUndo = true;
	bool _canRedo = true;
	// Where the window stands (UI units), and the screen it was last fitted to
	PicassoCodeEditorFrame _frame;
	float _screenWidth;
	float _screenHeight;
	// What the host keeps clear on the left (PicassoWindowArea), and the clear side the frame was last fitted with
	System.Func<float> _area;
	float _clearLeft;
	bool _referenceShown;
	// Docked (Dock): it fills its parent (a workspace's dock), no title bar, grips or place of its own
	bool _docked;
	bool _ownerBarShown;
	// The reference entry it opens on the first time with no word at the caret ("" for none)
	string _referenceHome = "";
	Sandbox.UI.Panel _findBar;
	Sandbox.UI.Panel _replaceRow;
	Sandbox.UI.Label _findLabel;
	PicassoCodeEntry _findEntry;
	PicassoCodeEntry _replaceEntry;
	Sandbox.UI.Label _caseToggle;
	Sandbox.UI.Label _wordToggle;
	Sandbox.UI.Label _findCount;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _gutter;
	Sandbox.UI.Label _numbers;
	PicassoCodeEntry _code;
	Sandbox.UI.Panel _completion;
	Sandbox.UI.Panel _completionList;
	Sandbox.UI.Label _completionDoc;
	Sandbox.UI.Panel _signature;
	Sandbox.UI.Label _signatureText;
	Sandbox.UI.Panel _hover;
	Sandbox.UI.Label _hoverTitle;
	Sandbox.UI.Label _hoverDoc;
	Sandbox.UI.Label _hoverExample;
	List<PicassoColourSwatch> _swatches = new List<PicassoColourSwatch>();
	Sandbox.UI.Label _inlineError;
	bool _light;
	Sandbox.UI.Label _position;
	Sandbox.UI.Label _status;
	Sandbox.UI.Label _size;
	Sandbox.UI.Label _caretDoc;
	Sandbox.UI.Label _printed;

	string _source = "";
	string _nameText = "";
	// What was last saved (opened, or kept by Save): the Save icon shows while the text or name differ
	string _savedSource = "";
	string _savedName = "";
	bool _dirty;
	bool _dirtyShown = true;
	int _lines = -1;
	bool _pending;
	bool _compiles;
	float _changedAt;
	bool _restyle;
	int _placeFrames;
	// The line GoToLine asked for, shown once the editor is laid out; 0 for none
	int _goToLine;
	float _placedScroll = float.NaN;
	string _shownStatus = "";
	string _shownCaretDoc = "";
	int _lastCaret = -1;
	int _bracketA = -1;
	int _bracketB = -1;
	PicassoEffectRun _shownRun;

	// The first mistake: where it is in the text and what it says
	int _errorOffset = -1;
	int _errorLength;
	int _errorLine;
	string _errorText = "";

	// Completion and signature help
	List<PicassoFxCompletion> _items = new List<PicassoFxCompletion>();
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	int _picked;
	int _wordStart;
	bool _assist;

	// Hover help
	int _hoverAt = -1;
	float _hoverMovedAt;
	bool _hoverShown;
	int _hoverStart;
	int _hoverEnd;
	int _hoverShownAt = -1;
	float _hoverLeftAt = -1f;
	string _hoverKey = "";

	// Find: "find", "replace", "line" or "" (closed)
	string _findMode = "";
	bool _matchCase;
	bool _wholeWord;
	List<int> _matches = new List<int>();
	int _match = -1;
	string _query = "";

	// The colour literal being picked, by where it starts
	int _picking = -1;

	/// <summary>The reference, a pane inside the window beside the code (F1 / the Reference tool toggles it).</summary>
	public PicassoCodeReference Reference { get; private set; }

	/// <summary>Whether what is typed (or an effect's name) differs from what was last saved.</summary>
	public bool HasUnsavedChanges => IsOpen && _dirty;

	/// <summary>Where the window stands and how big it is, in the UI's units (probes read it).</summary>
	public PicassoCodeEditorFrame Frame => _frame;

	public PicassoCodeEditor( PicassoEffectsSystem effects )
	{
		_effects = effects;
		_library = effects.Names;
		_docs = new PicassoFxDocs( _library );
		_highlighter = new PicassoFxHighlighter( _library );
		_colourFinder = new PicassoFxColourLiterals( _library );
		_completer = new PicassoFxCompleter( _library, _docs );
		_lexer.Tolerant = true;
		AddClass( "code-editor" );
		AddClass( "code-window" );
		StyleSheet.Load( StyleSheetPath );
		_frame = LoadFrame();

		// The title bar: the grip under it moves the window; what is on it stays clickable
		var titleBar = AddChild<Sandbox.UI.Panel>( "window-title" );
		titleBar.AddChild( new PicassoCodeEditorGrip( this, 0, 0 ) );
		// The window's title: what a document is ("Appearance code"), or an effect's name (type to rename it)
		_kind = titleBar.AddChild( new Sandbox.UI.Label( "Code" ) );
		_kind.AddClass( "window-kind" );
		_name = titleBar.AddChild( new Sandbox.UI.TextEntry() );
		_name.AddClass( "name-entry" );
		_name.Tooltip = "Its name: type to rename it";
		_name.TooltipClass = "picasso-tooltip";
		titleBar.AddChild<Sandbox.UI.Panel>( "window-spacer" );
		// Close, the title bar's last thing: as Escape and the menu's back arrow (what isn't saved is put back)
		System.Action close = Close;
		titleBar.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "window-close" );
		var header = AddChild<Sandbox.UI.Panel>( "editor-header" );
		var tools = header.AddChild<Sandbox.UI.Panel>( "tools" );
		System.Action undo = UndoEdit;
		_undo = tools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = RedoEdit;
		_redo = tools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		tools.AddChild<Sandbox.UI.Panel>( "tool-gap" );
		System.Action find = OpenFindBar;
		tools.AddChild( new PicassoIconButton( "search", "Find, replace (Ctrl+H), go to line (Ctrl+G)", "Ctrl+F", find ) );
		System.Action comment = ToggleComment;
		tools.AddChild( new PicassoIconButton( "code", "Comment the lines out, or back in", "Ctrl+/", comment ) );
		System.Action format = FormatSource;
		tools.AddChild( new PicassoIconButton( "sort", "Format: indent and space it the house way", "Alt+Shift+F", format ) );
		// Save: green, the group's last tool, shown only while something isn't saved
		System.Action save = Save;
		_save = tools.AddChild( new PicassoIconButton( "save", "Save", "Ctrl+S", save ) );
		_save.AddClass( "window-save" );
		header.AddChild<Sandbox.UI.Panel>( "window-spacer" );
		var side = header.AddChild<Sandbox.UI.Panel>( "tools" );
		// The authoring overlay over your own effects while this window is open (effects only)
		System.Action overlay = ToggleOverlay;
		_overlayButton = side.AddChild( new PicassoIconButton( "overlay", "Overlay: joints, layers, emit shapes and what each effect uses, shown to you only", "", overlay ) );
		System.Action reference = ToggleReference;
		_referenceButton = side.AddChild( new PicassoIconButton( "help", "Reference: everything a script can use, with examples", "F1", reference ) );
		System.Action maximise = ToggleMaximised;
		_maximise = side.AddChild( new PicassoIconButton( "frame", "Maximise (double-click the title bar)", "", maximise ) );

		_subtitle = AddChild( new Sandbox.UI.Label( "" ) );
		_subtitle.AddClass( "window-subtitle" );
		BuildFindBar();
		// The owner's own row of controls (play, scrub, time), hidden while empty
		OwnerBar = AddChild<Sandbox.UI.Panel>( "owner-bar" );
		OwnerBar.SetClass( "hidden", true );

		var main = AddChild<Sandbox.UI.Panel>( "window-main" );
		_body = main.AddChild<Sandbox.UI.Panel>( "code-body" );
		_gutter = _body.AddChild<Sandbox.UI.Panel>( "gutter" );
		_numbers = _gutter.AddChild( new Sandbox.UI.Label( "1" ) );
		_numbers.AddClass( "numbers" );
		_code = _body.AddChild( new PicassoCodeEntry() );
		_code.AddClass( "code" );
		_code.MakeCode();
		System.Func<string, bool> keys = CodeKey;
		_code.Keys = keys;
		System.Action<int> definition = GoToDefinition;
		_code.CtrlClicked = definition;
		System.Action foldMenu = FoldMenu;
		_code.RightClicked = foldMenu;
		System.Action<string> tooLong = TooLong;
		_code.Refused = tooLong;

		_completion = _body.AddChild<Sandbox.UI.Panel>( "popup" );
		_completion.AddClass( "completion" );
		_completionList = _completion.AddChild<Sandbox.UI.Panel>( "completion-list" );
		_completionDoc = _completion.AddChild( new Sandbox.UI.Label( "" ) );
		_completionDoc.AddClass( "completion-doc" );

		_signature = _body.AddChild<Sandbox.UI.Panel>( "popup" );
		_signature.AddClass( "signature" );
		_signatureText = _signature.AddChild( new Sandbox.UI.Label( "" ) );
		_signatureText.AddClass( "signature-text" );

		_hover = _body.AddChild<Sandbox.UI.Panel>( "popup" );
		_hover.AddClass( "hover" );
		_hoverTitle = _hover.AddChild( new Sandbox.UI.Label( "" ) );
		_hoverTitle.AddClass( "hover-title" );
		_hoverDoc = _hover.AddChild( new Sandbox.UI.Label( "" ) );
		_hoverDoc.AddClass( "hover-doc" );
		_hoverExample = _hover.AddChild( new Sandbox.UI.Label( "" ) );
		_hoverExample.AddClass( "hover-example" );
		var more = _hover.AddChild( new Sandbox.UI.Label( "More…" ) );
		more.AddClass( "hover-more" );
		System.Action openMore = OpenHoverReference;
		more.AddEventListener( "onclick", openMore );

		// A mistake's words beside its line (or under it when the line is long); click: go there
		_inlineError = _body.AddChild( new Sandbox.UI.Label( "" ) );
		_inlineError.AddClass( "inline-error" );
		_inlineError.TooltipClass = "picasso-tooltip";
		System.Action toMistake = JumpToError;
		_inlineError.AddEventListener( "onclick", toMistake );

		Reference = main.AddChild( new PicassoCodeReference( _library, _docs ) );
		System.Action<string> insert = InsertText;
		Reference.InsertExample = insert;
		System.Action<string> tryExample = TryExample;
		Reference.TryExample = tryExample;

		var footer = AddChild<Sandbox.UI.Panel>( "editor-footer" );
		var bar = footer.AddChild<Sandbox.UI.Panel>( "status-bar" );
		_position = bar.AddChild( new Sandbox.UI.Label( "Ln 1, Col 1" ) );
		_position.AddClass( "status-item" );
		_status = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "status" );
		System.Action toError = JumpToError;
		_status.AddEventListener( "onclick", toError );
		// What the last action said (Formatted, Saved, a Print, …), beside the size
		_printed = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_printed.AddClass( "printed" );
		_size = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_size.AddClass( "status-item" );
		// The word at the caret's signature and doc: a line of its own, only when there is one
		_caretDoc = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_caretDoc.AddClass( "caret-doc" );
		_caretDoc.SetClass( "hidden", true );
		_note = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_note.AddClass( "window-note" );

		// The edges and corners size it (hidden while maximised)
		AddChild( new PicassoCodeEditorGrip( this, -1, 0 ) );
		AddChild( new PicassoCodeEditorGrip( this, 1, 0 ) );
		AddChild( new PicassoCodeEditorGrip( this, 0, -1 ) );
		AddChild( new PicassoCodeEditorGrip( this, 0, 1 ) );
		AddChild( new PicassoCodeEditorGrip( this, -1, -1 ) );
		AddChild( new PicassoCodeEditorGrip( this, 1, -1 ) );
		AddChild( new PicassoCodeEditorGrip( this, -1, 1 ) );
		AddChild( new PicassoCodeEditorGrip( this, 1, 1 ) );

		HidePopups();
		SetClass( "hidden", true );
	}

	Sandbox.UI.Label Tool( Sandbox.UI.Panel parent, string text, string tip, System.Action action )
	{
		var tool = parent.AddChild( new Sandbox.UI.Label( text ) );
		tool.AddClass( "tool" );
		tool.Tooltip = tip;
		tool.AddEventListener( "onclick", action );
		return tool;
	}

	void BuildFindBar()
	{
		_findBar = AddChild<Sandbox.UI.Panel>( "find-bar" );
		var row = _findBar.AddChild<Sandbox.UI.Panel>( "find-row" );
		_findLabel = row.AddChild( new Sandbox.UI.Label( "Find" ) );
		_findLabel.AddClass( "find-label" );
		_findEntry = row.AddChild( new PicassoCodeEntry() );
		_findEntry.AddClass( "find-entry" );
		_findEntry.IsCode = false;
		System.Func<string, bool> findKeys = FindKey;
		_findEntry.Keys = findKeys;
		_caseToggle = Tool( row, "Aa", "Match case", ToggleCase );
		_wordToggle = Tool( row, "W", "Whole word", ToggleWord );
		_findCount = row.AddChild( new Sandbox.UI.Label( "" ) );
		_findCount.AddClass( "find-count" );
		System.Action previous = FindPrevious;
		row.AddChild( new PicassoIconButton( "chevron-up", "Previous match", "Shift+Enter", previous ) );
		System.Action next = FindNextMatch;
		row.AddChild( new PicassoIconButton( "chevron-down", "Next match", "Enter", next ) );
		Tool( row, "Replace", "Show replace (Ctrl+H); Esc closes the bar", OpenReplaceBar );

		_replaceRow = _findBar.AddChild<Sandbox.UI.Panel>( "find-row" );
		var with = _replaceRow.AddChild( new Sandbox.UI.Label( "With" ) );
		with.AddClass( "find-label" );
		_replaceEntry = _replaceRow.AddChild( new PicassoCodeEntry() );
		_replaceEntry.AddClass( "find-entry" );
		_replaceEntry.IsCode = false;
		System.Func<string, bool> replaceKeys = ReplaceKey;
		_replaceEntry.Keys = replaceKeys;
		Tool( _replaceRow, "Replace", "Replace this match (Enter)", ReplaceOne );
		Tool( _replaceRow, "All", "Replace every match", ReplaceAll );
		_findBar.SetClass( "hidden", true );
	}

	public bool IsOpen => _index >= 0 || _document is not null;

	/// <summary>An empty row between the toolbar and the code for the document's owner (play, a scrub slider, the time); hidden while empty, cleared when a document opens or the window closes.</summary>
	public Sandbox.UI.Panel OwnerBar { get; private set; }

	/// <summary>Whether it fills its parent (<see cref="Dock"/>).</summary>
	public bool IsDocked => _docked;

	/// <summary>
	/// Makes it fill its parent instead of floating: no title bar, grips, maximise or kept place (a workspace's dock
	/// holds it; the workspace shows the name). Call once, before opening anything.
	/// </summary>
	public void Dock()
	{
		_docked = true;
		AddClass( "docked" );
		_maximise.SetClass( "hidden", true );
	}

	/// <summary>
	/// Replaces the whole text as one undo step (as pasting would), the caret at the start; a document hears
	/// <see cref="PicassoCodeDocument.Changed"/> as after typing. A text over the document's most is refused as a paste
	/// is (<see cref="PicassoCodeDocument.TooLong"/>, else the footer says so): false.
	/// </summary>
	public bool ReplaceText( string text )
	{
		if ( !IsOpen ) return false;
		text = text ?? "";
		if ( text.Length > DocumentMost() )
		{
			TooLong( text );
			return false;
		}
		_code.Rewrite( text );
		_code.PutCaret( 0 );
		var now = _code.Source;
		if ( now != _source ) TextChanged( now );
		return true;
	}

	/// <summary>
	/// Puts <paramref name="text"/> in as one undo step, changing only what differs and keeping the caret near where it
	/// was (another editor of the same text changed it, e.g. the Effects workspace's controls). Nothing is told back.
	/// </summary>
	public void SyncText( string text )
	{
		if ( !IsOpen ) return;
		text = text ?? "";
		if ( text == _code.Source ) return;
		_code.Rewrite( text );
		var now = _code.Source;
		if ( now == _source ) return;
		TextChanged( now );
		// What it was told is already its owner's: no Changed for it
		_pending = false;
		Compile();
	}

	/// <summary>The text as typed now (a document's <see cref="PicassoCodeDocument.Changed"/> follows 0.4 s behind).</summary>
	public string Text => _code.Source;

	/// <summary>
	/// The values texts take inside quotes (completion, "did you mean"), this window's own: a document's owner adds its
	/// sets here (a weapon skin's part, finish and design names) beside the language's.
	/// </summary>
	public PicassoFxValueSets Values => _docs.Values;

	/// <summary>Opens library effect <paramref name="index"/>'s script (upgraded first if it is in the old syntax).</summary>
	public void Open( int index )
	{
		if ( IsOpen ) Close();
		_index = index;
		_id = _effects.Library.Effects[index].Id;
		var source = _effects.EffectSource( index );
		var upgraded = _effects.Library.Upgrade( source );
		if ( upgraded != source )
		{
			_effects.SetSource( index, upgraded );
			source = upgraded;
		}

		_code.MostLength = DocumentMost();
		_code.LoadText( source );
		_code.ScrollOffset = Vector2.Zero;
		_source = _code.Source;
		_nameText = _effects.EffectName( index );
		_name.Text = _nameText;
		MarkSaved();
		_lines = -1;
		_lastCaret = -1;
		_errorOffset = -1;
		ForgetReading();
		Analyse();
		RestoreFolds();
		Numbers();
		_effects.Editing = _id;
		ShowAs( "Effect code", false );
		HidePopups();
		CloseFind();
		Compile();
		SetClass( "hidden", false );
		_code.Focus();
		_placeFrames = 5;
	}

	/// <summary>
	/// Opens <paramref name="document"/> (any code besides a library effect): the same IDE, with its own check, live
	/// changes, save and close (see <see cref="PicassoCodeDocument"/>) and its reference entries; no effects library,
	/// compile, preview or save.
	/// </summary>
	public void OpenDocument( PicassoCodeDocument document )
	{
		if ( IsOpen ) Close();
		if ( document is null ) return;
		_document = document;
		OwnerBar.DeleteChildren( true );
		_docs.SetExtra( document.Docs );
		_code.MostLength = DocumentMost();
		_code.LoadText( document.Source ?? "" );
		_code.ScrollOffset = Vector2.Zero;
		_source = _code.Source;
		_nameText = document.Title ?? "";
		_name.Text = _nameText;
		MarkSaved();
		_lines = -1;
		_lastCaret = -1;
		_errorOffset = -1;
		ForgetReading();
		Analyse();
		RestoreFolds();
		Numbers();
		ShowAs( "Code", true );
		HidePopups();
		CloseFind();
		Compile();
		SetClass( "hidden", false );
		_code.Focus();
		_placeFrames = 5;
	}

	/// <summary>
	/// Closes, putting back what isn't saved (the back arrow, Escape): an effect's preview stops and what you wear shows again
	/// (its library script as last saved); a document hears Closed (its owner puts back what isn't saved). The reference
	/// hides with it.
	/// </summary>
	public void Close()
	{
		if ( !IsOpen ) return;
		var hadFocus = HasFocus;
		var document = _document;
		if ( document is not null )
		{
			_document = null;
			_docs.SetExtra( null );
		}
		else
		{
			_effects.StopPreview();
			_effects.Editing = null;
		}

		_pending = false;
		_index = -1;
		HidePopups();
		Reference.Hide();
		OwnerBar.DeleteChildren( true );
		SetClass( "reference-only", false );
		SetClass( "hidden", true );
		if ( document is not null && document.Closed is not null ) document.Closed.Invoke();
		// Nothing kept of the text once closed (after its owner was told, who may still read Text, unless it opened
		// something else meanwhile): the entry emptied (its undo with it), the read and the matches dropped. Not while
		// the editor is being deleted (a page's OnDeleted closing it): its parts may already be gone
		if ( !IsOpen && !Leaving() )
		{
			_code.LoadText( "" );
			_source = "";
			_savedSource = "";
			_step = 0;
			_stepSource = "";
			_matches.Clear();
			ForgetReading();
		}
		// The keyboard goes to the nearest panel above that takes it (the menu's view), as a blurred entry's does
		if ( !hadFocus ) return;
		for ( var above = Parent; above is not null; above = above.Parent )
		{
			if ( !above.AcceptsFocus ) continue;
			above.Focus();
			return;
		}
	}

	// The editor (or a panel above it) is being deleted, or its text entry is gone
	bool Leaving()
	{
		if ( !_code.IsValid() || _code.IsDeleting ) return true;
		for ( Sandbox.UI.Panel panel = this; panel is not null; panel = panel.Parent )
			if ( !panel.IsValid() || panel.IsDeleting ) return true;
		return false;
	}

	/// <summary>Whether the window shows (code open, or the reference alone).</summary>
	public bool IsShown => !HasClass( "hidden" );

	/// <summary>Whether the mouse is over the window (its reference pane included).</summary>
	public bool Hovered => IsShown && HasHovered;

	// ---- The window

	// Opened as an effect or a document: the title bar's parts, no note or subtitle until the owner gives one, and
	// the window where it was left (another editor may have moved it since), fitted to the screen
	void ShowAs( string kind, bool document )
	{
		_kind.Text = kind;
		SetClass( "reference-only", false );
		_kind.SetClass( "hidden", !document );
		_overlayButton.SetClass( "hidden", document );
		_name.SetClass( "hidden", document );
		_subtitle.Text = "";
		_subtitle.SetClass( "hidden", true );
		_note.Text = "";
		_note.SetClass( "hidden", true );
		_save.SetEnabled( true, "" );
		var tryable = !document || _document.TryExample is not null;
		Reference.SetTryable( tryable, document ? "Shows this example until you type again or go back" : "Runs this example on your character" );
		_dirtyShown = !_dirty;
		_referenceHome = "";
		_frame = LoadFrame();
		_screenWidth = -1f;
		FitToScreen();
		UseTextSize();
		// The reference pane as it was left (kept with the window's place)
		if ( _frame.ReferenceOpen && !Reference.IsOpen ) Reference.Open( null );
		else if ( !_frame.ReferenceOpen && Reference.IsOpen ) Reference.Hide();
	}

	// ---- Text size (Ctrl+= / Ctrl+- / Ctrl+0), kept with the window's place

	void Zoom( int step )
	{
		var size = step == 0 ? DefaultCodeSize : Math.Clamp( CodeSize() + step, LeastCodeSize, MostCodeSize );
		_frame.CodeSize = size;
		UseTextSize();
		SaveFrame();
		_printed.Text = $"Text {size} px";
	}

	float CodeSize() => _frame.CodeSize > 0f ? _frame.CodeSize : DefaultCodeSize;

	// The code and its line numbers share size and line height (20 px lines for 13 px text)
	void UseTextSize()
	{
		var size = CodeSize();
		var line = MathF.Round( size * 20f / 13f );
		_code.SetTextSize( size, line );
		_numbers.Style.FontSize = Sandbox.UI.Length.Pixels( size );
		_numbers.Style.LineHeight = Sandbox.UI.Length.Pixels( line );
		_placeFrames = Math.Max( _placeFrames, 3 );
	}

	/// <summary>
	/// What the window edits (its title bar's first words, e.g. "Appearance code"), a line under the toolbar ("" for
	/// none), and the reference entry it opens on the first time (null or "" for the caret's word).
	/// </summary>
	public void Describe( string kind, string subtitle, string referenceHome )
	{
		_kind.Text = kind ?? "";
		_subtitle.Text = subtitle ?? "";
		_subtitle.SetClass( "hidden", string.IsNullOrEmpty( subtitle ) );
		_referenceHome = referenceHome ?? "";
	}

	/// <summary>A line in the footer from the owner (its mistakes in plain words, how it works); "" hides it.</summary>
	public void ShowNote( string text, bool error )
	{
		_note.Text = text ?? "";
		_note.SetClass( "hidden", string.IsNullOrEmpty( text ) );
		_note.SetClass( "error", error );
	}

	/// <summary>Enables the title bar's Save, or disables it with the reason as its tooltip.</summary>
	public void SetSaveEnabled( bool enabled, string reason ) => _save.SetEnabled( enabled, reason );

	/// <summary>Whether it covers the whole screen.</summary>
	public bool IsMaximised => _frame.Maximised;

	/// <summary>Maximised, or back to where it was (as a double-click on the title bar does); kept.</summary>
	public void ToggleMaximised()
	{
		if ( _docked ) return;
		_frame.ToggleMaximised();
		UseFrame();
		SaveFrame();
		if ( IsOpen ) _code.Focus();
	}

	/// <summary>Moves the window's top-left corner to (<paramref name="left"/>, <paramref name="top"/>) in the UI's units, held whole on screen; kept.</summary>
	public void MoveTo( float left, float top )
	{
		_frame.Grab();
		_frame.MoveBy( left - _frame.Left, top - _frame.Top, _screenWidth, _screenHeight );
		UseFrame();
		SaveFrame();
	}

	/// <summary>Sizes the window from its bottom-right corner to <paramref name="width"/> × <paramref name="height"/> UI units (held to the least size and the screen); kept.</summary>
	public void SizeTo( float width, float height )
	{
		_frame.Grab();
		_frame.SizeBy( width - _frame.Width, height - _frame.Height, 1, 1, _screenWidth, _screenHeight );
		UseFrame();
		SaveFrame();
	}

	/// <summary>
	/// Where your character should stand (screen pixels, as the menu's boxes): the middle of the wider free side beside
	/// the window, from <paramref name="from"/> (the right of the menu's buttons) to the screen's right edge.
	/// </summary>
	public float FreeMiddle( float from )
	{
		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var origin = Parent is not null ? Parent.Box.Rect.Left : 0f;
		return origin + _frame.FreeMiddle( (from - origin) / scale, _screenWidth ) * scale;
	}

	/// <summary>A grip's drag starts (<see cref="PicassoCodeEditorGrip"/>).</summary>
	public void GripStarted()
	{
		_frame.Grab();
		AddClass( "dragging" );
	}

	/// <summary>A grip was dragged (<paramref name="dx"/>, <paramref name="dy"/>) UI units since it started: the title bar moves the window, an edge or corner sizes it.</summary>
	public void GripMoved( PicassoCodeEditorGrip grip, float dx, float dy )
	{
		if ( grip.Sideways == 0 && grip.Upwards == 0 ) _frame.MoveBy( dx, dy, _screenWidth, _screenHeight );
		else _frame.SizeBy( dx, dy, grip.Sideways, grip.Upwards, _screenWidth, _screenHeight );
		UseFrame();
	}

	/// <summary>A grip's drag ended: the place is kept, the keyboard goes back to the code.</summary>
	public void GripEnded()
	{
		RemoveClass( "dragging" );
		SaveFrame();
		if ( IsOpen ) _code.Focus();
	}

	// The screen in the UI's units (the window's parent covers it) and the side its host keeps clear (the menu's
	// back arrow, wordmark and section rail, as PicassoWindow does); a change (another resolution, the rail growing)
	// fits the window again
	void FitToScreen()
	{
		if ( _docked ) return;
		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var size = Parent is not null ? Parent.Box.Rect.Size : Vector2.Zero;
		if ( size.x <= 0f || size.y <= 0f ) size = Screen.Size;
		var width = size.x / scale;
		var height = size.y / scale;
		var clear = ClearLeft( scale );
		if ( width == _screenWidth && height == _screenHeight && clear == _clearLeft ) return;
		_screenWidth = width;
		_screenHeight = height;
		_clearLeft = clear;
		_frame.KeepClearLeft( clear );
		_frame.Fit( width, height );
		UseFrame();
	}

	// The host's clear side in UI units from the parent's left (0 with none), rounded so layout jitter refits nothing
	float ClearLeft( float scale )
	{
		if ( _area is null ) _area = PicassoWindowArea.For( this );
		if ( _area is null ) return 0f;
		var origin = Parent is not null ? Parent.Box.Rect.Left : 0f;
		return MathF.Max( MathF.Round( (_area() - origin) / scale ), 0f );
	}

	// The frame on screen: its place and size, or the whole screen when maximised
	void UseFrame()
	{
		if ( _docked ) return;
		var maximised = _frame.Maximised;
		SetClass( "maximised", maximised );
		var area = _frame.AreaLeft( _screenWidth );
		Style.Left = Sandbox.UI.Length.Pixels( maximised ? area : _frame.Left );
		Style.Top = Sandbox.UI.Length.Pixels( maximised ? 0f : _frame.Top );
		Style.Width = Sandbox.UI.Length.Pixels( maximised ? _screenWidth - area : _frame.Width );
		Style.Height = Sandbox.UI.Length.Pixels( maximised ? _screenHeight : _frame.Height );
		if ( _maximise.Active != maximised )
		{
			_maximise.Active = maximised;
			_maximise.Rename( maximised ? "Restore (double-click the title bar)" : "Maximise (double-click the title bar)" );
		}
		// The swatches and popups follow the text's new place
		_placeFrames = Math.Max( _placeFrames, 3 );
	}

	static PicassoCodeEditorFrame LoadFrame()
	{
		try
		{
			if ( FileSystem.Data.FileExists( FramePath ) )
			{
				var loaded = Json.Deserialize<PicassoCodeEditorFrame>( FileSystem.Data.ReadAllText( FramePath ) );
				if ( loaded is not null ) return loaded;
			}
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso: couldn't read " + FramePath + ": " + e.Message );
		}
		return new PicassoCodeEditorFrame();
	}

	void SaveFrame()
	{
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( FramePath, Json.Serialize( _frame ) );
	}

	// The reference pane: the tool marked while it shows, the code's overlays placed again for the narrower code
	void ShowReferenceState()
	{
		var open = Reference.IsOpen;
		if ( open == _referenceShown ) return;
		_referenceShown = open;
		_referenceButton.Active = open;
		SetClass( "with-reference", open );
		_placeFrames = Math.Max( _placeFrames, 3 );
		// Kept for the next opening, while code is open (closing the window hides it without forgetting)
		if ( IsOpen && _frame.ReferenceOpen != open )
		{
			_frame.ReferenceOpen = open;
			SaveFrame();
		}
	}

	/// <summary>Turns the authoring overlay over your own effects on or off (drawn only while this window is open; never for others).</summary>
	public void ToggleOverlay()
	{
		var world = _effects.Scene.GetSystem<PicassoFxWorldSystem>();
		if ( world is null ) return;
		world.OverlayOn = !world.OverlayOn;
		_overlayButton.Active = world.OverlayOn;
	}

	/// <summary>
	/// Opens the reference pane (at the caret's word, else where it was), or closes it. With no code open the window
	/// shows the reference alone, and goes when the reference is closed.
	/// </summary>
	public void ToggleReference()
	{
		if ( Reference.IsOpen )
		{
			Reference.Hide();
			return;
		}

		if ( !IsOpen )
		{
			_kind.Text = "Reference";
			_kind.SetClass( "hidden", false );
			SetClass( "reference-only", true );
			_frame = LoadFrame();
			_screenWidth = -1f;
			FitToScreen();
			SetClass( "hidden", false );
			Reference.Open( null );
			return;
		}

		OpenReferenceAtCaret();
	}

	/// <summary>
	/// Keeps what is typed (the green Save, Ctrl+S): an effect's script and name go into the library; a document's owner
	/// is told (<see cref="PicassoCodeDocument.Save"/>) and calls <see cref="MarkSaved"/> once it kept it.
	/// </summary>
	public void Save()
	{
		if ( !IsOpen ) return;
		var text = _code.Source;
		if ( text != _source ) TextChanged( text );
		_pending = true;
		Settle();
		Compile();
		if ( _document is not null )
		{
			if ( _document.Save is not null ) _document.Save.Invoke( _source );
			return;
		}

		_effects.SetSource( _index, _source );
		if ( PicassoEffectLibrary.CleanName( _nameText ) != _effects.EffectName( _index ) ) _effects.Rename( _index, _nameText );
		MarkSaved();
		_printed.Text = "Saved";
	}

	/// <summary>What is typed now counts as saved: the Save icon goes (a document's owner calls it when its Save kept the text).</summary>
	public void MarkSaved()
	{
		_savedSource = _code.Source;
		_savedName = _nameText;
		_dirty = false;
	}

	public override void Tick()
	{
		base.Tick();
		if ( !IsOpen )
		{
			// The reference alone: the window follows the screen, and goes with the reference
			if ( !HasClass( "reference-only" ) ) return;
			FitToScreen();
			ShowReferenceState();
			if ( Reference.IsOpen ) return;
			SetClass( "reference-only", false );
			SetClass( "hidden", true );
			return;
		}

		FitToScreen();

		// The library may have changed under it (a delete): find the effect again by id
		if ( _document is null )
		{
			_index = _effects.Library.IndexOf( _id );
			if ( _index < 0 )
			{
				_effects.StopPreview();
				_effects.Editing = null;
				HidePopups();
				Reference.Hide();
				SetClass( "hidden", true );
				return;
			}
		}

		var text = _code.Source;
		if ( text != _source ) TextChanged( text );
		if ( _reread && RealTime.Now - _changedAt > RereadDelaySeconds ) Analyse();
		StepReading();
		if ( _code.Folds.FoldVersion != _foldsSeen ) FoldsChanged();

		var name = _name.Text ?? "";
		if ( name != _nameText )
		{
			_nameText = name;
			_dirty = _source != _savedSource || _nameText != _savedName;
		}

		if ( _pending && RealTime.Now - _changedAt > CompileDelaySeconds )
		{
			Settle();
			Compile();
		}

		if ( _dirty != _dirtyShown )
		{
			_dirtyShown = _dirty;
			_save.SetClass( "hidden", !_dirty );
		}

		TickCaret();
		if ( _assist )
		{
			_assist = false;
			Assist();
		}

		if ( (_findMode == "find" || _findMode == "replace") && _findEntry.Source != _query ) Search();
		TickHover();
		ShowRun();
		if ( _code.HasUndo != _canUndo )
		{
			_canUndo = _code.HasUndo;
			_undo.SetEnabled( _canUndo, "Nothing to undo" );
		}
		if ( _code.HasRedo != _canRedo )
		{
			_canRedo = _code.HasRedo;
			_redo.SetEnabled( _canRedo, "Nothing to redo" );
		}
		var light = InLightTheme();
		if ( light != _light )
		{
			_light = light;
			_code.UsePalette( light );
			_restyle = true;
		}
		if ( _restyle ) Restyle();
		ShowReferenceState();
		TickOverlays();
		var owned = OwnerBar.HasChildren;
		if ( owned != _ownerBarShown )
		{
			_ownerBarShown = owned;
			OwnerBar.SetClass( "hidden", !owned );
		}
	}

	// Whether the menu around it shows the light theme
	bool InLightTheme()
	{
		for ( var panel = Parent; panel is not null; panel = panel.Parent )
		{
			if ( panel.HasClass( "theme-light" ) ) return true;
			if ( panel.HasClass( "theme-dark" ) ) return false;
		}
		return false;
	}

	void TextChanged( string text )
	{
		// Pasted (or typed) in the old syntax: upgraded in place, as one step undo takes back
		if ( _document is null && PicassoFxMigration.IsOld( text ) )
		{
			var upgraded = _effects.Library.Upgrade( text );
			if ( upgraded != text )
			{
				_code.Rewrite( upgraded );
				text = _code.Source;
				_printed.Text = "Upgraded from the old syntax";
			}
		}

		// Completion follows typing (one character more), not undo, replace or a picked colour
		var typed = text.Length == _source.Length + 1;
		var was = _source;
		_source = text;
		_pending = true;
		_changedAt = RealTime.Now;
		_dirty = _source != _savedSource || _nameText != _savedName;
		_errorOffset = -1;
		Follow( was, text );
		_hoverMouse = new Vector2( -1f, -1f );
		Numbers();
		if ( _findMode == "find" || _findMode == "replace" ) Search();
		_assist = typed;
		if ( !typed ) CloseCompletion();
		HideHover();
		_placeFrames = 3;
		_clampFrames = 3;
	}

	// An edit, followed without reading the text: colours, folds and colour literals after it move, the ones it falls in
	// stretch; the full read comes RereadDelaySeconds after the last key
	void Follow( string was, string now )
	{
		var most = Math.Min( was.Length, now.Length );
		var suffix = PicassoCodeFoldView.CommonSuffix( was, now, most );
		var start = PicassoCodeFoldView.CommonPrefix( was, now, most - suffix );
		var oldEnd = was.Length - suffix;
		var newEnd = now.Length - suffix;
		var delta = newEnd - oldEnd;
		_runs.Shift( start, oldEnd, newEnd );
		foreach ( var region in _regions )
		{
			if ( oldEnd <= region.Start )
			{
				region.Start += delta;
				region.End += delta;
			}
			else if ( start < region.End ) region.End = Math.Max( region.Start, region.End + delta );
		}
		foreach ( var literal in _colours ) if ( literal.Start >= oldEnd ) literal.Start += delta;
		_reread = true;
		_restyle = true;
	}

	// The tolerant read of the text: tokens, declarations, colours by kind, colour literals, the parts that fold. A long
	// text is read a step a frame (StepReading); one over the document's most is not read at all
	void Analyse()
	{
		_reread = false;
		var plain = _source.Length > MostLength();
		if ( plain != _plain )
		{
			_plain = plain;
			_printed.Text = plain ? "Long text: shown plain" : "";
		}
		if ( plain )
		{
			_step = 0;
			ForgetReading();
			return;
		}
		if ( _source.Length > StepsAbove )
		{
			_stepSource = _source;
			_step = 1;
			return;
		}

		_step = 0;
		_lexer.Read( _source );
		_outline.Read( _source, _lexer.Tokens );
		_runs = _highlighter.Runs( _source, _lexer );
		_colours = _colourFinder.Find( _lexer.Tokens );
		Commit( PicassoCodeFolds.Find( _source, _lexer.Tokens, _lexer.CommentStarts, _lexer.CommentLengths ) );
	}

	// The most characters it reads and colours: the document's, else an effect's, and never over an effect's 16 KB
	// (colour spans over a long text cost the engine far too much memory)
	int MostLength() => _document is not null && _document.MostLength > 0 ? Math.Min( _document.MostLength, PicassoFxCompiler.MaxSourceLength ) : PicassoFxCompiler.MaxSourceLength;

	// The most characters the text may have: the document's, else an effect's (the footer's size, and a paste's limit)
	int DocumentMost() => _document is not null && _document.MostLength > 0 ? _document.MostLength : PicassoFxCompiler.MaxSourceLength;

	// A paste (or a ReplaceText) of <paramref name="text"/> that would make the text longer than the most: refused. A
	// document that takes long text (TooLong) is handed it and says what happens; else the footer says why, with its note
	void TooLong( string text )
	{
		System.Action<string> owner = null;
		if ( _document is not null ) owner = _document.TooLong;
		if ( owner is not null )
		{
			owner.Invoke( text ?? "" );
			return;
		}
		var note = _document is null ? "" : _document.TooLongNote ?? "";
		_printed.Text = $"Too long to paste: the most is {DocumentMost()} characters" + (note == "" ? "" : ". " + note);
	}

	// One step of a long text's read a frame; the last puts it all in place at once. A change meanwhile starts it again
	void StepReading()
	{
		if ( _step == 0 ) return;
		if ( _stepSource != _source )
		{
			_step = 0;
			_reread = true;
			return;
		}

		var step = _step;
		_step++;
		if ( step == 1 )
		{
			_stepLexer.Tolerant = true;
			_stepLexer.Read( _stepSource );
		}
		else if ( step == 2 ) _stepOutline.Read( _stepSource, _stepLexer.Tokens );
		else if ( step == 3 ) _stepRuns = _highlighter.Runs( _stepSource, _stepLexer );
		else if ( step == 4 ) _stepColours = _colourFinder.Find( _stepLexer.Tokens );
		else
		{
			_step = 0;
			var regions = PicassoCodeFolds.Find( _stepSource, _stepLexer.Tokens, _stepLexer.CommentStarts, _stepLexer.CommentLengths );
			var lexer = _lexer;
			_lexer = _stepLexer;
			_stepLexer = lexer;
			var outline = _outline;
			_outline = _stepOutline;
			_stepOutline = outline;
			_runs = _stepRuns;
			_colours = _stepColours;
			_stepRuns = null;
			_stepColours = null;
			Commit( regions );
		}
	}

	void Commit( List<PicassoCodeFold> regions )
	{
		_regions = regions;
		_code.Regions = _regions;
		_restyle = true;
		_placeFrames = Math.Max( _placeFrames, 2 );
	}

	// Nothing read: no colours, colour literals, folds or declarations (another text opens, or one too long to read)
	void ForgetReading()
	{
		_runs = new PicassoCodeColourRuns();
		_colours = new List<PicassoFxColourLiteral>();
		_outline = new PicassoFxOutline();
		Commit( new List<PicassoCodeFold>() );
	}

	// Told the text 0.4 s after the last change: a document's live preview (an effect's is its compile); nothing is saved
	void Settle()
	{
		if ( !_pending ) return;
		_pending = false;
		if ( _document is not null && _document.Changed is not null ) _document.Changed.Invoke( _source );
	}

	// Compiles what is typed; a good script replaces the preview on the character. A document is checked by its owner
	void Compile()
	{
		if ( _document is not null )
		{
			var check = _document.Check;
			var mistake = check is null ? null : check.Invoke( _source );
			_compiles = mistake is null;
			if ( mistake is null ) ClearError();
			else MarkError( mistake.Line, mistake.Column, mistake.Message, $"Line {mistake.Line}:{mistake.Column}  {mistake.Message}" );
			return;
		}

		var program = _effects.Compile( _source );
		_compiles = program.IsGood;
		if ( !_compiles )
		{
			var error = program.Errors[0];
			MarkError( error.Line, error.Column, error.Message, $"Line {error.Line}:{error.Column}  {error.Message}" );
			return;
		}

		_effects.ShowPreview( _source );
		_shownRun = null;
	}

	// The mistake at line:column, underlined over its word (or one character)
	void MarkError( int line, int column, string message, string status )
	{
		var start = PicassoFxCodeText.OffsetOfLine( _source, line );
		var at = Math.Clamp( start + Math.Max( 0, column - 1 ), 0, _source.Length );
		var end = PicassoFxCodeText.WordEnd( _source, at );
		if ( column <= 0 )
		{
			// A whole line (a fault while running): its text, without the indent
			at = start + PicassoFxCodeText.Indentation( _source, start ).Length;
			end = PicassoFxCodeText.LineEnd( _source, start );
		}

		if ( at >= _source.Length && _source.Length > 0 ) at = _source.Length - 1;
		_errorOffset = at;
		_errorLength = Math.Max( 1, end - at );
		_errorLine = line;
		_errorText = message;
		Say( status, true );
		_restyle = true;
	}

	// No mistake: the underline goes and the footer says nothing
	void ClearError()
	{
		if ( _errorOffset >= 0 ) _restyle = true;
		_errorOffset = -1;
		_errorLine = 0;
		_errorText = "";
		Say( "", false );
	}

	void JumpToError()
	{
		if ( _errorOffset < 0 ) return;
		JumpTo( _errorOffset, _errorOffset + _errorLength );
	}

	// The preview's state: its build or run error, what it printed
	void ShowRun()
	{
		var most = DocumentMost();
		if ( _source.Length != _sizeShown )
		{
			_sizeShown = _source.Length;
			_size.Text = $"{Kilobytes( _source.Length )} of {most / 1024} KB";
		}
		_size.SetClass( "over", _source.Length > most );
		if ( _document is not null ) return;
		var run = _effects.Preview;
		if ( run is null || !run.IsBuilt || !_compiles || _pending ) return;

		if ( run.Error is not null )
		{
			if ( _errorLine != run.ErrorLine || _errorText != run.Error ) MarkError( run.ErrorLine, 0, run.Error, $"Line {run.ErrorLine}  {run.Error}" );
		}
		else ClearError();

		var printed = run.Printed;
		if ( printed.Count > 0 ) _printed.Text = "Print: " + printed[printed.Count - 1];
	}

	static string Kilobytes( int characters )
	{
		var tenths = (int)Math.Round( characters / 102.4 );
		return (tenths / 10) + "." + (tenths % 10);
	}

	void Say( string message, bool isError )
	{
		if ( message == _shownStatus ) return;
		_shownStatus = message;
		_status.Text = message;
		_status.SetClass( "error", isError );
	}

	// One true number per shown line in the gutter (folded lines skipped), rebuilt only when the shown lines or the folds change
	void Numbers()
	{
		var view = _code.Folds;
		var count = view.ShownLines();
		if ( count == _lines && view.FoldVersion == _numbersVersion ) return;
		_lines = count;
		_numbersVersion = view.FoldVersion;
		_numbers.Text = view.LineNumbers();
	}

	// ---- The caret: its place, the bracket it is at, the signature of its word

	void TickCaret()
	{
		var caret = _code.CaretAt;
		if ( caret == _lastCaret ) return;
		_lastCaret = caret;
		_position.Text = $"Ln {PicassoCodeFolds.Breaks( _source, 0, Math.Clamp( caret, 0, _source.Length ) ) + 1}, Col {PicassoFxCodeText.ColumnOf( _source, caret )}";

		var bracket = PicassoFxCodeText.MatchingBracket( _source, caret );
		var at = bracket < 0 ? -1 : caret < _source.Length && "(){}[]".IndexOf( _source[caret] ) >= 0 ? caret : caret - 1;
		if ( bracket != _bracketB || at != _bracketA )
		{
			_bracketA = at;
			_bracketB = bracket;
			_restyle = true;
		}

		if ( _items.Count > 0 && (caret < _wordStart || caret > PicassoFxCodeText.WordEnd( _source, _wordStart )) ) CloseCompletion();

		var entry = _completer.DocAt( _source, caret > 0 && !PicassoFxCodeText.IsWordCharacter( caret < _source.Length ? _source[caret] : ' ' ) ? caret - 1 : caret );
		var doc = entry is null ? "" : entry.Signature + ": " + entry.Summary;
		if ( doc != _shownCaretDoc )
		{
			_shownCaretDoc = doc;
			_caretDoc.Text = doc;
			_caretDoc.SetClass( "hidden", doc == "" );
		}

		ShowSignature();
	}

	// ---- Colours

	// Colours only the shown text in sight and PaintMargin characters each side (nothing folded away is touched), the
	// mistake, find matches and the matching brackets over them; a chip shows what is inside its fold
	void Restyle()
	{
		_restyle = false;
		var view = _code.Folds;
		var shownLength = view.Display.Length;
		var from = 0;
		var to = shownLength;
		if ( shownLength > PaintMargin * 2 )
		{
			var top = VisibleShown( true );
			var bottom = VisibleShown( false );
			if ( top < 0 || bottom < 0 )
			{
				top = view.ToDisplay( Math.Clamp( _code.CaretAt, 0, _source.Length ) );
				bottom = top;
			}
			from = Math.Max( 0, top - PaintMargin );
			to = Math.Min( shownLength, bottom + PaintMargin );
		}

		_paintFrom = from;
		_paintTo = to;
		var marks = new List<int>();
		if ( _errorOffset >= 0 )
		{
			marks.Add( _errorOffset );
			marks.Add( PicassoCodeEntry.ErrorBit );
		}
		if ( _query.Length > 0 )
		{
			for ( int m = 0; m < _matches.Count; m++ )
			{
				marks.Add( _matches[m] );
				marks.Add( m == _match ? PicassoCodeEntry.CurrentBit : PicassoCodeEntry.MatchBit );
			}
		}

		var keys = view.WindowKeys( _runs, from, to, PicassoCodeEntry.ChipKind, marks );
		if ( _errorOffset >= 0 ) Mark( keys, from, _errorOffset, _errorOffset + _errorLength, PicassoCodeEntry.ErrorBit );
		if ( _query.Length > 0 )
			for ( int m = 0; m < _matches.Count; m++ )
				Mark( keys, from, _matches[m], _matches[m] + _query.Length, m == _match ? PicassoCodeEntry.CurrentBit : PicassoCodeEntry.MatchBit );
		if ( _bracketA >= 0 ) Mark( keys, from, _bracketA, _bracketA + 1, PicassoCodeEntry.CurrentBit );
		if ( _bracketB >= 0 ) Mark( keys, from, _bracketB, _bracketB + 1, PicassoCodeEntry.CurrentBit );
		_code.Paint( keys, from );
	}

	// Full places <paramref name="start"/> to <paramref name="end"/> take <paramref name="bit"/> where they show inside the painted keys (a folded one marks its chip instead)
	void Mark( int[] keys, int from, int start, int end, int bit )
	{
		var view = _code.Folds;
		if ( view.IsHidden( start ) ) return;
		var a = Math.Max( view.ToDisplay( start ), from );
		var b = Math.Min( view.ToDisplay( Math.Min( end, _source.Length ) ), from + keys.Length );
		for ( int i = a; i < b; i++ ) keys[i - from] |= bit;
	}

	// The shown place at the top (or bottom) of the code in sight; -1 before it is laid out
	int VisibleShown( bool top )
	{
		var box = _code.Box.Rect;
		if ( box.Height <= 0f ) return -1;
		return _code.ShownOffsetAt( new Vector2( box.Left + 24f, top ? box.Top + 2f : box.Bottom - 2f ) );
	}

	// After edits and folds: the sideways scroll held to the widest shown line, with the caret's column in sight
	void ClampScroll( float scale )
	{
		var box = _code.Box.Rect;
		if ( box.Width <= 0f ) return;
		var most = MathF.Max( 0f, _code.TextWidth + 28f * scale - box.Width );
		var x = Math.Clamp( _code.ScrollOffset.x, 0f, most );
		var caret = _code.RectAt( _code.CaretAt );
		if ( caret.Height > 0f )
		{
			var left = box.Left + 10f * scale;
			var right = box.Right - 18f * scale;
			if ( caret.Left < left ) x -= left - caret.Left;
			else if ( caret.Right > right ) x += caret.Right - right;
			x = Math.Clamp( x, 0f, most );
		}
		if ( x != _code.ScrollOffset.x ) _code.ScrollOffset = new Vector2( x, _code.ScrollOffset.y );
	}

	// What is folded, in words: "4 data parts, 1 block folded" ("Nothing is folded")
	string FoldedSummary()
	{
		var data = 0;
		var blocks = 0;
		var sections = 0;
		foreach ( var fold in _code.Folds.Folded )
		{
			if ( fold.Kind == PicassoCodeFold.KindData ) data++;
			else if ( fold.Kind == PicassoCodeFold.KindBlock ) blocks++;
			else sections++;
		}
		var parts = new List<string>();
		if ( data > 0 ) parts.Add( data == 1 ? "1 data part" : data + " data parts" );
		if ( blocks > 0 ) parts.Add( blocks == 1 ? "1 block" : blocks + " blocks" );
		if ( sections > 0 ) parts.Add( sections == 1 ? "1 section" : sections + " sections" );
		return parts.Count == 0 ? "Nothing is folded" : string.Join( ", ", parts ) + " folded";
	}

	// ---- Keys

	bool CodeKey( string key )
	{
		// Ctrl+K started a chord: Ctrl+0 folds all data, Ctrl+J unfolds all (anything else ends it)
		if ( _chord )
		{
			_chord = false;
			switch ( key )
			{
				case "ctrl+0":
				case "ctrl+pad_0":
				case "ctrl+kp_0":
				case "0":
					FoldAllData();
					return true;
				case "ctrl+j":
				case "j":
					UnfoldAll();
					return true;
			}
		}

		if ( key == "ctrl+k" )
		{
			_chord = true;
			return true;
		}

		if ( _items.Count > 0 )
		{
			switch ( key )
			{
				case "up": MovePick( -1 ); return true;
				case "down": MovePick( 1 ); return true;
				case "pageup": MovePick( -8 ); return true;
				case "pagedown": MovePick( 8 ); return true;
				case "enter":
				case "pad_enter":
				case "tab":
					// The key can come in the same frame as the letter typed before it, ahead of this panel's tick: the
					// list follows the text as it is now first (and lets the key through when nothing is left to offer)
					if ( _code.Source != _source )
					{
						TextChanged( _code.Source );
						_assist = false;
						Assist();
					}
					if ( _items.Count == 0 ) break;
					Accept( _picked );
					return true;
				case "escape":
				case "onescape":
					CloseCompletion();
					return true;
			}
		}

		switch ( key )
		{
			case "ctrl+space": ShowCompletions( true ); return true;
			case "ctrl+f": OpenFind( "find" ); return true;
			case "ctrl+h": OpenFind( "replace" ); return true;
			case "ctrl+g": OpenFind( "line" ); return true;
			case "f3": FindNext( 1 ); return true;
			case "shift+f3": FindNext( -1 ); return true;
			case "f12": GoToDefinition( _code.CaretAt ); return true;
			case "f1": OpenReferenceAtCaret(); return true;
			case "ctrl+/":
			case "ctrl+slash":
			case "ctrl+divide":
			case "ctrl+kp_divide":
				ToggleComment();
				return true;
			case "alt+shift+f":
				FormatSource();
				return true;
			case "ctrl+s":
				Save();
				return true;
			case "ctrl+=":
			case "ctrl+equal":
			case "ctrl+equals":
			case "ctrl+shift+=":
			case "ctrl+shift+equal":
			case "ctrl+shift+equals":
			case "ctrl+plus":
			case "ctrl+pad_plus":
			case "ctrl+kp_plus":
				Zoom( 1 );
				return true;
			case "ctrl+-":
			case "ctrl+minus":
			case "ctrl+pad_minus":
			case "ctrl+kp_minus":
				Zoom( -1 );
				return true;
			case "ctrl+0":
			case "ctrl+pad_0":
			case "ctrl+kp_0":
				Zoom( 0 );
				return true;
			case "ctrl+shift+lbracket":
			case "ctrl+shift+[":
			case "ctrl+shift+{":
				FoldHere();
				return true;
			case "ctrl+shift+rbracket":
			case "ctrl+shift+]":
			case "ctrl+shift+}":
				UnfoldHere();
				return true;
			case "escape":
			case "onescape":
				// The editor's own things first; with none open the menu's back gets the Escape (the reference first)
				if ( !_hoverShown && _picking < 0 && !_signature.HasClass( "shown" ) && _findMode == "" ) return false;
				HideHover();
				ClosePicker();
				_signature.SetClass( "shown", false );
				if ( _findMode != "" ) CloseFind();
				return true;
		}

		return false;
	}

	void UndoEdit()
	{
		_code.UndoStep();
		_code.Focus();
	}

	void RedoEdit()
	{
		_code.RedoStep();
		_code.Focus();
	}

	void ToggleComment()
	{
		var from = _code.SelectionFrom;
		var to = _code.SelectionTo;
		_code.Rewrite( PicassoFxCodeText.ToggleComment( _source, from, to ) );
		_code.Focus();
	}

	// The script in the house style (lines, comments and texts kept), as one step undo takes back; refused while its
	// brackets don't pair or it doesn't read
	void FormatSource()
	{
		var formatted = _formatter.Format( _source );
		if ( formatted is null )
		{
			_printed.Text = "Fix the mistakes to format it";
			return;
		}

		if ( formatted == _source )
		{
			_printed.Text = "Already formatted";
			return;
		}

		var line = PicassoFxCodeText.LineOf( _source, Math.Clamp( _code.CaretAt, 0, _source.Length ) );
		_code.Rewrite( formatted );
		var at = PicassoFxCodeText.OffsetOfLine( _code.Source, Math.Clamp( line, 1, PicassoFxCodeText.LineCount( _code.Source ) ) );
		JumpTo( at, at );
		_printed.Text = "Formatted";
		_code.Focus();
	}

	// ---- Completion and signature help

	// After an edit: completion follows the word being typed (not in comments or texts)
	void Assist()
	{
		var caret = _code.CaretAt;
		var before = caret > 0 && caret <= _source.Length ? _source[caret - 1] : ' ';
		var inside = caret > 0 ? _runs.ClassAt( caret - 1 ) : PicassoFxHighlighter.Plain;
		if ( inside == PicassoFxHighlighter.Comment || inside == PicassoFxHighlighter.Text ) CloseCompletion();
		else if ( PicassoFxCodeText.IsWordCharacter( before ) || before == '.' ) ShowCompletions( false );
		else CloseCompletion();
		ShowSignature();
	}

	void ShowCompletions( bool asked )
	{
		var caret = _code.CaretAt;
		_items = _completer.At( _source, caret, _outline, asked );
		_wordStart = _completer.WordStart;
		_completionList.DeleteChildren( true );
		_rows = new List<Sandbox.UI.Panel>();
		for ( int i = 0; i < _items.Count; i++ )
		{
			var item = _items[i];
			var row = _completionList.AddChild<Sandbox.UI.Panel>( "completion-row" );
			var badge = row.AddChild( new Sandbox.UI.Label( Badge( item.Kind ) ) );
			badge.AddClass( "completion-kind" );
			badge.AddClass( "kind-" + Badge( item.Kind ) );
			// A named colour (Color.Red) shows its colour
			if ( _library.Colours.ContainsKey( item.Key ) )
			{
				var swatch = row.AddChild<Sandbox.UI.Panel>( "completion-swatch" );
				swatch.Style.BackgroundColor = _library.Colours[item.Key];
			}
			var label = row.AddChild( new Sandbox.UI.Label( item.Label ) );
			label.AddClass( "completion-label" );
			var detail = row.AddChild( new Sandbox.UI.Label( Short( item.Detail, 48 ) ) );
			detail.AddClass( "completion-detail" );
			int which = i;
			System.Action accept = () => Accept( which );
			row.AddEventListener( "onclick", accept );
			_rows.Add( row );
		}

		_picked = 0;
		_completion.SetClass( "shown", _items.Count > 0 );
		ShowPicked();
	}

	// A letter for what a completion is: f function, m member, k keyword, t type, c constant, v variable, e event, i input
	static string Badge( int kind )
	{
		switch ( kind )
		{
			case PicassoFxDoc.KindFunction: return "f";
			case PicassoFxDoc.KindMethod: return "m";
			case PicassoFxDoc.KindProperty: return "p";
			case PicassoFxDoc.KindKeyword: return "k";
			case PicassoFxDoc.KindType: return "t";
			case PicassoFxDoc.KindConstant:
			case PicassoFxDoc.KindChoice:
			case PicassoFxDoc.KindShape:
				return "c";
			case PicassoFxDoc.KindInput: return "i";
			case PicassoFxDoc.KindEvent: return "e";
		}

		return "v";
	}

	static string Short( string text, int most ) => text is null ? "" : text.Length <= most ? text : text.Substring( 0, most - 1 ) + "…";

	void MovePick( int step )
	{
		_picked = Math.Clamp( _picked + step, 0, _items.Count - 1 );
		ShowPicked();
	}

	// The picked row marked and scrolled into view, its doc line under the list
	void ShowPicked()
	{
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "picked", i == _picked );
		_completionDoc.Text = _picked < _items.Count ? Short( _items[_picked].Summary, 220 ) : "";

		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var shown = _completionList.Box.Rect.Height / scale;
		if ( shown <= 0f ) return;
		var top = _picked * CompletionRowHeight;
		var scroll = _completionList.ScrollOffset.y / scale;
		if ( top < scroll ) scroll = top;
		else if ( top + CompletionRowHeight > scroll + shown ) scroll = top + CompletionRowHeight - shown;
		_completionList.ScrollOffset = new Vector2( 0f, scroll * scale );
	}

	void Accept( int index )
	{
		if ( index < 0 || index >= _items.Count ) return;
		// From the text as it is now, not as the list was made: the whole word at the caret is replaced
		var edit = _completer.Accept( _code.Source, _code.CaretAt, _items[index], PicassoCodeEntry.Indent );
		CloseCompletion();
		_code.ReplaceRange( edit.Start, edit.End, edit.Text );
		_code.PutCaret( edit.Caret );
		_code.Focus();
	}

	void CloseCompletion()
	{
		_items = new List<PicassoFxCompletion>();
		_completion.SetClass( "shown", false );
	}

	// Inside a library call: its signature over the caret, the argument being typed marked
	void ShowSignature()
	{
		var entry = _items.Count > 0 ? null : _completer.CallAt( _source, _code.CaretAt );
		_signature.SetClass( "shown", entry is not null );
		if ( entry is null ) return;
		_signatureText.Text = entry.Signature + "   (argument " + (_completer.Argument + 1) + ")";
	}

	// ---- Hover help

	void TickHover()
	{
		// Looked up only when the mouse moved (or the text changed under it): an idle tick asks the text nothing
		var at = -1;
		if ( _code.HasHovered )
		{
			var mouse = Mouse.Position;
			if ( mouse != _hoverMouse )
			{
				_hoverMouse = mouse;
				at = _code.OffsetAt( mouse );
			}
			else at = _hoverAt;
		}
		if ( at != _hoverAt )
		{
			_hoverAt = at;
			_hoverMovedAt = RealTime.Now;
		}

		if ( _hoverShown )
		{
			var overPopup = _hover.HasHovered;
			var overWord = at >= _hoverStart && at < _hoverEnd;
			if ( overPopup || overWord ) _hoverLeftAt = -1f;
			else if ( _hoverLeftAt < 0f ) _hoverLeftAt = RealTime.Now;
			else if ( RealTime.Now - _hoverLeftAt > HoverCloseAfter ) HideHover();
			return;
		}

		if ( at < 0 || at == _hoverShownAt || RealTime.Now - _hoverMovedAt < HoverAfter ) return;
		_hoverShownAt = at;
		ShowHover( at );
	}

	void ShowHover( int at )
	{
		if ( _reread ) Analyse();
		var start = PicassoFxCodeText.WordStart( _source, at );
		var end = PicassoFxCodeText.WordEnd( _source, at );
		var title = "";
		var doc = "";
		var example = "";
		_hoverKey = "";

		if ( _errorOffset >= 0 && at >= _errorOffset && at < _errorOffset + _errorLength )
		{
			title = $"Line {_errorLine}";
			doc = _errorText;
			start = _errorOffset;
			end = _errorOffset + _errorLength;
		}
		else
		{
			var kind = _runs.ClassAt( at );
			if ( end <= start || kind == PicassoFxHighlighter.Comment || kind == PicassoFxHighlighter.Text || kind == PicassoFxHighlighter.Number ) return;
			var word = _source.Substring( start, end - start );
			var afterDot = start > 0 && _source[start - 1] == '.';
			var own = afterDot ? -1 : _outline.Find( word, at );
			if ( own >= 0 )
			{
				title = _outline.Describe( own );
				doc = _outline.Kinds[own] == PicassoFxOutline.KindFunction ? "Your function: F12 or Ctrl+click goes to it" : "Your variable: F12 or Ctrl+click goes to where it is made";
			}
			else
			{
				var entry = _completer.DocAt( _source, at );
				if ( entry is null ) return;
				title = entry.Signature;
				doc = entry.Summary;
				example = entry.Example;
				_hoverKey = entry.Key;
			}
		}

		_hoverStart = start;
		_hoverEnd = end;
		_hoverTitle.Text = Short( title, 120 );
		_hoverDoc.Text = Short( doc, 400 );
		_hoverExample.Text = Short( example, 400 );
		_hoverExample.SetClass( "hidden", example == "" );
		_hover.SetClass( "has-more", _hoverKey != "" );
		_hover.SetClass( "shown", true );
		_hoverShown = true;
		_hoverLeftAt = -1f;
		_placeFrames = 2;
	}

	void HideHover()
	{
		_hoverShown = false;
		_hover.SetClass( "shown", false );
	}

	void OpenHoverReference()
	{
		OpenReference( _hoverKey );
		HideHover();
	}

	void OpenReferenceAtCaret()
	{
		var caret = _code.CaretAt;
		var key = _completer.KeyAt( _source, caret > 0 && !PicassoFxCodeText.IsWordCharacter( caret < _source.Length ? _source[caret] : ' ' ) ? caret - 1 : caret );
		OpenReference( key );
	}

	void OpenReference( string key )
	{
		if ( key == "" && _referenceHome != "" ) key = _referenceHome;
		_referenceHome = "";
		Reference.Open( key == "" ? null : key );
	}

	// ---- Go to definition

	void GoToDefinition( int at )
	{
		if ( _reread ) Analyse();
		var start = PicassoFxCodeText.WordStart( _source, at );
		var end = PicassoFxCodeText.WordEnd( _source, at );
		if ( end <= start ) return;
		var word = _source.Substring( start, end - start );
		var key = _completer.KeyAt( _source, at );
		var afterDot = start > 0 && _source[start - 1] == '.';
		var own = afterDot ? -1 : _outline.Find( word, at );
		if ( own >= 0 )
		{
			JumpTo( _outline.Offsets[own], _outline.Offsets[own] + word.Length );
			_printed.Text = "Definition: " + _outline.Describe( own );
			return;
		}

		if ( _docs.Find( key ) is not null )
		{
			OpenReference( key );
			return;
		}

		_printed.Text = $"'{word}' isn't declared in this script";
	}

	void JumpTo( int start, int end )
	{
		_code.Focus();
		_code.SelectRange( start, end );
		_lastCaret = -1;
	}

	// ---- Inserting from the reference

	void InsertText( string text )
	{
		var at = _code.SelectionFrom;
		var lineStart = PicassoFxCodeText.LineStart( _source, at );
		var prefix = _source.Substring( lineStart, at - lineStart ).Trim().Length == 0 ? "" : "\n";
		_code.ReplaceRange( at, _code.SelectionTo, prefix + text + "\n" );
		_code.Focus();
	}

	void TryExample( string text )
	{
		if ( _document is null )
		{
			_effects.ShowPreview( text );
			return;
		}
		var tryExample = _document.TryExample;
		if ( tryExample is not null ) tryExample.Invoke( text );
	}

	// ---- Find, replace and go to line

	void OpenFindBar() => OpenFind( "find" );

	void OpenReplaceBar() => OpenFind( _findMode == "replace" ? "find" : "replace" );

	void OpenFind( string mode )
	{
		_findMode = mode;
		_findBar.SetClass( "hidden", false );
		_replaceRow.SetClass( "hidden", mode != "replace" );
		_findLabel.Text = mode == "line" ? "Line" : "Find";
		_caseToggle.SetClass( "hidden", mode == "line" );
		_wordToggle.SetClass( "hidden", mode == "line" );
		if ( mode == "line" ) _findEntry.LoadText( "" );
		else
		{
			var from = _code.SelectionFrom;
			var to = _code.SelectionTo;
			if ( to > from && to - from < 100 && _source.Substring( from, to - from ).IndexOf( '\n' ) < 0 ) _findEntry.LoadText( _source.Substring( from, to - from ) );
		}

		_findEntry.Focus();
		Search();
	}

	void CloseFind()
	{
		_findMode = "";
		_findBar.SetClass( "hidden", true );
		_query = "";
		_matches = new List<int>();
		_match = -1;
		_restyle = true;
		_code.Focus();
	}

	bool FindKey( string key )
	{
		switch ( key )
		{
			case "enter":
			case "pad_enter":
				if ( _findMode == "line" ) GoToTypedLine();
				else FindNext( 1 );
				return true;
			case "shift+enter":
			case "shift+f3":
				FindNext( -1 );
				return true;
			case "f3":
				FindNext( 1 );
				return true;
			case "escape":
			case "onescape":
				CloseFind();
				return true;
			case "ctrl+h":
				OpenFind( "replace" );
				return true;
		}

		return false;
	}

	bool ReplaceKey( string key )
	{
		switch ( key )
		{
			case "enter":
			case "pad_enter":
				ReplaceOne();
				return true;
			case "escape":
			case "onescape":
				CloseFind();
				return true;
		}

		return false;
	}

	void ToggleCase()
	{
		_matchCase = !_matchCase;
		_caseToggle.SetClass( "on", _matchCase );
		Search();
	}

	void ToggleWord()
	{
		_wholeWord = !_wholeWord;
		_wordToggle.SetClass( "on", _wholeWord );
		Search();
	}

	// Every match of what is looked for, the one at or after the caret current
	void Search()
	{
		if ( _findMode == "line" || _findMode == "" )
		{
			_findCount.Text = _findMode == "line" ? $"1 to {PicassoFxCodeText.LineCount( _source )}" : "";
			return;
		}

		_query = _findEntry.Source;
		_matches = PicassoFxCodeText.Find( _source, _query, _matchCase, _wholeWord );
		var caret = _code.SelectionFrom;
		_match = -1;
		for ( int i = 0; i < _matches.Count && _match < 0; i++ ) if ( _matches[i] >= caret ) _match = i;
		if ( _match < 0 && _matches.Count > 0 ) _match = 0;
		ShowCount();
		_restyle = true;
	}

	void ShowCount()
	{
		_findCount.Text = _query.Length == 0 ? "" : _matches.Count == 0 ? "No results"
			: $"{_match + 1} of {_matches.Count}{(_matches.Count >= PicassoFxCodeText.MostMatches ? "+" : "")}";
	}

	void FindNextMatch() => FindNext( 1 );

	void FindPrevious() => FindNext( -1 );

	// Selects the next (or previous) match; the text scrolls to it
	void FindNext( int step )
	{
		if ( _matches.Count == 0 ) return;
		_match = (_match + step + _matches.Count) % _matches.Count;
		var at = _matches[_match];
		_code.SelectRange( at, at + _query.Length );
		_lastCaret = -1;
		ShowCount();
		_restyle = true;
	}

	void ReplaceOne()
	{
		if ( _match < 0 || _match >= _matches.Count ) return;
		var at = _matches[_match];
		_code.ReplaceRange( at, at + _query.Length, _replaceEntry.Source );
		_source = _code.Source;
		Analyse();
		Search();
		FindNext( 0 );
	}

	void ReplaceAll()
	{
		if ( _matches.Count == 0 ) return;
		var with = _replaceEntry.Source;
		var text = new System.Text.StringBuilder();
		var from = 0;
		foreach ( var at in _matches )
		{
			text.Append( _source.Substring( from, at - from ) );
			text.Append( with );
			from = at + _query.Length;
		}

		text.Append( _source.Substring( from ) );
		var count = _matches.Count;
		_code.Rewrite( text.ToString() );
		_printed.Text = count == 1 ? "Replaced 1" : $"Replaced {count}";
	}

	void GoToTypedLine()
	{
		var typed = _findEntry.Source.Trim();
		var line = 0;
		foreach ( var c in typed )
		{
			if ( c < '0' || c > '9' ) return;
			if ( line < 100000 ) line = line * 10 + (c - '0');
		}

		if ( line <= 0 ) return;
		CloseFind();
		ShowLine( line );
	}

	/// <summary>
	/// Puts the caret at the start of line <paramref name="line"/> (1-based, held to the text's lines) and scrolls that
	/// line to the top, as Ctrl+G does. Right after opening it waits until the editor is laid out.
	/// </summary>
	public void GoToLine( int line )
	{
		_goToLine = Math.Max( 1, line );
	}

	// The caret to a line's start, that line scrolled to the top (as far as the text allows; a fold it is in unfolds)
	void ShowLine( int line )
	{
		line = Math.Clamp( line, 1, PicassoCodeFolds.Breaks( _source, 0, _source.Length ) + 1 );
		var at = PicassoFxCodeText.OffsetOfLine( _source, line );
		JumpTo( at, at );
		var height = LineHeight();
		if ( height <= 0f ) return;
		_code.ScrollOffset = new Vector2( _code.ScrollOffset.x, _code.Folds.ShownLineOf( at ) * height );
	}

	// One shown line's height on screen (pixels), measured over the shown text from its first character to its last (a
	// caret at a line's start can draw at the end of the line before); 0 before the text is laid out or with one line
	float LineHeight()
	{
		var shown = _code.Folds.Display;
		var last = shown.Length - 1;
		while ( last > 0 && shown[last] == '\n' ) last--;
		var lines = last > 0 ? PicassoCodeFolds.Breaks( shown, 0, last ) + 1 : 1;
		if ( lines < 2 ) return 0f;
		var first = _code.RectAt( 0 );
		var end = _code.RectAt( _code.Folds.ToFull( last, false ) );
		if ( first.Height <= 0f || end.Height <= 0f ) return 0f;
		return (end.Top - first.Top) / (lines - 1);
	}

	// ---- Colour swatches (in the gutter, beside the line of each colour written) and the colour panel

	void PickSwatch( int which )
	{
		if ( which < 0 || which >= _colours.Count ) return;
		var literal = _colours[which];
		_picking = literal.Start;
		System.Action<string> changed = ColourPicked;
		System.Action<string> committed = ColourKept;
		PicassoColourPanel.OpenBelow( _swatches[which], HexOf( literal ), changed, committed );
	}

	static string HexOf( PicassoFxColourLiteral literal ) => PicassoColours.Hex( new Color( (float)literal.R, (float)literal.G, (float)literal.B, 1f ) );

	// A colour picked: the literal written again in its own form, live
	void ColourPicked( string hex )
	{
		var literal = LiteralAt( _picking );
		var rgba = PicassoFxColourLiterals.ParseHex( hex );
		if ( literal is null || rgba is null ) return;
		_code.Rewrite( PicassoFxColourLiterals.Rewrite( _source, literal, rgba[0], rgba[1], rgba[2] ) );
		TextChanged( _code.Source );
	}

	void ColourKept( string hex )
	{
		ColourPicked( hex );
		_picking = -1;
	}

	PicassoFxColourLiteral LiteralAt( int start )
	{
		foreach ( var literal in _colours ) if ( literal.Start == start ) return literal;
		return null;
	}

	void ClosePicker()
	{
		_picking = -1;
	}

	void HidePopups()
	{
		CloseCompletion();
		HideHover();
		ClosePicker();
		_signature.SetClass( "shown", false );
	}

	// ---- Overlays: the line numbers, swatches and popups follow the text as it scrolls

	void TickOverlays()
	{
		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var scroll = _code.ScrollOffset.y + _code.ScrollOffset.x * 7919f;
		if ( scroll != _placedScroll )
		{
			_placedScroll = scroll;
			_placeFrames = Math.Max( _placeFrames, 1 );
			// Scrolled past what was painted: paint the lines now in sight
			if ( _paintFrom > 0 || _paintTo < _code.Folds.Display.Length )
			{
				var top = VisibleShown( true );
				var bottom = VisibleShown( false );
				if ( (top >= 0 && top < _paintFrom) || bottom > _paintTo ) _restyle = true;
			}
		}

		if ( _clampFrames > 0 )
		{
			_clampFrames--;
			ClampScroll( scale );
		}

		_numbers.Style.Top = Sandbox.UI.Length.Pixels( -_code.ScrollOffset.y / scale );
		KeepAnchor();
		FitSwatches();
		if ( _items.Count > 0 ) Place( _completion, _code.RectAt( _wordStart ), false );
		if ( _signature.HasClass( "shown" ) ) Place( _signature, _code.RectAt( _code.CaretAt ), true );
		if ( _hoverShown ) Place( _hover, _code.RectAt( _hoverStart ), false );
		PlaceError( scale );

		if ( _goToLine > 0 && _code.Box.Rect.Height > 0f && _code.RectAt( 0 ).Height > 0f )
		{
			var line = _goToLine;
			_goToLine = 0;
			ShowLine( line );
		}

		if ( _placeFrames <= 0 ) return;
		_placeFrames--;
		var origin = _body.Box.Rect.Position;
		var visible = _code.Box.Rect;
		for ( int i = 0; i < _colours.Count; i++ ) PlaceSwatch( _swatches[i], _colours[i], origin, visible, scale );
		PlaceChevrons( origin, visible, scale );
	}

	// As many swatches as colour literals, made or let go of only when the count changes
	void FitSwatches()
	{
		while ( _swatches.Count < _colours.Count )
		{
			var swatch = _body.AddChild( new PicassoColourSwatch() );
			swatch.AddClass( "code-swatch" );
			int which = _swatches.Count;
			System.Action pick = () => PickSwatch( which );
			swatch.Clicked = pick;
			_swatches.Add( swatch );
			_placeFrames = Math.Max( _placeFrames, 2 );
		}

		while ( _swatches.Count > _colours.Count )
		{
			_swatches[_swatches.Count - 1].Delete( false );
			_swatches.RemoveAt( _swatches.Count - 1 );
		}
	}

	// A swatch in the gutter beside its literal's line (a second one on the same line goes right of the first); it
	// shows the colour written, and hides while its line is scrolled out of sight
	void PlaceSwatch( PicassoColourSwatch swatch, PicassoFxColourLiteral literal, Vector2 origin, Rect visible, float scale )
	{
		var rect = _code.RectAt( literal.Start );
		var shows = rect.Height > 0f && rect.Top >= visible.Top && rect.Bottom <= visible.Bottom && !_code.Folds.IsHidden( literal.Start );
		swatch.SetClass( "hidden", !shows );
		if ( !shows ) return;
		swatch.Show( HexOf( literal ) );
		swatch.Style.Left = Sandbox.UI.Length.Pixels( SwatchGap + SameLineBefore( literal ) * (SwatchSize + SwatchGap) );
		swatch.Style.Top = Sandbox.UI.Length.Pixels( (rect.Top - origin.y) / scale + (rect.Height / scale - SwatchSize) / 2f );
	}

	// How many colour literals come before this one on its line
	int SameLineBefore( PicassoFxColourLiteral literal )
	{
		var lineStart = PicassoFxCodeText.LineStart( _source, literal.Start );
		var before = 0;
		foreach ( var other in _colours )
			if ( other.Start >= lineStart && other.Start < literal.Start ) before++;
		return Math.Min( before, 2 );
	}

	// The first mistake's words at the end of its line, or under the line when there is no room beside it
	void PlaceError( float scale )
	{
		var shows = _errorOffset >= 0 && _errorText != "";
		var rect = shows ? _code.RectAt( ShownLineEnd( Math.Min( _errorOffset, _source.Length ) ) ) : new Rect( 0, 0, 0, 0 );
		var visible = _code.Box.Rect;
		shows = shows && rect.Height > 0f && rect.Top >= visible.Top && rect.Bottom <= visible.Bottom;
		_inlineError.SetClass( "shown", shows );
		if ( !shows ) return;

		var text = $"Line {_errorLine}: {_errorText}";
		if ( _inlineError.Text != text )
		{
			_inlineError.Text = text;
			_inlineError.Tooltip = text + "\nClick to go there";
		}

		var origin = _body.Box.Rect.Position;
		var width = _body.Box.Rect.Width / scale;
		var left = (rect.Right - origin.x) / scale + 24f;
		var top = (rect.Top - origin.y) / scale;
		if ( width - left < ErrorRoom )
		{
			left = (_code.Box.Rect.Left - origin.x) / scale + 12f;
			top = (rect.Bottom - origin.y) / scale;
		}

		_inlineError.Style.Left = Sandbox.UI.Length.Pixels( left );
		_inlineError.Style.Top = Sandbox.UI.Length.Pixels( top );
		_inlineError.Style.MaxWidth = Sandbox.UI.Length.Pixels( MathF.Max( 120f, width - left - 12f ) );
	}

	// A popup under (or over) a place in the text, kept inside the code area
	void Place( Sandbox.UI.Panel popup, Rect at, bool above )
	{
		if ( at.Height <= 0f ) return;
		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var origin = _body.Box.Rect.Position;
		var width = popup.Box.Rect.Width / scale;
		var height = popup.Box.Rect.Height / scale;
		var roomX = _body.Box.Rect.Width / scale;
		var roomY = _body.Box.Rect.Height / scale;
		var left = Math.Clamp( (at.Left - origin.x) / scale, 0f, MathF.Max( 0f, roomX - width ) );
		var top = above ? (at.Top - origin.y) / scale - height - 2f : (at.Bottom - origin.y) / scale + 2f;
		if ( !above && top + height > roomY ) top = (at.Top - origin.y) / scale - height - 2f;
		if ( above && top < 0f ) top = (at.Bottom - origin.y) / scale + 2f;
		popup.Style.Left = Sandbox.UI.Length.Pixels( left );
		popup.Style.Top = Sandbox.UI.Length.Pixels( MathF.Max( 0f, top ) );
	}

	// The full place of the end of the shown line <paramref name="at"/> is on (past a chip on it)
	int ShownLineEnd( int at )
	{
		var view = _code.Folds;
		var shown = view.ToDisplay( at );
		var end = view.Display.IndexOf( '\n', shown );
		return view.ToFull( end < 0 ? view.Display.Length : end, true );
	}

	// ---- Folding: the gutter's chevrons, the keys, the right-click menu, and what is folded kept per document

	// The document's name for its kept folds: an effect's id, a document's title
	string FoldDocument() => _document is null ? "effect:" + _id : "document:" + (_document.Title ?? "");

	// On opening: what was folded in this document last time, and its data folded unless it was opened
	void RestoreFolds()
	{
		var document = FoldDocument();
		var system = PicassoMenuSystem.Current();
		var foldedKeys = system is null ? null : system.FoldedKeys;
		var openedKeys = system is null ? null : system.OpenedKeys;
		var folded = foldedKeys is not null && foldedKeys.ContainsKey( document ) ? foldedKeys[document] : null;
		var opened = openedKeys is not null && openedKeys.ContainsKey( document ) ? openedKeys[document] : null;
		var folds = new List<PicassoCodeFold>();
		foreach ( var region in _regions )
		{
			if ( folded is not null && folded.Contains( region.Key ) ) folds.Add( region );
			else if ( region.Kind == PicassoCodeFold.KindData && (opened is null || !opened.Contains( region.Key )) ) folds.Add( region );
		}
		_code.FoldOnly( folds );
		_foldsSeen = _code.Folds.FoldVersion;
	}

	// The folds changed (a key, a chevron, a chip, an edit into one): numbers, colours and overlays follow, and they are kept
	void FoldsChanged()
	{
		_foldsSeen = _code.Folds.FoldVersion;
		Numbers();
		_restyle = true;
		_placeFrames = Math.Max( _placeFrames, 3 );
		_clampFrames = 3;
		_printed.Text = FoldedSummary();
		var folded = new HashSet<string>();
		foreach ( var fold in _code.Folds.Folded ) folded.Add( fold.Key );
		var opened = new HashSet<string>();
		foreach ( var region in _regions )
			if ( region.Kind == PicassoCodeFold.KindData && !folded.Contains( region.Key ) ) opened.Add( region.Key );
		var document = FoldDocument();
		var system = PicassoMenuSystem.Current();
		if ( system is null ) return;
		system.FoldedKeys[document] = folded;
		system.OpenedKeys[document] = opened;
	}

	void FoldHere()
	{
		Anchor( _code.CaretAt );
		if ( !_code.FoldAtCaret() ) _printed.Text = "Nothing to fold here";
		_code.Focus();
	}

	void UnfoldHere()
	{
		Anchor( _code.CaretAt );
		if ( !_code.UnfoldAtCaret() ) _printed.Text = "Nothing folded on this line";
		_code.Focus();
	}

	void FoldAllData()
	{
		Anchor( _code.CaretAt );
		var count = _code.FoldAllData();
		_printed.Text = count == 0 ? "No more data to fold: " + FoldedSummary() : FoldedSummary();
		_code.Focus();
	}

	void UnfoldAll()
	{
		Anchor( _code.CaretAt );
		var count = _code.UnfoldAll();
		_printed.Text = count == 0 ? "Nothing is folded" : "Unfolded everything";
		_code.Focus();
	}

	// Keeps full place <paramref name="at"/>'s line where it stands on screen while the folds change (a few laid-out
	// frames), so the chevron clicked stays under the pointer and a second click toggles the same part back
	void Anchor( int at )
	{
		var rect = _code.RectAt( at );
		if ( rect.Height <= 0f ) return;
		_anchorAt = at;
		_anchorTop = rect.Top;
		_anchorFrames = 4;
	}

	void KeepAnchor()
	{
		if ( _anchorFrames <= 0 ) return;
		_anchorFrames--;
		var rect = _code.RectAt( Math.Min( _anchorAt, _source.Length ) );
		if ( rect.Height <= 0f || rect.Top == _anchorTop ) return;
		var y = MathF.Max( 0f, _code.ScrollOffset.y + rect.Top - _anchorTop );
		_code.ScrollOffset = new Vector2( _code.ScrollOffset.x, y );
		_placeFrames = Math.Max( _placeFrames, 2 );
	}

	// Right-click on the code: fold and unfold here, all data, everything
	void FoldMenu()
	{
		var data = false;
		foreach ( var region in _regions )
			if ( region.Kind == PicassoCodeFold.KindData && _code.Folds.FoldedAt( region.Start, region.End ) is null ) data = true;
		var folded = _code.Folds.Folded.Count > 0;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action here = FoldHere;
		System.Action open = UnfoldHere;
		System.Action all = FoldAllData;
		System.Action none = UnfoldAll;
		menu.Add( "chevron-right", "Fold here", "Ctrl+Shift+[", _regions.Count > 0, "Nothing here folds", here );
		menu.Add( "chevron-down", "Unfold here", "Ctrl+Shift+]", folded, "Nothing is folded", open );
		menu.AddSeparator();
		menu.Add( "chevron-right", "Fold all data", "Ctrl+K Ctrl+0", data, "No data to fold", all );
		menu.Add( "chevron-down", "Unfold all", "Ctrl+K Ctrl+J", folded, "Nothing is folded", none );
	}

	// A chevron in the gutter beside each shown line that starts a part that folds: down while open, right while folded
	// (the first part on a line); only the lines in sight get one
	void PlaceChevrons( Vector2 origin, Rect visible, float scale )
	{
		var view = _code.Folds;
		var top = _code.ShownOffsetAt( new Vector2( visible.Left + 24f, visible.Top + 2f ) );
		var bottom = _code.ShownOffsetAt( new Vector2( visible.Left + 24f, visible.Bottom - 2f ) );
		var from = top < 0 ? 0 : PicassoFxCodeText.LineStart( _source, view.ToFull( top, false ) );
		var to = bottom < 0 ? _source.Length : PicassoFxCodeText.LineEnd( _source, view.ToFull( bottom, true ) );
		var used = 0;
		var lastTop = float.NaN;
		foreach ( var region in _regions )
		{
			if ( region.Start < from ) continue;
			if ( region.Start > to ) break;
			if ( view.IsHidden( region.Start ) ) continue;
			var rect = _code.RectAt( region.Start );
			if ( rect.Height <= 0f || rect.Top < visible.Top || rect.Bottom > visible.Bottom || rect.Top == lastTop ) continue;
			lastTop = rect.Top;
			var chevron = Chevron( used );
			_chevronFolds[used] = region;
			used++;
			var folded = view.FoldedAt( region.Start, region.End ) is not null;
			if ( chevron.HasClass( "folded" ) != folded || chevron.HasClass( "hidden" ) )
			{
				chevron.SetClass( "folded", folded );
				chevron.Tooltip = folded ? "Unfold (Ctrl+Shift+])" : "Fold (Ctrl+Shift+[)";
			}
			chevron.SetClass( "hidden", false );
			chevron.Style.Top = Sandbox.UI.Length.Pixels( (rect.Top - origin.y) / scale + (rect.Height / scale - ChevronSize) / 2f );
		}

		for ( int i = used; i < _chevrons.Count; i++ ) _chevrons[i].SetClass( "hidden", true );
	}

	// The gutter's chevron number <paramref name="index"/>, made when first needed
	Sandbox.UI.Panel Chevron( int index )
	{
		while ( _chevrons.Count <= index )
		{
			var chevron = _body.AddChild<Sandbox.UI.Panel>( "fold-mark" );
			chevron.TooltipClass = "picasso-tooltip";
			chevron.SetClass( "hidden", true );
			var down = PicassoIcons.Add( chevron, "chevron-down" );
			down.AddClass( "fold-open" );
			var right = PicassoIcons.Add( chevron, "chevron-right" );
			right.AddClass( "fold-shut" );
			int which = _chevrons.Count;
			System.Action toggle = () => ToggleChevron( which );
			chevron.AddEventListener( "onclick", toggle );
			_chevrons.Add( chevron );
			_chevronFolds.Add( null );
		}
		return _chevrons[index];
	}

	void ToggleChevron( int which )
	{
		if ( which < 0 || which >= _chevronFolds.Count || _chevronFolds[which] is null ) return;
		var fold = _chevronFolds[which];
		Anchor( fold.Start );
		_code.ToggleFold( fold );
		_code.Focus();
	}
}
