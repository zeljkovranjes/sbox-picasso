/// <summary>
/// A weapon skin's reference in the code window (<see cref="PicassoCodeDocument.Docs"/>): a guide to skin code (the
/// look, plain values read without running anything, and the script, which runs like an effect while the weapon is
/// <c>Part( … )</c>, part props, the sticker chain, <c>.Paint( … )</c> and its brushes, <c>Effects.Add</c>, and pages
/// listing the names texts take (finishes, patterns, motions, props, the weapon's parts, your sticker designs and
/// effects). Those names also complete inside quotes (<see cref="PutValues"/>). The effects language's own entries
/// stay alongside for the script. Engine-free.
/// </summary>
public sealed class PicassoItemSkinDocs
{
	/// <summary>The guide the reference opens on (F1 with nothing under the caret).</summary>
	public const string Home = "Weapon skins";

	const string Guides = "Weapon skins";
	const string Whole = "Skin look";
	const string Parts = "Skin parts";
	const string Props = "Skin props";
	const string Stickers = "Skin stickers";
	const string Painting = "Skin paint";
	const string Effects = "Skin effects";

	const float MinScale = 0.25f;
	const float MaxScale = 8f;
	const float MaxScroll = 4f;
	const float MinSpeed = 0.01f;

	PicassoItemCode _code = new PicassoItemCode();
	List<string> _parts;
	List<string> _finishes;
	List<string> _patterns;
	List<string> _motions;
	List<string> _designs;
	List<string> _effects;

	public List<PicassoFxDoc> Entries { get; set; } = new List<PicassoFxDoc>();

	/// <summary>
	/// The entries for a skin of <paramref name="weapon"/> (its name as shown), whose parts are <paramref name="parts"/>,
	/// with the finishes, patterns and motions skins take, your sticker designs and your effects library's names.
	/// </summary>
	public PicassoItemSkinDocs( string weapon, List<string> parts, List<string> finishes, List<string> patterns, List<string> motions, List<string> designs, List<string> effects )
	{
		_parts = parts ?? new List<string>();
		_finishes = finishes ?? new List<string>();
		_patterns = patterns ?? new List<string>();
		_motions = motions ?? new List<string>();
		_designs = designs ?? new List<string>();
		_effects = effects ?? new List<string>();
		var item = string.IsNullOrEmpty( weapon ) ? "the weapon" : "the " + weapon;

		AddGuides( item );
		AddLists( item );
		AddWhole();
		AddParts( item );
		AddProps( item );
		AddStickers();
		AddPaint();
		Add( PicassoFxDoc.KindFunction, Effects, "Effects.Add", "Add", "Effects.Add( name );",
			$"Runs one of your effects (by its name in your effects library) while {item} is held, as its own effect beside the skin's script. At most {PicassoItemLook.MaxEffects} a skin. Your effects: {Names( _effects, "none yet" )}.",
			"Effects.Add( \"Ember hands\" );" );
	}

	void AddGuides( string item )
	{
		Add( PicassoFxDoc.KindGuide, Guides, Home, Home, "A weapon skin as code: the look, then the script",
			"A skin is one text in two halves. The look is plain statements at the top level: Skin.Field = value; for the whole weapon, Part( \"name\" ).Field = value; for one part, .Paint( … ) strokes, Sticker( … ) and Effects.Add( … ). Their values are plain: numbers, \"text\", Color.Parse( \"#hex\" ), true or false. The look is read without running anything, so the Weapons page, thumbnails, presets, sharing and other players all see it. Everything else is the script: variables, layers such as Light() or Sprite(), and events such as void OnShoot( Shot shot ) and void OnUpdate( float dt ). It runs like an effect while the weapon wearing the skin is held, yours and other players'. Inside it, Skin.Field = value; and Part( \"name\" ).Field = value; change the look live, and Skin.Revert( seconds ) puts it back. Edits show on " + item + " as you type; Save keeps them; Go back puts the skin back as it was.",
			"// The look: plain values\nSkin.Color = Color.Parse( \"#0b1f1c\" );\nSkin.Finish = \"Gloss\";\nSkin.Metalness = 0.8;\nSkin.Roughness = 0.2;\nSkin.Pattern = \"Carbon\";\nSkin.PatternColor = Color.Parse( \"#19e6c8\" );\nSkin.PatternScale = 2;\nPart( \"Front\" ).Color = Color.Parse( \"#1fd2ff\" );\nPart( \"Grip\" ).Paint( Brush.Fill, Color.Parse( \"#295fc4\" ) );\nSticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Turn( 15 );\n\n// The script: runs while the weapon is held\nvar flash = Light();\nflash.Color = Color.Parse( \"#19e6c8\" );\nflash.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tflash.Amount = 3;\n\tPart( \"Front\" ).Glow = 1;\n\tSkin.Revert( 0.15 );\n}\n\nvoid OnUpdate( float dt )\n{\n\tflash.Amount = Math.Max( 0, flash.Amount - dt * 12 );\n}" );
		Add( PicassoFxDoc.KindGuide, Guides, "Skin script", "Skin script", "Code that runs while the weapon is held",
			"Anything that isn't a plain look statement runs as an effect: while you hold the weapon, and on other players' screens while they hold it. A Skin. or Part( … ) line whose value is worked out (Color.Lerp( … ), a variable, Math.Sin( t )) is script too, so it changes the look as it runs. Every effect event works (OnShoot, OnReload, OnEquip, OnHit, OnUpdate and the rest), as do layers, Stickers.Flash( … ) and the rest of the effects language. Changes made this way last until Skin.Revert( seconds ) or until the skin changes.",
			"Skin.Color = Color.Parse( \"#2bffb0\" );\n\nvoid OnUpdate( float dt )\n{\n\tPart( \"Front\" ).Color = Color.Lerp( Color.Parse( \"#2bffb0\" ), Color.Parse( \"#1fd2ff\" ), Math.Sin( t ) * 0.5 + 0.5 );\n}" );
	}

	void AddWhole()
	{
		// The bare word: in skin code it is the whole weapon, not the effects' body skin (this entry shadows that one)
		Add( PicassoFxDoc.KindType, Whole, "Skin", "Skin", "Skin.Field = value;",
			"The whole weapon: Skin.Color, Skin.Finish, Skin.Metalness, Skin.Roughness, Skin.Glow, Skin.Pattern, Skin.PatternColor, Skin.PatternScale, Skin.PatternScroll, Skin.Motion, Skin.Speed, Skin.Bands and Skin.Palette. Skin.Part( name ) is Part( name ); in the script, Skin.Revert( seconds ) puts back what the script changed.",
			"Skin.Color = Color.Parse( \"#0b1f1c\" );\nSkin.Finish = \"Gloss\";" );
		Field( "Color", "Color.Parse( \"#hex\" )", "The colour over the whole weapon (Colour and Tint read the same). With a finish it tints the finish; without one it tints the weapon's own texture.", "Skin.Color = Color.Parse( \"#ffcc00\" );" );
		Field( "Finish", "\"name\"", $"A finish by name, stock or yours: {Names( _finishes, "none" )}. \"\" for the weapon's own.", "Skin.Finish = \"Gold\";" );
		Field( "Metalness", "0 to 1", "How metallic it looks, over the finish's own (unset: the finish's).", "Skin.Metalness = 0.8;" );
		Field( "Roughness", "0 to 1", "How rough it looks: 0 a mirror, 1 chalk. Over the finish's own (unset: the finish's).", "Skin.Roughness = 0.2;" );
		Field( "Glow", "0 to 1", "How much light it gives off itself, so it shows in the dark.", "Skin.Glow = 0.3;" );
		Field( "Pattern", "\"name\"", $"A pattern over the colour: {Names( _patterns, "none" )}. \"\" for none.", "Skin.Pattern = \"Camo\";\nSkin.PatternColor = Color.Parse( \"#202020\" );" );
		Field( "PatternColor", "Color.Parse( \"#hex\" )", "The pattern's colour (PatternColour reads the same).", "Skin.Pattern = \"Stripes\";\nSkin.PatternColor = Color.Parse( \"#e11103\" );" );
		Field( "PatternScale", $"{MinScale} to {MaxScale}", "How many times more the pattern repeats: 2 tiles it twice as often, 0.5 makes it twice as big. 1 when unset.", "Skin.Pattern = \"Checker\";\nSkin.PatternScale = 2;" );
		Field( "PatternScroll", $"-{MaxScroll} to {MaxScroll}", "Tiles a second the pattern scrolls along the weapon, either way.", "Skin.Pattern = \"Stripes\";\nSkin.PatternScroll = 0.5;" );
		Field( "Motion", "\"name\"", $"Colours running along the weapon: {Names( _motions, "none" )}. \"\" for still.", "Skin.Motion = \"Rain\";\nSkin.Speed = 2;" );
		Field( "Speed", $"{MinSpeed} to {PicassoSkinAnimator.MaxSpeed}", "The motion's pace: 1 is the clan tags' pace.", "Skin.Motion = \"Rainbow\";\nSkin.Speed = 2;" );
		Field( "Bands", $"{PicassoSkinAnimator.MinBands} to {PicassoSkinAnimator.MaxBands}", $"Bands of colour along the weapon the motion runs through ({PicassoSkinAnimator.DefaultBands} when unset).", "Skin.Motion = \"Cycl\";\nSkin.Bands = 16;" );
		Field( "Palette", $"\"#hex #hex\", at most {PicassoSkinFrame.MaxPalette}", "The colours the motion goes through, spaces between; \"\" for the motion's own. In the script a list of colours works too.", "Skin.Motion = \"Palette\";\nSkin.Palette = \"#2bffb0 #19e6c8\";" );
	}

	// Skin.<name> = <values>; (a look field of the whole weapon, found after "Skin.")
	void Field( string name, string values, string summary, string example )
	{
		Add( PicassoFxDoc.KindProperty, Whole, "Skin." + name, name, "Skin." + name + " = " + values + ";",
			summary + " Part( \"name\" )." + name + " sets one part; in the script it changes live.", example );
	}

	void AddParts( string item )
	{
		Add( PicassoFxDoc.KindFunction, Parts, "Part", "Part", "Part( name ).Field = value;",
			$"One part of {item} by name, as the Weapons page names it ({Names( _parts, "hold the weapon to see its parts" )}). It takes every field the whole skin takes (Color, Finish, Metalness, Roughness, Glow, Pattern, PatternColor, PatternScale, PatternScroll, Motion, Speed, Bands, Palette), Hidden = true to leave the part out and Prop = \"name\" to put a prop in its place; what a part leaves unset follows the whole skin. Skin.Part( name ) is the same part.",
			"Part( \"Front\" ).Color = Color.Parse( \"#1fd2ff\" );\nPart( \"Front\" ).Finish = \"Chrome\";\nPart( \"Magazine\" ).Hidden = true;" );
		Member( PicassoFxDoc.KindProperty, Parts, "Metalness", "Part( name ).Metalness = 0 to 1;", "How metallic a part (or the whole skin) looks, over its finish's own.", "Part( \"Front\" ).Metalness = 1;" );
		Member( PicassoFxDoc.KindProperty, Parts, "Roughness", "Part( name ).Roughness = 0 to 1;", "How rough a part (or the whole skin) looks: 0 a mirror, 1 chalk.", "Part( \"Grip\" ).Roughness = 0.9;" );
		Member( PicassoFxDoc.KindProperty, Parts, "Glow", "Part( name ).Glow = 0 to 1;", "How much light a part (or the whole skin) gives off itself.", "Part( \"Core\" ).Glow = 1;" );
		Member( PicassoFxDoc.KindProperty, Parts, "PatternColor", "Part( name ).PatternColor = Color.Parse( \"#hex\" );", "The colour of a part's pattern.", "Part( \"Body\" ).Pattern = \"Tiger\";\nPart( \"Body\" ).PatternColor = Color.Parse( \"#ff8800\" );" );
		Member( PicassoFxDoc.KindProperty, Parts, "PatternScale", $"Part( name ).PatternScale = {MinScale} to {MaxScale};", "How many times more a part's pattern repeats (1 when unset).", "Part( \"Body\" ).Pattern = \"Dots\";\nPart( \"Body\" ).PatternScale = 3;" );
		Member( PicassoFxDoc.KindProperty, Parts, "PatternScroll", $"Part( name ).PatternScroll = -{MaxScroll} to {MaxScroll};", "Tiles a second a part's pattern scrolls.", "Part( \"Body\" ).Pattern = \"Stripes\";\nPart( \"Body\" ).PatternScroll = -1;" );
		Member( PicassoFxDoc.KindProperty, Parts, "Motion", "Part( name ).Motion = \"name\";", $"Colours running along a part: {Names( _motions, "none" )}.", "Part( \"Front\" ).Motion = \"Pulse\";" );
		Member( PicassoFxDoc.KindProperty, Parts, "Bands", $"Part( name ).Bands = {PicassoSkinAnimator.MinBands} to {PicassoSkinAnimator.MaxBands};", "Bands of colour along a part its motion runs through.", "Part( \"Front\" ).Motion = \"Cycl\";\nPart( \"Front\" ).Bands = 4;" );
	}

	void AddProps( string item )
	{
		var props = PicassoItemProps.Names();
		Member( PicassoFxDoc.KindProperty, Props, "Prop", "Part( name ).Prop = \"prop\";",
			$"Puts a prop in a part's place on {item}: the part isn't drawn, the prop is, fitted to the part's size and riding the part's bone, so it moves with the reload. The part's own Color, Finish, Glow and the rest paint the prop; the whole skin's don't. Props: {Names( props, "none" )}. At most {PicassoItemLook.MaxProps} a skin. \"\" takes the prop away.",
			"Part( \"Magazine\" ).Prop = \"Soda can\";\nPart( \"Magazine\" ).Color = Color.Parse( \"#e11103\" );" );
		Member( PicassoFxDoc.KindProperty, Props, "PropOffset", "Part( name ).PropOffset = new Vector3( x, y, z );",
			$"Moves a part's prop from the part's middle, in inches along the weapon model's own axes (x forward, y left, z up), at most {PicassoItemSkinSource.MaxPropOffset} each way. The gizmo on the Weapons page writes it as you drag.",
			"Part( \"Magazine\" ).Prop = \"Soda can\";\nPart( \"Magazine\" ).PropOffset = new Vector3( 0, 0, -1.5 );" );
		Member( PicassoFxDoc.KindProperty, Props, "PropAngles", "Part( name ).PropAngles = new Angles( pitch, yaw, roll );",
			"Turns a part's prop, in degrees round the weapon model's own axes.",
			"Part( \"Magazine\" ).Prop = \"Coffee mug\";\nPart( \"Magazine\" ).PropAngles = new Angles( 0, 90, 0 );" );
		Member( PicassoFxDoc.KindProperty, Props, "PropScale", $"Part( name ).PropScale = {PicassoItemSkinSource.MinPropScale} to {PicassoItemSkinSource.MaxPropScale};",
			"How big a part's prop is drawn, times the size that fills the part's longest side (1 when unset).",
			"Part( \"Magazine\" ).Prop = \"Hotdog\";\nPart( \"Magazine\" ).PropScale = 1.5;" );
		Add( PicassoFxDoc.KindGuide, Guides, Props, Props, "Part( \"name\" ).Prop = \"prop\";",
			$"The props a part can be swapped for: {Names( props, "none" )}.",
			"Part( " + _code.Quote( First( _parts, "Magazine" ) ) + " ).Prop = " + _code.Quote( First( props, "Soda can" ) ) + ";" );
	}

	void AddStickers()
	{
		Add( PicassoFxDoc.KindFunction, Stickers, "Sticker", "Sticker", "Sticker( name ).At( x, y, z, nx, ny, nz ).Size( inches )",
			$"A sticker on the weapon, by its design's name ({Names( _designs, "no designs yet" )}): where it sits in the weapon model's own space and which way it faces (.At), and its size in inches ({PicassoStickerPlacement.MinSize} to {PicassoStickerPlacement.MaxSize}). Then, in any order: .Turn( degrees ), .Wear( 0 to 1 ), .Mirror(), .Material( name ), .Tint( colour ) and .Seed( n ). At most {PicassoItemLook.MaxStickers} a skin, bottom first. The Stickers tool writes these for you; your own designs travel with the skin when it is shared.",
			"Sticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Turn( 15 ).Wear( 0.2 );" );
		Member( PicassoFxDoc.KindMethod, Stickers, "Turn", "Sticker( name ).At( … ).Size( … ).Turn( degrees )", "Turns a sticker round the way it faces.", "Sticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Turn( 45 );" );
		Member( PicassoFxDoc.KindMethod, Stickers, "Wear", "Sticker( name ).At( … ).Size( … ).Wear( 0 to 1 )", "How worn a sticker looks: 0 new, 1 nearly scraped off. .Seed( n ) picks another pattern of wear.", "Sticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Wear( 0.4 ).Seed( 7 );" );
		Member( PicassoFxDoc.KindMethod, Stickers, "Material", "Sticker( name ).At( … ).Size( … ).Material( name )",
			$"What a sticker is printed on: {string.Join( ", ", PicassoStickerMaterials.Names.Split( ' ' ) )}. Without it, the design's own.",
			"Sticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Material( \"Gold\" );" );
		Member( PicassoFxDoc.KindMethod, Stickers, "Tint", "Sticker( name ).At( … ).Size( … ).Tint( colour )",
			"Tints this sticker in place of its design's own colour (white keeps the print as drawn). The Weapons window sets it for you.",
			"Sticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Tint( Color.Parse( \"#ffcc00\" ) );" );
	}

	void AddPaint()
	{
		Member( PicassoFxDoc.KindMethod, Painting, "Paint", "Part( name ).Paint( brush, colour, softness, seed, points )",
			$"A brush stroke on one part, painted in the Paint section and kept in the skin: the brush, its colour, how soft its edge is (0 to 1), the seed its spray dots come from and its points, packed as text. Then maybe its finish (\"{PicassoPaintFinishes.TitleList}\"), opacity (0.05 to 1) and size (0.25 to 4). Brush.Fill takes the colour only (then maybe a finish and opacity) and covers the whole part. Strokes lie in the order written, at most {PicassoItemLook.MostPaint} characters of them.",
			"Part( \"Grip\" ).Paint( Brush.Fill, Color.Parse( \"#295fc4\" ) );\nPart( \"Front\" ).Paint( Brush.Fill, Color.Parse( \"#e11103\" ), \"Metal\", 0.8 );" );
		foreach ( var tool in new PicassoPaintTools().All )
		{
			var code = PicassoItemSkinSource.ToolCode( tool.Name );
			var rest = tool.Fills ? "" : ", 0.5, 1907, \"AAAAAg\"";
			Add( PicassoFxDoc.KindConstant, Painting, code, code.Substring( 6 ), code,
				$"The {tool.Title.ToLowerInvariant()} brush, as the Paint section's dock has it, for .Paint( … ) on a part.",
				$"Part( \"Front\" ).Paint( {code}, Color.Parse( \"#e11103\" ){rest} );" );
		}
	}

	// Pages listing the names a skin's texts take (the same names complete inside the quotes)
	void AddLists( string item )
	{
		Add( PicassoFxDoc.KindGuide, Guides, "Weapon parts", "Weapon parts", "Part( \"name\" )",
			$"The parts of {item}: {Names( _parts, "hold the weapon to see its parts" )}.",
			"Part( " + _code.Quote( First( _parts, "Front" ) ) + " ).Color = Color.Parse( \"#1fd2ff\" );" );
		Add( PicassoFxDoc.KindGuide, Guides, "Skin finishes", "Skin finishes", "Skin.Finish = \"name\";",
			$"The finishes a skin or a part takes, stock and yours: {Names( _finishes, "none" )}.",
			"Skin.Finish = " + _code.Quote( First( _finishes, "Gold" ) ) + ";" );
		Add( PicassoFxDoc.KindGuide, Guides, "Skin patterns", "Skin patterns", "Skin.Pattern = \"name\";",
			$"The patterns: {Names( _patterns, "none" )}.",
			"Skin.Pattern = " + _code.Quote( First( _patterns, "Camo" ) ) + ";" );
		Add( PicassoFxDoc.KindGuide, Guides, "Skin motions", "Skin motions", "Skin.Motion = \"name\";",
			$"The motions: {Names( _motions, "none" )}.",
			"Skin.Motion = " + _code.Quote( First( _motions, "Rainbow" ) ) + ";" );
		Add( PicassoFxDoc.KindGuide, Guides, "Sticker designs", "Sticker designs", "Sticker( \"name\" )",
			$"The sticker designs you can place, yours first: {Names( _designs, "none yet" )}.",
			"Sticker( " + _code.Quote( First( _designs, "Picasso holo" ) ) + " ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 );" );
	}

	/// <summary>The names texts take inside quotes in a skin (parts, finishes, patterns, motions, designs, materials, effects, paint finishes), for completion.</summary>
	public void PutValues( PicassoFxValueSets values )
	{
		values.Put( "skin-parts", _parts, null );
		values.ForCall( "Part", 0, "skin-parts" );
		values.ForCall( "Skin.Part", 0, "skin-parts" );
		values.Put( "skin-finishes", _finishes, null );
		values.ForMember( ".Finish", "skin-finishes" );
		values.Put( "skin-patterns", _patterns, null );
		values.ForMember( ".Pattern", "skin-patterns" );
		values.Put( "skin-motions", _motions, null );
		values.ForMember( ".Motion", "skin-motions" );
		values.Put( "skin-props", PicassoItemProps.Names(), null );
		values.ForMember( ".Prop", "skin-props" );
		values.Put( "skin-designs", _designs, null );
		values.ForCall( "Sticker", 0, "skin-designs" );

		var materials = new List<string>();
		for ( int i = 0; i < PicassoStickerMaterials.Count; i++ ) materials.Add( PicassoStickerMaterials.NameOf( i ) );
		values.Put( "skin-sticker-materials", materials, null );
		values.ForCall( ".Material", 0, "skin-sticker-materials" );

		// Effects isn't a namespace of the language, so its Add is found as the member .Add
		values.Put( "skin-effects", _effects, null );
		values.ForCall( "Effects.Add", 0, "skin-effects" );
		values.ForCall( ".Add", 0, "skin-effects" );

		var paints = new List<string>();
		for ( int i = 0; i < PicassoPaintFinishes.Count; i++ ) paints.Add( PicassoPaintFinishes.TitleAt( i ) );
		values.Put( "skin-paint-finishes", paints, null );
		values.ForCall( ".Paint", 2, "skin-paint-finishes" );
		values.ForCall( ".Paint", 5, "skin-paint-finishes" );
	}

	static string Names( List<string> names, string none ) => names.Count == 0 ? none : string.Join( ", ", names );

	static string First( List<string> names, string fallback ) => names.Count == 0 ? fallback : names[0];

	void Member( int kind, string category, string name, string signature, string summary, string example ) =>
		Add( kind, category, "." + name, name, signature, summary, example );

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
