/// <summary>
/// What a screen of the Server window may ask of the window: the scene and its rules, a right-click menu at the mouse,
/// going to another tab or to one player's controls, and models' pictures and suggestions (through
/// <see cref="PicassoAdminModelsLink"/>, "" and nothing while the Models feature isn't here). A plain go-between, so
/// screens never name the window's type (Breen can't load a script class whose base names a type that names it back).
/// </summary>
public sealed class PicassoAdminNavigator
{
	public PicassoAdminNavigator( Scene scene )
	{
		GameScene = scene;
	}

	/// <summary>The game scene the window works on.</summary>
	public Scene GameScene { get; private set; }

	/// <summary>The server rules (and what you see).</summary>
	public PicassoServerRulesSystem Rules => GameScene.GetSystem<PicassoServerRulesSystem>();

	/// <summary>The link to the model selector (pictures, suggestions), or null.</summary>
	public PicassoAdminModelsLink Models => GameScene.GetSystem<PicassoAdminModelsLink>();

	/// <summary>The window's: shows a tab by name ("home", "players", …).</summary>
	public System.Action<string> Opener { get; set; }

	/// <summary>The window's: a fresh right-click menu at the mouse.</summary>
	public System.Func<PicassoContextMenu> MenuMaker { get; set; }

	/// <summary>The window's footer: a screen puts its primary action here (bottom right, primary last); emptied when the tab changes.</summary>
	public Sandbox.UI.Panel Footer { get; set; }

	/// <summary>The player picked in Players (Steam id, "" for none) and their name.</summary>
	public string Player { get; private set; } = "";
	public string PlayerName { get; private set; } = "";

	public void Open( string tab )
	{
		var open = Opener;
		if ( open is not null ) open( tab );
	}

	/// <summary>Opens Players on one player's controls (Steam id <paramref name="player"/>).</summary>
	public void OpenPlayer( string player, string name )
	{
		Pick( player, name );
		Open( "players" );
	}

	/// <summary>Picks the player Players shows the controls of ("" for none), without opening anything.</summary>
	public void Pick( string player, string name )
	{
		Player = player ?? "";
		PlayerName = name ?? "";
	}

	/// <summary>A fresh right-click menu at the mouse; add its actions.</summary>
	public PicassoContextMenu NewMenu()
	{
		var make = MenuMaker;
		return make();
	}

	/// <summary>The picture the Models cards show for <paramref name="pick"/>; "" for none.</summary>
	public string ThumbOf( PicassoAdminModelPick pick )
	{
		var link = Models;
		if ( link is null || pick is null ) return "";
		if ( (pick.Thumb ?? "") != "" ) return pick.Thumb;
		return link.ThumbOf( pick.Source ?? "", pick.Ident ?? "", pick.Model ?? "" );
	}

	/// <summary>The picture of what a model rule names (a package, a model, a game); "" for none.</summary>
	public string RuleThumb( string kind, string key )
	{
		var link = Models;
		return link is null ? "" : link.RuleThumb( kind ?? "", key ?? "" );
	}

	/// <summary>Models, packages, games, organisations or tags for what the host typed (see <see cref="PicassoAdminModelsLink.Suggest"/>).</summary>
	public List<PicassoSuggestion> SuggestModels( string kind, string text )
	{
		var link = Models;
		return link is null ? new List<PicassoSuggestion>() : link.Suggest( kind, text );
	}

	/// <summary>The players here but you whose name has <paramref name="text"/> ("" for all), with their avatars.</summary>
	public List<PicassoSuggestion> SuggestPlayers( string text )
	{
		var found = new List<PicassoSuggestion>();
		var lower = (text ?? "").Trim().ToLowerInvariant();
		foreach ( var connection in Connection.All )
		{
			if ( connection is null || connection.IsHost ) continue;
			var name = connection.DisplayName ?? "";
			if ( lower != "" && name.ToLowerInvariant().IndexOf( lower ) < 0 ) continue;
			var item = new PicassoSuggestion();
			item.Key = PicassoServerRulesSystem.SteamOf( connection );
			item.Kind = "player";
			item.Name = name;
			item.Sub = item.Key;
			item.Picture = "avatar:" + item.Key;
			item.Round = true;
			found.Add( item );
		}
		return found;
	}
}
