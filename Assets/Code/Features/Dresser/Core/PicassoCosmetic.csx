/// <summary>
/// One cosmetic you wear: a stock clothing item, for one pinned to a joint (hats, glasses, hair, necklaces …) how you
/// moved, turned and sized it there, and its colour: the whole item's, and any part's own (a part is one of the item's
/// materials, by name), which wins over the whole item's; and which parts it hides. Plain data, saved as JSON with the
/// outfit; the limits are applied where it is worn (see <see cref="PicassoCosmeticRules"/>).
/// </summary>
public sealed class PicassoCosmetic
{
	/// <summary>The clothing resource, e.g. "models/citizen_clothes/hat/beanie/beanie.clothing".</summary>
	public string Item { get; set; } = "";

	/// <summary>
	/// The Workshop package that brings <see cref="Item"/> ("org.name"), "" for stock clothing and avatar items: whoever
	/// shows it (you next time, other players) mounts it first, as its clothing isn't on disk until then.
	/// </summary>
	public string Package { get; set; } = "";

	/// <summary>
	/// Whether it is one of your s&box avatar's own items (the game dresses you in them before Picasso), adopted so it
	/// is edited like the rest: taking it off notes it in <see cref="PicassoCosmetics.Removed"/> (see
	/// <see cref="PicassoAvatarClothes"/>). Avatar items don't count against the cap.
	/// </summary>
	public bool Avatar { get; set; }

	/// <summary>
	/// Free placement (pinned items only): placed exactly by its joint and your move, turn and size, with none of
	/// auto-fit (no carrying onto your body, no swelling, no push out of the skin, no limits tied to the part; see
	/// <see cref="PicassoCosmeticRules.BoundFree"/>). False (older saves too): auto-fitted, your settings on top.
	/// </summary>
	public bool Free { get; set; }

	/// <summary>How far it is moved from where it was made to sit, in inches along the joint's rest directions.</summary>
	public float Forward { get; set; }
	public float Left { get; set; }
	public float Up { get; set; }

	/// <summary>How it is turned, in degrees.</summary>
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public float Roll { get; set; }

	/// <summary>Its size: 1 is the size it was made.</summary>
	public float Scale { get; set; } = 1f;

	/// <summary>The whole item's colour: a finish, a hue and how strongly it is tinted (see <see cref="PicassoPaint"/>).</summary>
	public PicassoPaint Paint { get; set; } = new PicassoPaint();

	/// <summary>Parts' own colours, each keyed by its material's name in <see cref="PicassoPaint.Part"/>.</summary>
	public List<PicassoPaint> Parts { get; set; } = new List<PicassoPaint>();

	/// <summary>The most parts one cosmetic hides (more, from an old file or another player, are ignored), and the longest part name kept.</summary>
	public const int MostHidden = 32;
	public const int MostPartName = 128;

	/// <summary>
	/// The parts not shown, each a material's name as <see cref="Parts"/> names them; every other part shows (empty, and
	/// older saves: all of it). Only the first <see cref="MostHidden"/> count. Shown only where the item is drawn rigid
	/// (pinned, or placed freely) with two materials or more; see PicassoCosmeticRack.
	/// </summary>
	public List<string> HiddenParts { get; set; } = new List<string>();

	/// <summary>Whether part <paramref name="material"/> is hidden. No allocation.</summary>
	public bool Hides( string material )
	{
		var hidden = HiddenParts;
		if ( hidden is null || string.IsNullOrEmpty( material ) ) return false;
		var count = Math.Min( hidden.Count, MostHidden );
		for ( int i = 0; i < count; i++ )
			if ( hidden[i] == material ) return true;
		return false;
	}

	/// <summary>Whether any part is hidden.</summary>
	public bool HidesAnyPart()
	{
		var hidden = HiddenParts;
		if ( hidden is null ) return false;
		var count = Math.Min( hidden.Count, MostHidden );
		for ( int i = 0; i < count; i++ )
			if ( !string.IsNullOrEmpty( hidden[i] ) ) return true;
		return false;
	}

	/// <summary>
	/// Shows part <paramref name="material"/> again (<paramref name="shown"/>) or hides it; false when nothing changed,
	/// or the name is empty or longer than <see cref="MostPartName"/>, or <see cref="MostHidden"/> parts are hidden already.
	/// </summary>
	public bool SetShown( string material, bool shown )
	{
		if ( string.IsNullOrEmpty( material ) || material.Length > MostPartName ) return false;
		if ( HiddenParts is null ) HiddenParts = new List<string>();
		if ( shown )
		{
			var found = false;
			for ( int i = HiddenParts.Count - 1; i >= 0; i-- )
			{
				if ( HiddenParts[i] != material ) continue;
				HiddenParts.RemoveAt( i );
				found = true;
			}
			return found;
		}
		if ( Hides( material ) || HiddenParts.Count >= MostHidden ) return false;
		HiddenParts.Add( material );
		return true;
	}

	/// <summary>The most characters of brush strokes one worn cosmetic carries (it travels with what you wear).</summary>
	public const int MostPaint = 6000;

	/// <summary>
	/// Brush strokes painted on it in the Paint section, as item code (<see cref="PicassoItemSkinSource"/>:
	/// <c>Part( "Body" ).Paint( Brush.Spray, … );</c> a stroke), laid over its colours or skin; "" for none. At most
	/// <see cref="MostPaint"/> characters.
	/// </summary>
	public string PaintCode { get; set; } = "";

	/// <summary>The colour part <paramref name="material"/> shows: its own when it has one set, else the whole item's.</summary>
	public PicassoPaint PaintOf( string material )
	{
		var own = FindPart( material );
		return own is not null && own.IsSet() ? own : Paint;
	}

	/// <summary>Part <paramref name="material"/>'s own colour, or null when it has none.</summary>
	public PicassoPaint FindPart( string material )
	{
		for ( int i = 0; i < Parts.Count; i++ )
			if ( Parts[i].Part == material ) return Parts[i];
		return null;
	}

	/// <summary>Part <paramref name="material"/>'s own colour, made (starting from the whole item's) on first ask.</summary>
	public PicassoPaint PartPaint( string material )
	{
		var own = FindPart( material );
		if ( own is not null ) return own;

		own = new PicassoPaint();
		own.Part = material;
		own.CopyFrom( Paint );
		Parts.Add( own );
		return own;
	}

	/// <summary>Drops part <paramref name="material"/>'s own colour: it shows the whole item's again.</summary>
	public void ClearPart( string material )
	{
		for ( int i = Parts.Count - 1; i >= 0; i-- )
			if ( Parts[i].Part == material ) Parts.RemoveAt( i );
	}
}
