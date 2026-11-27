/// <summary>
/// What a screen of the admin page may ask of the page: the scene and its rules, a right-click menu at the mouse, and
/// going to another screen or to one player's controls. A plain go-between, so screens never name the page's type
/// (Breen can't load a script class whose base names a type that names it back).
/// </summary>
public sealed class PicassoAdminNavigator
{
	public PicassoAdminNavigator( Scene scene )
	{
		GameScene = scene;
	}

	/// <summary>The game scene the page works on.</summary>
	public Scene GameScene { get; private set; }

	/// <summary>The server rules (and what you see).</summary>
	public PicassoServerRulesSystem Rules => GameScene.GetSystem<PicassoServerRulesSystem>();

	/// <summary>The page's: shows a screen by name ("home", "players", … , "player" for <see cref="Player"/>).</summary>
	public System.Action<string> Opener { get; set; }

	/// <summary>The page's: a fresh right-click menu at the mouse.</summary>
	public System.Func<PicassoContextMenu> MenuMaker { get; set; }

	/// <summary>The player <see cref="OpenPlayer"/> last asked for (Steam id) and their name.</summary>
	public string Player { get; private set; } = "";
	public string PlayerName { get; private set; } = "";

	public void Open( string tab )
	{
		var open = Opener;
		if ( open is not null ) open( tab );
	}

	/// <summary>Opens one player's controls (Steam id <paramref name="player"/>).</summary>
	public void OpenPlayer( string player, string name )
	{
		Player = player ?? "";
		PlayerName = name ?? "";
		Open( "player" );
	}

	/// <summary>A fresh right-click menu at the mouse; add its actions.</summary>
	public PicassoContextMenu NewMenu()
	{
		var make = MenuMaker;
		return make();
	}
}
