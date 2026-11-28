/// <summary>
/// How much of their effects a player shows: layers, lights, and sprites out at once. The host picks a level for
/// everyone (<see cref="Of"/>); each player can lower it for their own screen (<see cref="OfQuality"/>), never raise it.
/// Past it a player's last layers and lights wait and their sprites thin out; nothing is taken from their look.
/// </summary>
public sealed class PicassoAdminBudget
{
	public const string Low = "low";
	public const string Normal = "normal";
	public const string High = "high";
	public const string Custom = "custom";

	// What each level allows
	public const int LowLayers = 6;
	public const int LowLights = 1;
	public const int LowSprites = 150;
	public const int NormalLayers = 16;
	public const int NormalLights = 4;
	public const int NormalSprites = 400;
	public const int HighLayers = 24;
	public const int HighLights = 6;
	public const int HighSprites = 1000;

	/// <summary>The most a custom budget allows.</summary>
	public const int MostLayers = 32;
	public const int MostLights = 8;
	public const int MostSprites = 2000;

	public int Layers { get; set; }
	public int Lights { get; set; }
	public int Sprites { get; set; }

	public PicassoAdminBudget( int layers, int lights, int sprites )
	{
		Layers = Math.Clamp( layers, 0, MostLayers );
		Lights = Math.Clamp( lights, 0, MostLights );
		Sprites = Math.Clamp( sprites, 0, MostSprites );
	}

	/// <summary>What host level <paramref name="level"/> allows; a custom one is the numbers given, within the most.</summary>
	public static PicassoAdminBudget Of( string level, int layers, int lights, int sprites )
	{
		switch ( level )
		{
			case "low": return new PicassoAdminBudget( LowLayers, LowLights, LowSprites );
			case "high": return new PicassoAdminBudget( HighLayers, HighLights, HighSprites );
			case "custom": return new PicassoAdminBudget( layers, lights, sprites );
		}
		return new PicassoAdminBudget( NormalLayers, NormalLights, NormalSprites );
	}

	/// <summary>
	/// How much host level <paramref name="level"/> scales every effect cap (<see cref="PicassoFxCaps.Use"/>): Low ×0.5,
	/// Normal ×1, High ×2, Custom as its sprites against Normal's (<paramref name="sprites"/> / 400), all within
	/// <see cref="PicassoFxCaps.LeastFactor"/>..<see cref="PicassoFxCaps.MostFactor"/>. One number from what the rules
	/// already sync: nothing new travels.
	/// </summary>
	public static float FactorOf( string level, int sprites )
	{
		switch ( level )
		{
			case "low": return 0.5f;
			case "high": return 2f;
			case "custom": return Math.Clamp( sprites / (float)NormalSprites, PicassoFxCaps.LeastFactor, PicassoFxCaps.MostFactor );
		}
		return 1f;
	}

	/// <summary>
	/// The most a player who picked <paramref name="quality"/> (<see cref="PicassoAdminView"/>) sees of anyone's
	/// effects: High is as much as the host allows.
	/// </summary>
	public static PicassoAdminBudget OfQuality( string quality )
	{
		switch ( quality )
		{
			case "off": return new PicassoAdminBudget( 0, 0, 0 );
			case "low": return new PicassoAdminBudget( LowLayers, LowLights, LowSprites );
			case "normal": return new PicassoAdminBudget( NormalLayers, NormalLights, NormalSprites );
		}
		return new PicassoAdminBudget( MostLayers, MostLights, MostSprites );
	}

	/// <summary>The smaller of this and <paramref name="other"/>, number by number.</summary>
	public PicassoAdminBudget Min( PicassoAdminBudget other )
	{
		return new PicassoAdminBudget( Math.Min( Layers, other.Layers ), Math.Min( Lights, other.Lights ), Math.Min( Sprites, other.Sprites ) );
	}

	/// <summary>"16 layers, 4 lights, 400 sprites".</summary>
	public string Words() => Layers + " layers, " + Lights + " lights, " + Sprites + " sprites";
}
