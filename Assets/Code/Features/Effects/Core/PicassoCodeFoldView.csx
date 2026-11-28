/// <summary>
/// The code editor's text with parts folded away, engine-free: <see cref="Full"/> is the text (what is saved,
/// checked, searched and undone), <see cref="Display"/> what the entry shows (each outermost folded part replaced by
/// its chip). Maps places both ways, takes the entry's edits of the shown text back to the full text (an edit that
/// reaches into a chip is refused: the entry unfolds it instead), keeps the folds through edits around them (an edit
/// into one unfolds it), holds the undo history in full texts, and numbers the shown lines with their true numbers.
/// Diffs use native compares (a binary search over <c>string.CompareOrdinal</c>), never a loop a character.
/// </summary>
public sealed class PicassoCodeFoldView
{
	/// <summary>Edit kinds for undo: one step each, or a run of typed / deleted characters joined into one.</summary>
	public const int EditSingle = 0;
	public const int EditTyping = 1;
	public const int EditDeleting = 2;
	public const int MostUndoSteps = 100;
	const float RunSeconds = 1f;

	public string Full { get; private set; } = "";
	public string Display { get; private set; } = "";
	/// <summary>Every folded part by start (an outer before an inner at the same start); inner ones stay folded under an outer one.</summary>
	public List<PicassoCodeFold> Folded { get; private set; } = new List<PicassoCodeFold>();
	/// <summary>The outermost folded parts, whose chips are in <see cref="Display"/>, in order.</summary>
	public List<PicassoCodeFold> Shown { get; private set; } = new List<PicassoCodeFold>();
	/// <summary>Bumped whenever the folded set changes (line numbers and gutter marks follow it).</summary>
	public int FoldVersion { get; private set; }
	/// <summary>The fold an edit reached into when <see cref="DisplayEdit"/> refused it.</summary>
	public PicassoCodeFold Touched { get; private set; }

	List<string> _undo = new List<string>();
	List<string> _redo = new List<string>();
	int _runKind = EditSingle;
	int _runAt = -1;
	float _runTime = -100f;

	public bool HasFolds => Shown.Count > 0;
	public bool CanUndo => _undo.Count > 0;
	public bool CanRedo => _redo.Count > 0;

	/// <summary>A new text: nothing folded, no history.</summary>
	public void Load( string full )
	{
		Full = full ?? "";
		Folded = new List<PicassoCodeFold>();
		_undo.Clear();
		_redo.Clear();
		_runKind = EditSingle;
		FoldVersion++;
		Rebuild();
	}

	// The shown text from the full one and the outermost folds
	void Rebuild()
	{
		Shown = new List<PicassoCodeFold>();
		var reach = -1;
		foreach ( var fold in Folded )
		{
			if ( fold.Start < reach ) continue;
			Shown.Add( fold );
			reach = fold.End;
		}

		if ( Shown.Count == 0 )
		{
			Display = Full;
			return;
		}

		var text = new System.Text.StringBuilder();
		var at = 0;
		foreach ( var fold in Shown )
		{
			text.Append( Full, at, fold.Start - at );
			fold.ShownAt = text.Length;
			text.Append( fold.Chip );
			at = fold.End;
		}
		text.Append( Full, at, Full.Length - at );
		Display = text.ToString();
	}

	// ---- Folding

	/// <summary>Folds <paramref name="fold"/> (a copy is kept); false when it no longer fits the text or overlaps a fold partly.</summary>
	public bool Fold( PicassoCodeFold fold )
	{
		if ( !Add( fold ) ) return false;
		FoldVersion++;
		Rebuild();
		return true;
	}

	/// <summary>Folds every one of <paramref name="folds"/> that fits (one rebuild); how many were folded.</summary>
	public int FoldAll( List<PicassoCodeFold> folds )
	{
		var count = 0;
		if ( folds is not null ) foreach ( var fold in folds ) if ( Add( fold ) ) count++;
		if ( count == 0 ) return 0;
		FoldVersion++;
		Rebuild();
		return count;
	}

	bool Add( PicassoCodeFold fold )
	{
		if ( fold is null || fold.Start < 0 || fold.End > Full.Length || fold.End <= fold.Start ) return false;
		var at = 0;
		for ( int i = 0; i < Folded.Count; i++ )
		{
			var other = Folded[i];
			if ( other.Start == fold.Start && other.End == fold.End ) return false;
			var nested = (fold.Start >= other.Start && fold.End <= other.End) || (other.Start >= fold.Start && other.End <= fold.End);
			var apart = fold.End <= other.Start || fold.Start >= other.End;
			if ( !nested && !apart ) return false;
			if ( other.Start < fold.Start || (other.Start == fold.Start && other.End > fold.End) ) at = i + 1;
		}
		Folded.Insert( at, fold.Copy() );
		return true;
	}

	/// <summary>Unfolds the fold at exactly <paramref name="start"/> to <paramref name="end"/>; false when none is.</summary>
	public bool Unfold( int start, int end )
	{
		for ( int i = 0; i < Folded.Count; i++ )
		{
			if ( Folded[i].Start != start || Folded[i].End != end ) continue;
			Folded.RemoveAt( i );
			FoldVersion++;
			Rebuild();
			return true;
		}
		return false;
	}

	/// <summary>Unfolds every fold hiding <paramref name="at"/> (strictly inside it); how many.</summary>
	public int UnfoldAt( int at )
	{
		var count = 0;
		for ( int i = Folded.Count - 1; i >= 0; i-- )
		{
			if ( at <= Folded[i].Start || at >= Folded[i].End ) continue;
			Folded.RemoveAt( i );
			count++;
		}
		if ( count == 0 ) return 0;
		FoldVersion++;
		Rebuild();
		return count;
	}

	/// <summary>Unfolds everything; how many were folded.</summary>
	public int UnfoldAll()
	{
		var count = Folded.Count;
		if ( count == 0 ) return 0;
		Folded = new List<PicassoCodeFold>();
		FoldVersion++;
		Rebuild();
		return count;
	}

	/// <summary>Whether <paramref name="at"/> is hidden (strictly inside a shown fold).</summary>
	public bool IsHidden( int at )
	{
		foreach ( var fold in Shown )
		{
			if ( at <= fold.Start ) return false;
			if ( at < fold.End ) return true;
		}
		return false;
	}

	/// <summary>The fold folded at exactly <paramref name="start"/> to <paramref name="end"/> (shown or nested), or null.</summary>
	public PicassoCodeFold FoldedAt( int start, int end )
	{
		foreach ( var fold in Folded ) if ( fold.Start == start && fold.End == end ) return fold;
		return null;
	}

	// ---- Places

	/// <summary>Where full place <paramref name="at"/> shows (inside a fold: its chip's start).</summary>
	public int ToDisplay( int at )
	{
		var hidden = 0;
		foreach ( var fold in Shown )
		{
			if ( at <= fold.Start ) break;
			if ( at < fold.End ) return fold.ShownAt;
			hidden += fold.Length - fold.Chip.Length;
		}
		return at - hidden;
	}

	/// <summary>The full place of shown place <paramref name="at"/>; inside a chip its fold's start, or its end when <paramref name="towardEnd"/>.</summary>
	public int ToFull( int at, bool towardEnd )
	{
		var hidden = 0;
		foreach ( var fold in Shown )
		{
			if ( at <= fold.ShownAt ) break;
			if ( at < fold.ShownAt + fold.Chip.Length ) return towardEnd ? fold.End : fold.Start;
			hidden += fold.Length - fold.Chip.Length;
		}
		return Math.Clamp( at + hidden, 0, Full.Length );
	}

	/// <summary>The shown fold whose chip covers shown place <paramref name="at"/> (from its first character to its last), or null.</summary>
	public PicassoCodeFold ChipOver( int at )
	{
		foreach ( var fold in Shown )
		{
			if ( at < fold.ShownAt ) return null;
			if ( at < fold.ShownAt + fold.Chip.Length ) return fold;
		}
		return null;
	}

	/// <summary>The shown fold whose chip has shown place <paramref name="at"/> strictly inside it, or null.</summary>
	public PicassoCodeFold ChipInside( int at )
	{
		var fold = ChipOver( at );
		return fold is not null && at > fold.ShownAt ? fold : null;
	}

	// ---- Edits

	/// <summary>
	/// Replaces full <paramref name="start"/> to <paramref name="end"/> with <paramref name="text"/>, as an undo step
	/// (<paramref name="kind"/>: <see cref="EditTyping"/> / <see cref="EditDeleting"/> join a run within a second, at
	/// <paramref name="now"/> seconds). Folds before it move, folds after stay, folds it reaches into unfold.
	/// </summary>
	public void Edit( int start, int end, string text, int kind, float now )
	{
		start = Math.Clamp( start, 0, Full.Length );
		end = Math.Clamp( end, start, Full.Length );
		text = text ?? "";
		if ( start == end && text.Length == 0 ) return;
		Remember( kind, start, now );
		Change( start, end, text );
	}

	// The edit itself, folds kept around it
	void Change( int start, int end, string text )
	{
		Full = Full.Substring( 0, start ) + text + Full.Substring( end );
		var delta = text.Length - (end - start);
		var dropped = false;
		for ( int i = Folded.Count - 1; i >= 0; i-- )
		{
			var fold = Folded[i];
			if ( end <= fold.Start )
			{
				fold.Start += delta;
				fold.End += delta;
			}
			else if ( start < fold.End )
			{
				Folded.RemoveAt( i );
				dropped = true;
			}
		}
		if ( dropped ) FoldVersion++;
		Rebuild();
	}

	void Remember( int kind, int at, float now )
	{
		_redo.Clear();
		var joins = kind != EditSingle && kind == _runKind && now - _runTime < RunSeconds && Math.Abs( at - _runAt ) <= 1 && _undo.Count > 0;
		_runKind = kind;
		_runAt = kind == EditTyping ? at + 1 : at;
		_runTime = now;
		if ( joins ) return;
		_undo.Add( Full );
		if ( _undo.Count > MostUndoSteps ) _undo.RemoveAt( 0 );
	}

	/// <summary>
	/// Takes the entry's edit of the shown text (it now shows <paramref name="shown"/>, the caret at
	/// <paramref name="caret"/>) back to the full text. False when it reached into a chip (or copied one): nothing
	/// changed, <see cref="Touched"/> is that fold, and the entry should show <see cref="Display"/> again.
	/// </summary>
	public bool DisplayEdit( string shown, int caret, float now )
	{
		Touched = null;
		shown = shown ?? "";
		var old = Display;
		if ( shown == old ) return true;
		caret = Math.Clamp( caret, 0, shown.Length );
		var suffix = CommonSuffix( old, shown, Math.Min( old.Length, shown.Length - caret ) );
		var prefix = CommonPrefix( old, shown, Math.Min( old.Length, shown.Length ) - suffix );
		var from = prefix;
		var to = old.Length - suffix;
		var text = shown.Substring( prefix, shown.Length - suffix - prefix );
		foreach ( var fold in Shown )
		{
			var chipFrom = fold.ShownAt;
			var chipTo = chipFrom + fold.Chip.Length;
			// A chip's words brought in (a drag of shown text) are not code: refused wherever they land
			var copied = text.Length >= fold.Chip.Trim().Length && text.IndexOf( fold.Chip.Trim(), System.StringComparison.Ordinal ) >= 0;
			if ( !copied && (to <= chipFrom || from >= chipTo) ) continue;
			if ( !copied && from <= chipFrom && to >= chipTo ) continue;
			Touched = fold;
			return false;
		}

		var kind = EditSingle;
		if ( to == from && text.Length == 1 && text[0] != ' ' && text[0] != '\n' && text[0] != '\t' ) kind = EditTyping;
		else if ( to == from + 1 && text.Length == 0 ) kind = EditDeleting;
		var start = ToFull( from, false );
		var end = ToFull( to, true );
		if ( to == from ) end = start;
		Edit( start, end, text, kind, now );
		return true;
	}

	/// <summary>Undoes the last step; the caret's full place after it (the end of what came back), or -1 with nothing to undo.</summary>
	public int Undo()
	{
		if ( _undo.Count == 0 ) return -1;
		var back = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		_redo.Add( Full );
		_runKind = EditSingle;
		return Become( back );
	}

	/// <summary>Redoes the last undone step; the caret's full place after it, or -1 with nothing to redo.</summary>
	public int Redo()
	{
		if ( _redo.Count == 0 ) return -1;
		var again = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		_undo.Add( Full );
		_runKind = EditSingle;
		return Become( again );
	}

	// The full text becomes <paramref name="text"/> through the one span that differs (folds kept around it)
	int Become( string text )
	{
		var suffix = CommonSuffix( Full, text, Math.Min( Full.Length, text.Length ) );
		var prefix = CommonPrefix( Full, text, Math.Min( Full.Length, text.Length ) - suffix );
		var inserted = text.Substring( prefix, text.Length - suffix - prefix );
		Change( prefix, Full.Length - suffix, inserted );
		return prefix + inserted.Length;
	}

	/// <summary>How many characters <paramref name="a"/> and <paramref name="b"/> share from the start, at most <paramref name="most"/>.</summary>
	public static int CommonPrefix( string a, string b, int most )
	{
		var low = 0;
		var high = Math.Max( 0, Math.Min( most, Math.Min( a.Length, b.Length ) ) );
		while ( low < high )
		{
			var mid = (low + high + 1) / 2;
			if ( string.CompareOrdinal( a, 0, b, 0, mid ) == 0 ) low = mid;
			else high = mid - 1;
		}
		return low;
	}

	/// <summary>How many characters <paramref name="a"/> and <paramref name="b"/> share at the end, at most <paramref name="most"/>.</summary>
	public static int CommonSuffix( string a, string b, int most )
	{
		var low = 0;
		var high = Math.Max( 0, Math.Min( most, Math.Min( a.Length, b.Length ) ) );
		while ( low < high )
		{
			var mid = (low + high + 1) / 2;
			if ( string.CompareOrdinal( a, a.Length - mid, b, b.Length - mid, mid ) == 0 ) low = mid;
			else high = mid - 1;
		}
		return low;
	}

	// ---- Lines and colours

	/// <summary>The shown text's line count (a native search a line).</summary>
	public int ShownLines() => PicassoCodeFolds.Breaks( Display, 0, Display.Length ) + 1;

	/// <summary>The true (full text) number of each shown line, a line each: the gutter's numbers.</summary>
	public string LineNumbers()
	{
		var numbers = new System.Text.StringBuilder();
		var text = Display;
		var line = 1;
		var at = 0;
		var next = 0;
		while ( true )
		{
			while ( next < Shown.Count && Shown[next].ShownAt < at )
			{
				line += Shown[next].Lines;
				next++;
			}
			if ( at > 0 ) numbers.Append( '\n' );
			numbers.Append( line );
			var end = text.IndexOf( '\n', at );
			if ( end < 0 ) break;
			at = end + 1;
			line++;
		}
		return numbers.ToString();
	}

	/// <summary>The 0-based shown line of full place <paramref name="at"/>.</summary>
	public int ShownLineOf( int at )
	{
		var shown = ToDisplay( Math.Clamp( at, 0, Full.Length ) );
		return PicassoCodeFolds.Breaks( Display, 0, shown );
	}

	/// <summary>
	/// The colour keys of shown places <paramref name="from"/> to <paramref name="to"/> (one a character, from
	/// <paramref name="runs"/>, never touching what is folded away); each chip <paramref name="chipKey"/> with the bits of
	/// <paramref name="marks"/> (pairs of a full place and its bits: a mistake, find matches) that fall inside its fold.
	/// </summary>
	public int[] WindowKeys( PicassoCodeColourRuns runs, int from, int to, int chipKey, List<int> marks )
	{
		from = Math.Clamp( from, 0, Display.Length );
		to = Math.Clamp( to, from, Display.Length );
		var keys = new int[to - from];
		var at = from;
		foreach ( var fold in Shown )
		{
			var chipEnd = fold.ShownAt + fold.Chip.Length;
			if ( chipEnd <= at ) continue;
			if ( fold.ShownAt >= to ) break;
			if ( fold.ShownAt > at )
			{
				var full = ToFull( at, false );
				runs.Fill( keys, at - from, full, full + fold.ShownAt - at );
				at = fold.ShownAt;
			}

			var bits = 0;
			if ( marks is not null )
				for ( int m = 0; m + 1 < marks.Count; m += 2 )
					if ( marks[m] >= fold.Start && marks[m] < fold.End ) bits |= marks[m + 1];
			var end = Math.Min( chipEnd, to );
			for ( ; at < end; at++ ) keys[at - from] = chipKey | bits;
		}

		if ( at < to )
		{
			var full = ToFull( at, false );
			runs.Fill( keys, at - from, full, full + to - at );
		}
		return keys;
	}
}
