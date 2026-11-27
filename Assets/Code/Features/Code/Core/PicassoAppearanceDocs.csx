/// <summary>
/// The appearance code's reference: an entry (<see cref="PicassoFxDoc"/>, as the effects reference has) for every
/// statement <see cref="PicassoAppearanceReader"/> reads, every finish and motion, and a guide page, each with what it
/// does and a small piece of appearance code using it. The IDE adds them to its reference and completion while an
/// appearance is open (<see cref="PicassoCodeDocument.Docs"/>).
/// </summary>
public sealed class PicassoAppearanceDocs
{
	const string Guide = "Appearance";
	const string Outfit = "Outfit";
	const string Look = "Look";
	const string Cosmetics = "Cosmetics";
	const string Painting = "Paint";
	const string Effects = "Effects worn";
	const string Weapons = "Weapon skins";
	const string Finishes = "Finishes";
	const string Motions = "Motions";

	public List<PicassoFxDoc> Entries { get; set; } = new List<PicassoFxDoc>();

	public PicassoAppearanceDocs( PicassoAppearanceCatalog catalog )
	{
		Add( PicassoFxDoc.KindGuide, Guide, "Appearance code", "Appearance code", "Everything you look like, as code",
			"Your whole appearance written as C#-style code: your look (skin, body groups, face, part colours), the cosmetics you wear in order, your paint, your effects and your weapons' skins. Edit any line and your character changes as you type; Save keeps it, Go back puts back what you had. It only describes how you look: nothing in it runs, so there are no loops, functions or other names, and every mistake is shown with its line.",
			"// Outfit \"Night runner\"\nOutfit.Name( \"Night runner\" );\nLook.Morph( \"brow_raise\", 0.4 );\nLook.Colour( \"chest\", Finish.Gold, 0.12, 0.8 );" );

		Add( PicassoFxDoc.KindFunction, Outfit, "Outfit.Name", "Name", "Outfit.Name( name )",
			"The outfit's name, as kept among your outfits and shown in the workshop.",
			"Outfit.Name( \"Night runner\" );" );
		Add( PicassoFxDoc.KindFunction, Outfit, "Outfit.Character", "Character", "Outfit.Character( model )",
			"The character (player model) it was made on. Its look and paint go on only that character; cosmetics and effects go on any.",
			"Outfit.Character( \"models/citizen/citizen.vmdl\" );" );
		Add( PicassoFxDoc.KindFunction, Outfit, "Outfit.Created", "Created", "Outfit.Created( \"ticks\" )",
			"When the outfit was kept, in UTC ticks, as a text. Written for you; leave it as it is.",
			"Outfit.Created( \"638700000000000000\" );" );

		Add( PicassoFxDoc.KindFunction, Look, "Look.Skin", "Skin", "Look.Skin( skin )",
			"Picks one of the character's skins (its material groups) by name; \"\" keeps your avatar's.",
			"Look.Skin( \"default\" );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.BodyGroup", "BodyGroup", "Look.BodyGroup( group, choice )",
			"Picks a choice (0, 1, …) for one of the character's body groups, by the group's name.",
			"Look.BodyGroup( \"head\", 1 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.Morph", "Morph", "Look.Morph( morph, weight )",
			"Sets a face morph from 0 (at rest) to 1 (all the way). A morph set to 0 holds the face still where animation would move it.",
			"Look.Morph( \"brow_raise\", 0.4 );\nLook.Morph( \"smile\", 0 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.Colour", "Colour", "Look.Colour( part, finish, hue, tint )",
			$"Colours a piece of your skin ({string.Join( ", ", catalog.LookParts )}): a finish (Finish.None for the skin itself), a hue round the colour wheel from 0 to 1 (or a colour such as \"#e11103\", whose hue is taken) blended in by tint, from 0 (the finish's own colour) to 1. Add .Motion( … ) to move it.",
			"Look.Colour( \"chest\", Finish.Gold, 0.12, 0.8 );\nLook.Colour( \"face\", Finish.None, \"#e11103\", 0.5 );" );

		Add( PicassoFxDoc.KindFunction, Cosmetics, "Wear", "Wear", "var name = Wear( item );",
			"Puts on a cosmetic (a clothing item's path) and names it, so the lines below can move, turn, size and colour it. Cosmetics are worn in the order written.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Size( 1.1 );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, ".Move", "Move", "hat.Move( forward, left, up )",
			"Moves a cosmetic pinned to a joint (hats, glasses, hair, …) from where it was made to sit, in inches along the joint's directions.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Move( 0.5, 0, -1 );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, ".Turn", "Turn", "hat.Turn( pitch, yaw, roll )",
			"Turns a pinned cosmetic, in degrees.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Turn( 0, 15, 0 );" );
		// .Size and .Part are the effects language's keys already: these are found under the cosmetic's Wear
		Add( PicassoFxDoc.KindMethod, Cosmetics, "Wear.Size", "Size", "hat.Size( scale )",
			"Sizes a pinned cosmetic: 1 is the size it was made, 2 twice as big.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Size( 1.1 );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, ".Colour", "Colour", "hat.Colour( finish, hue, tint )",
			"Colours the whole cosmetic: a finish, a hue (0 to 1, or a colour) and how strongly it is tinted (0 to 1). Add .Motion( … ) to move it.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Colour( Finish.Clay, \"#295fc4\", 1 );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, "Wear.Part", "Part", "hat.Part( material, finish, hue, tint )",
			"Colours one part of a cosmetic (one of its materials, by name) on its own; it wins over the whole cosmetic's colour.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Part( \"beanie_trim\", Finish.Chrome, 0.1, 0.5 );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, ".Motion", "Motion", ".Motion( motion, speed, palette )",
			$"Moves the colour set just before it (Look.Colour, .Colour or .Part): a motion ({string.Join( ", ", catalog.Motions )}; \"\" for still), its speed (1 its own pace, up to {PicassoSkinAnimator.MaxSpeed}) and the colours it goes through (\"#rrggbb\" each, spaces between; \"\" for the motion's own).",
			"Look.Colour( \"chest\", Finish.Gold, 0.12, 0.8 ).Motion( \"Rainbow\", 2, \"#ff3333 #00ff00\" );\nvar hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Colour( Finish.Gloss, 0.6, 1 ).Motion( \"Pulse\" );" );

		Add( PicassoFxDoc.KindFunction, Painting, "Paint.Model", "Model", "Paint.Model( model )",
			"The body model the paint below was painted on; paint goes on that model only.",
			"Paint.Model( \"models/citizen/citizen.vmdl\" );" );
		Add( PicassoFxDoc.KindFunction, Painting, "Paint.Picture", "Picture", "Paint.Picture( layer, new[] { \"base64\", … } )",
			"One painted layer: the skin material it lies over, and its picture, a PNG written as base64 in pieces. Paint on the Paint page; the code carries the result.",
			"Paint.Model( \"models/citizen/citizen.vmdl\" );\nPaint.Picture( \"citizen_skin\", new[] { \"iVBORw0KGgo\", \"AAAANSUhEUgAA\" } );" );

		Add( PicassoFxDoc.KindFunction, Effects, "Effects.Wear", "Wear", "Effects.Wear( name )",
			"Wears one of your effects, by its name in your effects library. Effects are put on in the order written.",
			"Effects.Wear( \"Halo\" );" );
		Add( PicassoFxDoc.KindFunction, Effects, "Effects.Code", "Code", "Effects.Code( name, script )",
			"Wears an effect from its whole script (one that isn't in your library, or a changed copy); long scripts are written as texts joined with +.",
			"Effects.Code( \"Glow\",\n\t\"var glow = Sprite();\\n\" +\n\t\"glow.Size = 3;\\n\" );" );

		Add( PicassoFxDoc.KindFunction, Weapons, "Weapon.Skin", "Skin", "Weapon( weapon ).Skin( name )",
			"Puts one of your saved skins on a weapon (the weapon's world model path), by the skin's name.",
			"Weapon( \"weapons/pistol/w_pistol.vmdl\" ).Skin( \"Gold rush\" );" );
		Add( PicassoFxDoc.KindFunction, Weapons, "Weapon.Code", "Code", "Weapon( weapon ).Code( skin )",
			"Puts a skin on a weapon from the skin's own code (Skin.Color, Skin.Finish, Part( … ), …): one that isn't saved, or a changed copy.",
			"Weapon( \"weapons/pistol/w_pistol.vmdl\" ).Code( \"Skin.Finish = \\\"Gold\\\";\" );" );

		Add( PicassoFxDoc.KindConstant, Finishes, "Finish.None", "None", "Finish.None",
			"No finish: the skin or the item as made, tinted by the hue.",
			"Look.Colour( \"hands\", Finish.None, 0.3, 0.5 );" );
		foreach ( var finish in catalog.Finishes )
		{
			var name = PicassoAppearanceReader.FinishIdentifier( finish );
			if ( name == "" ) continue;
			Add( PicassoFxDoc.KindConstant, Finishes, "Finish." + name, name, "Finish." + name,
				$"The {finish} finish, tinted by the hue as strongly as the tint says.",
				$"Look.Colour( \"chest\", Finish.{name}, 0.6, 0.5 );" );
		}

		foreach ( var motion in catalog.Motions )
		{
			Add( PicassoFxDoc.KindChoice, Motions, "Motion." + motion, motion, $".Motion( \"{motion}\", speed, palette )",
				$"The {motion} motion, as weapon skins have it, moving a colour through its palette.",
				$"Look.Colour( \"chest\", Finish.Gloss, 0.6, 1 ).Motion( \"{motion}\", 1, \"\" );" );
		}
	}

	void Add( int kind, string category, string key, string name, string signature, string summary, string example )
	{
		var entry = new PicassoFxDoc();
		entry.Kind = kind;
		entry.Category = category;
		entry.Key = key;
		entry.Name = name;
		entry.Signature = signature;
		entry.Summary = summary;
		entry.Example = example;
		Entries.Add( entry );
	}
}
