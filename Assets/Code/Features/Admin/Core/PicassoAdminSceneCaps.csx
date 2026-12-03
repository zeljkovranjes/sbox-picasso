/// <summary>
/// How much one player may put in a scene with the world editor, per kind: props, NPCs, lights, paint strokes and
/// stickers. <see cref="Unlimited"/> (-1) lifts a kind's limit; in a player's override <see cref="Unset"/> (-2) means
/// "the server's limit". The host keeps one set for everyone (<see cref="PicassoServerRules.SceneCaps"/>) and
/// overrides per player (<see cref="PicassoAdminSceneOverride"/>). Plain data and its words.
/// </summary>
public sealed class PicassoAdminSceneCaps
{
	public const string PropsKind = "props";
	public const string NpcsKind = "npcs";
	public const string LightsKind = "lights";
	public const string PaintKind = "paint";
	public const string StickersKind = "stickers";

	public const int Unlimited = -1;
	public const int Unset = -2;
	/// <summary>The highest number a limit takes (past it, Unlimited).</summary>
	public const int Most = 1000;

	public int Props { get; set; } = 60;
	public int Npcs { get; set; } = 8;
	public int Lights { get; set; } = 12;
	public int Paint { get; set; } = 40;
	public int Stickers { get; set; } = 30;

	/// <summary>The kinds, in the order the Server window lists them.</summary>
	public static List<string> Kinds() => new List<string> { PropsKind, NpcsKind, LightsKind, PaintKind, StickersKind };

	/// <summary>Every kind <see cref="Unset"/>: a player override that changes nothing yet.</summary>
	public static PicassoAdminSceneCaps Blank()
	{
		var caps = new PicassoAdminSceneCaps();
		caps.Props = Unset;
		caps.Npcs = Unset;
		caps.Lights = Unset;
		caps.Paint = Unset;
		caps.Stickers = Unset;
		return caps;
	}

	/// <summary>The limit of <paramref name="kind"/>; <see cref="Unset"/> for an unknown kind.</summary>
	public int Get( string kind )
	{
		switch ( kind )
		{
			case "props": return Props;
			case "npcs": return Npcs;
			case "lights": return Lights;
			case "paint": return Paint;
			case "stickers": return Stickers;
		}
		return Unset;
	}

	/// <summary>
	/// Sets <paramref name="kind"/>'s limit to <paramref name="value"/> (held to 0..<see cref="Most"/>, or
	/// <see cref="Unlimited"/>, or <see cref="Unset"/> when <paramref name="unsetAllowed"/>); false for an unknown kind or
	/// no change.
	/// </summary>
	public bool Set( string kind, int value, bool unsetAllowed )
	{
		var held = Hold( value, unsetAllowed );
		if ( Get( kind ) == held ) return false;
		switch ( kind )
		{
			case "props": Props = held; return true;
			case "npcs": Npcs = held; return true;
			case "lights": Lights = held; return true;
			case "paint": Paint = held; return true;
			case "stickers": Stickers = held; return true;
		}
		return false;
	}

	/// <summary>Whether every kind is <see cref="Unset"/> (an override with nothing left in it).</summary>
	public bool IsBlank()
	{
		foreach ( var kind in Kinds() )
			if ( Get( kind ) != Unset ) return false;
		return true;
	}

	/// <summary>Keeps every limit in bounds (read from disk or the network: anyone can send anything).</summary>
	public void Tidy( bool unsetAllowed )
	{
		Props = Hold( Props, unsetAllowed );
		Npcs = Hold( Npcs, unsetAllowed );
		Lights = Hold( Lights, unsetAllowed );
		Paint = Hold( Paint, unsetAllowed );
		Stickers = Hold( Stickers, unsetAllowed );
	}

	static int Hold( int value, bool unsetAllowed )
	{
		if ( value == Unlimited ) return Unlimited;
		if ( value <= Unset ) return unsetAllowed ? Unset : 0;
		return Math.Clamp( value, 0, Most );
	}

	/// <summary>The kind's name in the Server window ("Props", "NPCs" …).</summary>
	public static string Title( string kind )
	{
		switch ( kind )
		{
			case "props": return "Props";
			case "npcs": return "NPCs";
			case "lights": return "Lights";
			case "paint": return "Paint strokes";
			case "stickers": return "Stickers";
		}
		return kind ?? "";
	}

	/// <summary>A limit in words: "Unlimited", "Server's", or the number.</summary>
	public static string Words( int value )
	{
		if ( value == Unlimited ) return "Unlimited";
		if ( value == Unset ) return "Server's";
		return value.ToString();
	}

	/// <summary>The numbers a limit is picked from, smallest first (then Unlimited).</summary>
	public static List<int> Choices() => new List<int> { 0, 4, 8, 12, 20, 30, 40, 60, 100, 200, 500, Most, Unlimited };
}
