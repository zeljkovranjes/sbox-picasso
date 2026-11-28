/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for batch 7 of the effect-code additions: pixel flipbooks
/// (<c>Pixels.Frames</c>, <c>layer.Fps</c>), patterns a light projects (<c>light.Pattern</c> and its angle, aim and
/// spin) and the held weapon's skin colours (<c>Weapon.SkinPalette</c>). Each has a whole example script (the docs
/// tests compile and build every one).
/// </summary>
public sealed class PicassoFxCraftDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Flipbooks( d );
		Patterns( d );
		SkinColours( d );
	}

	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}

	static void Guides( PicassoFxDocs d )
	{
		E( d, PicassoFxDoc.KindGuide, "Start here", "Flipbooks, patterns and weapon colours", "Pixels.Frames( open, shut )",
			"Pixels.Frames( a, b, ... ) turns pixel pictures into a flipbook a sprite layer plays at its Fps, on the clock every player shares. A light's Pattern throws a shape or a pixel picture onto the ground or a wall, like a lamp through a stencil. Weapon.SkinPalette( i ) gives the colours of the skin on the weapon you hold, so tracers and sparks can match it.",
			"var open = Pixels( \"c.c\" );\nvar shut = Pixels( \"...\", \"c.c\" );\nvar eyes = Sprite();\neyes.Picture = Pixels.Frames( open, open, open, shut );\neyes.Fps = 4;" );
	}

	static void Flipbooks( PicassoFxDocs d )
	{
		E( d, PicassoFxDoc.KindFunction, "Copies and pictures", "Pixels.Frames", "Pixels.Frames( a, b, ... )",
			"A flipbook for a sprite layer's Picture, from pictures made with Pixels( ... ): 1 to 8 frames, played in order and round again at the layer's Fps. A picture may come again (a blink is open, open, open, shut). The different frames hold 32 by 32 pixels together at most, and each is one of the effect's 4 pictures. Every player sees the same frame at the same moment.",
			"var open = Pixels( \".77.\", \"7117\", \".77.\" );\nvar shut = Pixels( \"....\", \"7777\", \"....\" );\nvar eye = Sprite();\neye.Picture = Pixels.Frames( open, open, open, open, shut );\neye.Fps = 5;\neye.Size = 3;" );
		E( d, PicassoFxDoc.KindProperty, "Layer fields", ".Fps", "layer.Fps = 6;",
			"How many frames a second the layer's flipbook plays (0.5 to 12; 8 unless set). On a light it is the pace of a flipbook used as its Pattern.",
			"var spark = Sprite();\nspark.Picture = Pixels.Frames( Pixels( \"a\" ), Pixels( \"9\" ), Pixels( \"8\" ) );\nspark.Fps = 3;" );
	}

	static void Patterns( PicassoFxDocs d )
	{
		var c = "Layer fields";
		E( d, PicassoFxDoc.KindProperty, c, ".Pattern", "light.Pattern = Shapes.Star5;",
			"A light layer throws this pattern onto the ground or the walls it shines on: any shape (Shapes.*, or one you drew with Shape()) in the light's colour, or a pixel picture in its own colours. Set nothing (\"\") to go back to a plain light. It still counts as one light. The pattern changes at most three times a second, however often the script sets it.",
			"Effect.Joint = Joint.Ground;\nvar lamp = Light();\nlamp.Offset = new Vector3( 0, 0, 40 );\nlamp.Size = 120;\nlamp.Pattern = Shapes.Star5;" );
		E( d, PicassoFxDoc.KindProperty, c, ".PatternAngle", "light.PatternAngle = 40;",
			"How wide a light's pattern spreads: the cone's half angle in degrees (5 to 80; 30 unless set). Wider throws a bigger pattern from the same height.",
			"var lamp = Light();\nlamp.Pattern = Shapes.Circle;\nlamp.PatternAngle = 45;" );
		E( d, PicassoFxDoc.KindProperty, c, ".PatternAim", "light.PatternAim = new Vector3( 1, 0, 0 );",
			"Which way a light throws its pattern, in the world (straight down unless set): down onto the floor, or sideways onto a wall.",
			"var lamp = Light();\nlamp.Pattern = Shapes.Heart;\n\nvoid OnUpdate( float dt )\n{\n\tlamp.PatternAim = Player.LookDirection;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".PatternSpin", "light.PatternSpin = 30;",
			"Degrees a second a light's pattern turns round the way it is thrown (-360 to 360), on the clock every player shares.",
			"var lamp = Light();\nlamp.Pattern = Shapes.Snowflake;\nlamp.PatternSpin = 45;" );
	}

	static void SkinColours( PicassoFxDocs d )
	{
		var c = "Weapons and hits";
		E( d, PicassoFxDoc.KindMethod, c, ".SkinPalette", "Weapon.SkinPalette( i )",
			"Colour i of the skin on the weapon you hold (counting from 0, going round past the last): its colours and its parts' colours in order, then their finishes' tints and the colours their motions go through, each once (8 at most). White when the weapon has no skin. Other players see your weapon's colours as they see its skin.",
			"void OnShoot( Shot shot )\n{\n\tTracer( shot.From, shot.To, Weapon.SkinPalette( 0 ), 1.5 );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".SkinPaletteCount", "Weapon.SkinPaletteCount",
			"How many colours the skin on the weapon you hold has (0 to 8).",
			"var glow = Sprite();\nglow.Joint = Joint.Muzzle;\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = Weapon.SkinPaletteCount == 0;\n\tglow.Color = Weapon.SkinPalette( 1 );\n}" );
	}
}
