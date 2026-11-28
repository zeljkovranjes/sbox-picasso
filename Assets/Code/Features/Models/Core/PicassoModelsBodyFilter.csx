/// <summary>
/// What a workshop package must pass before its card may show (and before any download), each check "" when it passes,
/// else why not:
/// - <see cref="TagReason"/>: no tag from <see cref="NotBodyTags"/> (any case, singular or plural);
/// - <see cref="TextReason"/>: no word from <see cref="NotBodyWords"/> as a whole word in its title, its ident or its
///   summary ("first person" as two words too), and no title or ident name starting like a view or world model
///   (<see cref="NotBodyPrefixes"/>: v_, c_, w_);
/// - <see cref="MetadataReason"/>: sbox.game's metadata shows a skeleton of at least <see cref="LeastBones"/> bones
///   and a body's size: at least <see cref="LeastHumanSize"/> on its longest side, or <see cref="LeastCreatureSize"/>
///   for a package whose tags, title or ident name an animal or bird (<see cref="SaysCreature"/>), and at most
///   <see cref="MostSize"/>. Search results carry no metadata: the catalog fetches each package for it. When it has
///   none (<see cref="MetadataKnown"/> false) the card waits for the full check.
/// Mounted games' models pass the same bone and size floors once read. Engine-free.
/// </summary>
public static class PicassoModelsBodyFilter
{
	/// <summary>Tags that mark a package as not a body (edit here).</summary>
	public static string[] NotBodyTags() => new string[] {
		"prop", "props", "building", "buildings", "architecture", "structure", "house", "furniture", "vehicle", "car",
		"weapon", "gun", "tool", "map", "scene", "environment", "terrain", "rock", "tree", "plant", "foliage",
		"decoration", "decor", "food", "item", "items", "object", "objects", "hat", "helmet", "mask", "accessory",
		"clothing", "hands", "hand", "arms", "arm", "citizen", "viewmodel", "viewmodels",
	};

	/// <summary>Whole words in a title, ident or summary that mark a package as not a body: props and maps, and body parts or things worn.</summary>
	public static string[] NotBodyWords() => new string[] {
		"prop", "props", "building", "buildings", "map", "maps",
		"hand", "hands", "arm", "arms", "fist", "fists", "glove", "gloves", "finger", "fingers", "viewmodel", "viewmodels",
		"firstperson", "fp", "head", "heads", "torso", "leg", "legs", "foot", "feet", "bust", "skull", "scalp",
	};

	/// <summary>How a title or ident name starts when it is a view model, first-person arms or a world model.</summary>
	public static string[] NotBodyPrefixes() => new string[] { "v_", "c_", "w_" };

	/// <summary>Words (tags, or whole words in a title or ident) that say a package is an animal or a bird, which may be small.</summary>
	public static string[] CreatureWords() => new string[] {
		"animal", "animals", "creature", "creatures", "bird", "birds", "pet", "pets", "cat", "kitty", "kitten", "dog",
		"puppy", "fox", "wolf", "rabbit", "bunny", "hamster", "hampter", "rat", "mouse", "chicken", "chick", "duck",
		"goose", "crow", "pigeon", "seagull", "parrot", "owl", "penguin", "pinguin", "frog", "lizard", "snake", "monkey",
		"capybara", "raccoon", "squirrel", "ferret", "pig", "piglet", "boar", "goat", "sheep", "lamb", "deer", "stag",
		"bear", "panda", "seal", "otter", "crab", "spider", "insect", "bug", "cockroach", "bee", "axolotl", "dragon", "dino",
		"dinosaur", "horse", "cow", "bull",
	};

	/// <summary>The fewest bones a body has.</summary>
	public const int LeastBones = 15;
	/// <summary>A body's least size (largest side, units): smaller is a hand, a hat or a toy.</summary>
	public const float LeastHumanSize = 48f;
	/// <summary>The least size of a package that says it is an animal or bird (largest side, units; a chicken is about 25).</summary>
	public const float LeastCreatureSize = 12f;
	/// <summary>The largest side of any body (units): bigger is a building or a map.</summary>
	public const float MostSize = 2000f;

	/// <summary>"" when no tag says it isn't a body, else the tag's reason.</summary>
	public static string TagReason( string[] tags )
	{
		if ( tags is null ) return "";
		var not = NotBodyTags();
		foreach ( var tag in tags )
		{
			var t = (tag ?? "").Trim().ToLowerInvariant();
			if ( t == "" ) continue;
			foreach ( var word in not )
				if ( t == word || t == word + "s" || t + "s" == word ) return "Tagged " + t;
		}
		return "";
	}

	/// <summary>
	/// "" when neither <paramref name="title"/>, the name part of <paramref name="ident"/> ("org.name") nor
	/// <paramref name="summary"/> says it isn't a body, else why.
	/// </summary>
	public static string TextReason( string title, string ident, string summary )
	{
		var name = IdentName( ident );
		var why = PrefixReason( title, "Its title" );
		if ( why == "" ) why = PrefixReason( name, "Its ident" );
		if ( why == "" ) why = WordReason( title, "Its title" );
		if ( why == "" ) why = WordReason( name, "Its ident" );
		if ( why == "" ) why = WordReason( summary, "Its summary" );
		return why;
	}

	/// <summary>The name part of a package ident ("org.name" gives "name").</summary>
	public static string IdentName( string ident )
	{
		var id = ident ?? "";
		var dot = id.IndexOf( '.' );
		return dot >= 0 ? id.Substring( dot + 1 ) : id;
	}

	static string PrefixReason( string text, string what )
	{
		var t = (text ?? "").Trim().ToLowerInvariant();
		foreach ( var prefix in NotBodyPrefixes() )
			if ( t.StartsWith( prefix ) ) return what + " starts with " + prefix;
		return "";
	}

	static string WordReason( string text, string what )
	{
		var words = Words( text );
		var not = NotBodyWords();
		for ( int i = 0; i < words.Count; i++ )
		{
			var word = words[i];
			if ( word == "first" && i + 1 < words.Count && words[i + 1] == "person" ) return what + " says first person";
			foreach ( var n in not )
				if ( word == n ) return what + " says " + word;
		}
		return "";
	}

	/// <summary>The whole words of <paramref name="text"/>, lowercase (letters and digits; anything else splits).</summary>
	public static List<string> Words( string text )
	{
		var words = new List<string>();
		var t = (text ?? "").ToLowerInvariant();
		var start = -1;
		for ( int i = 0; i <= t.Length; i++ )
		{
			var letter = i < t.Length && char.IsLetterOrDigit( t[i] );
			if ( letter && start < 0 ) start = i;
			if ( letter || start < 0 ) continue;
			words.Add( t.Substring( start, i - start ) );
			start = -1;
		}
		return words;
	}

	/// <summary>Whether its tags, title or ident name say it is an animal or a bird (which may be smaller than a person).</summary>
	public static bool SaysCreature( string[] tags, string title, string ident )
	{
		var creatures = CreatureWords();
		if ( tags is not null )
			foreach ( var tag in tags )
			{
				var t = (tag ?? "").Trim().ToLowerInvariant();
				foreach ( var c in creatures )
					if ( t == c ) return true;
			}
		var words = Words( title );
		words.AddRange( Words( IdentName( ident ) ) );
		foreach ( var word in words )
			foreach ( var c in creatures )
				if ( word == c ) return true;
		return false;
	}

	/// <summary>Whether sbox.game's metadata says enough to judge it: a bone count and bounds.</summary>
	public static bool MetadataKnown( int bones, float largest ) => bones >= 0 && largest > 0f;

	/// <summary>
	/// The metadata check: <paramref name="bones"/> (-1 when unknown), the largest side of its bounds (-1 when unknown),
	/// and whether it may be as small as a creature (<see cref="SaysCreature"/>).
	/// </summary>
	public static string MetadataReason( int bones, float largest, bool creature )
	{
		if ( bones == 0 ) return "It has no skeleton";
		if ( bones > 0 && bones < LeastBones ) return "It has " + bones + " bones; a body needs at least " + LeastBones;
		if ( largest > MostSize ) return "It is too big to be a body";
		if ( largest >= 0f && largest < (creature ? LeastCreatureSize : LeastHumanSize) ) return "It is too small to be a body";
		return "";
	}

	/// <summary>The least share of the skeleton's height its mesh's bounds must cover.</summary>
	public const float LeastSkeletonHeld = 0.6f;

	/// <summary>
	/// "" when the mesh's bounds (<paramref name="boundsLow"/>..<paramref name="boundsHigh"/>, z) cover at least
	/// <see cref="LeastSkeletonHeld"/> of the skeleton's height (<paramref name="bonesLow"/>..<paramref name="bonesHigh"/>),
	/// else why not. A mesh away from its bones (HL2's strider hangs 506 units below them, a zombie's torso sits under
	/// its spine) draws where its bounds aren't: culled, framed blank on its card, never a body to wear.
	/// </summary>
	public static string SkeletonReason( float bonesLow, float bonesHigh, float boundsLow, float boundsHigh )
	{
		var tall = bonesHigh - bonesLow;
		if ( tall <= 0.01f ) return "";
		var held = (Math.Min( bonesHigh, boundsHigh ) - Math.Max( bonesLow, boundsLow )) / tall;
		return held < LeastSkeletonHeld ? "Its mesh doesn't hold its skeleton" : "";
	}
}
