/// <summary>
/// What a skin does to an item (a weapon, a cosmetic), read from its code (<see cref="PicassoItemSkinSource"/>): the
/// whole item's paint, each part's own paint, and the effects attached (names in the effects library).
/// </summary>
public sealed class PicassoItemLook
{
	public const int MaxParts = 64;
	/// <summary>The most effects a skin attaches: what the effects run on a held weapon (<c>PicassoEffectsSystem.WeaponCap</c>).</summary>
	public const int MaxEffects = 4;
	/// <summary>
	/// The most characters a look's brush strokes take as code (<see cref="PaintLength"/>): a skin stays well inside
	/// <see cref="PicassoItemCode.MaxSource"/> and other players' share of the network.
	/// </summary>
	public const int MostPaint = 12000;

	public PicassoItemPaint Whole { get; set; } = new PicassoItemPaint();
	public List<PicassoItemPaint> Parts { get; set; } = new List<PicassoItemPaint>();
	public List<string> Effects { get; set; } = new List<string>();

	/// <summary>The part called <paramref name="name"/>'s own paint, or null when it has none.</summary>
	public PicassoItemPaint Find( string name )
	{
		foreach ( var part in Parts )
			if ( part.Name == name ) return part;
		return null;
	}

	/// <summary>
	/// The paint for a part of another model of the same item (a weapon's first-person model, whose parts are named a
	/// little differently from the world model's the skin was made on): the part called <paramref name="name"/>, else
	/// the longest part name that starts <paramref name="name"/> word for word ("Magazine" for "Magazine full"), else
	/// a part whose name <paramref name="name"/> starts ("Magazine full" for "Magazine"); null when none matches.
	/// </summary>
	public PicassoItemPaint FindLike( string name )
	{
		var exact = Find( name );
		if ( exact is not null || string.IsNullOrEmpty( name ) ) return exact;
		PicassoItemPaint best = null;
		foreach ( var part in Parts )
		{
			if ( !StartsWords( name, part.Name ) ) continue;
			if ( best is null || part.Name.Length > best.Name.Length ) best = part;
		}
		if ( best is not null ) return best;
		foreach ( var part in Parts )
			if ( StartsWords( part.Name, name ) ) return part;
		return null;
	}

	// Whether text starts with words (whole words, any case)
	static bool StartsWords( string text, string words )
	{
		if ( string.IsNullOrEmpty( words ) || text.Length < words.Length ) return false;
		if ( !text.StartsWith( words, System.StringComparison.OrdinalIgnoreCase ) ) return false;
		return text.Length == words.Length || text[words.Length] == ' ';
	}

	/// <summary>The part called <paramref name="name"/>'s own paint, made when it has none; null when the look is full.</summary>
	public PicassoItemPaint Part( string name )
	{
		var found = Find( name );
		if ( found is not null || Parts.Count >= MaxParts ) return found;

		var part = new PicassoItemPaint();
		part.Name = name;
		Parts.Add( part );
		return part;
	}

	/// <summary>Drops parts with nothing set, and repeated effects.</summary>
	public void Tidy()
	{
		for ( int i = Parts.Count - 1; i >= 0; i-- )
			if ( Parts[i].IsEmpty ) Parts.RemoveAt( i );

		for ( int i = Effects.Count - 1; i >= 0; i-- )
			if ( Effects[i] == "" || Effects.IndexOf( Effects[i] ) < i ) Effects.RemoveAt( i );
	}

	/// <summary>Whether any part has a look of its own (colour, finish, pattern, motion); brush strokes aside.</summary>
	public bool HasParts
	{
		get
		{
			foreach ( var part in Parts )
				if ( part.HasLook ) return true;
			return false;
		}
	}

	/// <summary>Whether any part has brush strokes.</summary>
	public bool HasPaint
	{
		get
		{
			foreach ( var part in Parts )
				if ( part.HasStrokes ) return true;
			return false;
		}
	}

	/// <summary>How many characters its strokes take as code, roughly (for the paint cap).</summary>
	public int PaintLength()
	{
		var length = 0;
		foreach ( var part in Parts )
			foreach ( var stroke in part.Strokes ) length += (stroke.Points ?? "").Length + part.Name.Length + 80;
		return length;
	}

	/// <summary>Whether it changes nothing.</summary>
	public bool IsEmpty => Whole.IsEmpty && !HasParts && !HasPaint && Effects.Count == 0;
}
