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
	const string Stickers = "Stickers";
	const string ViewModel = "View model";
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
		Add( PicassoFxDoc.KindFunction, Look, "Look.Body", "Body", "Look.Body( proportion, amount )",
			"Changes one of your body's proportions from -1 (the least) to 1 (the most); 0 is the model as made: height, head, neck, shoulders, chest, waist, hips, arm_length, arm_thickness, hands, leg_length, leg_thickness, feet.",
			"Look.Body( \"height\", 0.5 );\nLook.Body( \"head\", -0.2 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.Eyes", "Eyes", "Look.Eyes( colour, iris, pupil )",
			"Your eyes: the iris colour (\"#rrggbb\", or \"\" for your avatar's), the iris size from 0.6 to 1.6 and the pupil size from 0.5 to 2 (1 as made).",
			"Look.Eyes( \"#3a6ea5\", 1.1, 0.9 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeRight", "EyeRight", "Look.EyeRight( colour )",
			"Gives your right eye its own iris colour (\"#rrggbb\"), so each eye has its own; leave it out for both alike.",
			"Look.Eyes( \"#3a6ea5\", 1, 1 );\nLook.EyeRight( \"#6d8065\" );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeWhite", "EyeWhite", "Look.EyeWhite( colour [, \"paint\" or \"tint\" [, outer colour]] )",
			"The colour of the whites of your eyes (\"#rrggbb\"; \"\" for the eye's own). In an eye design, \"tint\" keeps the white's shading and veins and \"paint\" makes it that solid colour (black or red whites). A third colour blends the white from the first at the iris's edge to it at the eyeball's edge, for whites tinted with the iris's colour.",
			"Look.EyeWhite( \"#f2e3c4\" );\nLook.EyeWhite( \"#e0503a\", \"paint\", \"#2a0606\" );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeGlow", "EyeGlow", "Look.EyeGlow( colour, strength )",
			"Makes your irises glow in a colour (\"#rrggbb\"), from 0 (not at all) to 1 (brightly).",
			"Look.EyeGlow( \"#ffd400\", 0.6 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyePattern", "EyePattern", "Look.EyePattern( pattern )",
			"The pattern of fibres and flecks in your irises, from 0 to 100; leave it out for the eye's own.",
			"Look.EyePattern( 42 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeSide", "EyeSide", "Look.EyeSide( side )",
			"Which eye the Eye lines after it draw: \"right\" gives the right eye a drawing of its own (it starts plain), \"both\" goes back to both eyes (or the left one, when the right has its own).",
			"Look.EyeSide( \"right\" );\nLook.EyeIris( \"#2a8a3a\", \"#145020\" );\nLook.EyeSide( \"both\" );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeIris", "EyeIris", "Look.EyeIris( inner, outer [, from, to, texture] )",
			"The iris's colours: inner to outer (\"#rrggbb\"; \"\" keeps the eye's own), the gradient from and to (0 to 1 of the iris), and its texture: 0 a flat drawn iris, 1 real fibres.",
			"Look.EyeIris( \"#e0141c\", \"#9a0a10\", 0.15, 1, 0.15 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeGradient", "EyeGradient", "Look.EyeGradient( kind, angle, colour1, position1, colour2, position2 [, up to 6 colours] )",
			"The iris in several colours blended smoothly, in place of EyeIris's two: \"radial\" from the centre (0) to the edge (1), \"angular\" once round the eye from the angle, or \"linear\" across it along the angle (degrees); each colour \"#rrggbb\" with its position 0 to 1.",
			"Look.EyeGradient( \"radial\", 0, \"#ffe14a\", 0.2, \"#ff7a00\", 0.55, \"#7a0a3c\", 1 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeStreaks", "EyeStreaks", "Look.EyeStreaks( amount [, scale] )",
			"Blends the iris's colours in streaks out from the pupil: how much, 0 to 1, and how many round the eye, 1 to 64 (12 if left out).",
			"Look.EyeStreaks( 0.6, 24 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeLimbal", "EyeLimbal", "Look.EyeLimbal( colour [, width, softness] )",
			"The iris's dark edge: its colour, width (0 to 0.5 of the iris) and softness (0 to 1).",
			"Look.EyeLimbal( \"#1a0000\", 0.07, 0.3 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyePupil", "EyePupil", "Look.EyePupil( shape [, size, colour, turn] )",
			"The pupil: round, slit, bar, cross, star, ring or none; its size (0.2 to 3 times the eye's), colour (\"\" black) and turn in degrees.",
			"Look.EyePupil( \"slit\", 1.2, \"#000000\" );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeVeins", "EyeVeins", "Look.EyeVeins( colour, amount )",
			"Veins on the white: their colour (\"\" the eye's own red) and how many more, 0 to 1.",
			"Look.EyeVeins( \"#9a8fb5\", 0.8 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeShine", "EyeShine", "Look.EyeShine( size [, strength, angle] )",
			"A catchlight on the cornea: its size (0 to 1), strength (0 to 2) and where round the eye (degrees).",
			"Look.EyeShine( 0.15, 1, 45 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeShine2", "EyeShine2", "Look.EyeShine2( size [, strength, angle] )",
			"A second catchlight on the cornea: its size 0 to 1, strength 0 to 2 and where round the eye (degrees, 90 the top).",
			"Look.EyeShine2( 0.08, 0.8, 225 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeGloss", "EyeGloss", "Look.EyeGloss( amount )",
			"How wet the eye's reflection is, 0 to 2 (1 as made).",
			"Look.EyeGloss( 1.5 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeCover", "EyeCover", "Look.EyeCover( true or false )",
			"The design covers the whole eye, not just the iris: its edge (radius 1) is the eyeball's outline seen straight on, so the iris colour, gradient, layers and traced shapes fill the white too, and every size is a part of the whole eye (the pupil too). The limbal ring sits at the eyeball's edge (EyeLimbal with width 0 takes it away). For pictures whose whole eye is coloured.",
			"Look.EyeCover( true );\nLook.EyeGradient( \"radial\", 0, \"#ffe14a\", 0, \"#e07a10\", 1 );\nLook.EyePupil( \"slit\", 0.5 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeTurn", "EyeTurn", "Look.EyeTurn( degrees )",
			"Turns the whole drawing (every layer) round the eye's centre.",
			"Look.EyeTurn( 30 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeLayer", "EyeLayer", "Look.EyeLayer( shape, count, radius, size, colour [, thickness, turn, bend, detail, angle] )",
			"Draws a shape on the eye, up to 10 layers, later ones on top, never past the iris onto the white. In iris radii (the iris's edge is 1; radius and size 0 to 1): shape (circle, dot, ring, arc, petal, blade, triangle, star, spiral, tomoe, bar, cross, square, diamond, polygon, hexagon, heart, crescent, teardrop, flower, gear, hook, ripple, rays, chevron, zigzag, plus, x, bolt, almond, shuriken, roundstar, keyhole, line, ellipse, dotring, hatch, chord), count copies evenly round the centre, radius out from it, size, colour (\"#rrggbb\" or \"#rrggbbaa\"); thickness 0 fills it, more outlines it (a ring's, arc's or spiral's line width); turn each copy (degrees), bend (-1 to 1; a star's depth, where a chord cuts its disc), detail (an arc's span, a star's points, a spiral's turns, a petal's width, a tomoe's tail, a polygon's sides, a flower's petals, a gear's teeth, how many rings, rays, waves, dots or hatch lines), angle round the centre.",
			"Look.EyeLayer( \"ring\", 1, 0, 0.6, \"#0a0000\", 0.03 );\nLook.EyeLayer( \"tomoe\", 3, 0.6, 0.13, \"#0a0000\", 0, 0, 0.5, 0.7, 90 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyePath", "EyePath", "Look.EyePath( colour, count, angle, thickness, \"x,y x,y ...\" )",
			"Draws a traced shape exactly: closed outlines of points in iris radii (y up, 0,0 the centre, x toward the eye's outer corner), several split by \" | \" and filled together (one inside another is a hole); count copies round the centre, the first turned by angle (degrees); thickness 0 fills it, more outlines it (to 0.12). 3 to 96 points an outline, 256 a path, 3 paths an eye; it counts as a layer and takes EyeMotion, EyeMirror, EyeOutlineEach, EyeLayerGradient and EyeMorph.",
			"Look.EyePath( \"#1a0000\", 3, 90, 0, \"0.1,0.55 0.35,0.62 0.2,0.8\" );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeMotion", "EyeMotion", "Look.EyeMotion( spin [, pulse, pulseRate, hue] )",
			"Moves the layer above it: spin (degrees a second), pulse its size (0 to 1, at pulseRate times a second) and cycle its colour (hue turns a second).",
			"Look.EyeLayer( \"tomoe\", 3, 0.6, 0.13, \"#0a0000\" );\nLook.EyeMotion( 60 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeMorph", "EyeMorph", "Look.EyeMorph( shape, amount )",
			"Turns the layer above it part way into another shape (amount 0 to 1).",
			"Look.EyeLayer( \"tomoe\", 3, 0.6, 0.13, \"#0a0000\" );\nLook.EyeMorph( \"blade\", 0.5 );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeLayerGradient", "EyeLayerGradient", "Look.EyeLayerGradient( colour2 [, colour3] [, along] )",
			"Fades the layer above it from its own colour into colour2 (and on into colour3), \"along\" each copy from its back to its tip, \"out\" from the centre outward, or \"round\" the eye.",
			"Look.EyeLayer( \"tomoe\", 3, 0.6, 0.15, \"#000000\" );\nLook.EyeLayerGradient( \"#5a0000\", \"#ff2020\", \"along\" );" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeOutlineEach", "EyeOutlineEach", "Look.EyeOutlineEach()",
			"Outlines each copy of the layer above it on its own, so copies that cross show every edge (the layer needs a thickness).",
			"Look.EyeLayer( \"almond\", 3, 0, 0.95, \"#250000\", 0.03, 0, 0, 0.6, 90 );\nLook.EyeOutlineEach();" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeMirror", "EyeMirror", "Look.EyeMirror()",
			"Mirrors the layer above it: a tomoe's tail or a blade's curl turns the other way.",
			"Look.EyeLayer( \"tomoe\", 3, 0.6, 0.13, \"#0a0000\" );\nLook.EyeMirror();" );
		Add( PicassoFxDoc.KindFunction, Look, "Look.EyeAnim", "EyeAnim", "Look.EyeAnim( design [, hold, blend, \"loop\"] )",
			"Animates your eyes into a built-in design: they hold for hold seconds, blend into it over blend seconds and stay, or with \"loop\" go back and forth.",
			"Look.EyeAnim( \"Mangekyō Sharingan (Itachi)\", 3, 1, \"loop\" );" );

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
		Add( PicassoFxDoc.KindMethod, Cosmetics, "Wear.Shown", "Shown", "hat.Shown( material, shown )",
			"Hides one part of a cosmetic (one of its materials, by name, as .Part names it) with false, and shows it again with true; every part shows unless told. Hide a part with its eye in the Dresser's Parts list and the code shows its name. Parts hide on an item pinned to a joint or placed freely, of two materials or more, and one part always shows.",
			"var helmet = Wear( \"models/citizen_clothes/hat/tactical_helmet/tactical_helmet.clothing\" );\nhelmet.Shown( \"tactical_helmet_lense\", false );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, ".Motion", "Motion", ".Motion( motion, speed, palette )",
			$"Moves the colour set just before it (Look.Colour, .Colour or .Part): a motion ({string.Join( ", ", catalog.Motions )}; \"\" for still), its speed (1 its own pace, up to {PicassoSkinAnimator.MaxSpeed}) and the colours it goes through (\"#rrggbb\" each, spaces between; \"\" for the motion's own).",
			"Look.Colour( \"chest\", Finish.Gold, 0.12, 0.8 ).Motion( \"Rainbow\", 2, \"#ff3333 #00ff00\" );\nvar hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Colour( Finish.Gloss, 0.6, 1 ).Motion( \"Pulse\" );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, ".Avatar", "Avatar", "shirt.Avatar()",
			"Marks a cosmetic as one of your s&box avatar's own items, which the game puts on you: edited like any other, and taken off with Avatar.TakeOff. Avatar items don't count against the cap.",
			"var shirt = Wear( \"models/citizen_clothes/shirt/chef_shirt/chef_shirt.clothing\" ).Avatar();\nshirt.Colour( Finish.Clay, \"#295fc4\", 1 );" );
		Add( PicassoFxDoc.KindMethod, Cosmetics, ".Free", "Free", "hat.Free()",
			"Places a pinned cosmetic freely: exactly where its .Move, .Turn and .Size put it on its joint, at the shape it was made. Auto-fit no longer moves it, sizes it to your body or keeps it out of the skin.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" ).Free();\nhat.Move( 0, 0, 1.5 );" );
		Add( PicassoFxDoc.KindFunction, Cosmetics, "Avatar.TakeOff", "TakeOff", "Avatar.TakeOff( item );",
			"Takes off one of your s&box avatar's own items (its clothing path): it stays off every time the game dresses you, until you wear it again.",
			"Avatar.TakeOff( \"models/citizen_clothes/shoes/trainers/trainers.clothing\" );" );

		Add( PicassoFxDoc.KindFunction, Painting, "Paint.Model", "Model", "Paint.Model( model )",
			"The body model the paint below was painted on; paint goes on that model only.",
			"Paint.Model( \"models/citizen/citizen.vmdl\" );" );
		Add( PicassoFxDoc.KindFunction, Painting, "Paint.Layer", "Layer", "Paint.Layer( id, name, opacity, hidden, locked )",
			"One of your paint's layers, as the Layers list on the Paint page shows them, bottom first: its id (strokes name it with layer:), its name, how opaque it lays (0 to 1), whether it is hidden and whether it is locked. At most " + PicassoPaintSheets.MostSheets + "; code without them puts every stroke on one layer.",
			"Paint.Layer( 1, \"Base coat\", 1, false, false );\nPaint.Layer( 2, \"Shading\", 0.6, false, true );" );
		Add( PicassoFxDoc.KindFunction, Painting, "Paint.Picture", "Picture", "Paint.Picture( skin, new[] { \"base64\", … } )",
			"One painted skin: the skin material it lies over, and its picture, a PNG written as base64 in pieces. Paint on the Paint page; the code carries the result.",
			"Paint.Model( \"models/citizen/citizen.vmdl\" );\nPaint.Picture( \"citizen_skin\", new[] { \"iVBORw0KGgo\", \"AAAANSUhEUgAA\" } );" );
		Add( PicassoFxDoc.KindFunction, Painting, "Paint.Stroke", "Stroke", "Paint.Stroke( skin, part, brush, colour, softness, seed, points, layer: id )",
			"One brush stroke on a painted skin, kept so it can be edited again: the body part, brush, colour, softness, seed and points, then maybe its finish, opacity and size. layer: puts it on that layer; without it, or with an id no Paint.Layer has, it is on the bottom layer.",
			"Paint.Layer( 1, \"Base coat\", 1, false, false );\nPaint.Layer( 2, \"Shading\", 0.6, false, false );\nPaint.Stroke( \"citizen_skin\", \"chest\", Brush.Spray, Color.Parse( \"#e11103\" ), 0.5, 1907, \"AAAAAgBBBBBg\", layer: 2 );" );

		Add( PicassoFxDoc.KindFunction, Effects, "Effects.Wear", "Wear", "Effects.Wear( name )",
			"Wears one of your effects, by its name in your effects library. Effects are put on in the order written.",
			"Effects.Wear( \"Halo\" );" );
		Add( PicassoFxDoc.KindFunction, Effects, "Effects.Code", "Code", "Effects.Code( name, script, knobs )",
			"Wears an effect from its whole script (one that isn't in your library, a changed copy, or one with other knobs); long scripts are written as texts joined with +. knobs is optional: the wearer's picks for the script's Param( ... ) knobs, written name=value;name=value (a number, a colour #rrggbb, 1 or 0, or a word).",
			"Effects.Code( \"Glow\",\n\t\"var size = Param( \\\"Size\\\", 2, 0.5, 4 );\\n\" +\n\t\"var glow = Sprite();\\n\" +\n\t\"glow.Size = size;\\n\",\n\t\"Size=3\" );" );

		Add( PicassoFxDoc.KindFunction, Weapons, "Weapon.Skin", "Skin", "Weapon( weapon ).Skin( name )",
			"Puts one of your saved skins on a weapon (the weapon's world model path), by the skin's name.",
			"Weapon( \"weapons/pistol/w_pistol.vmdl\" ).Skin( \"Gold rush\" );" );
		Add( PicassoFxDoc.KindFunction, Weapons, "Weapon.Code", "Code", "Weapon( weapon ).Code( skin )",
			"Puts a skin on a weapon from the skin's own code (Skin.Color, Skin.Finish, Part( … ), stickers and its script, …): one that isn't saved, or a changed copy. To write a skin's code with its own reference, colours and live preview, open it from the Weapons page with Edit skin code.",
			"Weapon( \"weapons/pistol/w_pistol.vmdl\" ).Code( \"Skin.Finish = \\\"Gold\\\";\" );" );
		Add( PicassoFxDoc.KindFunction, Weapons, "Weapon.Paint", "Paint", "Weapon( weapon ).Skin( name ).Paint( part, brush, colour, softness, seed, points )",
			"A brush stroke painted on one part of the weapon (named as the Weapons page names it), kept in its skin: the brush (Brush.Spray, …), its colour, how soft its edge is (0 to 1), the seed its spray dots come from and its points, packed as text (written for you by the Paint section). Brush.Fill takes the part and colour only and covers the whole part.",
			"Weapon( \"weapons/physgun/w_physgun.vmdl\" ).Skin( \"Painted\" )\n\t.Paint( \"Front\", Brush.Fill, Color.Parse( \"#295fc4\" ) );" );
		Add( PicassoFxDoc.KindFunction, Stickers, "Sticker", "Sticker", "Sticker( name ).On( target, model ).At( x, y, z, nx, ny, nz ).Size( inches )",
			"A sticker you wear, by its design's name (stock or yours): what it is on (\"Body\", or \"Cosmetic\" or \"Weapon\" with its model), where in that model's own space and which way it faces (.At), its size in inches, and optionally .Turn( degrees ), .Wear( 0 to 1 ), .Mirror(), .Material( \"Gold\" ) and .Seed( n ). The Stickers tool writes these for you; bottom sticker first.",
			"Sticker( \"Picasso holo\" ).On( \"Weapon\", \"weapons/physgun/w_physgun.vmdl\" )\n\t.At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Turn( 15 );" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.Fov", "Fov", "ViewModel.Fov = degrees;",
			$"Your first-person weapon's own field of view, from {PicassoViewModelSettings.MinFov} to {PicassoViewModelSettings.MaxFov} degrees (apart from your view's); 0 keeps each weapon's own. Higher looks smaller and further away. Only you see your view model.",
			"ViewModel.Fov = 68;" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.Offset", "Offset", "ViewModel.Offset = new Vector3( forward, left, up );",
			$"Moves your first-person weapon and arms, in inches from where the game puts them (each from -{PicassoViewModelSettings.MostOffset} to {PicassoViewModelSettings.MostOffset}).",
			"ViewModel.Offset = new Vector3( 0, 2, -1 );" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.Tilt", "Tilt", "ViewModel.Tilt = new Angles( pitch, yaw, roll );",
			$"Turns your first-person weapon, in degrees (each from -{PicassoViewModelSettings.MostTilt} to {PicassoViewModelSettings.MostTilt}).",
			"ViewModel.Tilt = new Angles( 0, 0, 5 );" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.Scale", "Scale", "ViewModel.Scale = size;",
			$"Its size, from {PicassoViewModelSettings.MinScale} to {PicassoViewModelSettings.MaxScale}; 1 is the original size.",
			"ViewModel.Scale = 0.9;" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.Bob", "Bob", "ViewModel.Bob = amount;  ViewModel.Sway = amount;  ViewModel.Lag = amount;",
			$"How much it bobs with your stride and sways as you turn (1 the game's own, 0 none, up to {PicassoViewModelSettings.MostMotion}), and how far it lags behind a turn (0 none, 1 most).",
			"ViewModel.Bob = 0;\nViewModel.Sway = 0.5;\nViewModel.Lag = 0.3;" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.HideArms", "HideArms", "ViewModel.HideArms = true;  ViewModel.Hide = true;",
			"Hides your first-person arms (the weapon stays), or the whole view model (the crosshair stays).",
			"ViewModel.HideArms = true;" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.ModelArms", "ModelArms", "ViewModel.ModelArms = true;",
			"Your picked model's own arms in first person in place of the stock hands (off by default).",
			"ViewModel.ModelArms = true;" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "ViewModel.ArmsColor", "ArmsColor", "ViewModel.Arms = model;  ViewModel.ArmsColor = colour;  ViewModel.ArmsFinish = finish;",
			"Your first-person arms' colour (over their own) and finish, for the arms model named by ViewModel.Arms: on other arms they do nothing, and the rest of the view model still applies.",
			"ViewModel.Arms = \"weapons/shared/first_person/v_first_person_arms_human.vmdl\";\nViewModel.ArmsColor = Color.Parse( \"#c08060\" );\nViewModel.ArmsFinish = \"Gold\";" );
		Add( PicassoFxDoc.KindFunction, ViewModel, "ViewModel.Effects.Add", "Add", "ViewModel.Effects.Add( name );  ViewModel.Effect( name, script );",
			$"Runs one of your hand effects on your first-person arms (at most {PicassoViewModelLook.MostEffects}); ViewModel.Effect brings an effect along with its script.",
			"ViewModel.Effects.Add( \"Ember hands\" );" );
		Add( PicassoFxDoc.KindProperty, ViewModel, "Weapon.ViewModel", "ViewModel", "Weapon( weapon ).ViewModel.Fov = degrees;",
			"One weapon's own view model settings (Fov, Offset, Tilt, Scale, Bob, Sway, Lag, HideArms, Hide) in place of the ones every weapon takes: \"Apply to: This weapon\" on the View model page.",
			"Weapon( \"weapons/m4a1/w_m4a1.vmdl\" ).ViewModel.Offset = new Vector3( 0, 1, 0 );" );
		Add( PicassoFxDoc.KindFunction, Cosmetics, "Wear.Paint", "Paint", "hat.Paint( part, brush, colour, softness, seed, points )",
			"A brush stroke painted on one part of a cosmetic you wear (its parts as the Paint section names them; one-piece items have \"Body\"), kept with the cosmetic: the brush, its colour, softness (0 to 1), seed and points as for a weapon. Brush.Fill takes the part and colour only.",
			"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Paint( \"Body\", Brush.Fill, Color.Parse( \"#e11103\" ) );" );
		foreach ( var tool in new PicassoPaintTools().All )
		{
			var code = PicassoItemSkinSource.ToolCode( tool.Name );
			var rest = tool.Fills ? "" : ", 0.5, 1907, \"AAAAAg\"";
			Add( PicassoFxDoc.KindConstant, Painting, code, code.Substring( 6 ), code,
				$"The {tool.Title.ToLowerInvariant()} brush, as the Paint section's dock has it, for .Paint( … ) on a cosmetic or a weapon.",
				$"var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Paint( \"Body\", {code}, Color.Parse( \"#e11103\" ){rest} );" );
		}

		Add( PicassoFxDoc.KindConstant, Finishes, "Finish.None", "None", "Finish.None",
			"No finish: the skin or the original item, tinted by the hue.",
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
