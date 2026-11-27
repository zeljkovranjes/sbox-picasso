/// <summary>
/// The effects IDE: one library effect's script, opened over the left of the screen, in the C#-style effects language.
/// - The code: line numbers, colours by kind (keywords, names, numbers, texts, comments, library names), a swatch
///   before every colour written (click it: a picker writes the colour back in the same form, live), the bracket
///   matching the one at the caret marked, smart editing (indents, pairs, Tab / Shift+Tab) and the engine's undo.
/// - Help while typing: completion (library names, members after a dot, your own names, keywords; each with its
///   signature and a doc line; Ctrl+Space asks), signature help inside a call, docs when the mouse rests on a word (an
///   error's message on an underlined one), the word at the caret's signature in the status bar, F1 / "More" for the
///   reference panel (<see cref="PicassoCodeReference"/>) with every entry, a description and an example.
/// - Ctrl+F find (match case, whole word, next / previous, every match marked), Ctrl+H replace (one or all),
///   Ctrl+G go to line, Ctrl+/ comment lines, Alt+Shift+F format, F12 or Ctrl+click go to definition, Ctrl+S save;
///   Widen spreads the editor over the screen's left, and back.
/// - Compiles 0.4 s after the last key: a mistake is underlined with its message in the status bar (click: go there);
///   a good script runs on your character at once (the live preview; the worn copy steps aside). Everything typed is
///   saved at the same moment. An old-syntax script (opened or pasted) is upgraded in place.
/// </summary>
public sealed class PicassoCodeEditor : Sandbox.UI.Panel
{
	const float CompileDelaySeconds = 0.4f;
	const float HoverAfter = 0.45f;
	const float HoverCloseAfter = 0.5f;
	// A swatch's size and the gap between swatches in the gutter, in the UI's units; a completion row's height (the stylesheet's)
	const float SwatchSize = 12f;
	const float SwatchGap = 4f;
	const float CompletionRowHeight = 40f;
	// The least room an error's words get beside their line before they go under it
	const float ErrorRoom = 200f;

	PicassoEffectsSystem _effects;
	PicassoFxLibrary _library;
	PicassoFxDocs _docs;
	PicassoFxHighlighter _highlighter;
	PicassoFxColourLiterals _colourFinder;
	PicassoFxCompleter _completer;
	PicassoFxOutline _outline = new PicassoFxOutline();
	PicassoFxLexer _lexer = new PicassoFxLexer();
	PicassoFxFormatter _formatter = new PicassoFxFormatter();
	int[] _classes = new int[0];
	List<PicassoFxColourLiteral> _colours = new List<PicassoFxColourLiteral>();

	int _index = -1;
	string _id = "";
	// The document open instead of a library effect (OpenDocument), or null
	PicassoCodeDocument _document;

	Sandbox.UI.TextEntry _name;
	PicassoButton _goBack;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	PicassoIconButton _widen;
	// Widened over the screen's left (kept while the page lives)
	bool _wide;
	bool _canUndo = true;
	bool _canRedo = true;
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
	Sandbox.UI.Label _chip;
	string _chipShown = "";
	bool _light;
	Sandbox.UI.Label _position;
	Sandbox.UI.Label _status;
	Sandbox.UI.Label _size;
	Sandbox.UI.Label _caretDoc;
	Sandbox.UI.Label _printed;

	string _source = "";
	string _nameText = "";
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

	/// <summary>The reference panel; the page puts it beside the editor.</summary>
	public PicassoCodeReference Reference { get; private set; }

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

		var header = AddChild<Sandbox.UI.Panel>( "editor-header" );
		System.Action back = Close;
		_goBack = header.AddChild( new PicassoButton( "Go back", "ghost", back ) );
		_name = header.AddChild( new Sandbox.UI.TextEntry() );
		_name.AddClass( "name-entry" );
		_name.Tooltip = "Its name: type to rename it";
		_name.TooltipClass = "picasso-tooltip";
		var tools = header.AddChild<Sandbox.UI.Panel>( "tools" );
		System.Action undo = UndoEdit;
		_undo = tools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = RedoEdit;
		_redo = tools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		System.Action find = OpenFindBar;
		tools.AddChild( new PicassoIconButton( "search", "Find, replace (Ctrl+H), go to line (Ctrl+G)", "Ctrl+F", find ) );
		System.Action comment = ToggleComment;
		tools.AddChild( new PicassoIconButton( "code", "Comment the lines out, or back in", "Ctrl+/", comment ) );
		System.Action format = FormatSource;
		tools.AddChild( new PicassoIconButton( "sort", "Format: indent and space it the house way", "Alt+Shift+F", format ) );
		System.Action widen = ToggleWide;
		_widen = tools.AddChild( new PicassoIconButton( "frame", "Widen", "", widen ) );
		System.Action reference = OpenReferenceAtCaret;
		tools.AddChild( new PicassoIconButton( "help", "Reference: everything a script can use, with examples", "F1", reference ) );

		BuildFindBar();

		_body = AddChild<Sandbox.UI.Panel>( "code-body" );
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

		var footer = AddChild<Sandbox.UI.Panel>( "editor-footer" );
		var bar = footer.AddChild<Sandbox.UI.Panel>( "status-bar" );
		_chip = bar.AddChild( new Sandbox.UI.Label( "OK" ) );
		_chip.AddClass( "status-chip" );
		_position = bar.AddChild( new Sandbox.UI.Label( "Ln 1, Col 1" ) );
		_position.AddClass( "status-item" );
		_status = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "status" );
		System.Action toError = JumpToError;
		_status.AddEventListener( "onclick", toError );
		_size = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_size.AddClass( "status-item" );
		_caretDoc = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_caretDoc.AddClass( "caret-doc" );
		_printed = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_printed.AddClass( "printed" );

		Reference = new PicassoCodeReference( _library, _docs );
		System.Action<string> insert = InsertText;
		Reference.InsertExample = insert;
		System.Action<string> tryExample = TryExample;
		Reference.TryExample = tryExample;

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

	/// <summary>The text as typed now (a document's <see cref="PicassoCodeDocument.Changed"/> follows 0.4 s behind).</summary>
	public string Text => _code.Source;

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

		_code.LoadText( source );
		_source = _code.Source;
		_nameText = _effects.EffectName( index );
		_name.Text = _nameText;
		_lines = -1;
		_lastCaret = -1;
		_errorOffset = -1;
		Analyse();
		Numbers();
		_effects.Editing = _id;
		_goBack.SetClass( "hidden", false );
		_widen.SetClass( "hidden", false );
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
		_docs.SetExtra( document.Docs );
		_code.LoadText( document.Source ?? "" );
		_source = _code.Source;
		_nameText = document.Title ?? "";
		_name.Text = _nameText;
		_lines = -1;
		_lastCaret = -1;
		_errorOffset = -1;
		Analyse();
		Numbers();
		// A document's owner has its own Go back
		_goBack.SetClass( "hidden", true );
		_widen.SetClass( "hidden", true );
		HidePopups();
		CloseFind();
		Compile();
		SetClass( "hidden", false );
		_code.Focus();
		_placeFrames = 5;
	}

	/// <summary>Saves anything typed (an effect), stops the preview and hides (the reference too); a document hears Closed.</summary>
	public void Close()
	{
		if ( !IsOpen ) return;
		var document = _document;
		if ( document is not null )
		{
			if ( _pending ) SaveNow();
			_document = null;
			_docs.SetExtra( null );
		}
		else
		{
			SaveNow();
			_effects.StopPreview();
			_effects.Editing = null;
		}

		_index = -1;
		HidePopups();
		Reference.Hide();
		SetClass( "hidden", true );
		if ( document is not null && document.Closed is not null ) document.Closed.Invoke();
	}

	/// <summary>Whether the mouse is over the editor or its reference.</summary>
	public bool Hovered => IsOpen && (HasHovered || (Reference.IsOpen && Reference.HasHovered));

	public override void Tick()
	{
		base.Tick();
		if ( !IsOpen ) return;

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

		var name = _name.Text ?? "";
		if ( name != _nameText )
		{
			_nameText = name;
			_pending = true;
			_changedAt = RealTime.Now;
		}

		if ( _pending && RealTime.Now - _changedAt > CompileDelaySeconds )
		{
			SaveNow();
			Compile();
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
		if ( _code.CanUndo != _canUndo )
		{
			_canUndo = _code.CanUndo;
			_undo.SetEnabled( _canUndo, "Nothing to undo" );
		}
		if ( _code.CanRedo != _canRedo )
		{
			_canRedo = _code.CanRedo;
			_redo.SetEnabled( _canRedo, "Nothing to redo" );
		}
		ShowChip();
		var light = InLightTheme();
		if ( light != _light )
		{
			_light = light;
			_code.UsePalette( light );
			_restyle = true;
		}
		if ( _restyle ) Restyle();
		// Widened, it stops short of the reference sheet while that is open
		SetClass( "beside-reference", _wide && Reference.IsOpen );
		TickOverlays();
	}

	// The status chip: Compiling… while a change waits, Error while there is a mistake, else OK
	void ShowChip()
	{
		var chip = _pending ? "Compiling…" : _errorOffset >= 0 || !_compiles ? "Error" : "OK";
		if ( chip == _chipShown ) return;
		_chipShown = chip;
		_chip.Text = chip;
		_chip.SetClass( "compiling", _pending );
		_chip.SetClass( "error", chip == "Error" );
		_chip.SetClass( "ok", chip == "OK" );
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
		_source = text;
		_pending = true;
		_changedAt = RealTime.Now;
		_errorOffset = -1;
		Analyse();
		Numbers();
		if ( _findMode == "find" || _findMode == "replace" ) Search();
		_assist = typed;
		if ( !typed ) CloseCompletion();
		HideHover();
		_placeFrames = 3;
	}

	// The tolerant read of the text: tokens, declarations, colours by kind, colour literals
	void Analyse()
	{
		_lexer.Read( _source );
		_outline.Read( _source, _lexer.Tokens );
		_classes = _highlighter.Classify( _source, _lexer );
		_colours = _colourFinder.Find( _lexer.Tokens );
		_restyle = true;
	}

	void SaveNow()
	{
		if ( _document is not null )
		{
			// A document is told its text (its live preview); saving is its own Save
			if ( !_pending ) return;
			_pending = false;
			if ( _document.Changed is not null ) _document.Changed.Invoke( _source );
			return;
		}

		if ( !_pending || _index < 0 ) return;
		_pending = false;
		_effects.SetSource( _index, _source );
		if ( PicassoEffectLibrary.CleanName( _nameText ) != _effects.EffectName( _index ) ) _effects.Rename( _index, _nameText );
	}

	// Compiles what is typed; a good script replaces the preview on the character. A document is checked by its owner
	void Compile()
	{
		if ( _document is not null )
		{
			var check = _document.Check;
			var mistake = check is null ? null : check.Invoke( _source );
			_compiles = mistake is null;
			if ( mistake is null ) ClearError( "No mistakes" );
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

	void ClearError( string status )
	{
		if ( _errorOffset >= 0 ) _restyle = true;
		_errorOffset = -1;
		_errorLine = 0;
		_errorText = "";
		Say( status, false );
	}

	void JumpToError()
	{
		if ( _errorOffset < 0 ) return;
		JumpTo( _errorOffset, _errorOffset + _errorLength );
	}

	// The preview's state: its build or run error, what it printed
	void ShowRun()
	{
		var most = _document is not null && _document.MostLength > 0 ? _document.MostLength : PicassoFxCompiler.MaxSourceLength;
		_size.Text = $"{Kilobytes( _source.Length )} of {most / 1024} KB";
		_size.SetClass( "over", _source.Length > most );
		if ( _document is not null ) return;
		var run = _effects.Preview;
		if ( run is null || !run.IsBuilt || !_compiles || _pending ) return;

		if ( run.Error is not null )
		{
			if ( _errorLine != run.ErrorLine || _errorText != run.Error ) MarkError( run.ErrorLine, 0, run.Error, $"Line {run.ErrorLine}  {run.Error}" );
		}
		else
		{
			var layers = run.Effect.Layers.Count;
			var shapes = run.Effect.Shapes.Count;
			ClearError( $"Runs: {layers} layer{(layers == 1 ? "" : "s")}" + (shapes > 0 ? $", {shapes} shape{(shapes == 1 ? "" : "s")}" : "") );
		}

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

	// One number per line in the gutter, rebuilt only when the count changes
	void Numbers()
	{
		var count = PicassoFxCodeText.LineCount( _source );
		if ( count == _lines ) return;
		_lines = count;
		var text = new System.Text.StringBuilder();
		for ( int i = 1; i <= count; i++ )
		{
			if ( i > 1 ) text.Append( '\n' );
			text.Append( i );
		}

		_numbers.Text = text.ToString();
	}

	// ---- The caret: its place, the bracket it is at, the signature of its word

	void TickCaret()
	{
		var caret = _code.CaretAt;
		if ( caret == _lastCaret ) return;
		_lastCaret = caret;
		_position.Text = $"Ln {PicassoFxCodeText.LineOf( _source, caret )}, Col {PicassoFxCodeText.ColumnOf( _source, caret )}";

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
		var doc = entry is null ? "" : entry.Signature + "  —  " + entry.Summary;
		if ( doc != _shownCaretDoc )
		{
			_shownCaretDoc = doc;
			_caretDoc.Text = doc;
		}

		ShowSignature();
	}

	// ---- Colours

	void Restyle()
	{
		_restyle = false;
		var length = Math.Min( _classes.Length, _source.Length );
		var keys = new int[length];
		for ( int i = 0; i < length; i++ ) keys[i] = _classes[i];

		if ( _errorOffset >= 0 )
		{
			var end = Math.Min( length, _errorOffset + _errorLength );
			for ( int i = _errorOffset; i < end; i++ ) keys[i] |= PicassoCodeEntry.ErrorBit;
		}

		if ( _query.Length > 0 )
		{
			for ( int m = 0; m < _matches.Count; m++ )
			{
				var bit = m == _match ? PicassoCodeEntry.CurrentBit : PicassoCodeEntry.MatchBit;
				var end = Math.Min( length, _matches[m] + _query.Length );
				for ( int i = _matches[m]; i < end; i++ ) keys[i] |= bit;
			}
		}

		if ( _bracketA >= 0 && _bracketA < length ) keys[_bracketA] |= PicassoCodeEntry.CurrentBit;
		if ( _bracketB >= 0 && _bracketB < length ) keys[_bracketB] |= PicassoCodeEntry.CurrentBit;
		_code.Paint( keys );
	}

	// ---- Keys

	bool CodeKey( string key )
	{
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
				_pending = true;
				SaveNow();
				Compile();
				if ( _document is not null && _document.Save is not null ) _document.Save.Invoke( _source );
				return true;
			case "escape":
				if ( _hoverShown || _picking >= 0 || _signature.HasClass( "shown" ) || _findMode != "" )
				{
					HideHover();
					ClosePicker();
					_signature.SetClass( "shown", false );
					if ( _findMode != "" ) CloseFind();
					return true;
				}

				return false;
		}

		return false;
	}

	void UndoEdit()
	{
		_code.Undo();
		_code.Focus();
	}

	void RedoEdit()
	{
		_code.Redo();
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

	// Widened over the screen's left, or back beside the page
	void ToggleWide()
	{
		_wide = !_wide;
		SetClass( "wide", _wide );
		_widen.Active = _wide;
		_widen.Rename( _wide ? "Narrow" : "Widen" );
		_placeFrames = Math.Max( _placeFrames, 3 );
	}

	// ---- Completion and signature help

	// After an edit: completion follows the word being typed (not in comments or texts)
	void Assist()
	{
		var caret = _code.CaretAt;
		var before = caret > 0 && caret <= _source.Length ? _source[caret - 1] : ' ';
		var inside = caret > 0 && caret - 1 < _classes.Length ? _classes[caret - 1] : PicassoFxHighlighter.Plain;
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
		var at = _code.HasHovered ? _code.OffsetAt( Mouse.Position ) : -1;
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
			var kind = at < _classes.Length ? _classes[at] : PicassoFxHighlighter.Plain;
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
		Reference.Open( key == "" ? null : key );
	}

	// ---- Go to definition

	void GoToDefinition( int at )
	{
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
		if ( _document is null ) _effects.ShowPreview( text );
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

	// The caret to a line's start, that line scrolled to the top (as far as the text allows)
	void ShowLine( int line )
	{
		line = Math.Clamp( line, 1, PicassoFxCodeText.LineCount( _source ) );
		var at = PicassoFxCodeText.OffsetOfLine( _source, line );
		JumpTo( at, at );
		var height = LineHeight();
		if ( height <= 0f ) return;
		_code.ScrollOffset = new Vector2( _code.ScrollOffset.x, (line - 1) * height );
	}

	// One line's height on screen (pixels), measured over the whole text from its first character to its last (a caret
	// at a line's start can draw at the end of the line before); 0 before the text is laid out or with one line
	float LineHeight()
	{
		var last = _source.Length - 1;
		while ( last > 0 && _source[last] == '\n' ) last--;
		var lines = last > 0 ? PicassoFxCodeText.LineOf( _source, last ) : 1;
		if ( lines < 2 ) return 0f;
		var first = _code.RectAt( 0 );
		var end = _code.RectAt( last );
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
		}

		_numbers.Style.Top = Sandbox.UI.Length.Pixels( -_code.ScrollOffset.y / scale );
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
			_swatches[_swatches.Count - 1].Delete( true );
			_swatches.RemoveAt( _swatches.Count - 1 );
		}
	}

	// A swatch in the gutter beside its literal's line (a second one on the same line goes right of the first); it
	// shows the colour written, and hides while its line is scrolled out of sight
	void PlaceSwatch( PicassoColourSwatch swatch, PicassoFxColourLiteral literal, Vector2 origin, Rect visible, float scale )
	{
		var rect = _code.RectAt( literal.Start );
		var shows = rect.Height > 0f && rect.Top >= visible.Top && rect.Bottom <= visible.Bottom;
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
		var rect = shows ? _code.RectAt( PicassoFxCodeText.LineEnd( _source, Math.Min( _errorOffset, _source.Length ) ) ) : new Rect( 0, 0, 0, 0 );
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
}
