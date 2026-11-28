/// <summary>
/// The admin's link to the model selector (<see cref="PicassoModelsSystem"/>): installs on
/// <see cref="PicassoServerRulesSystem"/> the model picker the host's dialogs browse with (the selector's window in
/// picker mode), how a player's current model is described (their Body section, or what you wear), and the mounted
/// games the Models tab lists with their logos. The Server window also asks it for models' pictures
/// (<see cref="ThumbOf"/>, <see cref="RuleThumb"/>: the same pictures the Models cards show) and for suggestions as
/// the host types (<see cref="Suggest"/>: models, packages, games, organisations and tags this machine knows). Kept
/// apart from the rules system on purpose: a script that names a broken type fails to load, so the rules every feature
/// asks never name the Models feature's types. Installs once a second (a reload makes a new rules system); reads the
/// games again every 30 s on the host.
/// </summary>
public sealed class PicassoAdminModelsLink : GameObjectSystem
{
	const float InstallSeconds = 1f;
	const float GamesSeconds = 30f;
	const int MostSuggested = 8;
	// Workshop thumbnails asked of sbox.game at most, per session
	const int MostThumbs = 400;

	float _installedAt = -100f;
	float _gamesAt = -100f;
	PicassoModelsCatalog _catalog;
	// sbox.game package ident -> its thumbnail ("" while asked or when it has none); made on first use
	Dictionary<string, string> _thumbs;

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

	// ------------------------------------------------------------------ pictures

	/// <summary>
	/// The picture the Models cards show for a model (<see cref="PicassoAdminModelPick"/>'s source, ident and path):
	/// an sbox.game package's thumbnail (asked of sbox.game once when no card has it), a game's or the game's own model
	/// rendered by the engine (<c>thumb:</c>); "" for none (their own character).
	/// </summary>
	public string ThumbOf( string source, string ident, string model )
	{
		if ( source == PicassoModelChoice.Workshop ) return WorkshopThumb( ident );
		if ( source != PicassoModelChoice.Mount && source != PicassoModelChoice.Local ) return "";
		var path = model ?? "";
		if ( path == "" ) return "";
		var lower = path.ToLowerInvariant();
		foreach ( var entry in Known() )
			if ( (entry.Model ?? "").ToLowerInvariant() == lower && (entry.Thumb ?? "") != "" ) return entry.Thumb;
		return "thumb:" + path;
	}

	/// <summary>The picture of what a model rule (<see cref="PicassoAdminModelRule"/>) names: a package's thumbnail, a model's, a game's logo; "" for organisations and tags.</summary>
	public string RuleThumb( string kind, string key )
	{
		if ( kind == PicassoAdminModelRule.Workshop ) return WorkshopThumb( key );
		if ( kind == PicassoAdminModelRule.Model ) return ThumbOf( key.StartsWith( "mount://" ) ? PicassoModelChoice.Mount : PicassoModelChoice.Local, "", key );
		if ( kind == PicassoAdminModelRule.Game ) return GameLogo( key );
		return "";
	}

	string GameLogo( string ident )
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return "";
		foreach ( var game in rules.Games )
			if ( game is not null && game.Ident == ident ) return game.Logo ?? "";
		return "";
	}

	string WorkshopThumb( string ident )
	{
		var key = (ident ?? "").Trim().ToLowerInvariant();
		if ( key == "" ) return "";
		foreach ( var entry in Known() )
			if ( entry.Source == PicassoModelChoice.Workshop && (entry.Ident ?? "").ToLowerInvariant() == key && (entry.Thumb ?? "") != "" ) return entry.Thumb;
		var thumbs = Thumbs();
		if ( thumbs.ContainsKey( key ) ) return thumbs[key];
		if ( thumbs.Count >= MostThumbs || !PicassoAdminModelRule.IsPackage( key ) ) return "";
		thumbs[key] = "";
		var task = AskThumb( key );
		return "";
	}

	Dictionary<string, string> Thumbs()
	{
		if ( _thumbs is null ) _thumbs = new Dictionary<string, string>();
		return _thumbs;
	}

	// Script tasks give no results: the answer goes in the thumbnails kept, shown the next time a list is built
	async Task AskThumb( string ident )
	{
		var package = await Package.FetchAsync( ident, false );
		Thumbs()[ident] = package is not null ? package.Thumb ?? "" : "";
	}

	// Every model the selector knows on this machine: recent and favourites first, then its sources' loaded entries
	List<PicassoModelEntry> Known()
	{
		var known = new List<PicassoModelEntry>();
		var models = Scene.GetSystem<PicassoModelsSystem>();
		if ( models is null ) return known;
		var picks = models.Picks;
		if ( picks is not null )
		{
			foreach ( var entry in picks.Recent ) if ( entry is not null ) known.Add( entry );
			foreach ( var entry in picks.Favourites ) if ( entry is not null ) known.Add( entry );
		}
		var catalog = models.Catalog;
		if ( catalog is null ) return known;
		foreach ( var source in catalog.Sources )
		{
			if ( source is null ) continue;
			foreach ( var entry in source.Entries ) if ( entry is not null ) known.Add( entry );
		}
		return known;
	}

	// ------------------------------------------------------------------ suggestions

	/// <summary>The model the selector knows by <paramref name="key"/> (a suggestion of kind "any"), as the admin keeps it; null when unknown.</summary>
	public PicassoAdminModelPick PickByKey( string key )
	{
		foreach ( var entry in Known() )
			if ( entry.Key == key ) return PickOf( entry );
		return null;
	}

	/// <summary>
	/// What the host may mean by <paramref name="text"/> ("" for the first few), with pictures:
	/// <see cref="PicassoAdminModelRule.Game"/> games, <see cref="PicassoAdminModelRule.Workshop"/> sbox.game packages,
	/// <see cref="PicassoAdminModelRule.Model"/> games' and the game's own models, <see cref="PicassoAdminModelRule.Org"/>
	/// organisations, <see cref="PicassoAdminModelRule.Tag"/> tags, "any" any model (its key is the selector's, see
	/// <see cref="PickByKey"/>). Keys are what the rules keep. Text typed as a valid key comes last, as typed.
	/// </summary>
	public List<PicassoSuggestion> Suggest( string kind, string text )
	{
		var found = new List<PicassoSuggestion>();
		var typed = (text ?? "").Trim();
		var lower = typed.ToLowerInvariant();
		if ( kind == PicassoAdminModelRule.Game ) SuggestGames( found, lower );
		else if ( kind == PicassoAdminModelRule.Org || kind == PicassoAdminModelRule.Tag ) SuggestWords( found, kind, lower );
		else SuggestModels( found, kind, lower );

		var valid = kind == "any" ? PicassoAdminModelPick.Typed( typed ) is not null : PicassoAdminModelRule.Normal( kind, typed ) != "";
		var offered = false;
		foreach ( var item in found )
			if ( item.Key.ToLowerInvariant() == lower ) offered = true;
		if ( valid && !offered )
		{
			var own = new PicassoSuggestion();
			own.Key = kind == "any" ? typed : lower;
			own.Kind = "typed";
			own.Name = typed;
			own.Sub = "As typed";
			own.Icon = "add";
			own.Picture = kind == "any" ? "" : RuleThumb( kind, lower );
			found.Add( own );
		}
		return found;
	}

	void SuggestGames( List<PicassoSuggestion> found, string lower )
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return;
		foreach ( var game in rules.Games )
		{
			if ( found.Count >= MostSuggested ) return;
			if ( game is null || !PicassoAdminModelRule.IsWord( game.Ident ) ) continue;
			var title = (game.Title ?? "") != "" ? game.Title : game.Ident;
			if ( lower != "" && (title + " " + game.Ident).ToLowerInvariant().IndexOf( lower ) < 0 ) continue;
			var item = new PicassoSuggestion();
			item.Key = game.Ident;
			item.Kind = PicassoAdminModelRule.Game;
			item.Name = title;
			item.Sub = "Every model of this game";
			item.Picture = game.Logo ?? "";
			item.Icon = "mounts";
			found.Add( item );
		}
	}

	// Organisations and tags of the sbox.game models this machine has seen
	void SuggestWords( List<PicassoSuggestion> found, string kind, string lower )
	{
		var seen = new List<string>();
		foreach ( var entry in Known() )
		{
			if ( found.Count >= MostSuggested ) return;
			if ( entry.Source != PicassoModelChoice.Workshop ) continue;
			var words = new List<string>();
			if ( kind == PicassoAdminModelRule.Org ) words.Add( PicassoAdminModelRule.OrgOf( (entry.Ident ?? "").ToLowerInvariant() ) );
			else foreach ( var tag in (entry.Tags ?? "").Split( ',' ) ) words.Add( tag.Trim().ToLowerInvariant() );
			foreach ( var word in words )
			{
				if ( found.Count >= MostSuggested ) return;
				if ( !PicassoAdminModelRule.IsWord( word ) || seen.Contains( word ) ) continue;
				if ( lower != "" && word.IndexOf( lower ) < 0 ) continue;
				seen.Add( word );
				var item = new PicassoSuggestion();
				item.Key = word;
				item.Kind = kind;
				item.Name = word;
				item.Sub = kind == PicassoAdminModelRule.Org ? "Everything this organisation publishes" : "Every sbox.game model with this tag";
				item.Picture = kind == PicassoAdminModelRule.Org ? (entry.Thumb ?? "") : "";
				item.Icon = kind == PicassoAdminModelRule.Org ? "model-workshop" : "filter";
				found.Add( item );
			}
		}
	}

	void SuggestModels( List<PicassoSuggestion> found, string kind, string lower )
	{
		var keys = new List<string>();
		foreach ( var entry in Known() )
		{
			if ( found.Count >= MostSuggested ) return;
			var source = entry.Source ?? "";
			var workshop = source == PicassoModelChoice.Workshop;
			var path = source == PicassoModelChoice.Mount || source == PicassoModelChoice.Local;
			if ( !workshop && !path ) continue;
			if ( kind == PicassoAdminModelRule.Workshop && !workshop ) continue;
			if ( kind == PicassoAdminModelRule.Model && !path ) continue;
			var key = kind == PicassoAdminModelRule.Workshop ? (entry.Ident ?? "").ToLowerInvariant()
				: kind == PicassoAdminModelRule.Model ? (entry.Model ?? "").ToLowerInvariant()
				: entry.Key;
			if ( key == "" || keys.Contains( key ) ) continue;
			if ( kind != "any" && PicassoAdminModelRule.Normal( kind, key ) == "" ) continue;
			var title = (entry.Title ?? "") != "" ? entry.Title : PicassoModelEntry.TitleOf( entry.Model ?? "" );
			if ( lower != "" && (title + " " + entry.Ident + " " + entry.Model + " " + entry.Author).ToLowerInvariant().IndexOf( lower ) < 0 ) continue;
			keys.Add( key );
			var item = new PicassoSuggestion();
			item.Key = key;
			item.Kind = source;
			item.Name = title;
			item.Sub = workshop ? "sbox.game, " + entry.Ident : (entry.Author ?? "") != "" ? entry.Author : PicassoAdminModelRule.GameOf( (entry.Model ?? "").ToLowerInvariant() );
			item.Picture = entry.Thumb ?? "";
			item.Icon = workshop ? "model-workshop" : "model-mount";
			found.Add( item );
		}
	}
}
