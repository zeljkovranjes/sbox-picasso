/// <summary>
/// The Dresser's rules, the same as the Player Model Selector's where it has them:
/// - you wear at most <see cref="Cap"/> cosmetics (its cap, 8), any mix, two hats if you like;
/// - clothing categories sort onto shelves, and pinned kinds (hats, glasses, hair, facial hair, head pieces,
///   necklaces) ride one joint while the rest follow the whole body;
/// - a pinned item's size and reach are bounded by the size of the body part it sits on, measured on the player's
///   own model, so nothing can be scaled to absurd lengths or moved off the body: its size within a band round the
///   size auto-fit gives it, and never more than a little past the part itself.
/// </summary>
public sealed class PicassoCosmeticRules
{
	// The most cosmetics worn at once: the Player Model Selector's cap
	const int MaxWorn = 8;

	/// <summary>The most cosmetics worn at once (8, the Player Model Selector's cap).</summary>
	public int Cap => MaxWorn;

	// Your s&box avatar's own items, adopted as cosmetics (see PicassoAvatarClothes): they don't count against the cap,
	// but no avatar has more than this many, and at most this many taken off are remembered
	const int MaxAvatar = 24;
	const int MaxRemoved = 64;

	/// <summary>The most avatar items worn as cosmetics (24); they don't count against <see cref="Cap"/>.</summary>
	public int AvatarCap => MaxAvatar;

	/// <summary>The most taken-off avatar items remembered (64).</summary>
	public int RemovedCap => MaxRemoved;

	// Sizes: the scale on top of auto-fit's (1 fits as made) stays within this band, and the item is never longer than
	// this many times the part it sits on; moved at most this share of the part's size along each axis
	const float MostOfPart = 1.6f;
	const float LeastScale = 0.7f;
	const float MostScale = 1.35f;
	const float ReachOfPart = 0.6f;
	const float MostTurn = 180f;

	string[] _joints = new string[] { "head", "neck" };

	string[] _shelves = new string[] { "Head", "Face", "Torso", "Arms", "Hands", "Legs", "Feet", "Accessories" };

	/// <summary>The shelves, in the order the Dresser shows them.</summary>
	public string[] Shelves => _shelves;

	/// <summary>
	/// The selector's group for a clothing category, or "" for a body's skin, which isn't worn. Anything new lands in
	/// "Other": every item is offered.
	/// </summary>
	public string GroupOf( string category )
	{
		if ( string.IsNullOrEmpty( category ) || category == "Skin" ) return "";
		if ( category.StartsWith( "Glasses" ) || category == "Eyewear" ) return "Eyewear";
		if ( category.StartsWith( "Hat" ) || category == "Headwear" ) return "Hats";
		if ( category.StartsWith( "FacialHair" ) || category == "Facial" ) return "Facial hair";
		if ( category.StartsWith( "Hair" ) ) return "Hair";
		if ( category.StartsWith( "Head" ) || category == "EarringStud" || category == "Piercing" ) return "Head";
		if ( category.StartsWith( "Necklace" ) ) return "Neck";
		if ( category.StartsWith( "Makeup" ) ) return "Makeup";
		if ( Is( category, "|TShirt|Shirt|Tops|Hoodie|Sweatshirt|Knitwear|" ) ) return "Tops";
		if ( Is( category, "|Jacket|Coat|Cardigan|Gilet|Vest|" ) ) return "Jackets";
		if ( Is( category, "|Dress|Skirt|Suit|Costume|" ) ) return "Outfits";
		if ( Is( category, "|Trousers|Jeans|Shorts|Bottoms|" ) ) return "Bottoms";
		if ( Is( category, "|Boots|Heels|Shoes|Trainers|Slippers|Sandals|Footwear|Socks|" ) ) return "Footwear";
		if ( category == "Gloves" ) return "Gloves";
		if ( Is( category, "|WristWatch|Wristwear|Ring|" ) ) return "Wrist";
		if ( Is( category, "|Underwear|Bra|" ) ) return "Underwear";
		return "Other";
	}

	// Whether the category is one of the names in <paramref name="names"/>, written "|A|B|C|"
	static bool Is( string category, string names ) => names.Contains( "|" + category + "|" );

	/// <summary>The shelf a group sits on.</summary>
	public string ShelfOf( string group )
	{
		if ( group == "Hats" || group == "Hair" || group == "Head" ) return "Head";
		if ( group == "Eyewear" || group == "Facial hair" || group == "Makeup" ) return "Face";
		if ( group == "Tops" || group == "Jackets" || group == "Outfits" || group == "Underwear" ) return "Torso";
		if ( group == "Wrist" ) return "Arms";
		if ( group == "Gloves" ) return "Hands";
		if ( group == "Bottoms" ) return "Legs";
		if ( group == "Footwear" ) return "Feet";
		return "Accessories";
	}

	/// <summary>The joints pinned items ride.</summary>
	public string[] Joints => _joints;

	/// <summary>Whether a joint's part takes the bones below it too (the head its face's), measured from the mesh.</summary>
	public bool TakesItsBranch( string joint ) => joint == "head";

	/// <summary>The joint a group's items are pinned to, or "" for those that follow the whole body.</summary>
	public string JointOf( string group )
	{
		if ( group == "Neck" ) return "neck";
		if ( group == "Eyewear" || group == "Hats" || group == "Hair" || group == "Facial hair" || group == "Head" ) return "head";
		return "";
	}

	/// <summary>The citizen bone a joint rides, most likely first.</summary>
	public string[] BonesOf( string joint )
	{
		if ( joint == "neck" ) return new string[] { "neck_0", "neck_1", "neck", "Neck" };
		return new string[] { "head", "Head" };
	}

	/// <summary>
	/// The largest scale (on top of auto-fit's <paramref name="fitScale"/>) an item <paramref name="itemSize"/> long may
	/// take on a part <paramref name="partSize"/> big: within the band, and never longer than the part allows, though
	/// always as big as it was made (a wide brim keeps its width).
	/// </summary>
	public float MaxScale( float partSize, float itemSize, float fitScale )
	{
		var fitted = itemSize * fitScale;
		if ( partSize <= 0f || fitted <= 0f ) return MostScale;
		return Math.Clamp( partSize * MostOfPart / fitted, 1f, MostScale );
	}

	/// <summary>How far an item may be moved along each axis on a part <paramref name="partSize"/> big.</summary>
	public float Reach( float partSize ) => partSize <= 0f ? 0f : partSize * ReachOfPart;

	/// <summary>The least scale any item takes.</summary>
	public float MinScale => LeastScale;

	/// <summary>Puts <paramref name="worn"/> within the part's limits, in place.</summary>
	public void Bound( PicassoCosmetic worn, float partSize, float itemSize, float fitScale )
	{
		var reach = Reach( partSize );
		worn.Forward = Finite( Math.Clamp( worn.Forward, -reach, reach ) );
		worn.Left = Finite( Math.Clamp( worn.Left, -reach, reach ) );
		worn.Up = Finite( Math.Clamp( worn.Up, -reach, reach ) );
		worn.Pitch = Finite( Math.Clamp( worn.Pitch, -MostTurn, MostTurn ) );
		worn.Yaw = Finite( Math.Clamp( worn.Yaw, -MostTurn, MostTurn ) );
		worn.Roll = Finite( Math.Clamp( worn.Roll, -MostTurn, MostTurn ) );
		worn.Scale = Math.Clamp( float.IsFinite( worn.Scale ) ? worn.Scale : 1f, LeastScale, MaxScale( partSize, itemSize, fitScale ) );
	}

	// Free placement's limits, the same for every part: moved at most this many inches along each axis, sized within
	// this band of the size it was made
	const float FreeReach = 24f;
	const float FreeLeastScale = 0.2f;
	const float FreeMostScale = 4f;

	/// <summary>Puts <paramref name="worn"/>, placed freely, within sane limits (not tied to the part), in place.</summary>
	public void BoundFree( PicassoCosmetic worn )
	{
		worn.Forward = Finite( Math.Clamp( worn.Forward, -FreeReach, FreeReach ) );
		worn.Left = Finite( Math.Clamp( worn.Left, -FreeReach, FreeReach ) );
		worn.Up = Finite( Math.Clamp( worn.Up, -FreeReach, FreeReach ) );
		worn.Pitch = Finite( Math.Clamp( worn.Pitch, -MostTurn, MostTurn ) );
		worn.Yaw = Finite( Math.Clamp( worn.Yaw, -MostTurn, MostTurn ) );
		worn.Roll = Finite( Math.Clamp( worn.Roll, -MostTurn, MostTurn ) );
		worn.Scale = Math.Clamp( float.IsFinite( worn.Scale ) ? worn.Scale : 1f, FreeLeastScale, FreeMostScale );
	}

	static float Finite( float value ) => float.IsFinite( value ) ? value : 0f;
}
