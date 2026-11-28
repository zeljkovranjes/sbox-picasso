/// <summary>
/// The admin's link to the model selector (<see cref="PicassoModelsSystem"/>): installs on
/// <see cref="PicassoServerRulesSystem"/> the model picker the host's dialogs browse with (the selector's window in
/// picker mode), how a player's current model is described (their Body section, or what you wear), and the mounted
/// games the Models tab lists with their logos. Kept apart from the rules system on purpose: a script that names a
/// broken type fails to load, so the rules every feature asks never name the Models feature's types. Installs once a
/// second (a reload makes a new rules system); reads the games again every 30 s on the host.
/// </summary>
public sealed class PicassoAdminModelsLink : GameObjectSystem
{
	const float InstallSeconds = 1f;
	const float GamesSeconds = 30f;

	float _installedAt = -100f;
	float _gamesAt = -100f;
	PicassoModelsCatalog _catalog;

	public PicassoAdminModelsLink( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 4, Update, "PicassoAdminModelsLink" );
	}

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		var now = RealTime.Now;
		if ( now - _installedAt < InstallSeconds ) return;
		_installedAt = now;

		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return;
		if ( rules.ModelPicker is null )
		{
			System.Action<PicassoAdminModelAsk> pick = Pick;
			rules.ModelPicker = pick;
		}
		if ( rules.ModelOf is null )
		{
			System.Func<Connection, PicassoAdminModelPick> of = ModelOf;
			rules.ModelOf = of;
		}
		if ( rules.IsHost && now - _gamesAt >= GamesSeconds )
		{
			_gamesAt = now;
			Games( rules );
		}
	}

	// The selector's window in picker mode; its pick handed on in the admin's words
	void Pick( PicassoAdminModelAsk ask )
	{
		var models = Scene.GetSystem<PicassoModelsSystem>();
		if ( models is null || ask is null || ask.Picked is null ) return;
		var picked = ask.Picked;
		System.Action<PicassoModelEntry> chosen = entry =>
		{
			if ( entry is not null ) picked( PickOf( entry ) );
		};
		models.Pick( ask.Title, chosen );
	}

	static PicassoAdminModelPick PickOf( PicassoModelEntry entry )
	{
		var pick = new PicassoAdminModelPick();
		pick.Source = entry.Source ?? "";
		pick.Ident = entry.Ident ?? "";
		pick.Model = entry.Model ?? "";
		pick.Kind = entry.Kind ?? "";
		pick.Title = entry.Title ?? "";
		pick.Tags = entry.Tags ?? "";
		pick.Thumb = entry.Thumb ?? "";
		return pick;
	}

	static PicassoAdminModelPick PickOf( PicassoModelChoice choice )
	{
		if ( choice is null ) return null;
		var pick = new PicassoAdminModelPick();
		pick.Source = choice.Source ?? "";
		pick.Ident = choice.Ident ?? "";
		pick.Model = choice.Model ?? "";
		pick.Kind = choice.Kind ?? "";
		pick.Title = choice.IsOriginal ? "Their own character" : choice.Title ?? "";
		return pick;
	}

	// What a player's body shows: yours as the selector knows it, others' from their Body section
	PicassoAdminModelPick ModelOf( Connection connection )
	{
		if ( connection is null ) return null;
		var models = Scene.GetSystem<PicassoModelsSystem>();
		if ( models is null ) return null;
		if ( Connection.Local is not null && connection.Id == Connection.Local.Id ) return PickOf( models.Worn );
		var net = PicassoAdminPlayerLook.NetOf( Scene, connection.Id.ToString() );
		var section = net is null ? null : PicassoModelsSystem.ReadBody( net.Body );
		return section is null ? null : PickOf( section.Choice );
	}

	// The games this machine can mount, with their logos
	void Games( PicassoServerRulesSystem rules )
	{
		if ( _catalog is null ) _catalog = new PicassoModelsCatalog();
		_catalog.FindGames();
		var games = new List<PicassoAdminGame>();
		foreach ( var source in _catalog.Games )
		{
			if ( source is null || !PicassoAdminModelRule.IsWord( source.Game ) ) continue;
			var game = new PicassoAdminGame();
			game.Ident = source.Game;
			game.Title = source.Title ?? "";
			game.Logo = source.Picture ?? "";
			games.Add( game );
		}
		rules.Games = games;
	}
}
