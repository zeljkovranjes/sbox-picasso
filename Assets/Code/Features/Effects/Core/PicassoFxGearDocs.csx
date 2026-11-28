/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for batch 5 of the effect-code additions: anchors on the held
/// weapon's parts and on worn cosmetics, what a shot hit, and blends of two of the wearer's saved effects; and the
/// texts <c>Weapon.Part</c> and <c>Wear.Anchor</c> complete inside their quotes. Each entry has a whole example
/// script (the docs tests compile and build every one).
/// </summary>
public sealed class PicassoFxGearDocs
{
	/// <summary>Adds every entry and value set to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Anchors( d );
		Hits( d );
		Blends( d );
		ValueSets( d );
	}

	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}

	static void Guides( PicassoFxDocs d )
	{
		E( d, PicassoFxDoc.KindGuide, "Start here", "Gear, hits and blends", "Weapon.Part( \"Magazine\" )  Wear.Anchor( \"hat\" )",
			"Weapon.Part( \"Magazine\" ) and Wear.Anchor( \"hat\" ) are joints on your own gear: a part of the weapon in your hands, as the Weapons page names it, or a cosmetic you wear, moved, turned and sized as you placed it. In OnShoot, shot.HitKind says whether the world, a prop or a player was hit and shot.Normal which way the surface faces, so sparks and frost can start where the shot landed. Effect.Blend( \"calm\", \"rage\", amount ) mixes two of your saved effects.",
			"var smoke = Sprite();\nsmoke.Joint = Weapon.Part( \"Front\" );\nsmoke.Color = Color.Gray;\n\nvar sparkle = Sprite();\nsparkle.Joint = Wear.Anchor( \"hat\" );" );
	}

	static void Anchors( PicassoFxDocs d )
	{
		var c = "Weapons and hits";
		E( d, PicassoFxDoc.KindMethod, c, "Weapon.Part", "Weapon.Part( \"Magazine\" )",
			"A joint on a part of the weapon in your hands, named as the Weapons page and weapon paint name it (\"Body\", \"Magazine\", \"Grip\", \"Front top\"; case aside, and \"Gasblock\" finds \"Gasblock high\"): the part's middle, turning with the weapon. A name the weapon hasn't sits at the muzzle, and the code window says which parts it has. 8 parts an effect. Hidden from your own first-person view, as the weapon your body holds is.",
			"var smoke = Sprite();\nsmoke.Joint = Weapon.Part( \"Front\" );\nsmoke.Color = Color.Gray;\nsmoke.Speed = 6;\nsmoke.Gravity = -20;" );
		E( d, PicassoFxDoc.KindType, "Inputs", "Wear", "Wear.Anchor( \"hat\" )  Wear.Anchor( 0 )  Wear.Count()",
			"The cosmetics you wear, as joints an effect can sit on. Only your own: an effect never reaches another player's things.",
			"var sparkle = Sprite();\nsparkle.Joint = Wear.Anchor( \"hat\" );" );
		E( d, PicassoFxDoc.KindFunction, "Inputs", "Wear.Anchor", "Wear.Anchor( \"beanie\" )  Wear.Anchor( 0 )",
			"A joint on a cosmetic you wear: by its name (\"Beanie\"), its file (\"beanie\"), the kind of thing it is (\"hat\", \"hair\", \"glasses\") or its Dresser shelf (\"head\", \"feet\"), the best match first; or by its place in what you wear (0 the first, avatar items too). It sits at the middle of the item and turns with it, wherever the Dresser moved, turned and sized it. While you wear nothing that matches, the layer sits at the middle of your body. 8 an effect.",
			"var sparkle = Sprite();\nsparkle.Joint = Wear.Anchor( \"beanie\" );\nsparkle.ComesFrom = ComesFrom.Sphere;\nsparkle.Spread = 5;" );
		E( d, PicassoFxDoc.KindFunction, "Inputs", "Wear.Count", "Wear.Count()",
			"How many cosmetics you wear, avatar items too (counted again once a second).",
			"var glints = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglints.Amount = Wear.Count() * 4;\n}" );
	}

	static void Hits( PicassoFxDocs d )
	{
		var c = "Weapons and hits";
		E( d, PicassoFxDoc.KindProperty, c, ".HitKind", "shot.HitKind == HitKind.World",
			"What a shot hit: HitKind.World (walls, floors, anything fixed), HitKind.Prop (something that moves), HitKind.Player, or HitKind.None when it hit nothing. Effects spawn in the world at the hit (shot.To) and never on another player or their things; bursts and decals keep their reach and caps.",
			"var sparks = Sprite();\nsparks.Amount = 0;\nsparks.Color = Color.Orange;\n\nvoid OnShoot( Shot shot )\n{\n\tif ( shot.HitKind == HitKind.Prop ) sparks.EmitAt( shot.To, 16 );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, "shot.Normal", "shot.Normal",
			"Which way the surface a shot hit faces, a length 1 direction (zero when it hit nothing). shot.To + shot.Normal * 2 is just off the surface: frost on a wall, sparks thrown back out.",
			"var frost = Sprite();\nfrost.Amount = 0;\nfrost.Color = Color.Parse( \"#bfefff\" );\n\nvoid OnShoot( Shot shot )\n{\n\tif ( shot.HitKind == HitKind.World ) frost.EmitAt( shot.To + shot.Normal * 2, 12 );\n}" );
		E( d, PicassoFxDoc.KindType, c, "HitKind", "HitKind.None  HitKind.World  HitKind.Prop  HitKind.Player",
			"What a shot hit (shot.HitKind).",
			"void OnShoot( Shot shot )\n{\n\tif ( shot.HitKind == HitKind.World ) Decal( Decal.Scorch, shot.To, 6, shot.Normal );\n}" );
		E( d, PicassoFxDoc.KindChoice, c, "HitKind.None", "HitKind.None", "HitKind: the shot hit nothing.",
			"var puff = Sprite();\npuff.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tif ( shot.HitKind == HitKind.None ) puff.Emit( 4 );\n}" );
		E( d, PicassoFxDoc.KindChoice, c, "HitKind.World", "HitKind.World", "HitKind: a wall, floor or anything fixed in the map.",
			"void OnShoot( Shot shot )\n{\n\tif ( shot.HitKind == HitKind.World ) Decal( Decal.Crack, shot.To, 8, shot.Normal );\n}" );
		E( d, PicassoFxDoc.KindChoice, c, "HitKind.Prop", "HitKind.Prop", "HitKind: something that moves (a prop, a crate, a physics object). A click shot another player's physgun or toolgun made, heard from them, counts as a prop when no wall is there.",
			"var sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tif ( shot.HitKind == HitKind.Prop ) sparks.EmitAt( shot.To, 10 );\n}" );
		E( d, PicassoFxDoc.KindChoice, c, "HitKind.Player", "HitKind.Player", "HitKind: another player. Effects still spawn in the world at the hit, never on them.",
			"var ping = Sprite();\nping.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tif ( shot.HitKind == HitKind.Player ) ping.EmitAt( shot.To, 6 );\n}" );
	}

	static void Blends( PicassoFxDocs d )
	{
		var c = "Showing";
		E( d, PicassoFxDoc.KindMethod, c, "Effect.Blend", "var mood = Effect.Blend( \"calm\", \"rage\", 0 );",
			"Mixes two of your saved effects by an amount, 0 the first to 1 the second: their layers pair up in order, numbers (size, speed, amount, offset, ...) go between and colours mix; a picture, shape or shader switches at half, and a layer without a partner fades. Call it at the top of the script; then set mood.Amount, or call it again with the same names and a new amount. Both are built once, so only the amount costs anything later. Names are your own effects' names in your Effects library; other players get the two scripts with yours, so the effect and both together must fit 16,384 characters. One blend an effect, the two building within one effect's instructions, and its layers count among the effect's 8. Their own functions (OnUpdate, events) don't run in a blend.",
			"var mood = Effect.Blend( \"calm\", \"rage\", 0 );\n\nvoid OnUpdate( float dt )\n{\n\tmood.Amount = Math.Clamp( Player.Speed / 300, 0, 1 );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, "blend.Amount", "mood.Amount = 0.5;",
			"How far a blend is from its first effect (0) to its second (1); held to 0 to 1.",
			"var mood = Effect.Blend( \"calm\", \"rage\", 0 );\n\nvoid OnUpdate( float dt )\n{\n\tmood.Amount = 0.5 + 0.5 * Math.Sin( t );\n}" );
	}

	// The texts Weapon.Part and Wear.Anchor take inside their quotes
	static void ValueSets( PicassoFxDocs d )
	{
		var v = d.Values;
		v.Put( "weaponparts",
			new List<string> { "Body", "Front", "Back", "Top", "Grip", "Core", "Front top", "Back top", "Front under", "Magazine", "Carryhandle", "Handguard covers", "Gasblock high", "Gasblock low" },
			new List<string> { "The largest piece", "The front of a one-piece weapon", "The back of a one-piece weapon", "On top", "Under the back: where the hand holds it", "The middle", "Front, on top", "Back, on top", "Front, underneath", "The magazine (M4A1)", "The carry handle (M4A1)", "The handguard covers (M4A1)", "The upper gas block (M4A1)", "The lower gas block (M4A1)" } );
		v.ForCall( "Weapon.Part", 0, "weaponparts" );

		v.Put( "cosmetics",
			new List<string> { "head", "face", "torso", "arms", "hands", "legs", "feet", "accessories", "hat", "hair", "glasses", "necklace", "watch", "jacket", "shirt", "jumper", "gloves", "trousers", "shorts", "shoes", "beanie", "baseball cap", "cowboy hat", "fedora", "headphones" },
			new List<string> { "Anything on the Head shelf", "Anything on the Face shelf", "Anything on the Torso shelf", "Anything on the Arms shelf", "Anything on the Hands shelf", "Anything on the Legs shelf", "Anything on the Feet shelf", "Anything on the Accessories shelf",
				"Any hat", "Any hair", "Any glasses", "Any necklace", "Any watch", "Any jacket", "Any shirt", "Any jumper", "Any gloves", "Any trousers", "Any shorts", "Any shoes", "The beanie", "The baseball cap", "The cowboy hat", "The fedora", "The headphones" } );
		v.ForCall( "Wear.Anchor", 0, "cosmetics" );
	}
}
