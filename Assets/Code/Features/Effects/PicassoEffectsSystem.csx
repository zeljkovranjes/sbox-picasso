/// <summary>
/// Your effects: the library (shared by every character, saved to <c>picasso/effects.json</c>), what you wear from it
/// (each character its own: switching character switches it, see <see cref="PicassoEffectLibrary.SwitchTo"/>), and the
/// effects running on your character while worn (and the one being edited, as a preview). Other players' worn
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
	public const int RemoteFrameBudget = PicassoFxCaps.RunFrame;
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
	// The id of the held weapon's skin script run (WeaponRole), and what goes before its script: a skin's layers start
	// at the muzzle (on the first line, so the script's line numbers stay; its own Effect.Joint comes later and wins)
	const string SkinScriptId = "weapon-skin";
	const string SkinScriptJoint = "Effect.Joint = Joint.Muzzle; ";
	// The least time between two skin changes reaching item skins (ShowSkin): 10 a second per player
	const float SkinItemsGap = 0.1f;
	/// <summary>How long another player's effects are kept after the network lets them go (a death, a leave), so a respawn carries on with them.</summary>
	public const float KeepSeconds = 30f;
	/// <summary>The most effect events (keys, clicks) sent a second, and heard a second from one player.</summary>
	public const int SendsPerSecond = 6;
	public const int HeardPerSecond = 10;

	List<PicassoEffectsRemote> _remotes = new List<PicassoEffectsRemote>();

	// The names scripts can use and the compiler over them: made on first use (Fx, Compiler), so a scene that never
	// runs an effect (a card's preview scene) never builds the tables
	PicassoFxLibrary _fx;
	PicassoFxCompiler _compiler;
	PicassoEffectParts _parts = new PicassoEffectParts();
	Dictionary<string, PicassoFxProgram> _programs = new Dictionary<string, PicassoFxProgram>();
	List<PicassoEffectRun> _runs = new List<PicassoEffectRun>();
	PicassoFxBody _body = new PicassoFxBody();
	PlayerController _player;
	// When the local player was last looked for while there was none (Player looks at most every PlayerLookSeconds)
	float _playerLookedAt = -1f;
	const float PlayerLookSeconds = 0.5f;
	string _previewSource;
	// A wear switch flipped: the runs follow what is worn only once the switches have been still this long, so flicking
	// one on and off quickly starts and stops nothing until the last state (2026-12-05, owner: spamming a switch froze
	// his game)
	const float WearSettleSeconds = 0.25f;
	float _settleUntil = -1f;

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
	// The held weapon's skin script as it runs (SkinScriptJoint first), "" for none; its run has the id SkinScriptId
	string _weaponScript = "";
	string _weaponScriptName = "";
	// When the item skins last took your effects' skin changes (ShowSkin), and the changes waiting for their turn
	float _skinItemsAt = -1f;
	List<PicassoFxSkinPart> _skinItemsWaiting;
	// ShowSkin's lists, reused: the body paints gathered (copied only when there are some) and your item changes
	List<PicassoPaint> _skinPaints = new List<PicassoPaint>();
	List<PicassoFxSkinPart> _skinItems = new List<PicassoFxSkinPart>();
	// An outfit's effects tried on (TryOnOutfit) in place of the worn ones, their overrides (one each), and its JSON;
	// null while not trying one on
	List<string> _tryOnSources;
	List<string> _tryOnParams;
	string _tryOnJson;
	// The character model the worn list was last moved to (PicassoCharacterWatch.Character); null before any body
	string _followed;

	/// <summary>
	/// Your effects and what you wear on the character you are on, read from <c>picasso/effects.json</c> (or the
	/// examples) the first time it is asked for. Change it through this system's methods, which save.
	/// </summary>
	public PicassoEffectLibrary Library
	{
		get
		{
			if ( _library is null ) Load();
			return _library;
		}
	}
	PicassoEffectLibrary _library;

	/// <summary>The library of names scripts can use (for the editor).</summary>
	public PicassoFxLibrary Names => Fx;

	PicassoFxLibrary Fx
	{
		get
		{
			if ( _fx is null ) _fx = new PicassoFxLibrary();
			return _fx;
		}
	}

	PicassoFxCompiler Compiler
	{
		get
		{
			if ( _compiler is null ) _compiler = new PicassoFxCompiler( Fx );
			return _compiler;
		}
	}

	/// <summary>The preview being run while the code editor is open, or null.</summary>
	public PicassoEffectRun Preview { get; private set; }

	/// <summary>This frame's totals (<see cref="PicassoFxCaps"/>): every other player's runs share them, and everyone's heat layers.</summary>
	public PicassoFxCaps Caps => _caps;
	PicassoFxCaps _caps = new PicassoFxCaps();

	/// <summary>The materials and pictures effects draw with, each loaded once in the background and kept (<see cref="PicassoFxResources"/>).</summary>
	public PicassoFxResources Files { get; private set; } = new PicassoFxResources();

	/// <summary>Plays every run's sounds here, under this listener's limits and mutes.</summary>
	public PicassoFxSoundPlayer Sounds { get; private set; } = new PicassoFxSoundPlayer();
	PicassoEffectsSoundChip _soundChip;
	PicassoEffectsEntityFx _entityFx;
	// Instructions the player being stepped has left this frame, and who goes first among the others
	int _playerLeft;
	int _remoteStart;
	// Who goes first among objects, scripted things stepped per spawner this frame, presets things play by name
	int _objectStart;
	Dictionary<string, int> _spawnerScripted = new Dictionary<string, int>();
	PicassoEffectPresets _thingPresets;

	/// <summary>The id of the effect open in the code editor, whose worn copy steps aside for the preview; null for none.</summary>
	public string Editing { get; set; }

	public PicassoEffectsSystem( Scene scene ) : base( scene )
	{
		_me = new PicassoFxActor( "", true, _hits );
		var letters = "abcdefghijklmnopqrstuvwxyz0123456789";
		for ( int i = 0; i < letters.Length; i++ ) _keys.Add( letters.Substring( i, 1 ) );
		// The library is read on first use (Library), not here: every scene gets this system, a card's preview too

		// Placed once the frame is final and before anything draws it, so effects sit on their joints in the frame that
		// renders: after the animation (UpdateBones), the camera's view and the view model (PreRender, Picasso's driver
		// included), and before the engine's sprite upload (SceneSpriteSystem, FinishUpdate 1) and particle step (0).
		// Drawn lines are built when placed (PicassoFxLines), as LineRenderer reads its points in PreRender, before this.
		// At order 2 every sprite and line drew where the joint was a frame before (measured 2026-11-28: 1.2 in walking,
		// 3.5 running, 6.4 jumping at 90 fps).
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, -1, Apply, "PicassoEffects" );
	}

	/// <summary>
	/// The local player's controller, or null while there is none: the character watch's when it has one, else looked
	/// for at most every <see cref="PlayerLookSeconds"/> (dead, spectating).
	/// </summary>
	public PlayerController Player
	{
		get
		{
			if ( _player.IsValid() ) return _player;
			var watch = Scene.GetSystem<PicassoCharacterWatch>();
			var watched = watch is null ? null : watch.Player;
			if ( watched is not null )
			{
				_player = watched;
				return _player;
			}
			var now = RealTime.Now;
			if ( _playerLookedAt >= 0f && now - _playerLookedAt < PlayerLookSeconds ) return null;
			_playerLookedAt = now;
			_player = null;
			foreach ( var controller in Scene.GetAllComponents<PlayerController>() )
			{
				if ( controller.IsProxy ) continue;
				_player = controller;
				break;
			}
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
		var copy = Create( effect.Name + " copy", "// A copy of " + effect.Name + "\n" + effect.Source );
		if ( copy >= 0 && copy != index ) SetParams( copy, effect.Params );
		return copy;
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
		FollowCharacter();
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

	/// <summary>Puts effect <paramref name="index"/> on the character you are on; returns why not, or null when it is on.</summary>
	public string Wear( int index )
	{
		FollowCharacter();
		var why = Library.CantWear( index );
		if ( why is not null ) return why;
		Library.Wear( index );
		_settleUntil = RealTime.Now + WearSettleSeconds;
		Save();
		return null;
	}

	public void TakeOff( int index )
	{
		FollowCharacter();
		Library.TakeOff( index );
		_settleUntil = RealTime.Now + WearSettleSeconds;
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

	/// <summary>The wearer's overrides of effect <paramref name="index"/>'s knobs (<see cref="PicassoFxParams"/>' text), "" for none.</summary>
	public string EffectParams( int index ) => Valid( index ) ? Library.Effects[index].Params ?? "" : "";

	/// <summary>
	/// Sets knob <paramref name="name"/> of effect <paramref name="index"/> to <paramref name="value"/>
	/// (<see cref="PicassoFxParams"/>' value form; "" gives it back the script's default) and saves; its worn run (and
	/// the code editor's preview of it) starts again with it.
	/// </summary>
	public void SetParam( int index, string name, string value )
	{
		if ( !Valid( index ) ) return;
		SetParams( index, PicassoFxParams.With( Library.Effects[index].Params, name ?? "", value ?? "" ) );
	}

	/// <summary>Sets every override of effect <paramref name="index"/> at once (cleaned; "" resets every knob), as <see cref="SetParam"/> does.</summary>
	public void SetParams( int index, string text )
	{
		if ( !Valid( index ) ) return;
		var effect = Library.Effects[index];
		text = PicassoFxParams.Clean( text );
		if ( effect.Params == text ) return;
		effect.Params = text;
		// The worn run starts again in Sync (its overrides no longer match); the preview of it here
		if ( Preview is not null && Editing is not null && effect.Id == Editing )
		{
			var source = _previewSource;
			StopPreview();
			ShowPreview( source );
		}
		Save();
	}

	/// <summary>
	/// The knobs effect <paramref name="index"/> declares (<c>Param( ... )</c>), as its worn run built them (while it is
	/// open in the code editor, as the preview did); null while none is built.
	/// </summary>
	public List<PicassoFxParam> DeclaredParams( int index )
	{
		var run = RunOf( index );
		if ( run is null && Valid( index ) && Editing is not null && Library.Effects[index].Id == Editing ) run = Preview;
		if ( run is null || !run.IsBuilt || run.Params is null ) return null;
		return run.Params.Declared;
	}

	/// <summary>Compiles <paramref name="source"/> (kept, so the same script compiles once).</summary>
	public PicassoFxProgram Compile( string source )
	{
		source = source ?? "";
		if ( _programs.ContainsKey( source ) ) return _programs[source];
		if ( _programs.Count >= MaxPrograms ) _programs.Clear();
		var program = Compiler.Compile( source );
		_programs[source] = program;
		return program;
	}

	// ---- Preview

	/// <summary>
	/// Runs <paramref name="source"/> on your character as a preview (the code editor's), replacing the last preview;
	/// worn effects keep running. The effect open in the code editor (<see cref="Editing"/>) lends it its overrides.
	/// </summary>
	public void ShowPreview( string source )
	{
		ShowPreviewWith( source, EditingParams() );
	}

	/// <summary>
	/// <see cref="ShowPreview"/> with <paramref name="overrides"/> (<see cref="PicassoFxParams"/>' text, cleaned; "" the
	/// script's defaults): a workshop effect tried on shows the knobs it was published with.
	/// </summary>
	public void ShowPreviewWith( string source, string overrides )
	{
		overrides = PicassoEffectsNetLimits.ParamsFit( overrides ) ? PicassoFxParams.Clean( overrides ) : "";
		if ( Preview is not null && _previewSource == source && Preview.ParamOverrides == overrides ) return;
		StopPreview();
		_previewSource = source;
		Preview = new PicassoEffectRun( PreviewId, source, Compile( source ) );
		Preview.ParamOverrides = overrides;
	}

	// The overrides of the effect open in the code editor, "" for none
	string EditingParams()
	{
		var index = Editing is null ? -1 : Library.IndexOf( Editing );
		return index >= 0 ? Library.Effects[index].Params : "";
	}

	public void StopPreview()
	{
		if ( Preview is not null ) Preview.Stop();
		Preview = null;
		_previewSource = null;
	}

	/// <summary>
	/// Makes the preview (<see cref="Preview"/>) hear <paramref name="name"/> at its next tick as if it happened (the
	/// effects workspace's event buttons): "shoot" (from the muzzle along the aim, 600 inches, no hit), "jump", "land"
	/// (falling at 400), "reload", "kill", "hit" and "hurt" (the torso, 25 damage), "death", "respawn", "crouch",
	/// "uncrouch", "sprint", "stopsprint", "startmoving", "stopmoving". Unknown names are ignored; no preview: nothing.
	/// While paused it is heard once the preview runs again.
	/// </summary>
	public void FirePreview( string name )
	{
		if ( Preview is not null ) Preview.Fire( name );
	}

	/// <summary>While true the preview stands still: its time, events, <c>OnUpdate</c> and sprites stop, and it stays drawn.</summary>
	public bool PreviewPaused { get; set; }

	/// <summary>
	/// While true your own runs and the preview are shown as in first person whatever the camera (the menu's
	/// first-person view has camera controls off): their layers on joints your first-person view can't see take
	/// <c>viewer</c>. Set it back to false when the preview ends.
	/// </summary>
	public bool PreviewFirstPerson { get; set; }

	/// <summary>
	/// Shows the whole previewed effect at once (<see cref="PicassoEffectRun.PreviewAll"/>): every layer as if its
	/// trigger were on, moments bursting again and again, its scripts hearing a round of events, trails drawn as
	/// ribbons, afterimages left behind. Your body stays as it is. Off by default.
	/// </summary>
	public bool PreviewAll { get; set; }

	// ---- Weapon effects

	/// <summary>
	/// The held weapon's shown skin effects, by library name (unknown names are skipped; empty or null: none), and its
	/// skin's script (<paramref name="script"/>, <see cref="PicassoItemLook.Script"/>; "" or null: none). They run on your
	/// character while held, placed by their own script's <c>Effect.Joint</c> (<c>Joint.Weapon</c>, <c>Joint.Muzzle</c>
	/// …; the skin's script starts at the muzzle), are never saved nor listed as worn (one you also wear runs once), and
	/// go to other players with your worn effects, marked as the weapon's (the script named
	/// <see cref="WeaponScriptName"/>). At most <see cref="WeaponCap"/> together, the script among them; a script longer
	/// than a script may be doesn't run. Call it when the held weapon, its shown skin or a try-on changes, not every
	/// frame: an unchanged script keeps running.
	/// </summary>
	public void ShowWeaponEffects( List<string> names, string script )
	{
		var run = script is null || script.Trim() == "" ? "" : SkinScriptJoint + script;
		if ( run.Length > PicassoFxCompiler.MaxSourceLength ) run = "";
		var name = run == "" ? "" : PicassoEffectLibrary.CleanName( WeaponScriptName == "" ? "Skin" : WeaponScriptName );
		var most = run == "" ? WeaponCap : WeaponCap - 1;
		var ids = new List<string>();
		if ( names is not null )
		{
			foreach ( var effect in names )
			{
				if ( ids.Count >= most ) break;
				var index = IndexOfName( effect );
				if ( index < 0 ) continue;
				var id = Library.Effects[index].Id;
				if ( !ids.Contains( id ) ) ids.Add( id );
			}
		}

		if ( SameIds( ids, _weaponIds ) && run == _weaponScript && name == _weaponScriptName ) return;
		_weaponIds = ids;
		_weaponScript = run;
		_weaponScriptName = name;
		// The network sends the effects section again
		Changes++;
	}

	/// <summary>What the held weapon's skin script is called when it goes to other players (the skin's name); set before <see cref="ShowWeaponEffects"/>.</summary>
	public string WeaponScriptName { get; set; } = "";

	/// <summary>The held weapon's skin script as it runs now (<see cref="ShowWeaponEffects"/>), "" for none: for checks.</summary>
	public string WeaponScript => _weaponScript;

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

	// ---- Your first-person arms' effects (PicassoViewModelSystem)

	/// <summary>The most effects run on your first-person arms.</summary>
	public const int ArmsCap = 4;
	// Why a run runs on your arms (PicassoEffectRun.Role)
	const int ArmsRole = 3;
	List<string> _armsIds = new List<string>();
	List<string> _armsWanted = new List<string>();
	List<PicassoEffectRun> _armsRuns = new List<PicassoEffectRun>();
	PicassoFxBody _armsBody = new PicassoFxBody();
	SkinnedModelRenderer _armsRenderer;
	SkinnedModelRenderer _armsWeapon;
	GameObject _armsMuzzle;

	/// <summary>
	/// Runs your effects called <paramref name="names"/> (library names; unknown ones skipped; at most
	/// <see cref="ArmsCap"/>) on your first-person arms <paramref name="arms"/>, the view model's weapon renderer
	/// <paramref name="weapon"/> and its muzzle <paramref name="muzzle"/> standing in for <c>Joint.Weapon</c> and
	/// <c>Joint.Muzzle</c>. Local only: never sent, saved or listed as worn; they share your own budget. Null arms
	/// stop them (third person, the view model hidden) until arms come back. Cheap when nothing changed: call it every
	/// frame.
	/// </summary>
	public void ShowArmsEffects( List<string> names, SkinnedModelRenderer arms, SkinnedModelRenderer weapon, GameObject muzzle )
	{
		_armsRenderer = arms is not null && arms.IsValid() ? arms : null;
		_armsWeapon = weapon is not null && weapon.IsValid() ? weapon : null;
		_armsMuzzle = muzzle is not null && muzzle.IsValid() ? muzzle : null;

		_armsWanted.Clear();
		if ( names is not null )
		{
			foreach ( var name in names )
			{
				if ( _armsWanted.Count >= ArmsCap ) break;
				var index = IndexOfName( name );
				if ( index < 0 ) continue;
				var id = Library.Effects[index].Id;
				if ( !_armsWanted.Contains( id ) ) _armsWanted.Add( id );
			}
		}

		if ( !SameIds( _armsWanted, _armsIds ) )
		{
			_armsIds.Clear();
			_armsIds.AddRange( _armsWanted );
		}

		// Runs whose effect went, or whose script changed, or every run while there are no arms
		for ( int i = _armsRuns.Count - 1; i >= 0; i-- )
		{
			var run = _armsRuns[i];
			var index = Library.IndexOf( run.Id );
			if ( _armsRenderer is not null && _armsIds.Contains( run.Id ) && index >= 0 && Library.Effects[index].Source == run.Source && Library.Effects[index].Params == run.ParamOverrides ) continue;
			run.Stop();
			_armsRuns.RemoveAt( i );
		}
	}

	/// <summary>The effects running on your first-person arms now, by name (for checks).</summary>
	public List<string> ArmsEffectNames()
	{
		var names = new List<string>();
		foreach ( var run in _armsRuns )
		{
			var index = Library.IndexOf( run.Id );
			if ( index >= 0 ) names.Add( Library.Effects[index].Name + (run.IsBuilt ? "" : " (building)") + (run.Error is null ? "" : " (" + run.Error + ")") );
		}
		return names;
	}

	// Starts the next arms effect without a run, then moves every one on, on the arms this frame
	bool StepArms( bool heavy, CameraComponent camera, float dt )
	{
		if ( _armsRenderer is null || !_armsRenderer.IsValid() || _armsIds.Count == 0 ) return heavy;
		if ( _armsRuns.Count < _armsIds.Count )
		{
			for ( int k = 0; k < _armsIds.Count; k++ )
			{
				var id = _armsIds[k];
				var running = false;
				for ( int r = 0; r < _armsRuns.Count; r++ ) running |= _armsRuns[r].Id == id;
				if ( running ) continue;
				var index = Library.IndexOf( id );
				if ( index < 0 ) continue;
				var source = Library.Effects[index].Source;
				var made = new PicassoEffectRun( id, source, Compile( source ) );
				made.Role = ArmsRole;
				made.ParamOverrides = Library.Effects[index].Params;
				made.ScriptsRun = OwnScripts( source );
				_armsRuns.Add( made );
				break;
			}
		}

		if ( !_armsBody.Use( _armsRenderer ) ) return heavy;
		var weapon = _armsWeapon is not null && _armsWeapon.IsValid();
		var muzzle = _armsMuzzle is not null && _armsMuzzle.IsValid();
		_armsBody.UseWeapon( weapon, weapon ? _armsWeapon.WorldPosition : Vector3.Zero, muzzle ? _armsMuzzle.WorldPosition : weapon ? _armsWeapon.WorldPosition : Vector3.Zero );
		for ( int i = 0; i < _armsRuns.Count; i++ ) heavy = Step( _armsRuns[i], heavy, _armsBody, _me, camera, dt, FrameBudget, _allowance );
		return heavy;
	}

	// ---- Effects on scene objects (Scenes: a prop's effects and script, on every machine)

	/// <summary>The most scene objects running effects at once, and how far from the camera theirs still show (inches).</summary>
	public const int MostObjects = 128;
	/// <summary>One spawner's scripted things (rules or scripts) stepped a frame; the rest wait their turn.</summary>
	public const int MostScriptedPerSpawner = 32;
	// A thing's script changes its own effects at most this often (seconds)
	const float ThingEffectSeconds = 0.1f;
	public const float ObjectReach = 4000f;
	List<PicassoFxObjectEffects> _objects = new List<PicassoFxObjectEffects>();

	/// <summary>
	/// Runs on <paramref name="target"/> the effects of <paramref name="outfitJson"/> (<see cref="Export"/>'s form: at
	/// most <see cref="RemoteCap"/>, each with its knob overrides) and <paramref name="script"/> (effects code, one
	/// more run), on every machine that calls it, under <paramref name="id"/> (e.g. "scene-" + the object's id). They
	/// ride the object: every joint at the middle of what it draws, turning with it; scripts get OnUpdate, timers and
	/// knobs, never a player's events. Budgeted like another player's effects (the server's effects budget, everyone's
	/// shared totals, one built a frame), hidden beyond <see cref="ObjectReach"/>; scripts held to the server's script
	/// rules. The same id and texts again change nothing; both "" (or no target) stop them; at most
	/// <see cref="MostObjects"/> objects.
	/// </summary>
	public void ShowOnObject( string id, GameObject target, string outfitJson, string script )
	{
		id = id ?? "";
		outfitJson = outfitJson ?? "";
		script = script ?? "";
		var at = ObjectIndex( id );
		if ( id == "" || !target.IsValid() || (outfitJson.Trim() == "" && script.Trim() == "") )
		{
			if ( at >= 0 ) DropObject( at );
			return;
		}

		var on = at >= 0 ? _objects[at] : null;
		if ( on is not null && on.Target == target && on.Outfit == outfitJson && on.Script == script ) return;
		if ( on is null )
		{
			if ( _objects.Count >= MostObjects ) return;
			on = new PicassoFxObjectEffects();
			on.Id = id;
			on.Actor = new PicassoFxActor( id, false, _hits );
			_objects.Add( on );
		}
		else
		{
			StopRuns( on.Runs );
			// A new script (or object) starts from the object as made
			RestoreProp( on );
			on.Prop.Reset();
		}

		on.Target = target;
		on.Renderer = target.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		on.Outfit = outfitJson;
		on.Script = script;
		on.Hidden = false;
		on.PropShown = -1;

		// The runs are made now (compiled programs are kept; building waits its turn in StepObjects)
		var outfit = outfitJson.Trim() == "" ? null : ParseOutfit( outfitJson );
		var sources = new List<string>();
		if ( outfit is not null && outfit.Effects is not null )
		{
			foreach ( var share in outfit.Effects )
			{
				if ( sources.Count >= RemoteCap ) break;
				if ( share is null || string.IsNullOrWhiteSpace( share.Source ) || share.Source.Length > PicassoFxCompiler.MaxSourceLength ) continue;
				if ( sources.Contains( share.Source ) ) continue;
				sources.Add( share.Source );
				var run = new PicassoEffectRun( id, share.Source, Compile( share.Source ) );
				run.ParamOverrides = PicassoEffectsNetLimits.ParamsFit( share.Params ) ? PicassoFxParams.Clean( share.Params ) : "";
				run.Prop = on.Prop;
				run.Thing = on.Thing;
				on.Runs.Add( run );
			}
		}
		if ( script.Trim() != "" && script.Length <= PicassoFxCompiler.MaxSourceLength )
		{
			var run = new PicassoEffectRun( id, script, Compile( script ) );
			run.Prop = on.Prop;
			run.Thing = on.Thing;
			on.Runs.Add( run );
		}
	}

	/// <summary>Events a scene object's scripts hear, at most this many a second (the rest are dropped).</summary>
	public const int ObjectEventsPerSecond = 8;
	// The longest name an object event carries
	const int ObjectWhoLength = 32;
	// How much brighter a prop glowing fully is drawn
	const float PropGlowBrightness = 2f;
	// The most renderers of one object a script changes
	const int MostPropRenderers = 8;

	/// <summary>
	/// Something happened to the scene object whose effects run under <paramref name="id"/>: <paramref name="kind"/>
	/// "use", "touch" or "shot" (any case) by <paramref name="who"/> (a name). Its scripts hear it as OnUse, OnTouch or
	/// OnShot( who ) at their next tick. Call it on every machine (the host relays it), at most
	/// <see cref="ObjectEventsPerSecond"/> a second an object.
	/// </summary>
	public void ObjectEvent( string id, string kind, string who )
	{
		var at = ObjectIndex( id ?? "" );
		if ( at < 0 ) return;
		var word = (kind ?? "").Trim().ToLowerInvariant();
		var k = word == "use" ? PicassoFxEvent.Use : word == "touch" ? PicassoFxEvent.Touch : word == "shot" ? PicassoFxEvent.Shot : 0;
		if ( k == 0 ) return;
		var on = _objects[at];
		var now = RealTime.Now;
		if ( now - on.HeardSince >= 1f || now < on.HeardSince )
		{
			on.HeardSince = now;
			on.Heard = 0;
		}
		if ( ++on.Heard > ObjectEventsPerSecond ) return;
		var e = on.Actor.Add( k );
		if ( e is null ) return;
		var name = (who ?? "").Trim();
		e.Text = name.Length > ObjectWhoLength ? name.Substring( 0, ObjectWhoLength ) : name;
	}

	// Scene objects your own shots hit (their ids), for whoever relays them (TakeObjectShot)
	List<string> _objectShots = new List<string>();
	const int MostObjectShots = 8;

	/// <summary>
	/// Your shot hit <paramref name="hit"/> (traced on your machine, <see cref="PicassoFxActor"/>): when it is a scene
	/// object running effects (or part of one), its id waits for <see cref="TakeObjectShot"/>, so the host can relay it
	/// to every machine as <see cref="ObjectEvent"/>( id, "shot", you ).
	/// </summary>
	public void ObjectShot( GameObject hit )
	{
		if ( _objects.Count == 0 || !hit.IsValid() || _objectShots.Count >= MostObjectShots ) return;
		var at = hit;
		for ( int depth = 0; depth < 8 && at.IsValid(); depth++ )
		{
			for ( int i = 0; i < _objects.Count; i++ )
			{
				if ( _objects[i].Target != at ) continue;
				if ( !_objectShots.Contains( _objects[i].Id ) ) _objectShots.Add( _objects[i].Id );
				return;
			}
			at = at.Parent;
		}
	}

	/// <summary>The id of the next scene object your shots hit (see <see cref="ObjectShot"/>), taken off the queue; "" for none.</summary>
	public string TakeObjectShot()
	{
		if ( _objectShots.Count == 0 ) return "";
		var id = _objectShots[0];
		_objectShots.RemoveAt( 0 );
		return id;
	}

	// The prop's look on the object's renderers: tint (its colour, else theirs, brighter as it glows), shown or hidden,
	// and, while it is drawn moved, stand-ins under a holder placed by its Offset, Turn and Size in their place (the
	// object and its own renderers never move; those are hidden meanwhile). Only when the prop changed.
	void ApplyProp( PicassoFxObjectEffects on )
	{
		var p = on.Prop;
		if ( on.PropShown < 0 ) TakeOwn( on );
		on.PropShown = p.Version;
		var bright = 1f + p.Glow * PropGlowBrightness;
		var moved = p.Moved;
		if ( moved && (on.Holder is null || !on.Holder.IsValid()) )
		{
			on.Holder = new GameObject( on.Target, true, "Picasso prop visual" );
			on.Holder.NetworkMode = NetworkMode.Never;
			on.Holder.Flags = on.Holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			for ( int i = 0; i < on.Copies.Count; i++ ) on.Copies[i] = null;
		}
		if ( on.Holder is not null && on.Holder.IsValid() )
		{
			on.Holder.LocalPosition = p.Offset;
			on.Holder.LocalRotation = Rotation.From( p.Turn.x, p.Turn.y, p.Turn.z );
			on.Holder.LocalScale = new Vector3( p.Size, p.Size, p.Size );
			if ( on.Holder.Enabled != moved ) on.Holder.Enabled = moved;
		}

		for ( int i = 0; i < on.Drawn.Count; i++ )
		{
			var r = on.Drawn[i];
			if ( r is null || !r.IsValid() ) continue;
			var own = on.OwnTint[i];
			var c = p.HasColour ? p.Colour : own;
			var tint = new Color( c.r * bright, c.g * bright, c.b * bright, own.a );
			if ( moved )
			{
				var copy = on.Copies[i];
				if ( copy is null || !copy.IsValid() )
				{
					copy = StandIn( on, r );
					on.Copies[i] = copy;
				}
				copy.Tint = tint;
				copy.MaterialOverride = r.MaterialOverride;
				if ( copy.Enabled != p.Visible ) copy.Enabled = p.Visible;
				if ( r.Enabled ) r.Enabled = false;
				continue;
			}
			r.Tint = tint;
			var shown = p.Visible && on.OwnEnabled[i];
			if ( r.Enabled != shown ) r.Enabled = shown;
		}
	}

	// The object's renderers and what each had, the first time the prop changes them
	void TakeOwn( PicassoFxObjectEffects on )
	{
		on.Drawn.Clear();
		on.OwnTint.Clear();
		on.OwnEnabled.Clear();
		on.Copies.Clear();
		foreach ( var r in on.Target.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( on.Drawn.Count >= MostPropRenderers ) break;
			on.Drawn.Add( r );
			on.OwnTint.Add( r.Tint );
			on.OwnEnabled.Add( r.Enabled );
			on.Copies.Add( null );
		}
	}

	// A renderer's stand-in under the holder, where the renderer sits against the object (made once)
	static ModelRenderer StandIn( PicassoFxObjectEffects on, ModelRenderer r )
	{
		var target = on.Target;
		var place = new GameObject( on.Holder, true, "Picasso prop stand-in" );
		place.NetworkMode = NetworkMode.Never;
		place.Flags = place.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var turn = target.WorldRotation.Inverse;
		var scale = target.WorldScale;
		var offset = turn * (r.WorldPosition - target.WorldPosition);
		place.LocalPosition = new Vector3( offset.x / Math.Max( scale.x, 0.0001f ), offset.y / Math.Max( scale.y, 0.0001f ), offset.z / Math.Max( scale.z, 0.0001f ) );
		place.LocalRotation = turn * r.WorldRotation;
		var own = r.WorldScale;
		place.LocalScale = new Vector3( own.x / Math.Max( scale.x, 0.0001f ), own.y / Math.Max( scale.y, 0.0001f ), own.z / Math.Max( scale.z, 0.0001f ) );
		var copy = place.Components.Create<ModelRenderer>( false );
		copy.Model = r.Model;
		copy.MaterialOverride = r.MaterialOverride;
		copy.RenderType = r.RenderType;
		copy.Tint = r.Tint;
		copy.Enabled = true;
		return copy;
	}

	// The object's renderers back as they were, the stand-ins gone
	static void RestoreProp( PicassoFxObjectEffects on )
	{
		if ( on.Holder is not null && on.Holder.IsValid() ) on.Holder.Destroy();
		on.Holder = null;
		if ( on.PropShown >= 0 )
		{
			for ( int i = 0; i < on.Drawn.Count; i++ )
			{
				var r = on.Drawn[i];
				if ( r is null || !r.IsValid() ) continue;
				r.Tint = on.OwnTint[i];
				r.Enabled = on.OwnEnabled[i];
			}
		}
		on.Drawn.Clear();
		on.OwnTint.Clear();
		on.OwnEnabled.Clear();
		on.Copies.Clear();
		on.PropShown = -1;
	}

	/// <summary>Entities' own effects changed here (<see cref="ShowEntityFx"/>).</summary>
	public PicassoEffectsEntityFx EntityFx
	{
		get
		{
			if ( _entityFx is null ) _entityFx = new PicassoEffectsEntityFx( this );
			return _entityFx;
		}
	}

	/// <summary>
	/// Shows <paramref name="design"/> (<see cref="PicassoFxEntityDesign"/>: its own effects recoloured, off or replaced,
	/// and its "When ... then ..." rules) on <paramref name="thing"/>, known by <paramref name="key"/> (the Scenes
	/// object's key) and spawned by <paramref name="spawner"/> (a connection's id, "" unknown). Call it on every machine
	/// when the design changes; the same design again does nothing; "" puts the thing's own effects back exactly and
	/// stops its rules and any Picasso effect in its own effects' place. Replacements, rules and their effects run as
	/// object effects (their caps), the rules as a script on the thing (<see cref="PicassoFxThingRules"/>).
	/// </summary>
	public void ShowEntityFx( GameObject thing, string key, string design, string spawner )
	{
		key = key ?? "";
		if ( key == "" ) return;
		design = PicassoFxEntityDesign.Safe( design );
		var valid = thing is not null && thing.IsValid();
		EntityFx.Show( valid ? thing : null, key, design );

		var rules = valid ? PicassoFxEntityDesign.ReadRules( design ) : new List<PicassoFxThingRule>();
		var script = PicassoFxThingRules.Script( rules );
		var rulesId = key + RulesSuffix;
		PicassoFxThing played = null;
		if ( script == "" )
		{
			StopOnObject( rulesId );
			// Nothing asks of its own effects any more
			if ( valid ) EntityFx.Ask( thing, key, "", true );
		}
		else
		{
			ShowOnObject( rulesId, thing, "", script );
			BindThing( rulesId, thing, spawner, key );
			var at = ObjectIndex( rulesId );
			if ( at >= 0 ) played = _objects[at].Thing;
		}

		// Each rule's effect runs on the thing, shown while its rule holds
		var sources = PicassoFxThingRules.Effects( rules );
		for ( int k = 0; k < PicassoFxThing.MostPlaying; k++ )
		{
			var id = key + PlaySuffix + k;
			if ( played is null || k >= sources.Count || sources[k] == "" )
			{
				StopOnObject( id );
				continue;
			}
			ShowOnObject( id, thing, "", sources[k] );
			var at = ObjectIndex( id );
			if ( at < 0 ) continue;
			_objects[at].PlayOf = played;
			_objects[at].PlayIndex = k;
		}
	}

	/// <summary>Puts <paramref name="key"/>'s thing back (its own effects, when it is still there), stops its rules and forgets it: the thing is gone or no longer edited.</summary>
	public void ForgetEntityFx( string key )
	{
		key = key ?? "";
		EntityFx.Forget( key );
		StopOnObject( key + RulesSuffix );
		for ( int k = 0; k < PicassoFxThing.MostPlaying; k++ ) StopOnObject( key + PlaySuffix + k );
	}

	const string RulesSuffix = "/rules";
	const string PlaySuffix = "/play";

	/// <summary>Stops the effects <see cref="ShowOnObject"/> runs under <paramref name="id"/>.</summary>
	public void StopOnObject( string id )
	{
		var at = ObjectIndex( id ?? "" );
		if ( at >= 0 ) DropObject( at );
	}

	/// <summary>
	/// Why <paramref name="script"/> (effects code for a scene object) can't run, "" when it can: too long, or the first
	/// mistake with its line. For the host's check before it takes the text.
	/// </summary>
	public string ScriptRefusal( string script )
	{
		script = script ?? "";
		if ( script.Trim() == "" ) return "";
		if ( script.Length > PicassoFxCompiler.MaxSourceLength ) return $"The script is longer than {PicassoFxCompiler.MaxSourceLength} characters";
		var program = Compile( script );
		if ( program.IsGood ) return "";
		var first = program.Errors[0];
		return $"Line {first.Line}: {first.Message}";
	}

	/// <summary>How many runs <see cref="ShowOnObject"/> keeps under <paramref name="id"/> (for checks), 0 for none.</summary>
	public int ObjectRuns( string id )
	{
		var at = ObjectIndex( id ?? "" );
		return at < 0 ? 0 : _objects[at].Runs.Count;
	}

	/// <summary>Whether the effects under <paramref name="id"/> are hidden now (off, far, or their rule not holding); true when there are none.</summary>
	public bool ObjectHidden( string id )
	{
		var at = ObjectIndex( id ?? "" );
		return at < 0 || _objects[at].Hidden;
	}

	/// <summary>The thing the scripts under <paramref name="id"/> read (for checks), or null.</summary>
	public PicassoFxThing ObjectThingOf( string id )
	{
		var at = ObjectIndex( id ?? "" );
		return at < 0 ? null : _objects[at].Thing;
	}

	/// <summary>The prop the scripts under <paramref name="id"/> change (for checks), or null.</summary>
	public PicassoFxProp ObjectProp( string id )
	{
		var at = ObjectIndex( id ?? "" );
		return at < 0 ? null : _objects[at].Prop;
	}

	int ObjectIndex( string id )
	{
		for ( int i = 0; i < _objects.Count; i++ )
			if ( _objects[i].Id == id ) return i;
		return -1;
	}

	void DropObject( int at )
	{
		var on = _objects[at];
		StopRuns( on.Runs );
		RestoreProp( on );
		on.Body.Unpin();
		_objects.RemoveAt( at );
	}

	// Moves every object's effects on: gone (and timed-out) objects let go, far ones hidden, one run built a frame (the
	// network's heavy step for other players' effects), each pinned to its object and ticked in a share of everyone's
	// budget. Who goes first turns each frame, so when the budget runs out (a contraption of scripted thrusters) every
	// object still gets its turn; past MostScriptedPerSpawner scripted things of one spawner, the rest wait.
	bool StepObjects( bool heavy, CameraComponent camera, float dt )
	{
		if ( _objects.Count == 0 ) return heavy;
		var now = Time.Now;
		for ( int i = _objects.Count - 1; i >= 0; i-- )
		{
			var on = _objects[i];
			if ( !on.Target.IsValid() || (on.Until >= 0f && now >= on.Until) ) DropObject( i );
		}
		var count = _objects.Count;
		if ( count == 0 ) return heavy;
		var network = Scene.GetSystem<PicassoAppearanceSystem>();
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var budget = rules is null ? null : rules.Rules.BudgetNow();
		var scriptChars = rules is null ? int.MaxValue : rules.Rules.ScriptChars;
		_spawnerScripted.Clear();
		_objectStart = (_objectStart + 1) % count;
		for ( int k = 0; k < count; k++ )
		{
			var on = _objects[(_objectStart + k) % count];
			heavy = StepObject( on, heavy, camera, dt, network, budget, scriptChars );
		}
		return heavy;
	}

	bool StepObject( PicassoFxObjectEffects on, bool heavy, CameraComponent camera, float dt, PicassoAppearanceSystem network, PicassoAdminBudget budget, int scriptChars )
	{
		var thing = on.ThingObject is not null && on.ThingObject.IsValid() ? on.ThingObject : null;
		if ( thing is not null ) PicassoFxThingReader.Read( thing, on, on.Thing );
		var renderer = on.Renderer is not null && on.Renderer.IsValid() ? on.Renderer : null;
		var middle = renderer is not null ? renderer.Bounds.Center : on.Target.WorldPosition;
		var hidden = !on.Target.Active || (camera.IsValid() && (middle - camera.WorldPosition).Length > ObjectReach)
			|| (on.PlayOf is not null && !on.PlayOf.Playing( on.PlayIndex ));
		if ( hidden != on.Hidden )
		{
			on.Hidden = hidden;
			for ( int r = 0; r < on.Runs.Count; r++ ) on.Runs[r].Show( !hidden );
		}
		if ( hidden )
		{
			on.Actor.Clear();
			if ( thing is not null ) Answer( on, thing );
			return heavy;
		}

		// One spawner's scripted things past the cap wait this frame (another gets its turn next frame)
		var scripted = on.Spawner != "" ? Scripted( on.Spawner ) : 0;
		var waits = scripted > MostScriptedPerSpawner;
		on.Body.Pin( middle, on.Target.WorldRotation, 1f );
		on.Allowance.Reset( budget );
		on.Allowance.Simulated = _caps.PlayerSimulatedShare;
		on.Allowance.Beams = _caps.Scaled( PicassoFxCaps.BeamsPerPlayer );
		on.Allowance.Ghosts = _caps.Scaled( PicassoFxCaps.GhostsPerPlayer );
		var left = waits ? 0 : _caps.PlayerShare;
		for ( int r = 0; r < on.Runs.Count; r++ )
		{
			var run = on.Runs[r];
			run.Caps = _caps;
			run.Heavy = network;
			if ( !run.IsBuilt )
			{
				if ( heavy || (network is not null && !network.TakeHeavy()) ) continue;
				heavy = true;
				run.ScriptsRun = run.Source.Length <= scriptChars;
				Build( run );
				continue;
			}
			var used = Guarded( run, on.Body, on.Actor, camera, dt, _caps.Give( left ), on.Allowance );
			left -= used;
			_caps.Used( used );
		}
		on.Actor.Clear();
		// What its scripts changed on the prop, once a change (none yet: the object is left as made)
		if ( on.Prop.Version != on.PropShown && (on.PropShown >= 0 || on.Prop.Version > 0) ) ApplyProp( on );
		if ( thing is not null ) Answer( on, thing );
		return heavy;
	}

	// How many scripted things of this spawner were stepped this frame, this one counted
	int Scripted( string spawner )
	{
		var n = _spawnerScripted.ContainsKey( spawner ) ? _spawnerScripted[spawner] + 1 : 1;
		_spawnerScripted[spawner] = n;
		return n;
	}

	// What a thing's script or rules asked this frame: its own effects' colour and on/off (ten changes a second at
	// most), its own actions (pops and thrust only where the thing is owned), presets played for a while
	void Answer( PicassoFxObjectEffects on, GameObject thing )
	{
		var t = on.Thing;
		var now = RealTime.Now;
		if ( t.EffectVersion != on.EffectSeen && now - on.EffectAt >= ThingEffectSeconds )
		{
			on.EffectSeen = t.EffectVersion;
			on.EffectAt = now;
			EntityFx.Ask( thing, on.EntityKey == "" ? on.Id : on.EntityKey, t.EffectColour, t.EffectOn );
		}
		var owner = !thing.IsProxy;
		for ( int i = 0; i < t.Actions.Count; i++ ) PicassoFxThingReader.Do( thing, on, t.Actions[i], owner );
		if ( owner && thing.IsValid() ) PicassoFxThingReader.Hold( thing, on );
		for ( int i = 0; i < t.Plays.Count; i++ ) PlayPreset( on, thing, t.Plays[i], t.PlaySeconds[i] );
		t.Asked();
	}

	// Effects.Play( preset, seconds ) on a thing: the preset (by name, any case) runs on it for that long
	void PlayPreset( PicassoFxObjectEffects on, GameObject thing, string name, float seconds )
	{
		if ( _thingPresets is null ) _thingPresets = new PicassoEffectPresets();
		var source = "";
		var key = name.Trim().ToLowerInvariant();
		foreach ( var preset in _thingPresets.All )
		{
			if ( preset.Name.ToLowerInvariant() == key ) source = preset.Source;
		}
		if ( source == "" ) return;
		on.PlaySlot = (on.PlaySlot + 1) % PicassoFxThing.MostPlays;
		var id = on.Id + "/fx" + on.PlaySlot;
		ShowOnObject( id, thing, "", source );
		var at = ObjectIndex( id );
		if ( at >= 0 ) _objects[at].Until = Time.Now + seconds;
	}

	/// <summary>
	/// Tells the scripts under <paramref name="id"/> (<see cref="ShowOnObject"/>) that they run on
	/// <paramref name="thing"/>, spawned by <paramref name="spawner"/> (a connection's id, "" unknown): <c>Thing</c> reads
	/// it each frame and its asks are done (its own effects' colour and on/off, its own actions, presets played).
	/// </summary>
	public void ObjectThing( string id, GameObject thing, string spawner ) => BindThing( id, thing, spawner, id );

	void BindThing( string id, GameObject thing, string spawner, string entityKey )
	{
		var at = ObjectIndex( id ?? "" );
		if ( at < 0 ) return;
		var on = _objects[at];
		on.ThingObject = thing is not null && thing.IsValid() ? thing : null;
		on.Spawner = spawner ?? "";
		on.EntityKey = entityKey ?? "";
	}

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
		var overrides = new List<string>();
		var outfit = json == "" ? null : ParseOutfit( json );
		if ( outfit is not null && outfit.Effects is not null )
		{
			foreach ( var share in outfit.Effects )
			{
				if ( sources.Count >= PicassoEffectLibrary.MaxWorn ) break;
				if ( share is null || string.IsNullOrWhiteSpace( share.Source ) || share.Source.Length > PicassoFxCompiler.MaxSourceLength ) continue;
				if ( sources.Contains( share.Source ) ) continue;
				sources.Add( share.Source );
				overrides.Add( PicassoFxParams.Clean( share.Params ) );
			}
		}

		_tryOnJson = json;
		_tryOnSources = sources;
		_tryOnParams = overrides;
	}

	/// <summary>Ends <see cref="TryOnOutfit"/>: the outfit's effects stop and your worn ones run again.</summary>
	public void StopTryOnOutfit()
	{
		_tryOnSources = null;
		_tryOnParams = null;
		_tryOnJson = null;
	}

	// ---- Running

	// The Workshop's real pictures of shared effects (PicassoEffectRunStill), handed over once the Workshop is there
	PicassoEffectRunStill _still;

	/// <summary>The Workshop's effect still (its hooks), null until the Workshop is there (for checks).</summary>
	public PicassoEffectRunStill Still => _still;

	void RegisterStill()
	{
		if ( _still is not null ) return;
		var workshop = Scene.GetSystem<PicassoWorkshopSystem>();
		if ( workshop is null ) return;
		_still = new PicassoEffectRunStill( Scene, this );
		workshop.RegisterStill( _still.Hooks );
	}

	void Apply()
	{
		// Every scene gets this system: only the game's scene has your character
		if ( !PicassoGameScene.Is( Scene ) ) return;
		Files.Preload();
		Rules();
		FollowCharacter();
		RegisterStill();
		Sounds.Tick();
		if ( _soundChip is null ) _soundChip = new PicassoEffectsSoundChip( this );
		_soundChip.Tick();

		var heavy = false;
		_caps.Reset();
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
			if ( OwnListens( PicassoFxEvent.Key ) || OwnListens( PicassoFxEvent.KeyUp ) || _me.Keys.AnyHeld ) _me.PollKeys( _keys );
			SendMine();
			_allowance.Reset( _ownBudget );
			_allowance.Simulated = _caps.PlayerSimulatedShare;
			_allowance.Beams = _caps.Scaled( PicassoFxCaps.BeamsPerPlayer );
			_allowance.Ghosts = _caps.Scaled( PicassoFxCaps.GhostsPerPlayer );
			var firstPerson = PreviewFirstPerson;
			for ( int i = 0; i < _runs.Count; i++ )
			{
				_runs[i].FirstPerson = firstPerson;
				heavy = Step( _runs[i], heavy, _body, _me, camera, dt, FrameBudget, _allowance );
			}
			if ( Preview is not null )
			{
				Preview.ScriptsRun = OwnScripts( Preview.Source );
				Preview.Paused = PreviewPaused;
				Preview.FirstPerson = firstPerson;
				Preview.PreviewAll = PreviewAll;
				heavy = Step( Preview, heavy, _body, _me, camera, dt, FrameBudget, _allowance );
			}
			heavy = StepArms( heavy, camera, dt );
		}

		_skinStamp = ShowSkin( "", player is null ? null : player.GameObject, _runs, null, Preview, _skinStamp, null );
		SendStickerCalls( "", _runs, false );
		_me.Clear();
		_me.ClickShot = null;
		heavy = StepObjects( heavy, camera, dt );

		if ( _remotes.Count == 0 ) return;
		var network = Scene.GetSystem<PicassoAppearanceSystem>();
		var now = RealTime.Now;
		for ( int i = _remotes.Count - 1; i >= 0; i-- )
		{
			var remote = _remotes[i];
			if ( remote.ForgottenAt >= 0f && now - remote.ForgottenAt > KeepSeconds ) Drop( i );
		}

		// Everyone shares the totals (PicassoFxCaps): who goes first turns each frame, so a shortfall spreads
		var count = _remotes.Count;
		if ( count == 0 ) return;
		_remoteStart = (_remoteStart + 1) % count;
		for ( int k = 0; k < count; k++ ) StepRemote( _remotes[(_remoteStart + k) % count], heavy, network, camera, dt );
	}

	// Builds a run if nothing heavy happened yet this frame, else moves it on; returns whether something heavy happened
	bool Step( PicassoEffectRun run, bool heavy, PicassoFxBody body, PicassoFxActor actor, CameraComponent camera, float dt, int budget, PicassoFxAllowance allowance )
	{
		if ( run.IsBuilt )
		{
			Guarded( run, body, actor, camera, dt, budget, allowance );
			return heavy;
		}

		if ( heavy ) return true;
		Build( run );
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
		// The host's effects level scales every effect cap (one factor, from the synced rules)
		_caps.Use( PicassoAdminBudget.FactorOf( rules.Rules.Budget, rules.Rules.Sprites ) );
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

	/// <summary>
	/// Holds <paramref name="run"/> and <paramref name="allowance"/> to exactly what a preview or try-on of yours gets:
	/// its scripts run only under the server's script rules, and the allowance is your effects budget at the host's
	/// level (call it each frame before ticking). For pictures made with no click (the Workshop's).
	/// </summary>
	public void LimitAsTryOn( PicassoEffectRun run, PicassoFxAllowance allowance )
	{
		run.ScriptsRun = OwnScripts( run.Source );
		allowance.Reset( _ownBudget );
		allowance.Simulated = _caps.PlayerSimulatedShare;
		allowance.Beams = _caps.Scaled( PicassoFxCaps.BeamsPerPlayer );
		allowance.Ghosts = _caps.Scaled( PicassoFxCaps.GhostsPerPlayer );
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

	// ---- Sticker calls (Stickers.Flash …): handed to the stickers feature, player id "" for you; a weapon effect's
	// (weapon: every run of runs is one; else the runs with WeaponRole) reach the held skin's stickers

	void SendStickerCalls( string id, List<PicassoEffectRun> runs, bool weapon )
	{
		PicassoStickerSystem stickers = null;
		for ( int i = 0; i < runs.Count; i++ )
		{
			var calls = runs[i].Effect.StickerCalls;
			if ( calls.Count == 0 ) continue;
			if ( stickers is null ) stickers = Scene.GetSystem<PicassoStickerSystem>();
			if ( stickers is not null )
			{
				for ( int k = 0; k < calls.Count; k++ )
				{
					calls[k].Weapon = weapon || runs[i].Role == WeaponRole;
					stickers.ScriptCall( id, calls[k] );
				}
			}
			calls.Clear();
		}
	}

	// ---- Skin changes

	// Puts what a player's runs change on their skin (Skin.Part) on them, when it changed (a stamp of the runs and their
	// skins' versions): body parts as paints over their look at once, other parts to the item skins at most every
	// SkinItemsGap (the latest wait their turn, see QueueItems). Returns the new stamp. more (another list of runs),
	// preview and remote (null: yours) may be null.
	int ShowSkin( string id, GameObject player, List<PicassoEffectRun> runs, List<PicassoEffectRun> more, PicassoEffectRun preview, int shown, PicassoEffectsRemote remote )
	{
		var stamp = 17;
		for ( int i = 0; i < runs.Count; i++ ) stamp = stamp * 31 + runs[i].Effect.Skin.Version + 1;
		if ( more is not null )
			for ( int i = 0; i < more.Count; i++ ) stamp = stamp * 31 + more[i].Effect.Skin.Version + 3;
		if ( preview is not null ) stamp = stamp * 31 + preview.Effect.Skin.Version + 7;
		if ( stamp == shown )
		{
			var waiting = remote is null ? _skinItemsWaiting : remote.SkinItemsWaiting;
			if ( waiting is not null ) QueueItems( id, player, waiting, remote );
			return shown;
		}

		// Yours reuse one list (the waiting ones are always the latest anyway); another player's get their own
		var paints = _skinPaints;
		paints.Clear();
		var items = remote is null ? _skinItems : new List<PicassoFxSkinPart>();
		items.Clear();
		for ( int i = 0; i < runs.Count; i++ ) Collect( runs[i].Effect.Skin, paints, items );
		if ( more is not null )
			for ( int i = 0; i < more.Count; i++ ) Collect( more[i].Effect.Skin, paints, items );
		if ( preview is not null ) Collect( preview.Effect.Skin, paints, items );

		var looks = Scene.GetSystem<PicassoLookSystem>();
		// The look system keeps the list it is given
		if ( looks is not null ) looks.SetEffectPaints( id, paints.Count == 0 ? null : new List<PicassoPaint>( paints ) );
		QueueItems( id, player, items, remote );
		return stamp;
	}

	// Hands items to the item skins when SkinItemsGap has passed since they last took some (yours: remote null), else
	// keeps them waiting (in place of any waiting before) for a later frame
	void QueueItems( string id, GameObject player, List<PicassoFxSkinPart> items, PicassoEffectsRemote remote )
	{
		var now = RealTime.Now;
		var at = remote is null ? _skinItemsAt : remote.SkinItemsAt;
		var due = at < 0f || now - at >= SkinItemsGap || now < at;
		if ( remote is null )
		{
			_skinItemsWaiting = due ? null : items;
			if ( due ) _skinItemsAt = now;
		}
		else
		{
			remote.SkinItemsWaiting = due ? null : items;
			if ( due ) remote.SkinItemsAt = now;
		}
		if ( due ) _skinHook.ShowItems( Scene, id, player, items );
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
			if ( PicassoEffectsNetLimits.IsKey( e.Kind ) ) Send( e.Kind, Vector3.Zero, Vector3.Zero, false, e.Text );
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
	/// An effect event <paramref name="owner"/> sent, as the host relayed it (see <see cref="PicassoAppearanceNet.FxRelay"/>,
	/// which the host sends only after its own checks): taken only from the host (<paramref name="caller"/>), at most
	/// <see cref="HeardPerSecond"/> a second, short, with finite points near their body, and only while their effects run
	/// here (on screen, near); handed to their runs next frame.
	/// </summary>
	public void Heard( string owner, Connection caller, int kind, Vector3 from, Vector3 to, bool hit, string text )
	{
		if ( caller is null || !caller.IsHost ) return;
		if ( Connection.Local is not null && owner == Connection.Local.Id.ToString() ) return;
		var index = RemoteIndex( owner );
		if ( index < 0 ) return;
		var remote = _remotes[index];
		if ( remote.ForgottenAt >= 0f || remote.Actor is null || remote.Sight is null || !remote.Sight.RunsEffects ) return;
		text = text ?? "";
		if ( !PicassoEffectsNetLimits.TextFits( text ) ) return;

		var now = RealTime.Now;
		if ( now - remote.HeardSince >= 1f )
		{
			remote.HeardSince = now;
			remote.Heard = 0;
		}
		if ( ++remote.Heard > HeardPerSecond ) return;

		if ( PicassoEffectsNetLimits.IsKey( kind ) )
		{
			if ( PicassoEffectsNetLimits.KeyFits( text ) ) remote.Actor.HeardKey( kind, text.ToLowerInvariant() );
			return;
		}

		if ( kind != PicassoFxEvent.Shoot || !remote.Body.IsValid() ) return;
		var at = remote.Body.WorldPosition;
		if ( !PicassoEffectsNetLimits.ShotFits( from, to, at ) ) return;
		remote.Actor.Shot( text.ToLowerInvariant(), from, to, hit, "" );
	}

	// ---- Hurts, hits and kills (see PicassoFxPlayerEvents: the game tells every machine)

	/// <summary><paramref name="victim"/> (a player's object) was hurt at <paramref name="at"/> by something at <paramref name="from"/> (zero: not known); their effects get OnHurt.</summary>
	public void Damaged( GameObject victim, Vector3 at, Vector3 from, float damage, bool head )
	{
		var actor = ActorOf( victim );
		if ( actor is not null ) actor.Hurt( at, from, damage, head );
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
				if ( remote.Runs.Count < remote.Sources.Count ) StartRemote( remote, remote.Sources, remote.Params, remote.Runs, network );
				else if ( remote.WeaponRuns.Count < remote.WeaponSources.Count ) StartRemote( remote, remote.WeaponSources, remote.WeaponParams, remote.WeaponRuns, network );
			}

			remote.Fx.UseWeapon( actor.Held is not null && actor.Held.IsValid(), actor.WeaponAt, actor.Weapon.Muzzle );
			remote.Allowance.Reset( remote.Budget );
			remote.Allowance.Simulated = _caps.PlayerSimulatedShare;
			remote.Allowance.Beams = _caps.Scaled( PicassoFxCaps.BeamsPerPlayer );
			remote.Allowance.Ghosts = _caps.Scaled( PicassoFxCaps.GhostsPerPlayer );
			_playerLeft = _caps.PlayerShare;
			TickRemote( remote.Runs, remote, heavy, network, camera, dt );
			TickRemote( remote.WeaponRuns, remote, heavy, network, camera, dt );

			var player = remote.Player.IsValid() ? remote.Player.GameObject : null;
			remote.SkinStamp = ShowSkin( remote.Id, player, remote.Runs, remote.WeaponRuns, null, remote.SkinStamp, remote );
			SendStickerCalls( remote.Id, remote.Runs, false );
			SendStickerCalls( remote.Id, remote.WeaponRuns, true );
		}

		actor.Clear();
	}

	// Starts the next of a player's scripts not running yet (compiling it is the network's heavy step, unless compiled
	// already), with its overrides (overrides, one per script)
	void StartRemote( PicassoEffectsRemote remote, List<string> sources, List<string> overrides, List<PicassoEffectRun> runs, PicassoAppearanceSystem network )
	{
		var at = runs.Count;
		var source = sources[at];
		if ( !_programs.ContainsKey( source ) && !network.TakeHeavy() ) return;
		var made = new PicassoEffectRun( remote.Id, source, Compile( source ) );
		made.ParamOverrides = at < overrides.Count ? overrides[at] : "";
		made.ScriptsRun = remote.ScriptsRun;
		runs.Add( made );
	}

	// Moves a player's built runs on, and builds one (the heavy step) when the frame allows
	void TickRemote( List<PicassoEffectRun> runs, PicassoEffectsRemote remote, bool heavy, PicassoAppearanceSystem network, CameraComponent camera, float dt )
	{
		for ( int i = 0; i < runs.Count; i++ )
		{
			var run = runs[i];
			run.Caps = _caps;
			run.Heavy = network;
			if ( run.IsBuilt )
			{
				// Each run its own share, its player's, everyone's: past them its scripts pause, its layers still follow
				var used = Guarded( run, remote.Fx, remote.Actor, camera, dt, _caps.Give( _playerLeft ), remote.Allowance );
				_playerLeft -= used;
				_caps.Used( used );
			}
			else if ( !heavy && network.TakeHeavy() )
			{
				Build( run );
				if ( remote.Tag != "" ) run.Tag( remote.Tag );
			}
		}
	}

	// One run's frame; a run that throws is stopped (kept in its list, so it isn't built again) and the rest go on
	int Guarded( PicassoEffectRun run, PicassoFxBody body, PicassoFxActor actor, CameraComponent camera, float dt, int budget, PicassoFxAllowance allowance )
	{
		try
		{
			run.Sounds = Sounds;
			return run.Tick( body, actor, camera, dt, budget, allowance );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso effect {run.Id} stopped: {e.Message}" );
			run.Stop();
			return 0;
		}
	}

	void Build( PicassoEffectRun run )
	{
		try
		{
			run.Build( Fx, Scene );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso effect {run.Id} stopped while building: {e.Message}" );
			run.Stop();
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
	/// <paramref name="id"/>; both null or empty stops them. <paramref name="sourceParams"/> and
	/// <paramref name="weaponParams"/> (null: none) hold each script's knob overrides, in the same order (cleaned here;
	/// the script holds each value to its declared range). The same worn scripts and overrides on a new body (a respawn)
	/// carry on, so their effects hear the respawn; another weapon's effects replace only the weapon's runs.
	/// <paramref name="player"/> (may be null) gives the scripts their inputs and events. <paramref name="sight"/>
	/// (theirs, kept up by the network) says when to run, hide or let them go. Under the server's rules,
	/// <paramref name="scriptsRun"/> false shows the effects as built (no events, OnUpdate or particle functions) and
	/// <paramref name="budget"/> (null: none) holds back their last layers and lights and thins their sprites.
	/// </summary>
	public void ShowRemote( string id, PlayerController player, SkinnedModelRenderer body, List<string> sources, List<string> sourceParams, List<string> weaponSources, List<string> weaponParams, PicassoAppearanceSight sight, bool scriptsRun, PicassoAdminBudget budget )
	{
		var worn = Capped( sources, RemoteCap );
		var wornParams = CappedParams( sources, sourceParams, RemoteCap );
		var weapon = Capped( weaponSources, WeaponCap );
		var weaponOverrides = CappedParams( weaponSources, weaponParams, WeaponCap );
		var showing = sight is not null && body.IsValid() && (worn.Count > 0 || weapon.Count > 0);
		var index = RemoteIndex( id );
		if ( index >= 0 )
		{
			var old = _remotes[index];
			if ( showing && SameIds( old.Sources, worn ) && SameIds( old.Params, wornParams ) )
			{
				old.Player = player;
				old.Body = body;
				old.Sight = sight;
				old.ForgottenAt = -1f;
				old.Budget = budget;
				old.ScriptsRun = scriptsRun;
				if ( !SameIds( old.WeaponSources, weapon ) || !SameIds( old.WeaponParams, weaponOverrides ) )
				{
					StopRuns( old.WeaponRuns );
					old.WeaponSources = weapon;
					old.WeaponParams = weaponOverrides;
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
		remote.StandIn = player is null;
		remote.Sources = worn;
		remote.Params = wornParams;
		remote.WeaponSources = weapon;
		remote.WeaponParams = weaponOverrides;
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
		if ( index < 0 ) return;
		// A stand-in's effects stop at once: its body stays (a still's stand-in is kept for the next picture), so they
		// would go on there, unseen by its camera, for KeepSeconds
		if ( _remotes[index].StandIn ) Drop( index );
		else if ( _remotes[index].ForgottenAt < 0f ) _remotes[index].ForgottenAt = RealTime.Now;
	}

	/// <summary>
	/// Gives every run of remote <paramref name="id"/> (worn and weapon, built now or later) the tag
	/// <paramref name="tag"/> on its objects, so a camera that draws only that tag (a still's) draws them. Cheap and the
	/// same each time: call it every frame a picture is dressed; nothing when there is no such remote yet.
	/// </summary>
	public void TagRemote( string id, string tag )
	{
		var index = RemoteIndex( id ?? "" );
		if ( index < 0 || string.IsNullOrEmpty( tag ) ) return;
		var remote = _remotes[index];
		if ( remote.Tag == tag ) return;
		remote.Tag = tag;
		foreach ( var run in remote.Runs ) run.Tag( tag );
		foreach ( var run in remote.WeaponRuns ) run.Tag( tag );
	}

	/// <summary>How many of remote <paramref name="id"/>'s worn runs are built (for a still to wait for); 0 for none.</summary>
	public int RemoteBuilt( string id )
	{
		var index = RemoteIndex( id ?? "" );
		if ( index < 0 ) return 0;
		var built = 0;
		foreach ( var run in _remotes[index].Runs )
		{
			if ( run.IsBuilt ) built++;
		}
		return built;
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

	/// <summary>Whether <paramref name="root"/> is the top object of one of your held weapon's effects (its skin's script or attached effects).</summary>
	public bool IsWeaponEffect( GameObject root )
	{
		if ( root is null ) return false;
		foreach ( var run in _runs ) if ( run.Role == WeaponRole && run.Root == root ) return true;
		return false;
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

	// The overrides (overrides, one per script of sources; null: none) of the scripts Capped keeps, cleaned
	static List<string> CappedParams( List<string> sources, List<string> overrides, int most )
	{
		var kept = new List<string>();
		if ( sources is null ) return kept;
		for ( int i = 0; i < sources.Count && kept.Count < most; i++ )
		{
			if ( sources[i] is null || sources[i].Length > PicassoFxCompiler.MaxSourceLength ) continue;
			kept.Add( overrides is not null && i < overrides.Count ? PicassoFxParams.Clean( overrides[i] ) : "" );
		}
		return kept;
	}

	// The runs follow what is worn (or the outfit tried on in its place), the held weapon's effects and its skin's
	// script: new ones start (compiled now, one a frame), changed or gone ones (another script, other overrides) stop.
	// The effect being edited steps aside for its preview. Once a pass finds nothing to start or stop, the next ones are
	// skipped until something they read changes (every library change saves, which moves Changes): with a dozen runs
	// and a long library the pass is thousands of name comparisons a frame. While wear switches are still being flicked
	// (WearSettleSeconds) it waits, so only the last state starts or stops anything.
	void Sync()
	{
		if ( RealTime.Now < _settleUntil || Synced() ) return;
		var trying = _tryOnSources is not null;
		for ( int i = _runs.Count - 1; i >= 0; i-- )
		{
			var run = _runs[i];
			if ( run.Role == TryOnRole )
			{
				if ( trying && TriedOn( run.Source, run.ParamOverrides ) ) continue;
			}
			else if ( run.Role == WeaponRole && run.Id == SkinScriptId )
			{
				if ( _weaponScript != "" && run.Source == _weaponScript ) continue;
			}
			else
			{
				var index = Library.IndexOf( run.Id );
				var wanted = run.Role == WeaponRole ? WeaponRuns( run.Id ) : !trying && Library.IsWorn( index );
				if ( wanted && index >= 0 && Library.Effects[index].Source == run.Source && Library.Effects[index].Params == run.ParamOverrides && run.Id != Editing ) continue;
			}
			run.Stop();
			_runs.RemoveAt( i );
		}

		if ( trying )
		{
			// for, not foreach: Breen boxes a list's enumerator (this runs every frame)
			for ( int i = 0; i < _tryOnSources.Count; i++ )
			{
				if ( Running( TryOnRole, TryOnId, _tryOnSources[i], _tryOnParams[i] ) ) continue;
				Start( TryOnId, _tryOnSources[i], _tryOnParams[i], TryOnRole );
				return;
			}
		}
		else if ( StartNext( Library.Worn, WornRole ) ) return;
		if ( StartNext( _weaponIds, WeaponRole ) ) return;
		if ( _weaponScript != "" && !Running( WeaponRole, SkinScriptId, _weaponScript, "" ) )
		{
			Start( SkinScriptId, _weaponScript, "", WeaponRole );
			return;
		}
		Settle();
	}

	// What Sync read when it last had nothing to do
	int _syncedChanges = -1;
	int _syncedRuns = -1;
	int _syncedEffects = -1;
	int _syncedWorn = -1;
	PicassoEffectLibrary _syncedLibrary;
	string _syncedEditing;
	List<string> _syncedTryOn;
	string _syncedScript;

	bool Synced() => _syncedChanges == Changes && _syncedRuns == _runs.Count && _syncedLibrary == Library && _syncedEffects == Library.Effects.Count
		&& _syncedWorn == Library.Worn.Count && _syncedEditing == Editing && _syncedTryOn == _tryOnSources && (object)_syncedScript == (object)_weaponScript;

	void Settle()
	{
		_syncedChanges = Changes;
		_syncedRuns = _runs.Count;
		_syncedLibrary = Library;
		_syncedEffects = Library.Effects.Count;
		_syncedWorn = Library.Worn.Count;
		_syncedEditing = Editing;
		_syncedTryOn = _tryOnSources;
		_syncedScript = _weaponScript;
	}

	// Whether the outfit tried on has source with these overrides
	bool TriedOn( string source, string overrides )
	{
		for ( int i = 0; i < _tryOnSources.Count; i++ )
			if ( _tryOnSources[i] == source && _tryOnParams[i] == overrides ) return true;
		return false;
	}

	// Starts the first library effect of ids (worn or the weapon's) without its run; whether it started one
	bool StartNext( List<string> ids, int role )
	{
		for ( int k = 0; k < ids.Count; k++ )
		{
			var id = ids[k];
			if ( id == Editing || (role == WeaponRole && !WeaponRuns( id )) ) continue;
			var index = Library.IndexOf( id );
			if ( index < 0 ) continue;
			var effect = Library.Effects[index];
			if ( Running( role, id, effect.Source, effect.Params ) ) continue;
			Start( id, effect.Source, effect.Params, role );
			return true;
		}
		return false;
	}

	bool Running( int role, string id, string source, string overrides )
	{
		for ( int i = 0; i < _runs.Count; i++ )
		{
			var run = _runs[i];
			if ( run.Role == role && run.Id == id && run.Source == source && run.ParamOverrides == overrides ) return true;
		}
		return false;
	}

	void Start( string id, string source, string overrides, int role )
	{
		var made = new PicassoEffectRun( id, source, Compile( source ) );
		made.Role = role;
		made.ParamOverrides = overrides;
		made.ScriptsRun = OwnScripts( source );
		_runs.Add( made );
	}

	// ---- Outfits and sharing

	/// <summary>The effects you wear now, as JSON for an outfit: their names, scripts and knob overrides.</summary>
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
	/// you wear (never an outfit tried on), then the held weapon's shown effects not among them and its skin's script
	/// (named after the skin; <see cref="WeaponCap"/> together); "" for none. An effect that blends two of your saved
	/// effects (<c>Effect.Blend</c>) carries their scripts after its own (<see cref="PicassoFxGearBlendText.Share"/>), so
	/// other players blend the same two.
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
			shown.Effects.Add( Carried( Share( Library.Effects[index] ) ) );
			sent.Add( id );
		}

		foreach ( var id in _weaponIds )
		{
			if ( shown.Weapon.Count >= WeaponCap ) break;
			var index = Library.IndexOf( id );
			if ( index < 0 || sent.Contains( id ) ) continue;
			shown.Weapon.Add( Carried( Share( Library.Effects[index] ) ) );
		}

		if ( _weaponScript != "" && shown.Weapon.Count < WeaponCap )
		{
			var skin = new PicassoEffectShare();
			skin.Name = _weaponScriptName;
			skin.Source = _weaponScript;
			var carried = Carried( skin );
			// A blend's scripts may not make it longer than a script may be: then without them
			if ( carried.Source.Length > PicassoFxCompiler.MaxSourceLength ) carried.Source = _weaponScript;
			shown.Weapon.Add( carried );
		}

		if ( shown.Effects.Count == 0 && shown.Weapon.Count == 0 ) return "";
		return Json.Serialize( shown );
	}

	// A shared effect with the scripts of the two saved effects it blends written after its own, when it blends
	PicassoEffectShare Carried( PicassoEffectShare share )
	{
		share.Source = PicassoFxGearBlendText.Share( share.Source, Library );
		return share;
	}

	/// <summary>
	/// Wears exactly the effects in <paramref name="json"/> (from <see cref="Export"/>): each one already in the library
	/// (same script) is reused, any other is added to it; each takes the outfit's knob overrides (cleaned; none in an
	/// outfit from before them). Empty or invalid JSON takes everything off.
	/// </summary>
	public void Import( string json )
	{
		FollowCharacter();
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

				Library.Effects[index].Params = PicassoFxParams.Clean( share.Params );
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
	/// Adds a published effect (from <see cref="ExportEffect"/>) to the library, with its knob overrides (cleaned) when
	/// it is new; returns its index (the existing one, its overrides kept, if the library has it already), or -1 when the
	/// JSON is invalid, too big, its script doesn't compile, or the library is full.
	/// </summary>
	public int ImportEffect( string json )
	{
		if ( json is null || json.Length > MaxShareLength ) return -1;
		var share = ParseShare( json );
		if ( share is null || string.IsNullOrWhiteSpace( share.Source ) || share.Source.Length > PicassoFxCompiler.MaxSourceLength ) return -1;
		if ( !Compile( share.Source ).IsGood ) return -1;

		var name = PicassoEffectLibrary.CleanName( share.Name );
		var existing = Library.IndexOfSame( name, share.Source );
		if ( existing >= 0 ) return existing;
		var index = Create( name, share.Source );
		if ( index >= 0 ) SetParams( index, share.Params );
		return index;
	}

	static PicassoEffectShare Share( PicassoEffect effect )
	{
		var share = new PicassoEffectShare();
		share.Name = effect.Name;
		share.Source = effect.Source;
		share.Params = effect.Params ?? "";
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

	// Worn effects belong to the character they were put on: when your body is another model, the last one's list is
	// kept for it and the new one's is worn (and sent, as Changes moves on). Only while a body is seen; cheap otherwise.
	void FollowCharacter()
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		if ( watch is null || !watch.Body.IsValid() ) return;
		var character = watch.Character;
		if ( character == _followed ) return;
		_followed = character;
		if ( Library.SwitchTo( character ) ) Save();
	}

	void Load()
	{
		_library = new PicassoEffectLibrary();
		if ( !FileSystem.Data.FileExists( SavePath ) )
		{
			// First time: a few examples to start from
			var examples = new PicassoEffectExamples();
			for ( int i = 0; i < examples.Names.Count; i++ ) _library.Add( examples.Names[i], examples.Sources[i], NewId() );
			foreach ( var effect in _library.Effects ) effect.Part = _parts.Of( effect.Source );
			return;
		}

		try
		{
			var saved = Json.Deserialize<PicassoEffectLibrary>( FileSystem.Data.ReadAllText( SavePath ) );
			if ( saved is null ) return;
			saved.Tidy();
			_library = saved;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read your saved effects ({SavePath}), starting empty: {e.Message}" );
		}
	}
}
