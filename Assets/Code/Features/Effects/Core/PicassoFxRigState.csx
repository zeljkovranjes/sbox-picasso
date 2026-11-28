/// <summary>
/// What the wearer's tools and seat are doing, as scripts read it: the physgun (<c>Weapon.Grabbing</c>,
/// <c>Weapon.BeamEnd</c>, <c>Weapon.GrabbedSize</c>: a bounds radius, never what was grabbed), the toolgun's tool
/// (<c>Weapon.ToolMode</c>), the seat (<c>Player.Seated</c>, <c>Player.InVehicle</c>) and the team
/// (<c>Player.HasTeam</c>, <c>Player.TeamColor</c>). Whoever runs the effect fills it each frame from what that machine
/// already has of the wearer (another player's proxy shows their beam, their seat and their tool), and
/// <see cref="Grab"/> finds the moments <c>OnGrab</c> and <c>OnDrop</c> run. Read only to scripts. Engine-free.
/// </summary>
public sealed class PicassoFxRigState
{
	/// <summary>Whether the physgun holds something now, where its beam ends (the muzzle when it holds nothing), and the held thing's bounds radius (inches; 0 when none).</summary>
	public bool Grabbing { get; private set; }
	public Vector3 BeamEnd { get; private set; }
	public float GrabbedSize { get; private set; }

	/// <summary>Whether this frame it took hold of something, or let go.</summary>
	public bool Grabbed { get; private set; }
	public bool Dropped { get; private set; }

	/// <summary>The toolgun's tool ("balloon", "weld", ...; see <see cref="ToolName"/>), "" without a toolgun or when not known.</summary>
	public string ToolMode { get; set; } = "";

	/// <summary>Whether the wearer sits in a seat, and whether that seat is part of a vehicle.</summary>
	public bool Seated { get; set; }
	public bool InVehicle { get; set; }

	/// <summary>Whether the game mode put the wearer in a team, and its colour (Sandbox has no teams: false, and the outfit's first colour).</summary>
	public bool HasTeam { get; set; }
	public Color TeamColor { get; set; } = new Color( 1f, 1f, 1f, 1f );

	/// <summary>
	/// This frame's physgun: <paramref name="grabbing"/> something whose bounds radius is <paramref name="size"/>, its
	/// beam ending at <paramref name="end"/>. Finds whether it took hold or let go since last frame.
	/// </summary>
	public void Grab( bool grabbing, Vector3 end, float size )
	{
		Grabbed = grabbing && !Grabbing;
		Dropped = !grabbing && Grabbing;
		Grabbing = grabbing;
		BeamEnd = PicassoFxCaps.Finite( end ) ? end : Vector3.Zero;
		GrabbedSize = grabbing && float.IsFinite( size ) ? Math.Clamp( size, 0f, PicassoFxCaps.GrabbedMostSize ) : 0f;
	}

	/// <summary>
	/// A tool's script name from its class name: lower case, letters and digits only, without a closing "ToolMode" or
	/// "Tool" (<c>BalloonTool</c> is "balloon", <c>NoCollideTool</c> "nocollide"), at most
	/// <see cref="PicassoFxCaps.ToolNameMostLength"/> characters. The same in every language.
	/// </summary>
	public static string ToolName( string className )
	{
		if ( string.IsNullOrEmpty( className ) ) return "";
		var name = "";
		for ( int i = 0; i < className.Length; i++ )
		{
			var c = className[i];
			if ( char.IsLetterOrDigit( c ) && c < 128 ) name += char.ToLowerInvariant( c );
		}
		if ( name.EndsWith( "toolmode" ) && name.Length > 8 ) name = name.Substring( 0, name.Length - 8 );
		else if ( name.EndsWith( "tool" ) && name.Length > 4 ) name = name.Substring( 0, name.Length - 4 );
		return name.Length > PicassoFxCaps.ToolNameMostLength ? name.Substring( 0, PicassoFxCaps.ToolNameMostLength ) : name;
	}

	/// <summary>The toolgun's tools as <see cref="ToolName"/> gives them (Sandbox's, for completion inside quotes).</summary>
	public static List<string> ToolNames() => new List<string>
	{
		"balloon", "ballsocket", "button", "camera", "colour", "decal", "duplicator", "elastic", "emitter", "gravity",
		"hoverball", "hydraulic", "keepupright", "light", "mass", "material", "motor", "muscle", "nocollide", "remover",
		"resizer", "rope", "slider", "spawner", "speaker", "stacker", "text", "thruster", "trail", "unbreakable",
		"weld", "wheel", "winch", "wire",
	};
}
