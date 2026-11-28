/// <summary>
/// A second pass an effect asks over its wearer's own body (<c>Body.Overlay = Shader.Rim;</c> or <c>"hologram"</c>,
/// <c>Body.OverlayColor</c>, <c>Body.OverlayAmount</c>, <c>Body.OverlayCosmetics</c>): one look from a fixed list, drawn
/// on top of the normal look by a bone-merged copy (never replacing paint or skin), its amount eased (no flashing:
/// a full swing takes at least <see cref="LeastSwing"/> seconds, so it pulses three times a second at most). Whoever
/// runs the effect draws it and takes it away when the effect stops. Engine-free.
/// </summary>
public sealed class PicassoFxOverlay
{
	public const int Off = -1;
	public const int Rim = 0;
	public const int Hologram = 1;
	public const int Dissolve = 2;
	public const int Glitter = 3;
	public const int Frozen = 4;
	public const int Fire = 5;

	/// <summary>The ease's time constant and the shortest full swing (0 to 1), seconds.</summary>
	public const float EaseSeconds = 0.1f;
	public const float LeastSwing = 1f / 6f;
	/// <summary>How bright the looks glow (the shader holds it to 4), and how far outside the body the pass sits (inches, at most 0.5).</summary>
	public const float Glow = 1.5f;
	public const float Inflate = 0.15f;
	public const float MostInflate = 0.5f;

	/// <summary>The looks by name, in value order (texts a script may give: "rim", "hologram", ...).</summary>
	public static List<string> Names() => new List<string> { "rim", "hologram", "dissolve", "glitter", "frozen", "fire" };

	public int Look { get; private set; } = Off;
	public Color Colour { get; private set; } = new Color( 0.4f, 0.9f, 1f, 1f );
	/// <summary>The amount the script asks (0..1) and the amount shown, eased towards it.</summary>
	public float Amount { get; private set; } = 1f;
	public float Shown { get; private set; }
	/// <summary>Whether the wearer's cosmetics get the pass too.</summary>
	public bool Cosmetics { get; set; } = true;

	/// <summary>Whether it should draw this frame.</summary>
	public bool Drawn => Look != Off && Shown > 0.001f;

	/// <summary>The look of a stock shader choice (<see cref="PicassoFxShaders"/>: Rim, Dissolve, Glitter, Fire), Off (-1) for one with no overlay look.</summary>
	public static int LookOfShader( int shader ) => Names().IndexOf( PicassoFxShaders.Name( shader ).ToLowerInvariant() );

	/// <summary>The look named <paramref name="name"/> (any case; "" or "none" is off); -2 for a name it doesn't know.</summary>
	public static int LookNamed( string name )
	{
		var word = (name ?? "").Trim().ToLowerInvariant();
		if ( word == "" || word == "none" || word == "off" || word == "default" ) return Off;
		var at = Names().IndexOf( word );
		return at >= 0 ? at : -2;
	}

	public void SetLook( int look ) => Look = look >= Rim && look <= Fire ? look : Off;

	/// <summary>A non-finite part turns the overlay off.</summary>
	public void SetColour( Color c )
	{
		if ( !float.IsFinite( c.r ) || !float.IsFinite( c.g ) || !float.IsFinite( c.b ) )
		{
			Look = Off;
			return;
		}
		Colour = new Color( Math.Clamp( c.r, 0f, 1f ), Math.Clamp( c.g, 0f, 1f ), Math.Clamp( c.b, 0f, 1f ), 1f );
	}

	/// <summary>Held to 0..1; a non-finite amount turns the overlay off.</summary>
	public void SetAmount( float amount )
	{
		if ( !float.IsFinite( amount ) )
		{
			Look = Off;
			return;
		}
		Amount = Math.Clamp( amount, 0f, 1f );
	}

	/// <summary>Eases the shown amount towards the asked one (or to nothing while off) over <paramref name="dt"/> seconds.</summary>
	public void Step( float dt )
	{
		if ( !(dt > 0f) ) return;
		var target = Look == Off ? 0f : Amount;
		var change = (target - Shown) * (1f - MathF.Exp( -dt / EaseSeconds ));
		var most = dt / LeastSwing;
		Shown = Math.Clamp( Shown + Math.Clamp( change, -most, most ), 0f, 1f );
	}
}
