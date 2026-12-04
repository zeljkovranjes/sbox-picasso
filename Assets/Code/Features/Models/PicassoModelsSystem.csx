/// <summary>
/// The player model selector: which model your body shows and everyone else's. You pick a model (sbox.game workshop,
/// a mounted game, recent, favourites) or go back to the original citizen (<see cref="Use"/>, <see cref="Original"/>);
/// it is fetched, mounted and read in the background (<see cref="PicassoModelsRequest"/>, one at a time, size-capped,
/// a newer pick drops the older), then put on your body with a transition (<see cref="PicassoModelsTransition"/>) as a
/// <see cref="PicassoModelsBody"/>. Your pick is kept (picasso/models.json) and put on again after every respawn and
/// next session. Models read are remembered (picasso/models-cache.json, <see cref="PicassoModelVerdicts"/>).
/// Other selectors are followed, never fought: the body the shared <see cref="PicassoCharacterWatch"/> sees is the
/// truth (<see cref="External"/>, <see cref="Worn"/>), and a model another selector puts on takes ours off.
/// Network (<see cref="ExportBody"/>, <see cref="ShowRemote"/>): the Body section says what your body shows plus your
/// citizen's look and cosmetics; receivers fetch the model, or show the citizen as you dressed it when they can't
/// (a mount they don't have). Nothing is allocated per frame while nothing changes.
/// </summary>
public sealed class PicassoModelsSystem : GameObjectSystem
{
	const string PicksPath = "picasso/models.json";
	const string CachePath = "picasso/models-cache.json";
	const string LookFile = "look.json";
	const string DresserFile = "dresser.json";
	/// <summary>The largest workshop package fetched to wear (megabytes).</summary>
	public const float MostMegabytes = 300f;
	/// <summary>A workshop load (its download) that takes longer than this is given up (seconds).</summary>
	const float LoadSeconds = 120f;
	/// <summary>
	/// A mounted game's or a local model that takes longer than this is given up (seconds): they load from this machine
	/// in under a second, so a mount that hasn't answered by then never will (2026-11-28: a switch interrupted mid-mount
	/// left the next pick pending for minutes).
	/// </summary>
	const float LocalSeconds = 10f;
	/// <summary>How long the verdict cache waits after a change before it is written (seconds).</summary>
	const float CacheSaveSeconds = 3f;

	PicassoModelPicks _picks;
	PicassoModelVerdicts _verdicts;
	bool _read;
	float _cacheDirtyAt = -1f;

	// The loader: waiting requests, the ones loading (LoadsAtOnce, the selector's recipe), models kept by key
	List<PicassoModelsRequest> _queue = new List<PicassoModelsRequest>();
	List<PicassoModelsRequest> _loading = new List<PicassoModelsRequest>();
	/// <summary>
	/// How many other players' models and window checks load at once (the Player Model Selector checks three at a time).
	/// Your own pick never waits for these: it starts at once, beside them. Of these, one mounted game's model at a time:
	/// a mount loads on the main thread (15 to 300 ms each), so two never land in the same frame.
	/// </summary>
	public const int LoadsAtOnce = 3;
	// Workshop packages downloaded this session (asked again, they cost nothing: no download gate)
	HashSet<string> _downloaded = new HashSet<string>();
	int _ids;
	// Loaded models kept ready: those in use (worn here, yours, turning in the window) plus a few recent of yours
	// (PicassoModelKeep); the rest are let go so the engine can unload them
	Dictionary<string, Model> _kept = new Dictionary<string, Model>();
	Dictionary<string, PicassoModelsReader> _keptReaders = new Dictionary<string, PicassoModelsReader>();
	// Model path → workshop package, for describing a body by its model (workshop models other selectors put on too)
	Dictionary<string, string> _packages = new Dictionary<string, string>();
	// Made on first use (a system kept across a script reload keeps its old fields): which kept models stay, whether
	// that is looked at again this frame (something came, went or changed use), the keys the window shows turning, the
	// keys loaded as bodies this session, the keys found unshowable here this session, and the window's reload of one
	PicassoModelKeep _keep;
	bool _trimDue;
	HashSet<string> _menuKeys;
	HashSet<string> _loadedOnce;
	HashSet<string> _unshowable;
	PicassoModelsRequest _warm;
	string _warmKey = "";

	PicassoModelKeep Keeper
	{
		get
		{
			if ( _keep is null ) _keep = new PicassoModelKeep();
			return _keep;
		}
	}

	HashSet<string> MenuKeys
	{
		get
		{
			if ( _menuKeys is null ) _menuKeys = new HashSet<string>();
			return _menuKeys;
		}
	}

	HashSet<string> LoadedOnce
	{
		get
		{
			if ( _loadedOnce is null ) _loadedOnce = new HashSet<string>();
			return _loadedOnce;
		}
	}

	HashSet<string> Unshowable
	{
		get
		{
			if ( _unshowable is null ) _unshowable = new HashSet<string>();
			return _unshowable;
		}
	}

	// Yours: the pick waiting to go on, the body ours put on, the renderer it is on and that renderer's own model
	PicassoModelsRequest _mine;
	PicassoModelsBody _body;
	SkinnedModelRenderer _renderer;
	Model _rendererModel;
	int _watchVersion = -1;
	string _wornKey = "";

	// The server's rules as last followed: their version, the forced model (overlay: never saved) and whether your pick
	// is off because the server refuses it (it goes back on when allowed again)
	int _rulesVersion = -1;
	PicassoModelChoice _forced;
	bool _refused;
	string _refusalTold = "";

	/// <summary>What every model window keeps: the sources, their entries and scroll (survives closing the window).</summary>
	public PicassoModelsCatalog Catalog { get; private set; } = new PicassoModelsCatalog();

	/// <summary>Whether the server owner set your model (nothing you pick goes on meanwhile).</summary>
	public bool Forced => _forced is not null;

	/// <summary>The server's words while it sets your model ("" otherwise).</summary>
	public string ForceWords { get; private set; } = "";

	/// <summary>Opens the Models window for the server admin in picker mode: <paramref name="picked"/> gets a copy of the model picked (Escape: never called).</summary>
	public void Pick( string title, System.Action<PicassoModelEntry> picked )
	{
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		var menu = menus is null ? null : menus.OpenMenu();
		if ( menu is null ) return;
		var page = menu.OpenModels();
		if ( page is not null ) page.Picker( title, picked );
	}

	/// <summary>Why the server won't let you wear <paramref name="entry"/> ("" when it will, or there is no server rule).</summary>
	public string RefusalOf( PicassoModelEntry entry )
	{
		if ( entry is null || entry.Source == PicassoModelChoice.Default ) return "";
		var kind = entry.Kind ?? "";
		if ( kind == "" )
		{
			var verdict = Known( entry.Key );
			if ( verdict is not null ) kind = verdict.Kind;
		}
		return Refusal( entry.Choice(), kind, entry.Tags ?? "" );
	}

	string Refusal( PicassoModelChoice choice, string kind, string tags )
	{
		if ( choice is null || choice.IsOriginal ) return "";
		return RuleRefusal( choice, kind ?? "", tags ?? "", "" );
	}

	/// <summary>Whether <paramref name="key"/>'s model is loaded and kept here (a preview can show it without a hitch).</summary>
	public bool IsKept( string key ) => _kept.ContainsKey( key ?? "" );

	/// <summary>
	/// The models the Models window shows turning now, by key (kept ready while shown); an empty list when it closes.
	/// </summary>
	public void Showing( List<string> keys )
	{
		var shown = MenuKeys;
		shown.Clear();
		if ( keys is not null )
			foreach ( var key in keys )
				if ( (key ?? "") != "" ) shown.Add( key );
		_trimDue = true;
	}

	/// <summary>
	/// Loads <paramref name="entry"/>'s model (its <paramref name="key"/>) again for the window when it was loaded this
	/// session and let go since, so a card hovered again turns once it is back; nothing when it is kept, being loaded
	/// again, or was never loaded here. Nothing is downloaded: its package came this session.
	/// </summary>
	public void Warm( PicassoModelEntry entry, string key )
	{
		if ( entry is null || (key ?? "") == "" || _kept.ContainsKey( key ) || !LoadedOnce.Contains( key ) ) return;
		if ( _warm is not null && !_warm.Done && !_warm.Cancelled && _warmKey == key ) return;
		if ( _queue.Count >= 12 ) return;
		var choice = entry.Choice();
		if ( !PicassoModelChoice.Valid( choice ) ) return;
		_warm = Ask( choice, "?" );
		_warmKey = key;
	}

	/// <summary>A style copied from one model to paste on another (Copy style / Paste style in the window); null for none.</summary>
	public PicassoOutfit CopiedStyle { get; set; }

	PicassoModelsTransition _transition = new PicassoModelsTransition();

	// Other players
	List<PicassoModelsRemote> _remotes = new List<PicassoModelsRemote>();

	public PicassoModelsSystem( Scene scene ) : base( scene )
	{
		if ( scene.IsEditor ) return;
		// After the network hands sections on (StartUpdate 1), before the features dress bodies (FinishUpdate)
		Listen( GameObjectSystem.Stage.StartUpdate, 2, Update, "PicassoModels" );
	}

	/// <summary>Bumped whenever what your body shows changes (the network sends the Body section after it).</summary>
	public int Changes { get; private set; }

	/// <summary>Your picks (current, recent, favourites).</summary>
	public PicassoModelPicks Picks
	{
		get
		{
			ReadFiles();
			return _picks;
		}
	}

	/// <summary>What your body shows now, whichever selector put it there.</summary>
	public PicassoModelChoice Worn { get; private set; } = PicassoModelChoice.Original();

	/// <summary>Whether your body shows a model another selector put on (Facepunch's, another addon's).</summary>
	public bool External { get; private set; }

	/// <summary>Your pick being made ready (null: none), for the window's loading state.</summary>
	public PicassoModelsRequest Pending => _mine is not null && !_mine.Cancelled && !_mine.Done ? _mine : null;

	/// <summary>Why your last pick couldn't be worn ("" when it could).</summary>
	public string LastError { get; private set; } = "";

	/// <summary>The body ours put on (null: none, or another selector's shows).</summary>
	public PicassoModelsBody Body => _body is not null && _body.IsValid() ? _body : null;

	/// <summary>The transition on your body (for checks and frame-sequence shots).</summary>
	public PicassoModelsTransition Transition => _transition;

	/// <summary>How many other players' models are shown, waiting, or fallen back to the citizen (checks).</summary>
	public int RemoteCount => _remotes.Count;

	/// <summary>The verdicts kept.</summary>
	public PicassoModelVerdicts Verdicts
	{
		get
		{
			ReadFiles();
			return _verdicts;
		}
	}

	// ------------------------------------------------------------------ yours

	/// <summary>Wears <paramref name="entry"/>: fetched and read in the background, then put on with the transition.</summary>
	public void Use( PicassoModelEntry entry )
	{
		ReadFiles();
		if ( Forced )
		{
			LastError = ForceWords;
			return;
		}
		if ( entry is null || entry.Source == PicassoModelChoice.Default )
		{
			Original();
			return;
		}
		// A path saved by an earlier version (a loadout, the admin's pick): worn by today's name
		if ( entry.Source != PicassoModelChoice.Workshop && (entry.Model ?? "") != "" )
		{
			var now = CurrentPath( entry.Model );
			if ( now == "" )
			{
				LastError = "Its game no longer has that model";
				return;
			}
			if ( now != entry.Model )
			{
				entry = entry.Copy();
				entry.Model = now;
			}
		}
		var choice = entry.Choice();
		if ( !PicassoModelChoice.Valid( choice ) )
		{
			LastError = "That model can't be worn";
			return;
		}
		var refusal = RefusalOf( entry );
		if ( refusal != "" )
		{
			LastError = refusal;
			return;
		}
		// Over the download limit: nothing changes (Use shows the countdown)
		var busy = DownloadRefusal( entry );
		if ( busy != "" )
		{
			LastError = busy;
			return;
		}
		LastError = "";
		_refused = false;
		_picks.Use( entry );
		SavePicks();
		Wear( choice );
	}

	// Asks for a model to go on your body, the transition waiting on the body meanwhile
	void Wear( PicassoModelChoice choice )
	{
		if ( _mine is not null ) _mine.Cancelled = true;
		_trimDue = true;
		_mine = Ask( choice, "" );
		var body = WatchedBody();
		if ( body is not null && !_mine.Done ) _transition.Wait( body );
	}

	/// <summary>Back to the original citizen (its own look, cosmetics and paint come back with it).</summary>
	public void Original()
	{
		ReadFiles();
		if ( Forced )
		{
			LastError = ForceWords;
			return;
		}
		_picks.Use( null );
		SavePicks();
		LastError = "";
		TakeOursOff();
	}

	// Ours comes off with the transition (the pick, if any, stays as it is)
	void TakeOursOff()
	{
		if ( _mine is not null ) _mine.Cancelled = true;
		_trimDue = true;
		_mine = null;
		var body = Body;
		if ( body is null ) return;
		_transition.Play( body.Renderer, PicassoModelsSwap.TakeOff( this, null ), Scene );
	}

	/// <summary>
	/// Applies what a transition changes at its swap (<see cref="PicassoModelsTransition"/>), once its copies cover the
	/// whole body; at once when there is nothing to play over.
	/// </summary>
	public void Apply( PicassoModelsSwap swap )
	{
		if ( swap is null ) return;
		_trimDue = true;
		var request = swap.Request;
		if ( request is null )
		{
			// Another player's model comes off, or yours
			if ( swap.Body is not null )
			{
				if ( swap.Body.IsValid() ) swap.Body.TakeOff();
				return;
			}
			if ( _body is not null && _body.IsValid() ) _body.TakeOff();
			_body = null;
			Changes++;
			return;
		}
		var renderer = swap.Renderer;
		if ( renderer is null || !renderer.IsValid() ) return;
		if ( swap.Remote is not null )
		{
			var ours = PicassoModelsBody.On( renderer );
			if ( ours is not null ) ours.TakeOff();
			PicassoModelsBody.Attach( renderer, swap.Player, request.Model, request.Reader, request.Choice.Key );
			Fallback( swap.Remote, false );
			return;
		}
		if ( _body is not null && _body.IsValid() ) _body.TakeOff();
		_body = PicassoModelsBody.Attach( renderer, swap.Player, request.Model, request.Reader, request.Choice.Key );
		// A forced model is the server's overlay: never one of your picks
		if ( !Forced )
		{
			_picks.Learn( EntryOf( request ) );
			SavePicks();
		}
		Changes++;
	}

	// The server's rules, when they change (and once): a forced model goes on over your pick (never saved) and comes off
	// when the force goes; a pick the server refuses comes off (kept, it goes on again when allowed); other players'
	// models are looked at again
	void FollowRules()
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var version = rules is null ? 0 : rules.Version;
		if ( version == _rulesVersion ) return;
		_rulesVersion = version;
		_trimDue = true;
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Section is not null ) _remotes[i].Retry = true;

		var choice = RuleForce();
		if ( choice is not null && PicassoModelChoice.Valid( choice ) )
		{
			var changed = _forced is null || !_forced.Same( choice );
			_forced = choice;
			if ( changed )
			{
				Tell( ForceWords );
				if ( choice.IsOriginal ) TakeOursOff();
				else Wear( choice );
			}
			return;
		}
		if ( _forced is not null )
		{
			// The force went: the forced model comes off, your pick goes on again (Mine) or the citizen stays
			_forced = null;
			ForceWords = "";
			TakeOursOff();
		}

		var current = _picks.Current;
		var refusal = current is null ? "" : RefusalOf( current );
		if ( refusal != "" )
		{
			_refused = true;
			TakeOursOff();
			if ( refusal != _refusalTold ) Tell( refusal );
			_refusalTold = refusal;
		}
		else
		{
			_refused = false;
			_refusalTold = "";
		}
	}

	// ------------------------------------------------------------------ the server's rules (AdminModels' API)
	// The only places Models calls into Features/Admin (PicassoServerRulesSystem and PicassoAdminEnforcer).

	// Why the server refuses <choice> for a player ("" for you when peer is "", else a connection or Steam id)
	string RuleRefusal( PicassoModelChoice choice, string kind, string tags, string peer )
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return "";
		var who = peer == "" ? Connection.Local : rules.Find( peer );
		return rules.ModelRefusal( choice.Source, choice.Ident, choice.Model, kind, tags, who ) ?? "";
	}

	// The model the server owner set on you (null: none); sets ForceWords to the server's words
	PicassoModelChoice RuleForce()
	{
		ForceWords = "";
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var force = rules is null ? null : rules.ForceOn( Connection.Local );
		if ( force is null || (force.ModelSource ?? "") == "" ) return null;
		var choice = new PicassoModelChoice();
		choice.Source = force.ModelSource;
		choice.Ident = force.ModelIdent ?? "";
		choice.Model = force.ModelPath ?? "";
		choice.Kind = force.ModelKind ?? "";
		choice.Title = force.ModelTitle ?? "";
		ForceWords = force.Words ?? "";
		return choice;
	}

	// A one-line notice on the HUD
	void Tell( string words )
	{
		if ( (words ?? "") == "" ) return;
		var enforcer = Scene.GetSystem<PicassoAdminEnforcer>();
		if ( enforcer is not null ) enforcer.Tell( words );
	}

	/// <summary>Makes <paramref name="entry"/> a favourite or not; true when it is one now.</summary>
	public bool ToggleFavourite( PicassoModelEntry entry )
	{
		ReadFiles();
		var on = _picks.ToggleFavourite( entry );
		SavePicks();
		return on;
	}

	/// <summary>What the cache knows of <paramref name="key"/> (null: never read).</summary>
	public PicassoModelVerdict Known( string key )
	{
		ReadFiles();
		return _verdicts.Find( key );
	}

	/// <summary>
	/// Reads <paramref name="entry"/>'s model in the background (for the catalog's badges) unless already known;
	/// returns the request (null when known or when the queue is long).
	/// </summary>
	public PicassoModelsRequest Check( PicassoModelEntry entry )
	{
		ReadFiles();
		if ( entry is null || _verdicts.Find( entry.Key ) is not null ) return null;
		for ( int i = 0; i < _queue.Count; i++ )
			if ( _queue[i].Choice.Key == entry.Key && !_queue[i].Cancelled ) return _queue[i];
		for ( int i = 0; i < _loading.Count; i++ )
			if ( _loading[i].Choice.Key == entry.Key ) return _loading[i];
		if ( _queue.Count >= 12 ) return null;
		// Out of the checks' download budget: the cheap pre-check is all the window gets meanwhile
		if ( entry.Source == PicassoModelChoice.Workshop && !_downloaded.Contains( entry.Ident ?? "" ) && ChecksSpent() ) return null;
		var choice = entry.Choice();
		if ( !PicassoModelChoice.Valid( choice ) ) return null;
		return Ask( choice, "?" );
	}

	/// <summary>The workshop package a model path came from, if any loaded here ("" for none).</summary>
	public string PackageOf( string path )
	{
		var key = PicassoCharacterBinding.Key( path );
		return _packages.ContainsKey( key ) ? _packages[key] : "";
	}

	bool _inLoadouts;

	void Update()
	{
		if ( !PicassoGameScene.Is( Scene ) ) return;
		ReadFiles();
		// The player model as a loadout section, once
		if ( !_inLoadouts )
		{
			_inLoadouts = true;
			Scene.GetSystem<PicassoLoadoutSystem>()?.Register( new PicassoModelsLoadoutPart() );
		}
		var now = RealTime.Now;
		Load( now );
		FollowRules();
		Mine( now );
		for ( int i = _remotes.Count - 1; i >= 0; i-- ) Remote( _remotes[i] );
		_transition.Tick( now );
		for ( int i = 0; i < _remotes.Count; i++ ) _remotes[i].Transition.Tick( now );
		if ( _cacheDirtyAt >= 0f && now - _cacheDirtyAt > CacheSaveSeconds ) SaveCache();
		if ( _trimDue ) Trim();
	}

	SkinnedModelRenderer WatchedBody()
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		return watch is null ? null : watch.Body;
	}

	// Your body: a pick ready goes on; a new body (respawn) gets your pick again; another selector's model takes ours off
	void Mine( float now )
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		if ( watch is null ) return;
		var renderer = watch.Renderer;

		// A new body (respawn), or none: ours went with the old one
		if ( renderer != _renderer )
		{
			_renderer = renderer;
			_rendererModel = renderer is not null ? renderer.Model : null;
			if ( _body is not null && (!_body.IsValid() || _body.Source != renderer) ) _body = null;
			_trimDue = true;
		}
		if ( renderer is null ) return;

		// Another selector changed the renderer's model, or put its own body in place of ours: follow it
		if ( renderer.Model != _rendererModel )
		{
			_rendererModel = renderer.Model;
			if ( Body is not null ) Abandon();
		}
		else if ( Body is not null && watch.Body is not null && watch.Body != _body.Renderer ) Abandon();

		// Your pick goes on once ready
		if ( _mine is not null && !_mine.Cancelled && _mine.Done )
		{
			var request = _mine;
			_mine = null;
			// Read now: the server may refuse its kind (animals, birds) though it allowed the model unread
			var refusal = Forced ? "" : Refusal( request.Choice, request.Reader is not null ? PicassoArmature.NameOf( request.Reader.Kind ) : "", "" );
			if ( request.Ready && refusal != "" )
			{
				LastError = refusal;
				_transition.Fail();
				Tell( refusal );
			}
			else if ( request.Ready ) PutOn( request, renderer, watch.Player, true );
			else
			{
				LastError = request.Error;
				_transition.Fail();
			}
		}
		// The waiting glitch only waits for a pick: one dropped or replaced without finishing (a newer pick that loaded at
		// once, Original, a pick that never started) fades instead of glitching on forever
		if ( _transition.Waiting && Pending is null ) _transition.Fail();

		// Respawned (or a new session) with a pick or a forced model: it goes on again, from the kept model when there is
		// one (a pick the server refuses stays off). Never while a switch plays: its body goes on at the swap, and putting
		// it on here first showed the new body bare before the glitch had covered the old one
		var current = Forced ? null : _refused ? null : _picks.Current;
		var wanted = Forced ? (_forced.IsOriginal ? null : _forced) : current is not null ? current.Choice() : null;
		if ( wanted is not null && Body is null && _mine is null && !_transition.Playing && !OtherBody( renderer, watch ) )
		{
			var key = wanted.Key;
			if ( _kept.ContainsKey( key ) && _keptReaders.ContainsKey( key ) )
			{
				Keeper.Keep( key, true );
				var request = new PicassoModelsRequest();
				request.Choice = wanted;
				request.Model = _kept[key];
				request.Reader = _keptReaders[key];
				request.Done = true;
				PutOn( request, renderer, watch.Player, false );
			}
			// (not asked again every frame while the download limit refuses it)
			else if ( GateRefusal( wanted ) == "" ) _mine = Ask( wanted, "" );
		}

		// What the body shows, described for the network and the window
		if ( watch.Version != _watchVersion )
		{
			_watchVersion = watch.Version;
			Describe( watch );
		}
	}

	// Whether something other than ours is drawn for the renderer (another selector's body, or its model on the renderer)
	bool OtherBody( SkinnedModelRenderer renderer, PicassoCharacterWatch watch )
	{
		if ( watch.StandsIn && (Body is null || watch.Body != _body.Renderer) ) return true;
		return !IsCitizen( renderer.Model );
	}

	// Another selector took over: ours comes off and the pick is forgotten (theirs is followed, never fought)
	void Abandon()
	{
		if ( _body is not null && _body.IsValid() ) _body.TakeOff();
		_body = null;
		_trimDue = true;
		_picks.Use( null );
		SavePicks();
		Changes++;
	}

	void PutOn( PicassoModelsRequest request, SkinnedModelRenderer renderer, PlayerController player, bool animate )
	{
		var old = WatchedBody();
		var swap = PicassoModelsSwap.PutOn( this, request, renderer, player, null );
		if ( animate && old is not null ) _transition.Play( old, swap, Scene );
		else Apply( swap );
	}

	PicassoModelEntry EntryOf( PicassoModelsRequest request )
	{
		var entry = new PicassoModelEntry();
		entry.Source = request.Choice.Source;
		entry.Ident = request.Choice.Ident;
		entry.Model = request.Model is not null ? request.Model.ResourcePath ?? "" : request.Choice.Model;
		entry.Kind = request.Reader is not null ? PicassoArmature.NameOf( request.Reader.Kind ) : "";
		return entry;
	}

	/// <summary>Whether <paramref name="model"/> is one of the game's citizens (the original body).</summary>
	public static bool IsCitizen( Model model )
	{
		if ( model is null ) return true;
		return PicassoCharacterBinding.Key( model.ResourcePath ).StartsWith( "models/citizen" );
	}

	// What your body shows: ours, another selector's (a stand-in, or another model on the renderer), or the citizen
	void Describe( PicassoCharacterWatch watch )
	{
		var before = Worn.Key;
		var body = watch.Body;
		var path = watch.Character;
		var ours = Forced ? _forced : _picks.Current is not null ? _picks.Current.Choice() : null;
		if ( Body is not null && body == _body.Renderer && ours is not null )
		{
			Worn = new PicassoModelChoice();
			Worn.Source = ours.Source;
			Worn.Ident = ours.Ident;
			Worn.Kind = ours.Kind;
			Worn.Title = ours.Title;
			Worn.Model = path;
			External = false;
		}
		else if ( body is null || (!watch.StandsIn && IsCitizen( body.Model )) )
		{
			Worn = PicassoModelChoice.Original();
			External = false;
		}
		else
		{
			Worn = Describe( path, body.Model );
			External = true;
		}
		if ( Worn.Key != before || Worn.Key != _wornKey )
		{
			_wornKey = Worn.Key;
			Changes++;
		}
	}

	PicassoModelChoice Describe( string path, Model model )
	{
		var kind = "";
		var key = PicassoCharacterBinding.Key( path );
		var verdict = _verdicts.Find( key );
		if ( verdict is not null ) kind = verdict.Kind;
		var title = PicassoModelEntry.TitleOf( path );
		if ( PicassoModelChoice.IsMountPath( path ) ) return PicassoModelChoice.FromMount( path, kind, title );
		var package = PackageOf( path );
		if ( package != "" ) return PicassoModelChoice.FromWorkshop( package, path, kind, title );
		return PicassoModelChoice.FromModel( PicassoModelChoice.IsGamePath( path ) ? path : "", kind, title );
	}

	// ------------------------------------------------------------------ the network

	/// <summary>
	/// Your Body section: what your body shows, and while that isn't the citizen, your citizen's look and cosmetics as
	/// sections (from their saved files) for players who can't show your model. Null before you have a body.
	/// </summary>
	public string ExportBody()
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		if ( watch is null || watch.Character == "" ) return null;
		var section = new PicassoModelsBodySection();
		section.Choice = Worn;
		if ( !Worn.IsOriginal && watch.Renderer is not null && watch.Renderer.Model is not null )
		{
			var citizen = watch.Renderer.Model.ResourcePath ?? "";
			if ( PicassoModelChoice.IsGamePath( citizen ) && IsCitizen( watch.Renderer.Model ) )
			{
				section.Citizen = citizen;
				section.CitizenLook = CitizenLook( citizen );
				section.CitizenCosmetics = CitizenCosmetics( citizen );
			}
		}
		if ( !PicassoModelsBodySection.Fits( section ) )
		{
			// Too much to carry: the model alone (players who can't show it see a bare citizen)
			section.Citizen = "";
			section.CitizenLook = "";
			section.CitizenCosmetics = "";
			if ( !PicassoModelsBodySection.Fits( section ) ) return "";
		}
		// Nested, the fallbacks' quotes are escaped, so the whole can pass the cap while each part fits its own: then
		// their cosmetics go, then their look (the model always goes)
		var text = PicassoNetJson.Compact( Json.Serialize( section ) );
		if ( text.Length > PicassoModelsBodySection.Cap )
		{
			section.CitizenCosmetics = "";
			text = PicassoNetJson.Compact( Json.Serialize( section ) );
		}
		if ( text.Length > PicassoModelsBodySection.Cap )
		{
			section.CitizenLook = "";
			text = PicassoNetJson.Compact( Json.Serialize( section ) );
		}
		return text;
	}

	static string CitizenLook( string citizen )
	{
		var path = PicassoCharacterFiles.PathOf( citizen, LookFile );
		if ( !FileSystem.Data.FileExists( path ) ) return "";
		try
		{
			var look = new PicassoAppearanceLook();
			look.Character = citizen;
			look.Look = Json.Deserialize<PicassoLook>( FileSystem.Data.ReadAllText( path ) ) ?? new PicassoLook();
			var text = PicassoNetJson.Compact( Json.Serialize( look ) );
			return text.Length <= PicassoModelsBodySection.MostLook ? text : "";
		}
		catch ( Exception )
		{
			return "";
		}
	}

	static string CitizenCosmetics( string citizen )
	{
		var path = PicassoCharacterFiles.PathOf( citizen, DresserFile );
		if ( !FileSystem.Data.FileExists( path ) ) return "";
		try
		{
			var saved = Json.Deserialize<PicassoCosmetics>( FileSystem.Data.ReadAllText( path ) );
			var cosmetics = new PicassoAppearanceCosmetics();
			cosmetics.Character = citizen;
			if ( saved is not null && saved.Worn is not null ) cosmetics.Worn = saved.Worn;
			// The avatar items taken off stay off on the citizen too (the game dresses it from their avatar)
			if ( saved is not null && saved.Removed is not null ) cosmetics.Removed = saved.Removed;
			var text = PicassoNetJson.Compact( Json.Serialize( cosmetics ) );
			return text.Length <= PicassoModelsBodySection.MostCosmetics ? text : "";
		}
		catch ( Exception )
		{
			return "";
		}
	}

	/// <summary>A Body section read and checked (null: unreadable or not within the limits).</summary>
	public static PicassoModelsBodySection ReadBody( string text )
	{
		if ( text is null || text == "" || text.Length > PicassoModelsBodySection.Cap ) return null;
		try
		{
			var section = Json.Deserialize<PicassoModelsBodySection>( text );
			return PicassoModelsBodySection.Fits( section ) ? section : null;
		}
		catch ( Exception )
		{
			return null;
		}
	}

	/// <summary>
	/// Another player's Body section arrived (<paramref name="text"/>, "" for none): their model is fetched and put on
	/// their citizen <paramref name="renderer"/>, unless their body already shows it (the engine or their selector
	/// replicated it); meanwhile, or when it can't be shown here, their citizen shows with their citizen sections.
	/// </summary>
	public void ShowRemote( string id, PlayerController player, SkinnedModelRenderer renderer, string text )
	{
		var remote = RemoteOf( id );
		_trimDue = true;
		remote.Player = player;
		remote.Renderer = renderer;
		var section = ReadBody( text ) ?? new PicassoModelsBodySection();
		remote.Section = section;
		var choice = section.Choice;
		if ( remote.Request is not null && (remote.Request.Choice is null || !remote.Request.Choice.Same( choice )) )
		{
			remote.Request.Cancelled = true;
			remote.Request = null;
		}

		// The host turned a refused model into their citizen (Original with the citizen sent), or this server refuses it
		// for them: their citizen shows, dressed as they dressed it
		var refused = !choice.IsOriginal && RuleRefusal( choice, choice.Kind ?? "", "", id ) != "";
		if ( refused || (choice.IsOriginal && (section.Citizen ?? "") != "") )
		{
			if ( remote.Request is not null ) remote.Request.Cancelled = true;
			remote.Request = null;
			RemoteOriginal( remote );
			Fallback( remote, true );
			return;
		}
		if ( choice.IsOriginal || (choice.Source == PicassoModelChoice.Local && choice.Model == "") )
		{
			RemoteOriginal( remote );
			return;
		}

		// Already shown: by us, or by their selector or the engine
		var ours = PicassoModelsBody.On( renderer );
		if ( ours is not null && ours.Key == choice.Key )
		{
			Fallback( remote, false );
			return;
		}
		var shown = PicassoCharacterWatch.ShownBodyOf( renderer );
		if ( ours is null && shown is not null && shown.Model is not null && choice.Model != "" && PicassoCharacterBinding.Same( shown.Model.ResourcePath, choice.Model ) )
		{
			Fallback( remote, false );
			return;
		}

		// Kept ready here: on at once
		var key = choice.Key;
		if ( _kept.ContainsKey( key ) && _keptReaders.ContainsKey( key ) )
		{
			Keeper.Keep( key, false );
			var request = new PicassoModelsRequest();
			request.Choice = choice;
			request.Model = _kept[key];
			request.Reader = _keptReaders[key];
			request.Done = true;
			RemotePutOn( remote, request );
			return;
		}

		// Known here not to be a body (a prop, a map …): never downloaded for them, their citizen shows. A package whose
		// metadata doesn't say (or sbox.game didn't answer) is read like any other: the full check decides
		var verdict = _verdicts.Find( key );
		var asked = new PicassoModelEntry();
		asked.Source = choice.Source;
		asked.Ident = choice.Ident;
		var quick = choice.Source == PicassoModelChoice.Workshop ? Catalog.QuickCheck( asked ) : "";
		var rule = PicassoModelsCatalog.RuleOf( quick );
		if ( (verdict is not null && verdict.Kind == "NotBody") || (rule != "" && rule != "unknown") )
		{
			RemoteOriginal( remote );
			Fallback( remote, true );
			return;
		}

		// Found unshowable here this session (not a model, over the size cap, no model in its package, its game not
		// installed): never fetched again, their citizen shows as after the first try
		if ( remote.Request is null && Unshowable.Contains( key ) )
		{
			remote.Transition.Fail();
			Fallback( remote, true );
			return;
		}

		// Fetched in the background; their citizen (dressed as they dressed it) meanwhile
		if ( remote.Request is null ) remote.Request = Ask( choice, id );
		if ( ours is null ) Fallback( remote, true );
		var body = PicassoCharacterWatch.ShownBodyOf( renderer );
		if ( body is not null ) remote.Transition.Wait( body );
	}

	/// <summary>Takes another player's model off (they left, or their object went).</summary>
	public void ForgetRemote( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
		{
			var remote = _remotes[i];
			if ( remote.Id != id ) continue;
			if ( remote.Request is not null ) remote.Request.Cancelled = true;
			remote.Transition.Stop();
			var ours = remote.Renderer is not null && remote.Renderer.IsValid() ? PicassoModelsBody.On( remote.Renderer ) : null;
			if ( ours is not null ) ours.TakeOff();
			_remotes.RemoveAt( i );
			// Their model is let go with them (unless in use by another player or one of your recent ones)
			_trimDue = true;
			return;
		}
	}

	/// <summary>
	/// The text to show of another player's look or cosmetics section (<paramref name="look"/>: true for the look):
	/// their citizen's from the Body section while their citizen stands in for a model that can't be shown, else
	/// <paramref name="text"/> as sent.
	/// </summary>
	public string RemoteText( string id, bool look, string text )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
		{
			var remote = _remotes[i];
			if ( remote.Id != id || !remote.Fallback || remote.Section is null ) continue;
			return look ? remote.Section.CitizenLook ?? "" : remote.Section.CitizenCosmetics ?? "";
		}
		return text;
	}

	/// <summary>Bumped whenever another player's fallback starts or ends (the network hands their sections on again).</summary>
	public int RemoteVersion( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return _remotes[i].Version;
		return 0;
	}

	/// <summary>
	/// Whether another player's switch glitch is still on (waiting for their model, or the old body changing into the new
	/// one): its copies of both bodies draw over them meanwhile, so a still picture waits it out.
	/// </summary>
	public bool RemoteSwitching( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return _remotes[i].Transition.Waiting || _remotes[i].Transition.Playing;
		return false;
	}

	/// <summary>Whether another player shows as their citizen in place of a model that can't be shown here (checks).</summary>
	public bool RemoteFallback( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return _remotes[i].Fallback;
		return false;
	}

	PicassoModelsRemote RemoteOf( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return _remotes[i];
		var remote = new PicassoModelsRemote();
		remote.Id = id;
		_remotes.Add( remote );
		return remote;
	}

	void Fallback( PicassoModelsRemote remote, bool on )
	{
		if ( remote.Fallback == on ) return;
		remote.Fallback = on;
		remote.Version++;
	}

	void RemoteOriginal( PicassoModelsRemote remote )
	{
		Fallback( remote, false );
		if ( remote.Renderer is null || !remote.Renderer.IsValid() ) return;
		var ours = PicassoModelsBody.On( remote.Renderer );
		if ( ours is null ) return;
		remote.Transition.Play( ours.Renderer, PicassoModelsSwap.TakeOff( this, ours ), Scene );
	}

	// Each frame per player: their model ready goes on; one that failed stays the citizen; a new body gets it again
	void Remote( PicassoModelsRemote remote )
	{
		var renderer = remote.Player is not null && remote.Player.IsValid() ? remote.Player.Renderer : remote.Renderer;
		if ( renderer != remote.Renderer )
		{
			// Respawned: their section goes on the new body
			remote.Renderer = renderer;
			if ( renderer is not null && remote.Section is not null && !remote.Section.Choice.IsOriginal ) remote.Retry = true;
		}

		var request = remote.Request;
		if ( request is not null && request.Done )
		{
			remote.Request = null;
			_trimDue = true;
			if ( request.Ready && !request.Cancelled ) RemotePutOn( remote, request );
			else
			{
				// Can't be shown here (a mount this machine lacks, a failed download): their citizen, as they dressed it
				remote.Transition.Fail();
				Fallback( remote, true );
				// Over the download limit for other players' models: tried again once a slot may have freed
				if ( request.Refused && !request.Cancelled )
				{
					remote.Retry = true;
					var downloads = Scene.GetSystem<PicassoDownloadsSystem>();
					remote.RetryAt = RealTime.Now + (downloads is null ? 10f : downloads.Settings.OthersRetrySeconds);
				}
			}
		}

		if ( remote.Retry && remote.Renderer is not null && remote.Request is null && RealTime.Now >= remote.RetryAt )
		{
			remote.Retry = false;
			var section = remote.Section;
			var text = Json.Serialize( section );
			ShowRemote( remote.Id, remote.Player, remote.Renderer, text );
		}
	}

	void RemotePutOn( PicassoModelsRemote remote, PicassoModelsRequest request )
	{
		var renderer = remote.Renderer;
		if ( renderer is null || !renderer.IsValid() ) return;
		var player = remote.Player;
		var old = PicassoCharacterWatch.ShownBodyOf( renderer );
		var swap = PicassoModelsSwap.PutOn( this, request, renderer, player, remote );
		if ( old is not null ) remote.Transition.Play( old, swap, Scene );
		else Apply( swap );
	}

	// ------------------------------------------------------------------ the loader

	PicassoModelsRequest Ask( PicassoModelChoice choice, string owner )
	{
		var request = new PicassoModelsRequest();
		request.Id = ++_ids;
		request.Choice = choice;
		request.Owner = owner;
		request.Asked = RealTime.Now;
		var key = choice.Key;
		if ( _kept.ContainsKey( key ) && _keptReaders.ContainsKey( key ) )
		{
			Keeper.Keep( key, owner == "" || owner == "?" );
			request.Model = _kept[key];
			request.Reader = _keptReaders[key];
			request.Done = true;
			return request;
		}
		// A workshop package not downloaded this session goes through its download gate: yours, other players', checks
		if ( choice.Source == PicassoModelChoice.Workshop && !_downloaded.Contains( choice.Ident ) )
		{
			var gate = GateOf( owner );
			if ( gate is not null )
			{
				request.Ticket = gate.Ask( choice.Ident, PicassoDownloadsSystem.Now() );
				if ( request.Ticket.Refused )
				{
					request.Refused = true;
					Done( request, request.Ticket.Reason );
					return request;
				}
			}
		}
		// Yours first, then other players', then catalog checks
		var at = _queue.Count;
		if ( owner == "" ) at = 0;
		else if ( owner != "?" )
			for ( at = 0; at < _queue.Count && _queue[at].Owner != "?"; at++ ) { }
		_queue.Insert( at, request );
		return request;
	}

	// The gate a request of <owner> goes through ("" yours, "?" the window's checks, else another player's)
	PicassoDownloadGate GateOf( string owner )
	{
		var downloads = Scene.GetSystem<PicassoDownloadsSystem>();
		if ( downloads is null ) return null;
		return owner == "" ? downloads.Player : owner == "?" ? downloads.Checks : downloads.Others;
	}

	/// <summary>Why <paramref name="entry"/> can't be downloaded now ("" when it can, or needs no download): Use's disabled state with the countdown.</summary>
	public string DownloadRefusal( PicassoModelEntry entry )
	{
		return entry is null ? "" : GateRefusal( entry.Choice() );
	}

	string GateRefusal( PicassoModelChoice choice )
	{
		if ( choice is null || choice.Source != PicassoModelChoice.Workshop || _downloaded.Contains( choice.Ident ?? "" ) ) return "";
		if ( _kept.ContainsKey( choice.Key ) ) return "";
		var gate = GateOf( "" );
		return gate is null ? "" : gate.Refusal( PicassoDownloadsSystem.Now() );
	}

	/// <summary>Seconds until <paramref name="entry"/> may be downloaded under the rate limit (0: now, or no download needed).</summary>
	public int DownloadSeconds( PicassoModelEntry entry )
	{
		if ( entry is null || DownloadRefusal( entry ) == "" ) return 0;
		var gate = GateOf( "" );
		return gate is null ? 0 : gate.SecondsLeft( PicassoDownloadsSystem.Now() );
	}

	/// <summary>Whether the window's background checks are out of budget (only the cheap pre-check runs then).</summary>
	public bool ChecksSpent()
	{
		var gate = GateOf( "?" );
		return gate is not null && gate.Refusal( PicassoDownloadsSystem.Now() ) != "";
	}

	// A request's slot in its gate is free again (done, or cancelled: it still counted toward the rate)
	void Release( PicassoModelsRequest request )
	{
		var ticket = request.Ticket;
		if ( ticket is null ) return;
		var gate = GateOf( request.Owner );
		if ( gate is not null ) gate.Release( ticket );
	}

	// Your pick starts at once; others' and the window's checks up to LoadsAtOnce at a time (a download only once its gate
	// lets it run), one mounted game's model of them at a time. A load is given up after LoadSeconds (a download) or
	// LocalSeconds (a mount, a local model); a cancelled one leaves its slot at once (its task ends on its own, its result
	// unread)
	void Load( float now )
	{
		for ( int i = _loading.Count - 1; i >= 0; i-- )
		{
			var loading = _loading[i];
			if ( loading.Cancelled )
			{
				_loading.RemoveAt( i );
				Release( loading );
				continue;
			}
			var task = loading.Task;
			var failed = task is not null && (task.IsFaulted || task.IsCanceled);
			var workshop = loading.Choice.Source == PicassoModelChoice.Workshop;
			if ( failed && !loading.Done )
			{
				loading.Error = workshop ? "It couldn't be downloaded" : "It couldn't be loaded";
				loading.Done = true;
			}
			if ( !loading.Done && now - loading.Asked > (workshop ? LoadSeconds : LocalSeconds) )
			{
				loading.Error = workshop ? "It took too long to download" : "It took too long to load";
				loading.Done = true;
			}
			if ( !loading.Done ) continue;
			_loading.RemoveAt( i );
			Release( loading );
			if ( loading.Error == "" && workshop ) _downloaded.Add( loading.Choice.Ident );
			Finish( loading );
			// Never fetched again for another player this session: it would fail the same way
			if ( loading.Error != "" && loading.Lasting ) Unshowable.Add( loading.Choice.Key );
		}

		var others = 0;
		var mounting = false;
		foreach ( var loading in _loading )
		{
			if ( loading.Owner == "" ) continue;
			others++;
			if ( loading.Choice.Source == PicassoModelChoice.Mount ) mounting = true;
		}
		for ( int i = 0; i < _queue.Count; )
		{
			var next = _queue[i];
			if ( next.Cancelled )
			{
				Release( next );
				_queue.RemoveAt( i );
				continue;
			}
			// Waiting in its gate, or for a slot: the ones behind it may still start (yours never waits for a slot)
			// A mounted game's model loads on the main thread: others' and the checks' one at a time, never two a frame
			var mine = next.Owner == "";
			var mount = !mine && next.Choice.Source == PicassoModelChoice.Mount;
			if ( (next.Ticket is not null && !next.Ticket.Running) || (!mine && others >= LoadsAtOnce) || (mount && mounting) )
			{
				i++;
				continue;
			}
			_queue.RemoveAt( i );
			_loading.Add( next );
			if ( !mine ) others++;
			if ( mount ) mounting = true;
			next.Started = true;
			next.Asked = now;
			next.Task = LoadAsync( next );
		}
	}

	// A model loaded: read once (or from the cache's verdict), kept for switching back. A failure that would happen again
	// (an error model, no materials, not a body) is Lasting
	void Finish( PicassoModelsRequest request )
	{
		if ( request.Error == "" && (request.Model is null || request.Model.IsError) )
		{
			request.Error = "It didn't load";
			request.Lasting = request.Model is not null;
		}
		if ( request.Error != "" )
		{
			request.Model = null;
			return;
		}

		var key = request.Choice.Key;
		var reader = PicassoModelsReader.Read( request.Model );
		request.Reader = reader;
		var path = request.Model.ResourcePath ?? "";
		_verdicts.Remember( reader.Verdict( key, path ) );
		if ( path != "" && key != PicassoCharacterBinding.Key( path ) ) _verdicts.Remember( reader.Verdict( PicassoCharacterBinding.Key( path ), path ) );
		_cacheDirtyAt = RealTime.Now;
		if ( request.Choice.Source == PicassoModelChoice.Workshop && path != "" ) _packages[PicassoCharacterBinding.Key( path )] = request.Choice.Ident;

		// The Player Model Selector's full check: a package published without its materials shows the error checkerboard
		if ( reader.Kind != PicassoModelKind.NotBody && request.Choice.Source == PicassoModelChoice.Workshop && OnlyErrorMaterials( request.Model ) )
		{
			request.Error = "Not a body: it has no materials";
			request.Lasting = true;
			var none = new PicassoModelVerdict();
			none.Key = key;
			none.Model = path;
			none.Kind = "NotBody";
			none.Reason = "It has no materials";
			_verdicts.Remember( none );
			request.Model = null;
			return;
		}

		if ( reader.Kind == PicassoModelKind.NotBody )
		{
			request.Error = "Not a body: " + reader.Reason;
			request.Lasting = true;
			request.Model = null;
			return;
		}

		// Yours and the window's may stay among the recent ones; another player's only while in use
		Keep( key, request.Model, reader, request.Owner == "" || request.Owner == "?" );
	}

	static bool OnlyErrorMaterials( Model model )
	{
		var any = false;
		foreach ( var material in model.Materials )
		{
			if ( material is null ) continue;
			any = true;
			var path = (material.ResourcePath ?? "").ToLowerInvariant();
			if ( !path.EndsWith( "materials/error.vmat" ) && !path.EndsWith( "materials/error.vmat_c" ) ) return false;
		}
		return any;
	}

	void Keep( string key, Model model, PicassoModelsReader reader, bool yours )
	{
		_kept[key] = model;
		_keptReaders[key] = reader;
		Keeper.Keep( key, yours );
		LoadedOnce.Add( key );
		_trimDue = true;
	}

	// Lets go of the kept models out of use, past the few recent of yours (PicassoModelKeep): their references are
	// dropped so the engine can unload them. In use: your body, your pick or forced model (it goes on again after a
	// respawn), each other player's model worn, wanted or loading, and the window's turning ones. Run only after
	// something changed, never per frame
	void Trim()
	{
		_trimDue = false;
		// The window's reload, once done, holds its model only through the kept set
		if ( _warm is not null && _warm.Done ) _warm = null;
		var keep = Keeper;
		keep.BeginUse();
		if ( Body is not null ) keep.Use( _body.Key );
		if ( _mine is not null && !_mine.Cancelled && _mine.Choice is not null ) keep.Use( _mine.Choice.Key );
		if ( _forced is not null ) keep.Use( _forced.Key );
		else if ( !_refused && _picks is not null && _picks.Current is not null ) keep.Use( _picks.Current.Key );
		for ( int i = 0; i < _remotes.Count; i++ )
		{
			var remote = _remotes[i];
			if ( remote.Section is not null && remote.Section.Choice is not null ) keep.Use( remote.Section.Choice.Key );
			if ( remote.Request is not null && !remote.Request.Cancelled && remote.Request.Choice is not null ) keep.Use( remote.Request.Choice.Key );
			var worn = PicassoModelsBody.On( remote.Renderer );
			if ( worn is not null ) keep.Use( worn.Key );
		}
		if ( _menuKeys is not null )
			foreach ( var shown in _menuKeys ) keep.Use( shown );
		var dropped = keep.Trim();
		for ( int i = 0; i < dropped.Count; i++ )
		{
			_kept.Remove( dropped[i] );
			_keptReaders.Remove( dropped[i] );
		}
	}

	// Fetches, mounts and loads the request's model; the result goes in the request (script tasks give no results)
	async Task LoadAsync( PicassoModelsRequest request )
	{
		var choice = request.Choice;
		if ( choice.Source == PicassoModelChoice.Workshop )
		{
			var package = await Package.FetchAsync( choice.Ident, false );
			if ( request.Cancelled || package is null || package.TypeName != "model" )
			{
				request.Lasting = !request.Cancelled && package is not null;
				Done( request, "It isn't a model on sbox.game" );
				return;
			}
			request.Megabytes = package.FileSize;
			if ( package.FileSize > MostMegabytes )
			{
				request.Lasting = true;
				Done( request, "It is over " + (int)MostMegabytes + " MB" );
				return;
			}
			await package.MountAsync( false );
			var primary = package.PrimaryAsset ?? "";
			if ( request.Cancelled || primary == "" || !primary.ToLowerInvariant().EndsWith( ".vmdl" ) )
			{
				request.Lasting = !request.Cancelled;
				Done( request, "Its package has no model" );
				return;
			}
			var loaded = await Model.LoadAsync( primary );
			request.Model = loaded;
			Done( request, "" );
			return;
		}
		if ( choice.Source == PicassoModelChoice.Mount )
		{
			// The game's own way: its game mounted if it is installed here (nothing when already mounted), then the model;
			// a Source model's twin with its sequences first
			var game = PicassoModelChoice.GameOf( choice.Model );
			var mounting = new MountPrefabSpawner( "mount://" + game + "/picasso_mount.prefab" );
			await mounting.Loading;
			// Dropped meanwhile (the player left, a newer pick): no main-thread load for nothing
			if ( request.Cancelled )
			{
				Done( request, "It was dropped" );
				return;
			}
			var twin = PicassoModelsMounts.AnimatedTwin( choice.Model );
			if ( twin != "" )
			{
				var animated = new MountSpawner( twin, null );
				await animated.Loading;
				if ( animated.HasModel )
				{
					request.Model = animated.Model;
					Done( request, "" );
					return;
				}
			}
			if ( request.Cancelled )
			{
				Done( request, "It was dropped" );
				return;
			}
			var spawner = new MountSpawner( choice.Model, null );
			await spawner.Loading;
			request.Model = spawner.HasModel ? spawner.Model : null;
			request.Lasting = !spawner.HasModel;
			Done( request, spawner.HasModel ? "" : "That game isn't installed here" );
			return;
		}
		var model = await Model.LoadAsync( choice.Model );
		request.Model = model;
		Done( request, "" );
	}

	static void Done( PicassoModelsRequest request, string error )
	{
		request.Error = error ?? "";
		request.Done = true;
	}

	// ------------------------------------------------------------------ files

	void ReadFiles()
	{
		if ( _read ) return;
		_read = true;
		_picks = ReadPicks();
		// Paths saved by an earlier version, as they are called today; gone ones leave your lists
		System.Func<string, string> current = CurrentPath;
		if ( _picks.Migrate( current ) ) SavePicks();
		_verdicts = ReadCache();
	}

	// The games' scans on this machine, read once (they say how each game names its models today)
	PicassoModelsMountScans _scans;

	/// <summary>
	/// Today's path of model path <paramref name="path"/> saved earlier (a recent, a loadout, a server rule), by this
	/// machine's game scans: see <see cref="PicassoModelPaths.Current"/>; "" when its game no longer has it.
	/// </summary>
	public string CurrentPath( string path )
	{
		if ( _scans is null ) _scans = PicassoModelsMountLister.Kept();
		return PicassoModelPaths.Current( path, _scans );
	}

	static PicassoModelPicks ReadPicks()
	{
		PicassoModelPicks picks = null;
		if ( FileSystem.Data.FileExists( PicksPath ) )
		{
			try
			{
				picks = Json.Deserialize<PicassoModelPicks>( FileSystem.Data.ReadAllText( PicksPath ) );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso: couldn't read your model picks: {e.Message}" );
			}
		}
		if ( picks is null ) picks = new PicassoModelPicks();
		picks.Tidy();
		return picks;
	}

	static PicassoModelVerdicts ReadCache()
	{
		PicassoModelVerdicts verdicts = null;
		if ( FileSystem.Data.FileExists( CachePath ) )
		{
			try
			{
				verdicts = Json.Deserialize<PicassoModelVerdicts>( FileSystem.Data.ReadAllText( CachePath ) );
			}
			catch ( Exception )
			{
				verdicts = null;
			}
		}
		if ( verdicts is null ) verdicts = new PicassoModelVerdicts();
		verdicts.Tidy();
		return verdicts;
	}

	void SavePicks()
	{
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( PicksPath, Json.Serialize( _picks ) );
	}

	void SaveCache()
	{
		_cacheDirtyAt = -1f;
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( CachePath, Json.Serialize( _verdicts ) );
	}
}
