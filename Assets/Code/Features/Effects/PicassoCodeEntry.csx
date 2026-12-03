/// <summary>
/// The code editor's text: a multi-line text entry (selecting, pasting, the caret and scrolling to the caret are the
/// engine's own) that edits the way a code editor does when <see cref="IsCode"/>: Enter keeps the line's indent
/// (one more after a {, and a } typed on an empty line steps back), brackets and quotes close themselves (typing the
/// closer steps over it), Backspace between an empty pair takes both, Tab and Shift+Tab indent the selected lines, and
/// the common IDE keys (<see cref="PicassoFxLineEdits"/>): Ctrl+D duplicate, Ctrl+Shift+K delete, Alt+↑/↓ move the
/// lines; Ctrl+Enter / Ctrl+Shift+Enter a new line below / above; Ctrl+X / Ctrl+C with nothing selected take the whole
/// line; Home to the first non-blank (again: the line's start), End; Ctrl+← / Ctrl+→ by word (Shift selects);
/// Ctrl+Backspace / Ctrl+Delete by word; Ctrl+A all; Ctrl+Z undo, Ctrl+Y / Ctrl+Shift+Z redo.
/// Colours what it shows (<see cref="Paint"/>: a class per character, with bits for underlined errors and marked
/// matches). Keys the editor takes first go to <see cref="Keys"/> ("ctrl+f", "f12", "escape", "down" while a list is
/// open, ...); Ctrl+click goes to <see cref="CtrlClicked"/>. Places are offsets in <see cref="Source"/> (one per
/// character: scripts are ASCII; other text still works, its colours may sit a little off).
/// Folding (<see cref="Folds"/>, a <see cref="PicassoCodeFoldView"/>): the entry shows the text with its folded
/// parts as chips, while <see cref="Source"/>, every place, edit and copy and the undo history (its own, in full
/// texts) are the full text's. An edit into a chip, or a caret or selection end put inside a fold, unfolds it; a click
/// on a chip unfolds it; the caret steps over a chip.
/// </summary>
public sealed class PicassoCodeEntry : Sandbox.UI.TextEntry
{
	/// <summary>Bits over a character's class in <see cref="Paint"/>: an error's underline, a find match, the current match or a matching bracket.</summary>
	public const int ErrorBit = 16;
	public const int MatchBit = 32;
	public const int CurrentBit = 64;
	/// <summary>A folded part's chip in <see cref="Paint"/> (a class past the highlighter's).</summary>
	public const int ChipKind = 14;

	public const string Indent = "\t";

	/// <summary>Code editing (indents, pairs); off for a one-line entry (find, replace) that only wants <see cref="Keys"/>.</summary>
	public bool IsCode { get; set; } = true;

	/// <summary>Gets each key with its modifiers ("ctrl+shift+f"); true when it took the key.</summary>
	public System.Func<string, bool> Keys { get; set; }

	/// <summary>Gets the place clicked with Ctrl held (go to definition).</summary>
	public System.Action<int> CtrlClicked { get; set; }

	/// <summary>Told of a right-click on the text (the editor's menu: folding).</summary>
	public System.Action RightClicked { get; set; }

	/// <summary>The parts that can fold (<see cref="PicassoCodeFolds.Find"/>, set by the editor after each read of the text).</summary>
	public List<PicassoCodeFold> Regions { get; set; } = new List<PicassoCodeFold>();

	/// <summary>The most characters a paste may make the text (0: no limit); a longer paste is refused before the engine's entry gets it.</summary>
	public int MostLength { get; set; }

	/// <summary>Told the text of a refused paste (line breaks as \n).</summary>
	public System.Action<string> Refused { get; set; }

	Sandbox.UI.Label _label;
	bool _swallowSpace;
	// Ctrl+Enter was taken: the line break the same key types next is not typed again
	bool _swallowNewLine;
	// An Escape went on up past it: the panels above blur the focus on the way, so it takes it back next tick when
	// still shown (the menu closed only the reference, say)
	bool _refocus;
	// The whole line Ctrl+C / Ctrl+X last put on the clipboard with nothing selected ("" for none)
	string _lineCopy = "";
	Dictionary<int, Sandbox.UI.Styles> _styles = new Dictionary<int, Sandbox.UI.Styles>();
	// The text's colour for each PicassoFxHighlighter class, in the theme shown (Light: VS Code's Light+, else Dark+)
	List<Color> _colours = new List<Color>();
	bool _light;
	Color _error = new Color( 1f, 0.37f, 0.34f, 1f );
	Color _match = new Color( 0.98f, 0.69f, 0.01f, 0.28f );
	Color _current = new Color( 0.98f, 0.69f, 0.01f, 0.55f );
	Color _chip = new Color( 0.53f, 0.53f, 0.53f, 1f );
	Color _chipBack = new Color( 1f, 1f, 1f, 0.07f );
	PicassoCodeFoldView _view = new PicassoCodeFoldView();
	// The caret's shown place last tick: a caret that lands inside a chip steps on to its far side
	int _shownCaret;

	public PicassoCodeEntry()
	{
		AddClass( "code-entry" );
		foreach ( var child in Children )
		{
			if ( child is Sandbox.UI.Label label && child.HasClass( "content-label" ) ) _label = label;
		}

		UsePalette( false );
	}

	/// <summary>Colours the code for the light theme (VS Code's Light+ on paper) or the dark one (Dark+); repaint after.</summary>
	public void UsePalette( bool light )
	{
		if ( light == _light && _colours.Count > 0 ) return;
		_light = light;
		_colours.Clear();
		_styles.Clear();
		var hexes = light
			? new List<string> { "#1f1a17", "#0000ff", "#af00db", "#0b6e4f", "#a31515", "#2c6e1a", "#6b4f15", "#1f6f87", "#001080", "#001080", "#0058a6", "#0058a6", "#1f1a17" }
			: new List<string> { "#d4d4d4", "#569cd6", "#c586c0", "#b5cea8", "#ce9178", "#6a9955", "#dcdcaa", "#4ec9b0", "#9cdcfe", "#9cdcfe", "#4fc1ff", "#4fc1ff", "#d4d4d4" };
		foreach ( var hex in hexes )
		{
			var rgba = PicassoFxColourLiterals.ParseHex( hex );
			_colours.Add( new Color( (float)rgba[0], (float)rgba[1], (float)rgba[2], 1f ) );
		}

		_error = light ? new Color( 0.70f, 0.05f, 0.01f, 1f ) : new Color( 1f, 0.35f, 0.28f, 1f );
		_chip = light ? new Color( 0.40f, 0.40f, 0.40f, 1f ) : new Color( 0.53f, 0.53f, 0.53f, 1f );
		_chipBack = light ? new Color( 0f, 0f, 0f, 0.06f ) : new Color( 1f, 1f, 1f, 0.07f );
		if ( _label is not null )
		{
			_label.Tokenize = false;
			_label.SelectionColor = light ? new Color( 0.16f, 0.37f, 0.77f, 0.30f ) : new Color( 0.16f, 0.37f, 0.77f, 0.55f );
		}
	}

	/// <summary>Multi-line code: lines don't wrap.</summary>
	public void MakeCode()
	{
		Multiline = true;
		KeepLines();
	}

	// The entry sets its label to wrap when made multi-line; code scrolls sideways instead
	public void KeepLines()
	{
		if ( _label is not null ) _label.Style.WhiteSpace = Sandbox.UI.WhiteSpace.Pre;
	}

	/// <summary>The whole text (folded parts included): what is saved, checked and searched.</summary>
	public string Source => _view.Full;

	/// <summary>The text with its folds and undo history.</summary>
	public PicassoCodeFoldView Folds => _view;

	/// <summary>Whether there is an edit to undo / redo (the entry's own history).</summary>
	public bool HasUndo => _view.CanUndo;
	public bool HasRedo => _view.CanRedo;

	public int CaretAt => _view.ToFull( CaretPosition, false );

	/// <summary>The selection's first and last place (both the caret without one).</summary>
	public int SelectionFrom => _label is not null && _label.HasSelection() ? _view.ToFull( Math.Min( _label.SelectionStart, _label.SelectionEnd ), false ) : CaretAt;
	public int SelectionTo => _label is not null && _label.HasSelection() ? _view.ToFull( Math.Max( _label.SelectionStart, _label.SelectionEnd ), true ) : CaretAt;

	/// <summary>Sets the whole text, nothing folded, the undo starting over (a script opened).</summary>
	public void LoadText( string text )
	{
		_view.Load( Clean( text ) );
		ShowText();
		PutCaret( 0 );
		KeepLines();
	}

	// The entry shows the view's text (the engine's own undo is never used: its history is let go)
	void ShowText()
	{
		if ( (Text ?? "") != _view.Display ) Text = _view.Display;
		ClearUndoHistory();
	}

	/// <summary>Selects <paramref name="start"/> to <paramref name="end"/>, the caret at the end; a fold either end is inside unfolds.</summary>
	public void SelectRange( int start, int end )
	{
		if ( _label is null ) return;
		if ( _view.UnfoldAt( start ) + _view.UnfoldAt( end ) > 0 ) ShowText();
		var to = _view.ToDisplay( end );
		_label.SetSelection( _view.ToDisplay( start ), to );
		CaretPosition = to;
		_shownCaret = to;
	}

	/// <summary>Puts the caret at <paramref name="at"/>, nothing selected; a fold it is inside unfolds.</summary>
	public void PutCaret( int at )
	{
		if ( _view.UnfoldAt( at ) > 0 ) ShowText();
		if ( _label is not null ) _label.SetSelection( 0, 0 );
		var shown = _view.ToDisplay( at );
		CaretPosition = shown;
		_shownCaret = shown;
	}

	/// <summary>Replaces <paramref name="start"/> to <paramref name="end"/> with <paramref name="text"/>, as one step undo takes back; folds it reaches into unfold.</summary>
	public void ReplaceRange( int start, int end, string text )
	{
		text = Clean( text );
		start = Math.Clamp( start, 0, Source.Length );
		end = Math.Clamp( end, start, Source.Length );
		_view.Edit( start, end, text, PicassoCodeFoldView.EditSingle, RealTime.Now );
		ShowText();
		PutCaret( start + text.Length );
		base.OnValueChanged();
	}

	// ---- Undo (the entry's own, in full texts, so folding never mixes into it)

	public void UndoStep() => Arrive( _view.Undo() );

	public void RedoStep() => Arrive( _view.Redo() );

	void Arrive( int caret )
	{
		if ( caret < 0 ) return;
		ShowText();
		PutCaret( caret );
		base.OnValueChanged();
	}

	/// <summary>
	/// The engine changed the shown text (typing, Backspace, Delete, a paste, a drop): the change goes into the full
	/// text. One that reached into a chip is put back, and that part unfolds with the caret at its start.
	/// </summary>
	public override void OnValueChanged()
	{
		var shown = Text ?? "";
		if ( !_view.DisplayEdit( shown, CaretPosition, RealTime.Now ) )
		{
			var fold = _view.Touched;
			_view.Unfold( fold.Start, fold.End );
			ShowText();
			PutCaret( fold.Start );
			return;
		}

		if ( shown != _view.Display )
		{
			var caret = CaretAt;
			ShowText();
			PutCaret( caret );
		}

		_shownCaret = CaretPosition;
		base.OnValueChanged();
	}

	// ---- Folding

	/// <summary>Folds <paramref name="fold"/> (one of <see cref="Regions"/>); the caret, when it was inside, goes to its start.</summary>
	public void Fold( PicassoCodeFold fold )
	{
		var caret = CaretAt;
		if ( fold is null || !_view.Fold( fold ) ) return;
		Keep( caret );
	}

	/// <summary>Unfolds the folded part at exactly <paramref name="start"/> to <paramref name="end"/>.</summary>
	public void Unfold( int start, int end )
	{
		var caret = CaretAt;
		if ( _view.Unfold( start, end ) ) Keep( caret );
	}

	/// <summary>Folds or unfolds <paramref name="fold"/> (the gutter's chevron).</summary>
	public void ToggleFold( PicassoCodeFold fold )
	{
		if ( fold is null ) return;
		if ( _view.FoldedAt( fold.Start, fold.End ) is not null ) Unfold( fold.Start, fold.End );
		else Fold( fold );
	}

	/// <summary>
	/// Ctrl+Shift+[: folds the first unfolded part starting on the caret's line, else the innermost unfolded part
	/// around the caret; false when there is none.
	/// </summary>
	public bool FoldAtCaret()
	{
		var text = Source;
		var at = Math.Clamp( CaretAt, 0, text.Length );
		var lineStart = PicassoFxCodeText.LineStart( text, at );
		var lineEnd = PicassoFxCodeText.LineEnd( text, at );
		PicassoCodeFold around = null;
		foreach ( var fold in Regions )
		{
			if ( fold.Start > lineEnd ) break;
			if ( _view.FoldedAt( fold.Start, fold.End ) is not null ) continue;
			if ( fold.Start >= lineStart )
			{
				Fold( fold );
				return true;
			}
			if ( fold.Start <= at && at <= fold.End ) around = fold;
		}

		if ( around is null ) return false;
		Fold( around );
		return true;
	}

	/// <summary>Ctrl+Shift+]: unfolds every chip on the caret's shown line; false when there is none.</summary>
	public bool UnfoldAtCaret()
	{
		var shown = _view.Display;
		var at = Math.Clamp( CaretPosition, 0, shown.Length );
		var lineStart = at == 0 ? 0 : shown.LastIndexOf( '\n', at - 1 ) + 1;
		var lineEnd = shown.IndexOf( '\n', at );
		if ( lineEnd < 0 ) lineEnd = shown.Length;
		var unfold = new List<PicassoCodeFold>();
		foreach ( var fold in _view.Shown ) if ( fold.ShownAt >= lineStart && fold.ShownAt <= lineEnd ) unfold.Add( fold );
		if ( unfold.Count == 0 ) return false;
		var caret = CaretAt;
		foreach ( var fold in unfold ) _view.Unfold( fold.Start, fold.End );
		Keep( caret );
		return true;
	}

	/// <summary>Folds every data part of <see cref="Regions"/> (Ctrl+K Ctrl+0); how many more were folded.</summary>
	public int FoldAllData()
	{
		var data = new List<PicassoCodeFold>();
		foreach ( var fold in Regions ) if ( fold.Kind == PicassoCodeFold.KindData ) data.Add( fold );
		var caret = CaretAt;
		var count = _view.FoldAll( data );
		if ( count > 0 ) Keep( caret );
		return count;
	}

	/// <summary>Unfolds everything (Ctrl+K Ctrl+J); how many were folded.</summary>
	public int UnfoldAll()
	{
		var caret = CaretAt;
		var count = _view.UnfoldAll();
		if ( count > 0 ) Keep( caret );
		return count;
	}

	/// <summary>Folds exactly <paramref name="folds"/> (an opening's remembered or default folds), after unfolding everything.</summary>
	public void FoldOnly( List<PicassoCodeFold> folds )
	{
		var caret = CaretAt;
		_view.UnfoldAll();
		_view.FoldAll( folds );
		Keep( caret );
	}

	// Shows the text again after the folds changed, the caret at full place <paramref name="caret"/> (a fold's start when hidden)
	void Keep( int caret )
	{
		ShowText();
		if ( _label is not null ) _label.SetSelection( 0, 0 );
		var shown = _view.ToDisplay( caret );
		CaretPosition = shown;
		_shownCaret = shown;
	}

	/// <summary>The folded part whose chip is under <paramref name="screen"/> (screen pixels), or null.</summary>
	public PicassoCodeFold ChipAt( Vector2 screen )
	{
		if ( _label is null || !_view.HasFolds ) return null;
		var at = _label.GetCharacterAtScreenPosition( screen );
		return at < 0 ? null : _view.ChipOver( at );
	}

	// Pasted text (Ctrl+V): line breaks as \n (the clipboard brings \r\n); a whole line copied with nothing selected
	// goes in above the caret's line, as an IDE does, the caret staying where it was in the text. A paste that would make
	// the text longer than MostLength never reaches the engine's entry (laying out a huge paste hangs the game)
	public override void OnPaste( string text )
	{
		text = Clean( text );
		if ( IsCode && MostLength > 0 && Source.Length - (SelectionTo - SelectionFrom) + text.Length > MostLength )
		{
			var refused = Refused;
			if ( refused is not null ) refused.Invoke( text );
			return;
		}

		if ( IsCode && _lineCopy != "" && text == _lineCopy && SelectionFrom == SelectionTo )
		{
			var at = Math.Clamp( CaretAt, 0, Source.Length );
			var lineStart = PicassoFxCodeText.LineStart( Source, at );
			ReplaceRange( lineStart, lineStart, text );
			PutCaret( at + text.Length );
			return;
		}

		base.OnPaste( text );
	}

	/// <summary>Makes the text <paramref name="text"/> as one undoable step, changing only what differs and keeping the caret near where it was.</summary>
	public void Rewrite( string text )
	{
		text = Clean( text );
		var now = Source;
		if ( now == text ) return;
		var caret = CaretAt;
		var most = Math.Min( now.Length, text.Length );
		var suffix = PicassoCodeFoldView.CommonSuffix( now, text, most );
		var prefix = PicassoCodeFoldView.CommonPrefix( now, text, most - suffix );
		ReplaceRange( prefix, now.Length - suffix, text.Substring( prefix, text.Length - suffix - prefix ) );
		PutCaret( caret <= prefix ? caret : Math.Clamp( caret + text.Length - now.Length, 0, text.Length ) );
	}

	/// <summary>Where <paramref name="at"/> is drawn now, in screen pixels (a caret's box; a folded place: its chip's start); empty before the text is laid out.</summary>
	public Rect RectAt( int at )
	{
		if ( _label is null || _label.Box.Rect.Width <= 0f ) return new Rect( 0, 0, 0, 0 );
		return _label.GetCaretRect( Math.Clamp( _view.ToDisplay( Math.Clamp( at, 0, Source.Length ) ), 0, _view.Display.Length ) );
	}

	/// <summary>The shown text's place under <paramref name="screen"/> (screen pixels; the nearest on that line), or -1.</summary>
	public int ShownOffsetAt( Vector2 screen ) => _label is null ? -1 : _label.GetCharacterAtScreenPosition( screen );

	/// <summary>The place of the character under <paramref name="screen"/> (screen pixels), or -1 off the text or on a chip.</summary>
	public int OffsetAt( Vector2 screen )
	{
		if ( _label is null ) return -1;
		var at = _label.GetCharacterAtScreenPosition( screen );
		if ( at < 0 || _view.ChipOver( at ) is not null ) return -1;
		return _view.ToFull( at, false );
	}

	/// <summary>
	/// Colours shown places <paramref name="from"/> on: <paramref name="keys"/> holds a <see cref="PicassoFxHighlighter"/>
	/// class (or <see cref="ChipKind"/>) per shown character, with <see cref="ErrorBit"/>, <see cref="MatchBit"/> and
	/// <see cref="CurrentBit"/> over it (<see cref="PicassoCodeFoldView.WindowKeys"/> makes them); the rest of the text
	/// stays plain until painted. One style per look, made once.
	/// </summary>
	public void Paint( int[] keys, int from )
	{
		if ( _label is null ) return;
		_label.ClearStyleSpans();
		var length = Math.Min( keys.Length, _view.Display.Length - from );
		var run = 0;
		for ( int i = 1; i <= length; i++ )
		{
			if ( i < length && keys[i] == keys[run] ) continue;
			_label.SetStyleSpan( from + run, from + i, StyleOf( keys[run] ) );
			run = i;
		}
	}

	/// <summary>How wide the shown text is laid out (screen pixels; the longest line).</summary>
	public float TextWidth => _label is null ? 0f : _label.Box.Rect.Width;

	Sandbox.UI.Styles StyleOf( int key )
	{
		if ( _styles.ContainsKey( key ) ) return _styles[key];
		var style = new Sandbox.UI.Styles();
		var kind = key & 15;
		if ( kind == ChipKind )
		{
			style.FontColor = (key & ErrorBit) != 0 ? _error : _chip;
			style.BackgroundColor = _chipBack;
		}
		else style.FontColor = _colours[kind < _colours.Count ? kind : 0];
		if ( (key & ErrorBit) != 0 )
		{
			style.TextDecorationLine = Sandbox.UI.TextDecoration.Underline;
			style.TextDecorationColor = _error;
		}

		if ( (key & CurrentBit) != 0 ) style.BackgroundColor = _current;
		else if ( (key & MatchBit) != 0 ) style.BackgroundColor = _match;
		_styles[key] = style;
		return style;
	}

	// ---- Escape

	/// <summary>
	/// The engine's Escape (its onescape to the focused panel; a keyboard's Escape never arrives as a typed key):
	/// offered to <see cref="Keys"/> as "onescape"; what they don't take goes on up (the menu's Go back) with the focus
	/// kept, instead of the engine's entry blurring and swallowing it.
	/// </summary>
	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		var keys = Keys;
		if ( keys is not null && keys.Invoke( "onescape" ) )
		{
			e.StopPropagation();
			return;
		}

		_refocus = true;
	}

	public override void Tick()
	{
		base.Tick();
		StepOverChip();
		if ( !_refocus ) return;
		_refocus = false;
		// Asked every time: the blur is only pending until the UI's focus pass, so HasFocus can still read true here
		if ( !AncestorsAndSelf.Any( x => x.HasClass( "hidden" ) ) ) Focus();
	}

	// A caret moved inside a chip (arrows, a click between its characters) goes on to the side it was heading for
	void StepOverChip()
	{
		var caret = CaretPosition;
		if ( caret == _shownCaret ) return;
		var chip = _view.HasFolds && (_label is null || !_label.HasSelection()) ? _view.ChipInside( caret ) : null;
		if ( chip is not null )
		{
			caret = _shownCaret <= chip.ShownAt ? chip.ShownAt + chip.Chip.Length : chip.ShownAt;
			CaretPosition = caret;
		}
		_shownCaret = caret;
	}

	// ---- Keys

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		_swallowNewLine = false;
		var name = (e.HasCtrl ? "ctrl+" : "") + (e.HasAlt ? "alt+" : "") + (e.HasShift ? "shift+" : "") + e.Button;
		var keys = Keys;
		if ( keys is not null && keys.Invoke( name ) )
		{
			if ( e.Button == "space" ) _swallowSpace = true;
			e.StopPropagation = true;
			return;
		}

		if ( IsCode && !Disabled && !ReadOnly )
		{
			if ( e.Button == "tab" && !e.HasCtrl )
			{
				e.StopPropagation = true;
				var from = SelectionFrom;
				var to = SelectionTo;
				if ( from == to && !e.HasShift ) ReplaceRange( from, to, Indent );
				else IndentLines( from, to, e.HasShift );
				return;
			}

			if ( e.Button == "backspace" && !e.HasCtrl && SelectionFrom == SelectionTo && DeletePair() )
			{
				e.StopPropagation = true;
				return;
			}

			if ( EditKey( name ) )
			{
				e.StopPropagation = true;
				return;
			}
		}

		base.OnButtonTyped( e );
	}

	// The IDE keys this entry does itself; false leaves the key to the engine's entry
	bool EditKey( string name )
	{
		var text = Source;
		var from = SelectionFrom;
		var to = SelectionTo;
		var caret = Math.Clamp( CaretAt, 0, text.Length );
		switch ( name )
		{
			case "ctrl+d":
				Use( PicassoFxLineEdits.Duplicate( text, from, to ) );
				return true;
			case "ctrl+shift+k":
				Use( PicassoFxLineEdits.Delete( text, from, to ) );
				return true;
			case "alt+up":
				Use( PicassoFxLineEdits.Move( text, from, to, true ) );
				return true;
			case "alt+down":
				Use( PicassoFxLineEdits.Move( text, from, to, false ) );
				return true;
			case "ctrl+enter":
			case "ctrl+pad_enter":
				Use( PicassoFxLineEdits.NewLineBelow( text, caret, Indent ) );
				_swallowNewLine = true;
				return true;
			case "ctrl+shift+enter":
			case "ctrl+shift+pad_enter":
				Use( PicassoFxLineEdits.NewLineAbove( text, caret ) );
				_swallowNewLine = true;
				return true;
			case "ctrl+z":
				UndoStep();
				return true;
			case "ctrl+y":
			case "ctrl+shift+z":
				RedoStep();
				return true;
			case "ctrl+a":
				SelectRange( 0, text.Length );
				return true;
			case "home":
				PutCaret( PicassoFxLineEdits.SmartHome( text, caret ) );
				return true;
			case "shift+home":
				Extend( PicassoFxLineEdits.SmartHome( text, caret ) );
				return true;
			case "end":
				PutCaret( PicassoFxCodeText.LineEnd( text, caret ) );
				return true;
			case "shift+end":
				Extend( PicassoFxCodeText.LineEnd( text, caret ) );
				return true;
			case "ctrl+left":
				PutCaret( to > from ? from : PicassoFxLineEdits.WordLeft( text, caret ) );
				return true;
			case "ctrl+right":
				PutCaret( to > from ? to : PicassoFxLineEdits.WordRight( text, caret ) );
				return true;
			case "ctrl+shift+left":
				Extend( PicassoFxLineEdits.WordLeft( text, caret ) );
				return true;
			case "ctrl+shift+right":
				Extend( PicassoFxLineEdits.WordRight( text, caret ) );
				return true;
			case "ctrl+backspace":
				Use( PicassoFxLineEdits.DeleteWordLeft( text, from, to ) );
				return true;
			case "ctrl+delete":
				Use( PicassoFxLineEdits.DeleteWordRight( text, from, to ) );
				return true;
		}

		return false;
	}

	// A line operation as one undo step, then its selection (or caret)
	void Use( PicassoFxLineEdit edit )
	{
		if ( edit is null ) return;
		ReplaceRange( edit.Start, edit.End, edit.Text );
		if ( edit.SelectFrom == edit.SelectTo ) PutCaret( edit.SelectFrom );
		else SelectRange( edit.SelectFrom, edit.SelectTo );
	}

	// Shift with a caret move: the selection from where it was anchored to <paramref name="at"/>
	void Extend( int at )
	{
		var from = SelectionFrom;
		var to = SelectionTo;
		var anchor = from == to ? CaretAt : CaretAt == from ? to : from;
		if ( anchor == at ) PutCaret( at );
		else SelectRange( anchor, at );
	}

	// Ctrl+C / Ctrl+X (the engine asks the focused entry what to put on the clipboard): the full text selected (folded
	// parts whole); with nothing selected, the whole line with its newline; a cut takes it out as one undo step
	public override string GetClipboardValue( bool cut )
	{
		var from = SelectionFrom;
		var to = SelectionTo;
		if ( !IsCode )
		{
			_lineCopy = "";
			return base.GetClipboardValue( cut );
		}

		var text = Source;
		if ( to > from )
		{
			_lineCopy = "";
			var part = text.Substring( from, to - from );
			if ( cut && !Disabled && !ReadOnly ) ReplaceRange( from, to, "" );
			return part;
		}

		var line = PicassoFxLineEdits.WholeLines( text, from, to );
		_lineCopy = line;
		if ( cut && !Disabled && !ReadOnly ) Use( PicassoFxLineEdits.Cut( text, Math.Clamp( CaretAt, 0, text.Length ) ) );
		return line;
	}

	/// <summary>The code's text size and line height (UI units), for the editor's zoom.</summary>
	public void SetTextSize( float size, float line )
	{
		Style.FontSize = Sandbox.UI.Length.Pixels( size );
		if ( _label is null ) return;
		_label.Style.FontSize = Sandbox.UI.Length.Pixels( size );
		_label.Style.LineHeight = Sandbox.UI.Length.Pixels( line );
	}

	public override void OnKeyTyped( char k )
	{
		if ( _swallowSpace && k == ' ' )
		{
			_swallowSpace = false;
			return;
		}

		_swallowSpace = false;
		if ( _swallowNewLine && (k == '\n' || k == '\r') )
		{
			_swallowNewLine = false;
			return;
		}

		// Characters a held Ctrl types (Ctrl+Backspace's DEL, Ctrl+D's 0x04, …) are not text
		if ( k == (char)127 || (k < ' ' && k != '\n' && k != '\r' && k != '\t') ) return;
		if ( !IsCode || Disabled || ReadOnly )
		{
			base.OnKeyTyped( k );
			return;
		}

		if ( k == '\r' ) k = '\n';
		if ( k == '\n' )
		{
			NewLine();
			return;
		}

		if ( TypePaired( k ) ) return;
		base.OnKeyTyped( k );
	}

	// Enter: the line's indent, one more after {, and a } right after the caret goes to its own line
	void NewLine()
	{
		var text = Source;
		var from = SelectionFrom;
		var to = SelectionTo;
		var indent = PicassoFxCodeText.Indentation( text, from );
		var opens = PicassoFxCodeText.Before( text, from ) == '{';
		var after = to < text.Length ? text[to] : '\0';
		if ( opens && after == '}' )
		{
			ReplaceRange( from, to, "\n" + indent + Indent + "\n" + indent );
			PutCaret( from + 2 + indent.Length + Indent.Length - 1 );
			return;
		}

		ReplaceRange( from, to, "\n" + indent + (opens ? Indent : "") );
	}

	// ( [ { " close themselves; a closer typed before the same closer steps over it; a } on an empty line steps back
	bool TypePaired( char k )
	{
		var text = Source;
		var from = SelectionFrom;
		var to = SelectionTo;
		var next = to < text.Length ? text[to] : '\0';
		if ( from == to && (k == ')' || k == ']' || k == '}' || k == '"') && next == k )
		{
			PutCaret( to + 1 );
			return true;
		}

		if ( k == '}' && from == to )
		{
			var start = PicassoFxCodeText.LineStart( text, from );
			var before = text.Substring( start, from - start );
			if ( before.Length > 0 && before.Trim().Length == 0 && before.EndsWith( Indent ) )
			{
				ReplaceRange( from - Indent.Length, from, "}" );
				return true;
			}

			return false;
		}

		var close = k == '(' ? ")" : k == '[' ? "]" : k == '{' ? "}" : k == '"' ? "\"" : "";
		if ( close == "" ) return false;

		// Only before a space, a closer or the end of the line, and a quote only when it doesn't end a text
		var free = next == '\0' || next == ' ' || next == '\t' || next == '\n' || next == ')' || next == ']' || next == '}' || next == ';' || next == ',';
		if ( !free || from != to ) return false;
		if ( k == '"' && from > 0 && PicassoFxCodeText.IsWordCharacter( text[from - 1] ) ) return false;
		ReplaceRange( from, to, k.ToString() + close );
		PutCaret( from + 1 );
		return true;
	}

	// Backspace between an empty pair takes both
	bool DeletePair()
	{
		var text = Source;
		var at = CaretAt;
		if ( at <= 0 || at >= text.Length ) return false;
		var pair = text.Substring( at - 1, 2 );
		if ( pair != "()" && pair != "[]" && pair != "{}" && pair != "\"\"" ) return false;
		ReplaceRange( at - 1, at + 1, "" );
		return true;
	}

	// Tab / Shift+Tab over a selection: every line in it one indent in or out
	void IndentLines( int from, int to, bool outdent )
	{
		var text = Source;
		var first = PicassoFxCodeText.LineStart( text, from );
		var lastEnd = PicassoFxCodeText.LineEnd( text, to > from && to > 0 && text[to - 1] == '\n' ? to - 1 : to );
		var lines = text.Substring( first, lastEnd - first ).Split( '\n' );
		var result = new System.Text.StringBuilder();
		for ( int i = 0; i < lines.Length; i++ )
		{
			if ( i > 0 ) result.Append( '\n' );
			var line = lines[i];
			if ( !outdent ) result.Append( line.Length > 0 ? Indent + line : line );
			else if ( line.StartsWith( "\t" ) ) result.Append( line.Substring( 1 ) );
			else if ( line.StartsWith( "    " ) ) result.Append( line.Substring( 4 ) );
			else result.Append( line.TrimStart( ' ' ) );
		}

		var written = result.ToString();
		ReplaceRange( first, lastEnd, written );
		SelectRange( first, first + written.Length );
	}

	// A press on a chip unfolds it (the caret at its start); Ctrl+click goes to the definition
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( !e.HasCtrl )
		{
			var chip = ChipAt( Mouse.Position );
			if ( chip is null ) return;
			var start = chip.Start;
			_view.Unfold( chip.Start, chip.End );
			Keep( start );
			return;
		}

		var clicked = CtrlClicked;
		if ( clicked is null ) return;
		var at = OffsetAt( Mouse.Position );
		if ( at >= 0 ) clicked.Invoke( at );
	}

	// A right-click puts the caret where it was (outside the selection), then the editor's menu acts there
	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		var clicked = RightClicked;
		if ( clicked is null ) return;
		e.StopPropagation();
		var shown = ShownOffsetAt( Mouse.Position );
		if ( shown >= 0 )
		{
			var at = _view.ToFull( shown, false );
			if ( at < SelectionFrom || at > SelectionTo ) PutCaret( at );
		}
		clicked.Invoke();
	}

	static string Clean( string text ) => (text ?? "").Replace( "\r\n", "\n" ).Replace( '\r', '\n' );
}
