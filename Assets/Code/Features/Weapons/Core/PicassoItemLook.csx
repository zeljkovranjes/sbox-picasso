/// <summary>
/// What a skin does to an item (a weapon, a cosmetic), read from its code (<see cref="PicassoItemSkinSource"/>): the
/// whole item's paint, each part's own paint, the stickers on it, the effects attached (names in the effects library)
/// and its script (the code that isn't the look, run as an effect while the item is held).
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
	/// <summary>The most stickers a skin carries.</summary>
	public const int MaxStickers = 16;
	/// <summary>The most parts a skin replaces with props (<see cref="PicassoItemPaint.Prop"/>).</summary>
	public const int MaxProps = 8;

	public PicassoItemPaint Whole { get; set; } = new PicassoItemPaint();
	public List<PicassoItemPaint> Parts { get; set; } = new List<PicassoItemPaint>();
	public List<string> Effects { get; set; } = new List<string>();

	/// <summary>The stickers on the item, bottom layer first (Target <see cref="PicassoStickerPlacement.TargetWeapon"/>, Key "").</summary>
	public List<PicassoStickerPlacement> Stickers { get; set; } = new List<PicassoStickerPlacement>();

	/// <summary>
	/// The skin's code with every look statement taken out (line breaks kept, so its lines are the code's); "" when
	/// only comments and spaces are left.
	/// </summary>
	public string Script { get; set; } = "";

	/// <summary>Whether the skin has a script.</summary>
	public bool HasScript => !string.IsNullOrEmpty( Script );

	/// <summary>
	/// The part called <paramref name="name"/>'s own paint (that exact name first, else the same name in any case, so an
	/// effect's "body" is the model's "Body"), or null when it has none.
	/// </summary>
	public PicassoItemPaint Find( string name )
	{
		var parts = Parts;
		for ( int i = 0; i < parts.Count; i++ )
			if ( parts[i].Name == name ) return parts[i];
		if ( string.IsNullOrEmpty( name ) ) return null;
		for ( int i = 0; i < parts.Count; i++ )
			if ( string.Equals( parts[i].Name, name, System.StringComparison.OrdinalIgnoreCase ) ) return parts[i];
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

	/// <summary>
	/// The part called <paramref name="name"/>'s own paint (any case, see <see cref="Find"/>), made when it has none; null
	/// when the look is full.
	/// </summary>
	public PicassoItemPaint Part( string name )
	{
		var found = Find( name );
		if ( found is not null || Parts.Count >= MaxParts ) return found;

		var part = new PicassoItemPaint();
		part.Name = name;
		Parts.Add( part );
		return part;
	}

	/// <summary>Drops parts with nothing set, repeated effects, and stickers past <see cref="MaxStickers"/>.</summary>
	public void Tidy()
	{
		for ( int i = Parts.Count - 1; i >= 0; i-- )
			if ( Parts[i].IsEmpty ) Parts.RemoveAt( i );

		for ( int i = Effects.Count - 1; i >= 0; i-- )
			if ( Effects[i] == "" || Effects.IndexOf( Effects[i] ) < i ) Effects.RemoveAt( i );

		while ( Stickers.Count > MaxStickers ) Stickers.RemoveAt( Stickers.Count - 1 );
	}

	/// <summary>Whether any part has a look of its own (colour, finish, pattern, motion, hidden); brush strokes aside.</summary>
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

	/// <summary>How many parts it replaces with props.</summary>
	public int PropCount()
	{
		var count = 0;
		foreach ( var part in Parts )
			if ( part.Prop != "" ) count++;
		return count;
	}

	/// <summary>Whether it changes nothing.</summary>
	public bool IsEmpty => Whole.IsEmpty && !HasParts && !HasPaint && Effects.Count == 0 && Stickers.Count == 0 && !HasScript;
}
