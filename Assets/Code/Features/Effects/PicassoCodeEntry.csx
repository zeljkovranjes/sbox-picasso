/// <summary>
/// The code editor's text: a multi-line text entry (selecting, copying, pasting, the caret, scrolling to the caret and
/// undo are the engine's own) that edits the way a code editor does when <see cref="IsCode"/>: Enter keeps the line's
/// indent (one more after a {, and a } typed on an empty line steps back), brackets and quotes close themselves (typing
/// the closer steps over it), Backspace between an empty pair takes both, Tab and Shift+Tab indent the selected lines.
/// Colours what it shows (<see cref="Paint"/>: a class per character, with bits for underlined errors and marked
/// matches). Keys the editor takes first go to <see cref="Keys"/> ("ctrl+f", "f12", "escape", "down" while a list is
/// open, ...); Ctrl+click goes to <see cref="CtrlClicked"/>. Places are offsets in <see cref="Source"/> (one per
/// character: scripts are ASCII; other text still works, its colours may sit a little off).
/// </summary>
public sealed class PicassoCodeEntry : Sandbox.UI.TextEntry
{
	/// <summary>Bits over a character's class in <see cref="Paint"/>: an error's underline, a find match, the current match or a matching bracket.</summary>
	public const int ErrorBit = 16;
	public const int MatchBit = 32;
	public const int CurrentBit = 64;

	public const string Indent = "\t";

	/// <summary>Code editing (indents, pairs); off for a one-line entry (find, replace) that only wants <see cref="Keys"/>.</summary>
	public bool IsCode { get; set; } = true;

	/// <summary>Gets each key with its modifiers ("ctrl+shift+f"); true when it took the key.</summary>
	public System.Func<string, bool> Keys { get; set; }

	/// <summary>Gets the place clicked with Ctrl held (go to definition).</summary>
	public System.Action<int> CtrlClicked { get; set; }

	Sandbox.UI.Label _label;
	bool _swallowSpace;
	Dictionary<int, Sandbox.UI.Styles> _styles = new Dictionary<int, Sandbox.UI.Styles>();
	// The text's colour for each PicassoFxHighlighter class, in the theme shown (Light: VS Code's Light+, else Dark+)
	List<Color> _colours = new List<Color>();
	bool _light;
	Color _error = new Color( 1f, 0.37f, 0.34f, 1f );
	Color _match = new Color( 0.98f, 0.69f, 0.01f, 0.28f );
	Color _current = new Color( 0.98f, 0.69f, 0.01f, 0.55f );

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

	public string Source => Text ?? "";

	public int CaretAt => CaretPosition;

	/// <summary>The selection's first and last place (both the caret without one).</summary>
	public int SelectionFrom => _label is not null && _label.HasSelection() ? Math.Min( _label.SelectionStart, _label.SelectionEnd ) : CaretPosition;
	public int SelectionTo => _label is not null && _label.HasSelection() ? Math.Max( _label.SelectionStart, _label.SelectionEnd ) : CaretPosition;

	/// <summary>Sets the whole text, the undo starting over (a script opened).</summary>
	public void LoadText( string text )
	{
		Text = Clean( text );
		ClearUndoHistory();
		PutCaret( 0 );
		KeepLines();
	}

	/// <summary>Selects <paramref name="start"/> to <paramref name="end"/>, the caret at the end.</summary>
	public void SelectRange( int start, int end )
	{
		if ( _label is null ) return;
		_label.SetSelection( start, end );
		CaretPosition = end;
	}

	/// <summary>Puts the caret at <paramref name="at"/>, nothing selected.</summary>
	public void PutCaret( int at )
	{
		if ( _label is not null ) _label.SetSelection( 0, 0 );
		CaretPosition = at;
	}

	/// <summary>Replaces <paramref name="start"/> to <paramref name="end"/> with <paramref name="text"/>, as one step undo takes back.</summary>
	public void ReplaceRange( int start, int end, string text )
	{
		if ( end > start ) SelectRange( start, end );
		else PutCaret( start );
		OnPaste( Clean( text ) );
	}

	/// <summary>Makes the text <paramref name="text"/> as one undoable step, changing only what differs and keeping the caret near where it was.</summary>
	public void Rewrite( string text )
	{
		text = Clean( text );
		var now = Source;
		if ( now == text ) return;
		var caret = CaretPosition;
		var most = Math.Min( now.Length, text.Length );
		var prefix = 0;
		while ( prefix < most && now[prefix] == text[prefix] ) prefix++;
		var suffix = 0;
		while ( suffix < most - prefix && now[now.Length - 1 - suffix] == text[text.Length - 1 - suffix] ) suffix++;
		ReplaceRange( prefix, now.Length - suffix, text.Substring( prefix, text.Length - suffix - prefix ) );
		PutCaret( caret <= prefix ? caret : Math.Clamp( caret + text.Length - now.Length, 0, text.Length ) );
	}

	/// <summary>Where <paramref name="at"/> is drawn now, in screen pixels (a caret's box); empty before the text is laid out.</summary>
	public Rect RectAt( int at )
	{
		if ( _label is null || _label.Box.Rect.Width <= 0f ) return new Rect( 0, 0, 0, 0 );
		return _label.GetCaretRect( Math.Clamp( at, 0, Source.Length ) );
	}

	/// <summary>The place of the character under <paramref name="screen"/> (screen pixels), or -1 off the text.</summary>
	public int OffsetAt( Vector2 screen ) => _label is null ? -1 : _label.GetCharacterAtScreenPosition( screen );

	/// <summary>
	/// Colours the text: <paramref name="keys"/> holds a <see cref="PicassoFxHighlighter"/> class per character, with
	/// <see cref="ErrorBit"/>, <see cref="MatchBit"/> and <see cref="CurrentBit"/> over it. One style per look, made once.
	/// </summary>
	public void Paint( int[] keys )
	{
		if ( _label is null ) return;
		_label.ClearStyleSpans();
		var length = Math.Min( keys.Length, Source.Length );
		var run = 0;
		for ( int i = 1; i <= length; i++ )
		{
			if ( i < length && keys[i] == keys[run] ) continue;
			_label.SetStyleSpan( run, i, StyleOf( keys[run] ) );
			run = i;
		}
	}

	Sandbox.UI.Styles StyleOf( int key )
	{
		if ( _styles.ContainsKey( key ) ) return _styles[key];
		var style = new Sandbox.UI.Styles();
		var kind = key & 15;
		style.FontColor = _colours[kind < _colours.Count ? kind : 0];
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

	// ---- Keys

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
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
		}

		base.OnButtonTyped( e );
	}

	public override void OnKeyTyped( char k )
	{
		if ( _swallowSpace && k == ' ' )
		{
			_swallowSpace = false;
			return;
		}

		_swallowSpace = false;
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
		var at = CaretPosition;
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

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( !e.HasCtrl ) return;
		var clicked = CtrlClicked;
		if ( clicked is null ) return;
		var at = OffsetAt( Mouse.Position );
		if ( at >= 0 ) clicked.Invoke( at );
	}

	static string Clean( string text ) => (text ?? "").Replace( "\r\n", "\n" ).Replace( '\r', '\n' );
}
