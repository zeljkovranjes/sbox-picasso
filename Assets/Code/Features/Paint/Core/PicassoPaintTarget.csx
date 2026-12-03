/// <summary>
/// What paint goes on: your body (one of its parts, or all of it), a worn cosmetic (by its place in what you wear, and
/// one of its parts or all of it), the weapon in your hands (a part, or all of it), or a prop handed to Paint (by its
/// key). The Paint section isolates one (strokes go only there) and lists them for picking. Plain data; parts are named
/// as the items' shapes name them ("Front", "Magazine"), body parts as <see cref="PicassoPaintParts"/> does.
/// </summary>
public sealed class PicassoPaintTarget
{
	public const int Body = 0;
	public const int Cosmetic = 1;
	public const int Weapon = 2;
	public const int Prop = 3;

	public int Kind { get; set; } = Body;

	/// <summary>The item's key: a cosmetic's clothing path, the weapon's world model path, a prop's key; "" for the body.</summary>
	public string Item { get; set; } = "";

	/// <summary>A cosmetic's place in what you wear; -1 otherwise.</summary>
	public int Index { get; set; } = -1;

	/// <summary>The item's name as shown ("Beanie", "Physgun"); "Body" for the body.</summary>
	public string Title { get; set; } = "Body";

	/// <summary>The part's name ("" for the whole thing); for the body, its part's (see <see cref="BodyPart"/>).</summary>
	public string Part { get; set; } = "";

	/// <summary>The body part (<see cref="PicassoPaintParts"/>), <see cref="PicassoPaintParts.None"/> for the whole body or an item.</summary>
	public int BodyPart { get; set; }

	/// <summary>Whether it is a whole thing (no part picked).</summary>
	public bool Whole => Part == "";

	/// <summary>Whether <paramref name="other"/> is the same thing and part.</summary>
	public bool Same( PicassoPaintTarget other ) => other is not null && SameThing( other ) && Part == other.Part;

	/// <summary>Whether <paramref name="other"/> is on the same thing (the body, the same worn cosmetic, the weapon), whatever the part.</summary>
	public bool SameThing( PicassoPaintTarget other ) => other is not null && Kind == other.Kind && Item == other.Item && Index == other.Index;

	/// <summary>Whether paint on <paramref name="other"/> lands inside this: the same part, or any part of this whole thing.</summary>
	public bool Holds( PicassoPaintTarget other ) => other is not null && SameThing( other ) && (Whole || Part == other.Part);

	/// <summary>A copy naming the whole thing.</summary>
	public PicassoPaintTarget WholeThing()
	{
		var whole = Copy();
		whole.Part = "";
		whole.BodyPart = 0;
		return whole;
	}

	public PicassoPaintTarget Copy()
	{
		var copy = new PicassoPaintTarget();
		copy.Kind = Kind;
		copy.Item = Item;
		copy.Index = Index;
		copy.Title = Title;
		copy.Part = Part;
		copy.BodyPart = BodyPart;
		return copy;
	}

	/// <summary>How it reads on the dock: "BODY, CHEST", "BEANIE", "PHYSGUN, FRONT".</summary>
	public string Label() => (Whole ? Title : Title + ", " + Part).ToUpperInvariant();

	/// <summary>A key telling things and parts apart (for undo steps kept per target).</summary>
	public string Key() => Kind + "|" + Item + "|" + Index + "|" + Part;
}
