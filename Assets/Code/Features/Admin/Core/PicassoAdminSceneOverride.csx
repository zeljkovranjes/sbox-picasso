/// <summary>One player's own world editor limits (<see cref="PicassoAdminSceneCaps"/>, Unset kinds follow the server's). Plain data.</summary>
public sealed class PicassoAdminSceneOverride
{
	/// <summary>Their Steam id, as text.</summary>
	public string Player { get; set; } = "";
	public string PlayerName { get; set; } = "";
	public PicassoAdminSceneCaps Caps { get; set; } = PicassoAdminSceneCaps.Blank();
}
