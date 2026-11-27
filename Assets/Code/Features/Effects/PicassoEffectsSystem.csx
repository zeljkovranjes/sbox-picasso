/// <summary>
/// Your effects: the library (shared by every character, saved to <c>picasso/effects.json</c>), what you wear from it,
/// and the effects running on your character while worn (and the one being edited, as a preview). Other players' worn
/// effects, heard over the network (see <see cref="PicassoAppearanceSystem"/>), run on their bodies too
/// (<see cref="ShowRemote"/>): at most <see cref="RemoteCap"/> each, on a smaller budget, ticked only on screen within
/// <see cref="PicassoAppearanceSight.EffectsRange"/>, hidden beyond it, let go beyond
/// <see cref="PicassoAppearanceSight.DetailRange"/>. Each frame, after the bodies are posed, it builds at most one of
/// your waiting effects, and at most one of everyone else's together (the network's one heavy step for other players);
/// every running one moves on within its instruction budget; a script compiles once, whoever wears it.
/// For outfits: <see cref="Export"/> / <see cref="Import"/>. For publishing one effect: <see cref="EffectCount"/>,
/// <see cref="EffectName"/>, <see cref="EffectPart"/>, <see cref="ExportEffect"/>, <see cref="ImportEffect"/>.
/// </summary>
public sealed class PicassoEffectsSystem : GameObjectSystem
{
	const string SaveFolder = "picasso";
	const string SavePath = "picasso/effects.json";
	const string PreviewId = "preview";

	/// <summary>How many script instructions one effect gets each frame (events, OnUpdate and particle functions together).</summary>
	public const int FrameBudget = 2000;
	/// <summary>The most a published effect's JSON is.</summary>
	public const int MaxShareLength = 32000;
	// The most compiled programs kept (by script): yours, the preview's and other players'
	const int MaxPrograms = 64;

	/// <summary>How many script instructions another player's effect gets each frame.</summary>
	public const int RemoteFrameBudget = 1000;
	/// <summary>The most of another player's worn effects run here.</summary>
	public const int RemoteCap = 4;
	/// <summary>The most of a held weapon's skin effects run (yours and each other player's).</summary>
	public const int WeaponCap = 4;
	// Why a run of yours runs (PicassoEffectRun.Role)
	const int WornRole = 0;
	const int WeaponRole = 1;
	const int TryOnRole = 2;
	// The id try-on runs carry
	const string TryOnId = "tryon";
	/// <summary>How long another player's effects are kept after the network lets them go (a death, a leave), so a respawn carries on with them.</summary>
	public const float KeepSeconds = 30f;
	/// <summary>The most effect events (keys, clicks) sent a second, and heard a second from one player.</summary>
	public const int SendsPerSecond = 6;
	public const int HeardPerSecond = 10;
	// The most characters of a weapon's name or a key in an event heard
	const int MaxHeardText = 24;
	// The furthest an event heard may be from its player's body
	const float MaxHeardReach = 20000f;

	List<PicassoEffectsRemote> _remotes = new List<PicassoEffectsRemote>();

	PicassoFxLibrary _fx = new PicassoFxLibrary();
	PicassoFxCompiler _compiler;
	PicassoEffectParts _parts = new PicassoEffectParts();
	Dictionary<string, PicassoFxProgram> _programs = new Dictionary<string, PicassoFxProgram>();
	List<PicassoEffectRun> _runs = new List<PicassoEffectRun>();
	PicassoFxBody _body = new PicassoFxBody();
	PlayerController _player;
	string _previewSource;

	// You, watched for your effects' events; where hits land on bodies; your budget left this frame
	PicassoFxHitParts _hits = new PicassoFxHitParts();
	PicassoFxActor _me;
	PicassoFxAllowance _allowance = new PicassoFxAllowance();
	PicassoEffectSkinHook _skinHook = new PicassoEffectSkinHook();
	int _skinStamp;
	// The keys OnKey hears: letters and numbers
	List<string> _keys = new List<string>();
	// Events sent in the second since _sentSince
	int _sent;
	float _sentSince;
	// The server's rules as last applied (their version), and your budget and scripts under them
	int _rulesVersion = -1;
	PicassoAdminBudget _ownBudget;
	bool _ownScripts = true;
	// The library ids of the held weapon's shown skin effects (ShowWeaponEffects): run while held, never saved or worn
	List<string> _weaponIds = new List<string>();
	// An outfit's effects tried on (TryOnOutfit) in place of the worn ones, and its JSON; null while not trying one on
	List<string> _tryOnSources;
	string _tryOnJson;

	/// <summary>Your effects and what you wear. Change it through this system's methods, which save.</summary>
	public PicassoEffectLibrary Library { get; private set; } = new PicassoEffectLibrary();

	/// <summary>The library of names scripts can use (for the editor).</summary>
	public PicassoFxLibrary Names => _fx;

	/// <summary>The preview being run while the code editor is open, or null.</summary>
	public PicassoEffectRun Preview { get; private set; }

	/// <summary>The id of the effect open in the code editor, whose worn copy steps aside for the preview; null for none.</summary>
	public string Editing { get; set; }

	public PicassoEffectsSystem( Scene scene ) : base( scene )
	{
		_compiler = new PicassoFxCompiler( _fx );
		_me = new PicassoFxActor( "", true, _hits );
		var letters = "abcdefghijklmnopqrstuvwxyz0123456789";
		for ( int i = 0; i < letters.Length; i++ ) _keys.Add( letters.Substring( i, 1 ) );
		Load();
		// After the animation has posed the body, so effects ride their joints where they are this frame
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 2, Apply, "PicassoEffects" );
	}

	/// <summary>The local player's controller, or null while there is none.</summary>
	public PlayerController Player
	{
		get
		{
			if ( !_player.IsValid() ) _player = Scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
			return _player.IsValid() ? _player : null;
		}
	}

	// ---- The library

	public int EffectCount => Library.Effects.Count;

	public string EffectName( int index ) => Valid( index ) ? Library.Effects[index].Name : "";

	/// <summary>The library's effects' names, in order.</summary>
	public List<string> EffectNames() => Library.Effects.Select( x => x.Name ).ToList();

	/// <summary>The body part effect <paramref name="index"/> is on: "head", "face", "torso", "arms", "hands", "legs" or "feet"; "" for several.</summary>
	public string EffectPart( int index ) => Valid( index ) ? Library.Effects[index].Part : "";

	public string EffectSource( int index ) => Valid( index ) ? Library.Effects[index].Source : "";

	public bool IsWorn( int index ) => Library.IsWorn( index );

	bool Valid( int index ) => index >= 0 && index < Library.Effects.Count;

	/// <summary>Adds an effect to the library; returns its index, or -1 when it is full.</summary>
	public int Create( string name, string source )
	{
		var index = Library.Add( name, source, NewId() );
		if ( index < 0 ) return -1;
		Library.Effects[index].Part = _parts.Of( source );
		Save();
		return index;
	}

	/// <summary>
	/// A copy of effect <paramref name="index"/>, named as a copy; its index or -1 when the library is full. The copy's
	/// script starts with a <c>// A copy of …</c> line, so the library (which keeps a script once) keeps both.
	/// </summary>
	public int Duplicate( int index )
	{
		if ( !Valid( index ) ) return -1;
		var effect = Library.Effects[index];
		return Create( effect.Name + " copy", "// A copy of " + effect.Name + "\n" + effect.Source );
	}

	public void Remove( int index )
	{
		Library.Remove( index );
		Save();
	}

	/// <summary>
	/// Puts back an effect <see cref="Remove"/> took (Undo): the same id, name and script at <paramref name="index"/>,
	/// worn again when <paramref name="worn"/> and there is room. Its index, or -1 when the library is full; the existing
	/// one when the library has its script again meanwhile.
	/// </summary>
	public int Restore( PicassoEffect effect, int index, bool worn )
	{
		if ( effect is null ) return -1;
		var existing = Library.IndexOfSource( effect.Source );
		if ( existing >= 0 ) return existing;
		if ( Library.Effects.Count >= PicassoEffectLibrary.MaxEffects || Library.IndexOf( effect.Id ) >= 0 ) return -1;
		index = Math.Clamp( index, 0, Library.Effects.Count );
		Library.Effects.Insert( index, effect );
		if ( worn ) Library.Wear( index );
		Save();
		return index;
	}

	public void Rename( int index, string name )
	{
		if ( !Valid( index ) ) return;
		Library.Effects[index].Name = PicassoEffectLibrary.CleanName( name );
		Save();
	}

	/// <summary>Sets effect <paramref name="index"/>'s script; a worn one restarts with it.</summary>
	public void SetSource( int index, string source )
	{
		if ( !Valid( index ) ) return;
		var effect = Library.Effects[index];
		if ( effect.Source == source ) return;
		effect.Source = source ?? "";
		effect.Part = _parts.Of( effect.Source );
		Save();
	}

	/// <summary>Puts effect <paramref name="index"/> on; returns why not, or null when it is on.</summary>
	public string Wear( int index )
	{
		var why = Library.CantWear( index );
		if ( why is not null ) return why;
		Library.Wear( index );
		Save();
		return null;
	}

	public void TakeOff( int index )
	{
		Library.TakeOff( index );
		Save();
	}

	/// <summary>The running copy of effect <paramref name="index"/> while worn, or null.</summary>
	public PicassoEffectRun RunOf( int index )
	{
		if ( !Valid( index ) ) return null;
		var id = Library.Effects[index].Id;
		foreach ( var run in _runs ) if ( run.Id == id && run.Role == WornRole ) return run;
		return null;
	}

	/// <summary>Compiles <paramref name="source"/> (kept, so the same script compiles once).</summary>
	public PicassoFxProgram Compile( string source )
	{
		source = source ?? "";
		if ( _programs.ContainsKey( source ) ) return _programs[source];
		if ( _programs.Count >= MaxPrograms ) _programs.Clear();
		var program = _compiler.Compile( source );
		_programs[source] = program;
		return program;
	}

	// ---- Preview

	/// <summary>Runs <paramref name="source"/> on your character as a preview (the code editor's), replacing the last preview; worn effects keep running.</summary>
	public void ShowPreview( string source )
	{
		if ( Preview is not null && _previewSource == source ) return;
		StopPreview();
		_previewSource = source;
		Preview = new PicassoEffectRun( PreviewId, source, Compile( source ) );
	}

	public void StopPreview()
	{
		if ( Preview is not null ) Preview.Stop();
		Preview = null;
		_previewSource = null;
	}

	// ---- Weapon effects

	/// <summary>
	/// The held weapon's shown skin effects, by library name (unknown names are skipped; at most <see cref="WeaponCap"/>;
	/// empty or null: none). They run on your character while held, placed by their own script's <c>Effect.Joint</c>
	/// (<c>Joint.Weapon</c>, <c>Joint.Muzzle</c> …), are never saved nor listed as worn (one you also wear runs once), and
	/// go to other players with your worn effects, marked as the weapon's. Call it when the held weapon, its shown skin
	/// or a try-on changes, not every frame.
	/// </summary>
	public void ShowWeaponEffects( List<string> names )
	{
		var ids = new List<string>();
		if ( names is not null )
		{
			foreach ( var name in names )
			{
				if ( ids.Count >= WeaponCap ) break;
				var index = IndexOfName( name );
				if ( index < 0 ) continue;
				var id = Library.Effects[index].Id;
				if ( !ids.Contains( id ) ) ids.Add( id );
			}
		}

		if ( SameIds( ids, _weaponIds ) ) return;
		_weaponIds = ids;
		// The network sends the effects section again
		Changes++;
	}

	/// <summary>The names of the weapon effects shown now (<see cref="ShowWeaponEffects"/>), for checks.</summary>
	public List<string> WeaponEffectNames()
	{
		var names = new List<string>();
		foreach ( var id in _weaponIds )
		{
			var index = Library.IndexOf( id );
			if ( index >= 0 ) names.Add( Library.Effects[index].Name );
		}
		return names;
	}

	// The first library effect named name, or -1
	int IndexOfName( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return -1;
		for ( int i = 0; i < Library.Effects.Count; i++ )
			if ( Library.Effects[i].Name == name ) return i;
		return -1;
	}

	static bool SameIds( List<string> a, List<string> b )
	{
		if ( a.Count != b.Count ) return false;
		for ( int i = 0; i < a.Count; i++ )
			if ( a[i] != b[i] ) return false;
		return true;
	}

	// Whether library effect id runs as a weapon effect: shown by the weapon and not running as worn (a worn one runs once)
	bool WeaponRuns( string id ) => _weaponIds.Contains( id ) && (_tryOnSources is not null || !Library.Worn.Contains( id ));

	// ---- Trying an outfit's effects on

	/// <summary>Whether an outfit's effects are being tried on (<see cref="TryOnOutfit"/>).</summary>
	public bool IsTryingOnOutfit => _tryOnSources is not null;

	/// <summary>
	/// Runs exactly the effects in <paramref name="json"/> (<see cref="Export"/>'s form) on your character in place of
	/// the worn ones, as previews: nothing is saved, added to the library, or sent to other players (they keep seeing
	/// what you wear). Each call replaces the last; the same JSON again costs nothing. Invalid or empty JSON tries on
	/// nothing (your worn effects step aside all the same). <see cref="StopTryOnOutfit"/> brings the worn ones back.
	/// </summary>
	public void TryOnOutfit( string json )
	{
		json = json ?? "";
		if ( _tryOnSources is not null && _tryOnJson == json ) return;
		var sources = new List<string>();
		var outfit = json == "" ? null : ParseOutfit( json );
		if ( outfit is not null && outfit.Effects is not null )
		{
			foreach ( var share in outfit.Effects )
			{
				if ( sources.Count >= PicassoEffectLibrary.MaxWorn ) break;
				if ( share is null || string.IsNullOrWhiteSpace( share.Source ) || share.Source.Length > PicassoFxCompiler.MaxSourceLength ) continue;
				if ( !sources.Contains( share.Source ) ) sources.Add( share.Source );
			}
		}

		_tryOnJson = json;
		_tryOnSources = sources;
	}

	/// <summary>Ends <see cref="TryOnOutfit"/>: the outfit's effects stop and your worn ones run again.</summary>
	public void StopTryOnOutfit()
	{
		_tryOnSources = null;
		_tryOnJson = null;
	}

	// ---- Running

	void Apply()
	{
		// Every scene gets this system: only the game's scene has your character
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		Rules();

		var heavy = false;
		var dt = Time.Delta;
		var camera = Scene.Camera;
		var player = Player;
		var renderer = player is null ? null : player.Renderer;
		_me.Follow( player, renderer );
		_me.Poll();
		if ( _body.Use( renderer ) )
		{
			Sync();
			_body.UseWeapon( _me.Held is not null && _me.Held.IsValid(), _me.WeaponAt, _me.Weapon.Muzzle );
			_me.PollClicks();
			if ( OwnListens( PicassoFxEvent.Key ) ) _me.PollKeys( _keys );
			SendMine();
			_allowance.Reset( _ownBudget );
			foreach ( var run in _runs ) heavy = Step( run, heavy, _body, _me, camera, dt, FrameBudget, _allowance );
			if ( Preview is not null )
			{
				Preview.ScriptsRun = OwnScripts( Preview.Source );
				heavy = Step( Preview, heavy, _body, _me, camera, dt, FrameBudget, _allowance );
			}
		}

		_skinStamp = ShowSkin( "", player is null ? null : player.GameObject, _runs, null, Preview, _skinStamp );
		_me.Clear();
		_me.ClickShot = null;

		if ( _remotes.Count == 0 ) return;
		var network = Scene.GetSystem<PicassoAppearanceSystem>();
		var now = RealTime.Now;
		for ( int i = _remotes.Count - 1; i >= 0; i-- )
		{
			var remote = _remotes[i];
			if ( remote.ForgottenAt >= 0f && now - remote.ForgottenAt > KeepSeconds ) Drop( i );
			else StepRemote( remote, heavy, network, camera, dt );
		}
	}

	// Builds a run if nothing heavy happened yet this frame, else moves it on; returns whether something heavy happened
	bool Step( PicassoEffectRun run, bool heavy, PicassoFxBody body, PicassoFxActor actor, CameraComponent camera, float dt, int budget, PicassoFxAllowance allowance )
	{
		if ( run.IsBuilt )
		{
			run.Tick( body, actor, camera, dt, budget, allowance );
			return heavy;
		}

		if ( heavy ) return true;
		run.Build( _fx, Scene );
		return true;
	}

	// Whether any of your runs (or the preview) has a function for events of kind
	bool OwnListens( int kind )
	{
		for ( int i = 0; i < _runs.Count; i++ )
			if ( _runs[i].Listens( kind ) ) return true;
		return Preview is not null && Preview.Listens( kind );
	}

	// ---- The server's rules

	// Your effects budget and whether your scripts run, and other players', again whenever the rules change
	void Rules()
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null || rules.Version == _rulesVersion ) return;
		_rulesVersion = rules.Version;
		var me = Connection.Local;
		_ownBudget = me is null ? null : rules.BudgetFor( me );
		foreach ( var run in _runs ) run.ScriptsRun = OwnScripts( run.Source );

		foreach ( var remote in _remotes )
		{
			var who = rules.Find( remote.Id );
			if ( who is null ) continue;
			remote.Budget = rules.BudgetFor( who );
			remote.ScriptsRun = rules.ScriptRuns( who, Math.Max( Longest( remote.Sources ), Longest( remote.WeaponSources ) ) );
			foreach ( var run in remote.Runs ) run.ScriptsRun = remote.ScriptsRun;
			foreach ( var run in remote.WeaponRuns ) run.ScriptsRun = remote.ScriptsRun;
		}
	}

	// Whether a script of yours runs under the server's rules (the host's always does)
	bool OwnScripts( string source )
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var me = Connection.Local;
		return rules is null || me is null || rules.ScriptRuns( me, (source ?? "").Length );
	}

	static int Longest( List<string> sources )
	{
		var longest = 0;
		foreach ( var source in sources ) longest = Math.Max( longest, source.Length );
		return longest;
	}

	// ---- Skin changes

	// Puts what a player's runs change on their skin (Skin.Part) on them, when it changed (a stamp of the runs and their
	// skins' versions): body parts as paints over their look, other parts to the item skins. Returns the new stamp.
	// more (another list of runs) and preview may be null.
	int ShowSkin( string id, GameObject player, List<PicassoEffectRun> runs, List<PicassoEffectRun> more, PicassoEffectRun preview, int shown )
	{
		var stamp = 17;
		for ( int i = 0; i < runs.Count; i++ ) stamp = stamp * 31 + runs[i].Effect.Skin.Version + 1;
		if ( more is not null )
			for ( int i = 0; i < more.Count; i++ ) stamp = stamp * 31 + more[i].Effect.Skin.Version + 3;
		if ( preview is not null ) stamp = stamp * 31 + preview.Effect.Skin.Version + 7;
		if ( stamp == shown ) return shown;

		var paints = new List<PicassoPaint>();
		var items = new List<PicassoFxSkinPart>();
		for ( int i = 0; i < runs.Count; i++ ) Collect( runs[i].Effect.Skin, paints, items );
		if ( more is not null )
			for ( int i = 0; i < more.Count; i++ ) Collect( more[i].Effect.Skin, paints, items );
		if ( preview is not null ) Collect( preview.Effect.Skin, paints, items );

		var looks = Scene.GetSystem<PicassoLookSystem>();
		if ( looks is not null ) looks.SetEffectPaints( id, paints );
		_skinHook.ShowItems( Scene, id, player, items );
		return stamp;
	}

	// A skin's changed parts: body parts as paints (a later effect's over an earlier's), the rest for the item skins
	static void Collect( PicassoFxSkin skin, List<PicassoPaint> paints, List<PicassoFxSkinPart> items )
	{
		foreach ( var part in skin.Parts )
		{
			if ( !part.IsSet() ) continue;
			var piece = PicassoFxSkin.PaintOf( part.Name );
			if ( piece == "" )
			{
				items.Add( part );
				continue;
			}

			for ( int i = paints.Count - 1; i >= 0; i-- )
				if ( paints[i].Part == piece ) paints.RemoveAt( i );
			var paint = new PicassoPaint();
			paint.Part = piece;
			paint.Finish = part.Finish != "" ? part.Finish : null;
			paint.Tint = -1f;
			if ( part.HasColour ) Tint( paint, part.Colour );
			paints.Add( paint );
		}
	}

	// A colour as a paint's hue (0 to 1 round the wheel) and tint (how strong the colour is)
	static void Tint( PicassoPaint paint, Color c )
	{
		var max = MathF.Max( c.r, MathF.Max( c.g, c.b ) );
		var min = MathF.Min( c.r, MathF.Min( c.g, c.b ) );
		var spread = max - min;
		var hue = 0f;
		if ( spread > 0.0001f )
		{
			if ( max == c.r ) hue = ((c.g - c.b) / spread) % 6f;
			else if ( max == c.g ) hue = (c.b - c.r) / spread + 2f;
			else hue = (c.r - c.g) / spread + 4f;
			hue /= 6f;
			if ( hue < 0f ) hue += 1f;
		}

		paint.Hue = hue;
		paint.Tint = max <= 0f ? 0f : Math.Clamp( spread / max, 0f, 1f );
	}

	// ---- Events other players' copies of your effects need, that the engine doesn't relay (keys, clicks' shots)

	void SendMine()
	{
		var click = _me.ClickShot;
		if ( click is not null && (OwnListens( PicassoFxEvent.Shoot ) || OwnListens( PicassoFxEvent.Hit )) )
			Send( PicassoFxEvent.Shoot, click.From, click.To, click.Struck, click.Text );

		for ( int i = 0; i < _me.EventCount; i++ )
		{
			var e = _me.Events[i];
			if ( e.Kind == PicassoFxEvent.Key ) Send( PicassoFxEvent.Key, Vector3.Zero, Vector3.Zero, false, e.Text );
		}
	}

	// At most SendsPerSecond a second, unreliable, only while networked and only with your appearance object
	void Send( int kind, Vector3 from, Vector3 to, bool hit, string text )
	{
		if ( !Networking.IsActive ) return;
		var now = RealTime.Now;
		if ( now - _sentSince >= 1f )
		{
			_sentSince = now;
			_sent = 0;
		}
		if ( _sent >= SendsPerSecond ) return;

		var network = Scene.GetSystem<PicassoAppearanceSystem>();
		var net = network is null ? null : network.Mine;
		if ( net is null || !net.IsValid() ) return;
		_sent++;
		net.FxEvent( kind, from, to, hit, text ?? "" );
	}

	/// <summary>
	/// An effect event <paramref name="owner"/> sent (see <see cref="PicassoAppearanceNet.FxEvent"/>): taken only from
	/// that player (<paramref name="caller"/>), at most <see cref="HeardPerSecond"/> a second, short, near their body,
	/// and only while their effects run here (on screen, near); handed to their runs next frame.
	/// </summary>
	public void Heard( string owner, Connection caller, int kind, Vector3 from, Vector3 to, bool hit, string text )
	{
		if ( caller is null || caller.Id.ToString() != owner ) return;
		if ( Connection.Local is not null && owner == Connection.Local.Id.ToString() ) return;
		var index = RemoteIndex( owner );
		if ( index < 0 ) return;
		var remote = _remotes[index];
		if ( remote.ForgottenAt >= 0f || remote.Actor is null || remote.Sight is null || !remote.Sight.RunsEffects ) return;
		text = text ?? "";
		if ( text.Length > MaxHeardText ) return;

		var now = RealTime.Now;
		if ( now - remote.HeardSince >= 1f )
		{
			remote.HeardSince = now;
			remote.Heard = 0;
		}
		if ( ++remote.Heard > HeardPerSecond ) return;

		if ( kind == PicassoFxEvent.Key )
		{
			var e = remote.Actor.Add( PicassoFxEvent.Key );
			if ( e is not null ) e.Text = text.ToLowerInvariant();
			return;
		}

		if ( kind != PicassoFxEvent.Shoot || !remote.Body.IsValid() ) return;
		var at = remote.Body.WorldPosition;
		if ( (from - at).Length > MaxHeardReach || (to - at).Length > MaxHeardReach ) return;
		remote.Actor.Shot( text.ToLowerInvariant(), from, to, hit, "" );
	}

	// ---- Hurts, hits and kills (see PicassoFxPlayerEvents: the game tells every machine)

	/// <summary><paramref name="victim"/> (a player's object) was hurt at <paramref name="at"/>; their effects get OnHurt.</summary>
	public void Damaged( GameObject victim, Vector3 at, float damage, bool head )
	{
		var actor = ActorOf( victim );
		if ( actor is not null ) actor.Hurt( at, damage, head );
	}

	/// <summary><paramref name="victim"/> died at the hands of <paramref name="killer"/>; the killer's effects get OnKill (not for killing yourself).</summary>
	public void Died( GameObject victim, GameObject killer )
	{
		if ( !killer.IsValid() || (victim.IsValid() && victim.Id == killer.Id) ) return;
		var actor = ActorOf( killer );
		if ( actor is not null ) actor.Add( PicassoFxEvent.Kill );
	}

	// The watched player whose object is (or holds) o
	PicassoFxActor ActorOf( GameObject o )
	{
		if ( !o.IsValid() ) return null;
		var controller = o.Components.GetInAncestorsOrSelf<PlayerController>();
		if ( !controller.IsValid() ) return null;
		if ( _me.Controller.IsValid() && _me.Controller.Id == controller.Id ) return _me;
		foreach ( var remote in _remotes )
			if ( remote.Actor is not null && remote.Actor.Controller.IsValid() && remote.Actor.Controller.Id == controller.Id ) return remote.Actor;
		return null;
	}

	// ---- Other players

	// Another player's effects. Let go beyond the detail range (made again when they come back), hidden beyond the
	// effects range or while they have no body, not ticked off screen. Their runs start and build one at a time, each a
	// heavy step (unless the script is compiled already) taken from the network's one a frame for other players, and
	// only when yours left the frame free; then they move on, each in the smaller budget
	void StepRemote( PicassoEffectsRemote remote, bool heavy, PicassoAppearanceSystem network, CameraComponent camera, float dt )
	{
		var sight = remote.Sight;
		if ( !sight.Kept )
		{
			Stop( remote );
			return;
		}

		var actor = remote.Actor;
		actor.Follow( remote.Player, remote.Body );
		actor.Poll();
		var hasBody = remote.Fx.Use( remote.Body );
		var hidden = !sight.ShowsEffects || !hasBody;
		if ( hidden != remote.Hidden )
		{
			remote.Hidden = hidden;
			for ( int i = 0; i < remote.Runs.Count; i++ ) remote.Runs[i].Show( !hidden );
			for ( int i = 0; i < remote.WeaponRuns.Count; i++ ) remote.WeaponRuns[i].Show( !hidden );
		}

		if ( sight.RunsEffects && hasBody )
		{
			// Worn effects start first, then the weapon's
			if ( !heavy && remote.ForgottenAt < 0f )
			{
				if ( remote.Runs.Count < remote.Sources.Count ) StartRemote( remote, remote.Sources, remote.Runs, network );
				else if ( remote.WeaponRuns.Count < remote.WeaponSources.Count ) StartRemote( remote, remote.WeaponSources, remote.WeaponRuns, network );
			}

			remote.Fx.UseWeapon( actor.Held is not null && actor.Held.IsValid(), actor.WeaponAt, actor.Weapon.Muzzle );
			remote.Allowance.Reset( remote.Budget );
			TickRemote( remote.Runs, remote, heavy, network, camera, dt );
			TickRemote( remote.WeaponRuns, remote, heavy, network, camera, dt );

			var player = remote.Player.IsValid() ? remote.Player.GameObject : null;
			remote.SkinStamp = ShowSkin( remote.Id, player, remote.Runs, remote.WeaponRuns, null, remote.SkinStamp );
		}

		actor.Clear();
	}

	// Starts the next of a player's scripts not running yet (compiling it is the network's heavy step, unless compiled already)
	void StartRemote( PicassoEffectsRemote remote, List<string> sources, List<PicassoEffectRun> runs, PicassoAppearanceSystem network )
	{
		var source = sources[runs.Count];
		if ( !_programs.ContainsKey( source ) && !network.TakeHeavy() ) return;
		var made = new PicassoEffectRun( remote.Id, source, Compile( source ) );
		made.ScriptsRun = remote.ScriptsRun;
		runs.Add( made );
	}

	// Moves a player's built runs on, and builds one (the heavy step) when the frame allows
	void TickRemote( List<PicassoEffectRun> runs, PicassoEffectsRemote remote, bool heavy, PicassoAppearanceSystem network, CameraComponent camera, float dt )
	{
		for ( int i = 0; i < runs.Count; i++ )
		{
			var run = runs[i];
			if ( run.IsBuilt ) run.Tick( remote.Fx, remote.Actor, camera, dt, RemoteFrameBudget, remote.Allowance );
			else if ( !heavy && network.TakeHeavy() ) run.Build( _fx, Scene );
		}
	}

	static void Stop( PicassoEffectsRemote remote )
	{
		StopRuns( remote.Runs );
		StopRuns( remote.WeaponRuns );
		remote.Hidden = false;
	}

	static void StopRuns( List<PicassoEffectRun> runs )
	{
		for ( int i = 0; i < runs.Count; i++ ) runs[i].Stop();
		runs.Clear();
	}

	// Stops another player's effects for good: runs, their listener, their skin changes
	void Drop( int index )
	{
		var remote = _remotes[index];
		Stop( remote );
		if ( remote.Actor is not null ) remote.Actor.Forget();
		if ( remote.SkinStamp != 0 )
		{
			var looks = Scene.GetSystem<PicassoLookSystem>();
			if ( looks is not null ) looks.SetEffectPaints( remote.Id, null );
			_skinHook.ShowItems( Scene, remote.Id, remote.Player.IsValid() ? remote.Player.GameObject : null, new List<PicassoFxSkinPart>() );
		}
		_remotes.RemoveAt( index );
	}

	/// <summary>
	/// Runs another player's worn effects (<paramref name="sources"/>, their scripts; the first <see cref="RemoteCap"/>
	/// only) and their held weapon's shown skin effects (<paramref name="weaponSources"/>; the first
	/// <see cref="WeaponCap"/>) on their <paramref name="body"/> from now on, in place of the last shown for
	/// <paramref name="id"/>; both null or empty stops them. The same worn scripts on a new body (a respawn) carry on, so
	/// their effects hear the respawn; another weapon's effects replace only the weapon's runs.
	/// <paramref name="player"/> (may be null) gives the scripts their inputs and events. <paramref name="sight"/>
	/// (theirs, kept up by the network) says when to run, hide or let them go. Under the server's rules,
	/// <paramref name="scriptsRun"/> false shows the effects as built (no events, OnUpdate or particle functions) and
	/// <paramref name="budget"/> (null: none) holds back their last layers and lights and thins their sprites.
	/// </summary>
	public void ShowRemote( string id, PlayerController player, SkinnedModelRenderer body, List<string> sources, List<string> weaponSources, PicassoAppearanceSight sight, bool scriptsRun, PicassoAdminBudget budget )
	{
		var worn = Capped( sources, RemoteCap );
		var weapon = Capped( weaponSources, WeaponCap );
		var showing = sight is not null && body.IsValid() && (worn.Count > 0 || weapon.Count > 0);
		var index = RemoteIndex( id );
		if ( index >= 0 )
		{
			var old = _remotes[index];
			if ( showing && SameIds( old.Sources, worn ) )
			{
				old.Player = player;
				old.Body = body;
				old.Sight = sight;
				old.ForgottenAt = -1f;
				old.Budget = budget;
				old.ScriptsRun = scriptsRun;
				if ( !SameIds( old.WeaponSources, weapon ) )
				{
					StopRuns( old.WeaponRuns );
					old.WeaponSources = weapon;
				}
				foreach ( var run in old.Runs ) run.ScriptsRun = scriptsRun;
				foreach ( var run in old.WeaponRuns ) run.ScriptsRun = scriptsRun;
				return;
			}

			Drop( index );
		}
		if ( !showing ) return;

		var remote = new PicassoEffectsRemote();
		remote.Id = id;
		remote.Player = player;
		remote.Body = body;
		remote.Sight = sight;
		remote.ScriptsRun = scriptsRun;
		remote.Budget = budget;
		remote.Actor = new PicassoFxActor( id, false, _hits );
		remote.Sources = worn;
		remote.WeaponSources = weapon;
		_remotes.Add( remote );
	}

	/// <summary>
	/// The network let <paramref name="id"/> go (they died, left, or changed character): their effects stay where they
	/// were for a while (what they did as they died plays out), hidden once the body is gone, and are stopped after
	/// <see cref="KeepSeconds"/> unless <see cref="ShowRemote"/> brings them back.
	/// </summary>
	public void ForgetRemote( string id )
	{
		var index = RemoteIndex( id );
		if ( index >= 0 && _remotes[index].ForgottenAt < 0f ) _remotes[index].ForgottenAt = RealTime.Now;
	}

	/// <summary>How many other players have effects here, and how many of one's are running, for checks.</summary>
	public int RemoteCount => _remotes.Count;
	public int RemoteRuns( string id )
	{
		var index = RemoteIndex( id );
		return index >= 0 ? _remotes[index].Runs.Count : 0;
	}

	/// <summary>How many of another player's weapon effects are running, for checks.</summary>
	public int RemoteWeaponRuns( string id )
	{
		var index = RemoteIndex( id );
		return index >= 0 ? _remotes[index].WeaponRuns.Count : 0;
	}

	int RemoteIndex( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return i;
		return -1;
	}

	// The first most usable scripts of sources (null: none)
	static List<string> Capped( List<string> sources, int most )
	{
		var kept = new List<string>();
		if ( sources is null ) return kept;
		for ( int i = 0; i < sources.Count && kept.Count < most; i++ )
			if ( sources[i] is not null && sources[i].Length <= PicassoFxCompiler.MaxSourceLength ) kept.Add( sources[i] );
		return kept;
	}

	// The runs follow what is worn (or the outfit tried on in its place) and the held weapon's effects: new ones start
	// (compiled now, one a frame), changed or gone ones stop. The effect being edited steps aside for its preview.
	void Sync()
	{
		var trying = _tryOnSources is not null;
		for ( int i = _runs.Count - 1; i >= 0; i-- )
		{
			var run = _runs[i];
			if ( run.Role == TryOnRole )
			{
				if ( trying && _tryOnSources.Contains( run.Source ) ) continue;
			}
			else
			{
				var index = Library.IndexOf( run.Id );
				var wanted = run.Role == WeaponRole ? WeaponRuns( run.Id ) : !trying && Library.IsWorn( index );
				if ( wanted && index >= 0 && Library.Effects[index].Source == run.Source && run.Id != Editing ) continue;
			}
			run.Stop();
			_runs.RemoveAt( i );
		}

		if ( trying )
		{
			foreach ( var source in _tryOnSources )
			{
				if ( Running( TryOnRole, TryOnId, source ) ) continue;
				Start( TryOnId, source, TryOnRole );
				return;
			}
		}
		else if ( StartNext( Library.Worn, WornRole ) ) return;
		StartNext( _weaponIds, WeaponRole );
	}

	// Starts the first library effect of ids (worn or the weapon's) without its run; whether it started one
	bool StartNext( List<string> ids, int role )
	{
		foreach ( var id in ids )
		{
			if ( id == Editing || (role == WeaponRole && !WeaponRuns( id )) ) continue;
			var index = Library.IndexOf( id );
			if ( index < 0 ) continue;
			var source = Library.Effects[index].Source;
			if ( Running( role, id, source ) ) continue;
			Start( id, source, role );
			return true;
		}
		return false;
	}

	bool Running( int role, string id, string source )
	{
		foreach ( var run in _runs )
			if ( run.Role == role && run.Id == id && run.Source == source ) return true;
		return false;
	}

	void Start( string id, string source, int role )
	{
		var made = new PicassoEffectRun( id, source, Compile( source ) );
		made.Role = role;
		made.ScriptsRun = OwnScripts( source );
		_runs.Add( made );
	}

	// ---- Outfits and sharing

	/// <summary>The effects you wear now, as JSON for an outfit: their names and scripts.</summary>
	public string Export() => ExportFirst( int.MaxValue );

	/// <summary>The first <paramref name="most"/> effects you wear, as <see cref="Export"/> writes them (the network sends <see cref="RemoteCap"/>).</summary>
	public string ExportFirst( int most )
	{
		var outfit = new PicassoEffectsOutfit();
		foreach ( var id in Library.Worn )
		{
			if ( outfit.Effects.Count >= most ) break;
			var index = Library.IndexOf( id );
			if ( index >= 0 ) outfit.Effects.Add( Share( Library.Effects[index] ) );
		}

		return Json.Serialize( outfit );
	}

	/// <summary>
	/// What other players get of your effects (<see cref="PicassoAppearanceEffects"/>): the first <see cref="RemoteCap"/>
	/// you wear (never an outfit tried on) and the held weapon's shown effects not among them (<see cref="WeaponCap"/>);
	/// "" for none.
	/// </summary>
	public string ExportShown()
	{
		var shown = new PicassoAppearanceEffects();
		var sent = new List<string>();
		foreach ( var id in Library.Worn )
		{
			if ( shown.Effects.Count >= RemoteCap ) break;
			var index = Library.IndexOf( id );
			if ( index < 0 ) continue;
			shown.Effects.Add( Share( Library.Effects[index] ) );
			sent.Add( id );
		}

		foreach ( var id in _weaponIds )
		{
			if ( shown.Weapon.Count >= WeaponCap ) break;
			var index = Library.IndexOf( id );
			if ( index < 0 || sent.Contains( id ) ) continue;
			shown.Weapon.Add( Share( Library.Effects[index] ) );
		}

		if ( shown.Effects.Count == 0 && shown.Weapon.Count == 0 ) return "";
		return Json.Serialize( shown );
	}

	/// <summary>
	/// Wears exactly the effects in <paramref name="json"/> (from <see cref="Export"/>): each one already in the library
	/// (same name and script) is reused, any other is added to it. Empty or invalid JSON takes everything off.
	/// </summary>
	public void Import( string json )
	{
		Library.Worn.Clear();
		var outfit = ParseOutfit( json );
		if ( outfit is not null && outfit.Effects is not null )
		{
			foreach ( var share in outfit.Effects )
			{
				if ( share is null || share.Source is null || share.Source.Length > PicassoFxCompiler.MaxSourceLength ) continue;
				var index = Library.IndexOfSame( PicassoEffectLibrary.CleanName( share.Name ), share.Source );
				if ( index < 0 )
				{
					index = Library.Add( share.Name, share.Source, NewId() );
					if ( index < 0 ) continue;
					Library.Effects[index].Part = _parts.Of( share.Source );
				}

				Library.Wear( index );
			}
		}

		Save();
	}

	/// <summary>Library effect <paramref name="index"/> as JSON to publish (under 32 KB), or "" for no such effect.</summary>
	public string ExportEffect( int index )
	{
		if ( !Valid( index ) ) return "";
		var json = Json.Serialize( Share( Library.Effects[index] ) );
		return json.Length <= MaxShareLength ? json : "";
	}

	/// <summary>
	/// Adds a published effect (from <see cref="ExportEffect"/>) to the library; returns its index (the existing one if
	/// the library has it already), or -1 when the JSON is invalid, too big, its script doesn't compile, or the library
	/// is full.
	/// </summary>
	public int ImportEffect( string json )
	{
		if ( json is null || json.Length > MaxShareLength ) return -1;
		var share = ParseShare( json );
		if ( share is null || string.IsNullOrWhiteSpace( share.Source ) || share.Source.Length > PicassoFxCompiler.MaxSourceLength ) return -1;
		if ( !Compile( share.Source ).IsGood ) return -1;

		var name = PicassoEffectLibrary.CleanName( share.Name );
		var existing = Library.IndexOfSame( name, share.Source );
		return existing >= 0 ? existing : Create( name, share.Source );
	}

	static PicassoEffectShare Share( PicassoEffect effect )
	{
		var share = new PicassoEffectShare();
		share.Name = effect.Name;
		share.Source = effect.Source;
		return share;
	}

	// Scripts can't declare generic methods, so one reader per shape of JSON
	static PicassoEffectsOutfit ParseOutfit( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoEffectsOutfit>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read an outfit's effects ({json.Length} characters): {e.Message}" );
			return null;
		}
	}

	static PicassoEffectShare ParseShare( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoEffectShare>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read a published effect ({json.Length} characters): {e.Message}" );
			return null;
		}
	}

	static string NewId() => Guid.NewGuid().ToString().Replace( "-", "" ).Substring( 0, 10 );

	// ---- Saving

	/// <summary>Bumped by every saved change, so pages know to redraw.</summary>
	public int Changes { get; private set; }

	/// <summary>Writes the library and what you wear to your local data.</summary>
	public void Save()
	{
		Changes++;
		FileSystem.Data.CreateDirectory( SaveFolder );
		FileSystem.Data.WriteAllText( SavePath, Json.Serialize( Library ) );
	}

	void Load()
	{
		if ( !FileSystem.Data.FileExists( SavePath ) )
		{
			// First time: a few examples to start from
			var examples = new PicassoEffectExamples();
			for ( int i = 0; i < examples.Names.Count; i++ ) Library.Add( examples.Names[i], examples.Sources[i], NewId() );
			foreach ( var effect in Library.Effects ) effect.Part = _parts.Of( effect.Source );
			return;
		}

		try
		{
			var saved = Json.Deserialize<PicassoEffectLibrary>( FileSystem.Data.ReadAllText( SavePath ) );
			if ( saved is null ) return;
			saved.Tidy();
			Library = saved;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read your saved effects ({SavePath}), starting empty: {e.Message}" );
		}
	}
}
