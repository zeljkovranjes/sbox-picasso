/// <summary>
/// The Dresser's rules, the same as the Player Model Selector's where it has them:
/// - you wear at most <see cref="Cap"/> cosmetics (its cap, 8), any mix, two hats if you like;
/// - clothing categories sort onto shelves, and pinned kinds (hats, glasses, hair, facial hair, head pieces,
///   necklaces, watches and wristwear) ride one joint while the rest follow the whole body;
/// - auto-fit fits head and neck items (<see cref="Fits"/>) to the skin, and bounds their size and reach by the size
///   of the body part they sit on, so nothing can be scaled to absurd lengths or moved off the body; every other
///   pinned item (wristwear, and clothes placed freely) sits on its bone as made, within <see cref="BoundFree"/>.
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

	// The joint wristwear rides (the nearer hand), and the one a cosmetic that follows the whole body rides once you
	// place it freely (the body's bone nearest the item's middle)
	const string HandJoint = "hand";
	const string AnyJoint = "body";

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

	/// <summary>The parts of the body underwear sits on and other clothes cover: the hips (and thighs), the chest.</summary>
	public const int Hips = 1;
	public const int Chest = 2;
	/// <summary>The mouth and jaw: a balaclava or gas mask covers it, and the face's mouth shapes are held still under it.</summary>
	public const int Mouth = 4;

	// The body slot over the mouth and jaw (Clothing.Slots HeadBottom)
	const int MouthSlots = 1 << 2;

	/// <summary>
	/// <see cref="Mouth"/> when an item covers the mouth and jaw (a balaclava, a gas mask, a bandana mask), else 0: by its
	/// body slots, else (Workshop items often set none) by its name. A mask for the eyes doesn't.
	/// </summary>
	public int MouthOf( int slots, string name )
	{
		if ( (slots & MouthSlots) != 0 ) return Mouth;
		if ( slots != 0 ) return 0;
		if ( HasWord( name, "|eye|eyes|sleep|masquerade|domino|" ) ) return 0;
		return HasWord( name, "|balaclava|balaclavas|mask|masks|gasmask|facemask|respirator|niqab|" ) ? Mouth : 0;
	}

	// Body slots (Clothing.Slots) that lie over each part: chest; groin, thighs and waist
	const int ChestSlots = 1 << 4;
	const int HipSlots = (1 << 11) | (1 << 12) | (1 << 13) | (1 << 28);

	/// <summary>
	/// Which part underwear sits on (<see cref="Hips"/> or <see cref="Chest"/>), 0 for anything that isn't underwear: by
	/// its clothing category (Underwear, Underpants, Bra), or, for an item whose category says nothing (many Workshop items
	/// leave it unset), by the words in its name or path ("Y Front Pants", "heart_pattern_boxers", "lace_bra").
	/// </summary>
	public int UnderwearOf( string category, string name )
	{
		var group = GroupOf( category );
		if ( category == "Bra" ) return Chest;
		if ( group == "Underwear" || category == "Underpants" ) return BraWords( name ) ? Chest : Hips;
		if ( group != "Other" && group != "" ) return 0;
		if ( BraWords( name ) ) return Chest;
		return PantsWords( name ) ? Hips : 0;
	}

	/// <summary>
	/// Which parts a garment that isn't underwear covers (<see cref="Hips"/> | <see cref="Chest"/>): by its category
	/// (trousers, jeans, shorts, skirts, dresses, suits, tops, jackets …), by the body slots it takes (groin, thighs, waist;
	/// chest), or, with neither, by the words in its name. 0 for underwear and for what covers neither.
	/// </summary>
	public int CoverOf( string category, int slots, string name )
	{
		if ( UnderwearOf( category, name ) != 0 ) return 0;
		var covers = 0;
		var group = GroupOf( category );
		if ( group == "Bottoms" || group == "Outfits" ) covers |= Hips;
		if ( group == "Tops" || group == "Jackets" || (group == "Outfits" && category != "Skirt") ) covers |= Chest;
		if ( (slots & HipSlots) != 0 ) covers |= Hips;
		if ( (slots & ChestSlots) != 0 ) covers |= Chest;
		if ( covers != 0 || slots != 0 || (group != "Other" && group != "") ) return covers;
		if ( HasWord( name, "|trousers|pants|jeans|shorts|skirt|leggings|joggers|overalls|jumpsuit|dress|robe|gown|kilt|chaps|" ) ) covers |= Hips;
		if ( HasWord( name, "|shirt|tshirt|hoodie|jacket|coat|top|sweater|jumper|vest|blouse|jumpsuit|dress|robe|gown|" ) ) covers |= Chest;
		return covers;
	}

	// Words that make an item underwear for the hips: "underwear", "boxers", "briefs", "y front" …
	static bool PantsWords( string name )
	{
		if ( HasWord( name, "|underwear|underpants|boxer|boxers|brief|briefs|panties|panty|knickers|thong|lingerie|yfront|yfronts|undies|" ) ) return true;
		// "Y Front Pants", "y_front_pants_white": a "y" before "front"
		var text = (name ?? "").ToLowerInvariant();
		for ( int at = text.IndexOf( "front" ); at >= 0; at = text.IndexOf( "front", at + 1 ) )
		{
			var y = at - 1;
			while ( y >= 0 && !char.IsLetterOrDigit( text[y] ) ) y--;
			if ( y >= 0 && text[y] == 'y' && (y == 0 || !char.IsLetterOrDigit( text[y - 1] )) && y < at - 1 ) return true;
		}
		return false;
	}

	static bool BraWords( string name ) => HasWord( name, "|bra|bras|bralette|sportsbra|" );

	// Whether one of <paramref name="name"/>'s words (letters and digits, split at anything else, any case) is in
	// <paramref name="words"/>, written "|a|b|c|"
	static bool HasWord( string name, string words )
	{
		var text = (name ?? "").ToLowerInvariant();
		var start = -1;
		for ( int i = 0; i <= text.Length; i++ )
		{
			var letter = i < text.Length && char.IsLetterOrDigit( text[i] );
			if ( letter && start < 0 ) start = i;
			if ( letter || start < 0 ) continue;
			if ( words.Contains( "|" + text.Substring( start, i - start ) + "|" ) ) return true;
			start = -1;
		}
		return false;
	}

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

	/// <summary>The joints auto-fit measures and fits items to (head and neck).</summary>
	public string[] Joints => _joints;

	/// <summary>Whether auto-fit fits items on <paramref name="joint"/> to the skin; items on any other joint sit on it as made.</summary>
	public bool Fits( string joint ) => joint == "head" || joint == "neck";

	/// <summary>Whether a joint's part takes the bones below it too (the head its face's), measured from the mesh.</summary>
	public bool TakesItsBranch( string joint ) => joint == "head";

	/// <summary>
	/// Whether a body is a woman's, for which version of an item it wears: by its model's path (older human models) or,
	/// on the one human citizen model whose sex is a skin, by the material group it shows ("female_skin_dark" …).
	/// </summary>
	public bool IsFemaleBody( string modelPath, string materialGroup )
	{
		return (modelPath ?? "").ToLowerInvariant().Contains( "female" ) || (materialGroup ?? "").ToLowerInvariant().Contains( "female" );
	}

	/// <summary>
	/// The joint a group's items are pinned to, or "" for those that follow the whole body. Wristwear (watches,
	/// bracelets, rings) rides the nearer hand: following the body as clothes do, it couldn't be moved, turned or sized.
	/// </summary>
	public string JointOf( string group )
	{
		if ( group == "Neck" ) return "neck";
		if ( group == "Eyewear" || group == "Hats" || group == "Hair" || group == "Facial hair" || group == "Head" ) return "head";
		if ( group == "Wrist" ) return HandJoint;
		return "";
	}

	/// <summary>
	/// The joint a worn cosmetic rides: its item's (<paramref name="itemJoint"/>), or, for one that follows the whole
	/// body, none until it is placed freely (<paramref name="free"/>), then the body's bone nearest its middle.
	/// </summary>
	public string JointFor( string itemJoint, bool free )
	{
		if ( !string.IsNullOrEmpty( itemJoint ) ) return itemJoint;
		return free ? AnyJoint : "";
	}

	/// <summary>Whether an item on <paramref name="joint"/> rides the bone nearest its middle (of <see cref="BonesOf"/>, or of every bone) instead of the first the body has.</summary>
	public bool PicksNearest( string joint ) => joint == HandJoint || joint == AnyJoint;

	/// <summary>Whether <paramref name="joint"/> may take any of the body's bones (<see cref="Rides"/> says which).</summary>
	public bool AnyBone( string joint ) => joint == AnyJoint;

	/// <summary>Whether a cosmetic may ride bone <paramref name="bone"/> of the body: not the root, nor an IK target (they don't move with the limbs).</summary>
	public bool Rides( string bone )
	{
		if ( string.IsNullOrEmpty( bone ) ) return false;
		var name = bone.ToLowerInvariant();
		return name != "root" && !name.StartsWith( "root_" ) && !name.StartsWith( "ik_" ) && !name.Contains( "_ik" );
	}

	/// <summary>The citizen bone a joint rides, most likely first (both hands for wristwear: the nearer is taken).</summary>
	public string[] BonesOf( string joint )
	{
		if ( joint == "neck" ) return new string[] { "neck_0", "neck_1", "neck", "Neck" };
		if ( joint == HandJoint ) return new string[] { "hand_L", "hand_R", "Hand_L", "Hand_R", "hand_l", "hand_r" };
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

	/// <summary>Free placement's limits: inches along each axis, and the least and most size.</summary>
	public float FreeReachInches => FreeReach;
	public float FreeScaleMin => FreeLeastScale;
	public float FreeScaleMax => FreeMostScale;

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
