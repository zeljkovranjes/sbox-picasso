/// <summary>
/// Your first-person view model (the held weapon and the arms): its own field of view, offset, tilt, size, bob, sway,
/// lag, hidden arms or a hidden view model, the arms' colour and finish, and your effects on the arms, everywhere
/// or per weapon ("Only for this weapon"). Saved in <c>picasso/viewmodel.json</c> as view model code
/// (<see cref="PicassoViewModelCode"/>) with your named skins. Local only: nobody else sees your view model, so
/// nothing is sent.
/// Reads whatever view model and arms the game uses now (<see cref="PicassoCharacterWatch"/>) and puts the look on
/// top: the game's own bob and sway set to your amounts and hiding (FinishUpdate, after the watch), the arms look
/// (answering, once, anything that rewrites the arms after it), and the placement in one transform write after the
/// game's own, before rendering (<see cref="PicassoViewModelDriver"/>). Arms looks are kept by arms model; the
/// settings apply to any. In the menu (the View model section, a view model try-on) the same view model stands on the
/// studio stage in your place (<see cref="PicassoViewModelStage"/>), or the camera looks through your eyes there.
/// </summary>
public sealed class PicassoViewModelSystem : GameObjectSystem
{
	const string DriverName = "Picasso view model";

	PicassoViewModelStore _store = new PicassoViewModelStore();
	PicassoViewModelCode _code = new PicassoViewModelCode();
	PicassoViewModelHands _hands = new PicassoViewModelHands();
	PicassoViewModelPlacement _placement = new PicassoViewModelPlacement();
	PicassoViewModelArmsLook _armsLook = new PicassoViewModelArmsLook();
	PicassoViewModelModelArms _modelArms = new PicassoViewModelModelArms();
	// The arms that show this frame: your picked model's own, or the game's hands
	SkinnedModelRenderer _arms;
	PicassoViewModelPresets _presets = new PicassoViewModelPresets();
	// What you wear (Worn reads picasso/viewmodel.json the first time, with Library)
	PicassoViewModelLook _worn;
	PicassoViewModelLook _tryOn;
	string _tryOnCode = "";
	PicassoViewModelSettings _shown = new PicassoViewModelSettings();
	List<string> _effects = new List<string>();
	GameObject _driver;
	int _viewVersion = -1;
	bool _dirty;
	float _changedAt;
	bool _placing;
	PicassoViewModelStage _stage = new PicassoViewModelStage();
	bool _stageAsked;
	// The view model's weapon renderer this frame: tilt and size turn round its middle
	SkinnedModelRenderer _weapon;

	/// <summary>
	/// What <c>picasso/viewmodel.json</c> holds, read the first time it (or what you wear) is asked for: every scene
	/// gets this system, a card's preview scene too. Change it through this system's methods, which save.
	/// </summary>
	public PicassoViewModelLibrary Library
	{
		get
		{
			Load();
			return _library;
		}
	}
	PicassoViewModelLibrary _library;

	PicassoViewModelLook Worn
	{
		get
		{
			Load();
			return _worn;
		}
	}

	/// <summary>How Picasso's own bob and lag feel. Read live.</summary>
	public PicassoViewModelFeelSettings Feel { get; set; } = new PicassoViewModelFeelSettings();

	/// <summary>Bumped by every change of what you wear, your skins or a try-on (pages rebuild on it).</summary>
	public int Version { get; private set; }

	/// <summary>Whether something (the workshop's Try on) wants your view model on the menu's stage while it shows.</summary>
	public bool StageWanted { get; set; }

	/// <summary>How the menu's stage shows your view model. Read live.</summary>
	public PicassoViewModelStageSettings Staging { get; set; } = new PicassoViewModelStageSettings();

	/// <summary>
	/// Keeps your view model on the menu's stage in place of your character this frame: the menu calls it every frame
	/// (before FinishUpdate) while it should show; a frame without the call puts your character back.
	/// </summary>
	public void KeepOnStage() => _stageAsked = true;

	/// <summary>Whether the menu looks through your eyes on the stage (first person in the studio); off when the stage ends.</summary>
	public bool EyeView { get; set; }

	/// <summary>Whether your view model stands on the stage and has been measured (what follows is then its own).</summary>
	public bool OnStage => _stage.Ready;

	/// <summary>The view model's middle on the stage and its radius (inches); your eyes there, and where they look.</summary>
	public Vector3 StagePivot => _stage.Pivot;
	public float StageRadius => _stage.Radius;
	public Vector3 StageEyeAt => _stage.EyeAt;
	public Rotation StageEyeTurn => _stage.EyeTurn;

	public PicassoViewModelSystem( Scene scene ) : base( scene )
	{
		// The file is read on first use (Load), not here

		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		// After the character watch (-100) has found the view, before it settles (1000)
		Listen( GameObjectSystem.Stage.FinishUpdate, 3, Frame, "PicassoViewModel" );
	}

	void Load()
	{
		if ( _library is not null ) return;
		_library = _store.Load();
		// Saved as the old Minimal (which hid the physgun's hands): loaded as today's, written back with the next save
		var current = Migrated( _library.Current );
		var migrated = current != (_library.Current ?? "");
		_library.Current = current;
		foreach ( var skin in _library.Skins )
		{
			var code = Migrated( skin.Code );
			if ( code != (skin.Code ?? "") ) migrated = true;
			skin.Code = code;
		}
		_worn = Parse( _library.Current );
		if ( migrated )
		{
			_dirty = true;
			_changedAt = RealTime.Now;
		}
	}

	// Gone (the scene or the scripts unloaded): the game's hands come back
	public override void Dispose()
	{
		_modelArms.Release();
		base.Dispose();
	}

	// ------------------------------------------------------------------ what you wear

	/// <summary>What you wear: change it, then call <see cref="Changed"/>.</summary>
	public PicassoViewModelLook Look => Worn;

	/// <summary>Shown now: a try-on, else what you wear.</summary>
	public PicassoViewModelLook Shown => _tryOn ?? Worn;

	/// <summary>Takes a change to <see cref="Look"/>: shown at once, saved a moment later.</summary>
	public void Changed()
	{
		Worn.Settings.Clamp();
		foreach ( var weapon in Worn.Weapons ) weapon.Settings.Clamp();
		Library.Current = _code.Write( Worn );
		Library.Using = UsingAfterEdit();
		_dirty = true;
		_changedAt = RealTime.Now;
		Version++;
	}

	/// <summary>What you wear as view model code.</summary>
	public string CurrentCode() => _code.Write( Worn );

	/// <summary>Whether you wear the game's own view model in every way (what <see cref="UseOriginal"/> puts on).</summary>
	public bool WearsOriginal() => CurrentCode() == _code.Write( new PicassoViewModelLook() );

	/// <summary>Wears <paramref name="code"/> (the appearance code's Save); its mistakes in plain words, "" when none (then nothing changes).</summary>
	public string SetCode( string code )
	{
		var result = _code.Read( code );
		if ( !result.IsGood ) return Mistake( result );
		Wear( result.Look );
		return "";
	}

	/// <summary>The skin last used by name ("" when what you wear is the original or your own edit).</summary>
	public string Using => Library.Using;

	/// <summary>Back to the game's own view model in every way.</summary>
	public void UseOriginal()
	{
		Wear( new PicassoViewModelLook() );
		Library.Using = "";
	}

	/// <summary>Puts preset <paramref name="name"/>'s settings on (for every weapon: weapons' own settings go); the arms look and effects stay.</summary>
	public void UsePreset( string name )
	{
		var preset = _presets.Find( name );
		if ( preset is null ) return;
		Worn.Settings = preset.Settings.Copy();
		Worn.Weapons.Clear();
		Changed();
	}

	/// <summary>The stock presets.</summary>
	public PicassoViewModelPresets Presets => _presets;

	/// <summary>The preset whose settings you wear now (no weapon of its own), or "".</summary>
	public string PresetShown()
	{
		if ( Worn.Weapons.Count > 0 ) return "";
		var preset = _presets.Matching( Worn.Settings );
		return preset is null ? "" : preset.Name;
	}

	void Wear( PicassoViewModelLook look )
	{
		Load();
		_worn = look;
		Changed();
	}

	string UsingAfterEdit()
	{
		var index = Library.IndexOf( Library.Using );
		return index >= 0 && Library.Skins[index].Code == Library.Current ? Library.Using : "";
	}

	// ------------------------------------------------------------------ skins

	public int SkinCount() => Library.Skins.Count;

	public string SkinName( int index ) => ValidSkin( index ) ? Library.Skins[index].Name : "";

	/// <summary>Skin <paramref name="index"/> as view model code (a share's payload), "" for none.</summary>
	public string ExportSkin( int index ) => ValidSkin( index ) ? Library.Skins[index].Code : "";

	/// <summary>The arms model skin <paramref name="index"/>'s arms look was made for ("" when it has none: it fits any).</summary>
	public string SkinArmsModel( int index )
	{
		if ( !ValidSkin( index ) ) return "";
		var arms = Parse( Library.Skins[index].Code ).Arms;
		return arms.Changes() ? arms.Model : "";
	}

	/// <summary>Keeps what you wear as a new skin called <paramref name="name"/>; its index, or -1 when there are too many.</summary>
	public int SaveAs( string name )
	{
		var index = Library.Add( name, _code.Write( Worn ) );
		if ( index >= 0 ) Library.Using = Library.Skins[index].Name;
		SaveSoon();
		return index;
	}

	/// <summary>Wears skin <paramref name="index"/>.</summary>
	public void UseSkin( int index )
	{
		if ( !ValidSkin( index ) ) return;
		var skin = Library.Skins[index];
		Wear( Parse( skin.Code ) );
		Library.Using = skin.Name;
	}

	/// <summary>Puts what you wear into skin <paramref name="index"/> (Save over it).</summary>
	public void UpdateSkin( int index )
	{
		if ( !ValidSkin( index ) ) return;
		Library.Skins[index].Code = _code.Write( Worn );
		Library.Using = Library.Skins[index].Name;
		SaveSoon();
	}

	public string RenameSkin( int index, string name )
	{
		var made = Library.Rename( index, name );
		SaveSoon();
		return made;
	}

	/// <summary>Deletes skin <paramref name="index"/>; returns it for <see cref="RestoreSkin"/> (Undo).</summary>
	public PicassoViewModelSkin DeleteSkin( int index )
	{
		var gone = Library.Remove( index );
		SaveSoon();
		return gone;
	}

	public void RestoreSkin( PicassoViewModelSkin skin, int index )
	{
		Library.Restore( skin, index );
		SaveSoon();
	}

	bool ValidSkin( int index ) => index >= 0 && index < Library.Skins.Count;

	// ------------------------------------------------------------------ the workshop

	/// <summary>Whether a try-on shows in place of what you wear.</summary>
	public bool TryingOn => _tryOn is not null;

	/// <summary>Shows <paramref name="code"/> in first person in place of what you wear (local only); "" or its first mistake.</summary>
	public string TryOnCode( string code )
	{
		code = code ?? "";
		if ( _tryOn is not null && code == _tryOnCode ) return "";
		var result = _code.Read( code );
		if ( !result.IsGood ) return Mistake( result );
		_tryOn = result.Look;
		_tryOnCode = code;
		Version++;
		return "";
	}

	/// <summary>Stops a try-on: what you wear shows again.</summary>
	public void StopTryOn()
	{
		if ( _tryOn is null ) return;
		_tryOn = null;
		_tryOnCode = "";
		Version++;
	}

	/// <summary>
	/// Wears <paramref name="code"/> (a share's) and keeps it as a skin called <paramref name="name"/>; effects it
	/// brings with their scripts join your library and go on the arms. "" or why not.
	/// </summary>
	public string UseCode( string code, string name )
	{
		var result = _code.Read( code );
		if ( !result.IsGood ) return Mistake( result );
		var look = result.Look;
		AdoptCarried( look );
		StopTryOn();
		var index = Library.Add( name, _code.Write( look ) );
		Wear( look );
		if ( index >= 0 ) Library.Using = Library.Skins[index].Name;
		SaveSoon();
		return "";
	}

	/// <summary>Keeps <paramref name="code"/> as a skin called <paramref name="name"/> without wearing it; "" or why not.</summary>
	public string KeepCode( string code, string name )
	{
		var result = _code.Read( code );
		if ( !result.IsGood ) return Mistake( result );
		AdoptCarried( result.Look );
		if ( Library.Add( name, _code.Write( result.Look ) ) < 0 ) return $"You have {PicassoViewModelLibrary.MostSkins} view model skins: delete one first";
		SaveSoon();
		Version++;
		return "";
	}

	/// <summary>"" when a share made for arms model <paramref name="target"/> fits your arms, else what to tell you.</summary>
	public string ArmsNote( string target )
	{
		var arms = ArmsModel;
		if ( string.IsNullOrEmpty( target ) || arms == "" || target == arms ) return "";
		return "Arms made for " + PicassoCharacterName.Of( target ) + ": settings still apply";
	}

	/// <summary>Your effect <paramref name="effectIndex"/> as a view model effect share's payload, "" for none.</summary>
	public string ExportEffect( int effectIndex )
	{
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null || effectIndex < 0 || effectIndex >= effects.EffectCount ) return "";
		var look = new PicassoViewModelLook();
		var share = new PicassoEffectShare();
		share.Name = effects.EffectName( effectIndex );
		share.Source = effects.EffectSource( effectIndex );
		look.Carried.Add( share );
		var code = _code.Write( look );
		return code.Length > PicassoViewModelCode.MostLength ? "" : code;
	}

	// Effects a share brings with their scripts: into your library (an identical script is reused) and named on the look
	void AdoptCarried( PicassoViewModelLook look )
	{
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		foreach ( var carried in look.Carried )
		{
			if ( effects is null ) break;
			var index = effects.Library.IndexOfSource( carried.Source );
			if ( index < 0 ) index = effects.Create( carried.Name, carried.Source );
			var name = index >= 0 ? effects.EffectName( index ) : "";
			if ( name != "" && !look.Effects.Contains( name ) && look.Effects.Count < PicassoViewModelLook.MostEffects ) look.Effects.Add( name );
		}
		look.Carried.Clear();
	}

	// ------------------------------------------------------------------ what the page shows

	/// <summary>The arms model shown now ("" while no arms are in view): your picked model while its own arms stand in, else the game's.</summary>
	public string ArmsModel
	{
		get
		{
			if ( _modelArms.IsOn ) return _modelArms.ModelPath;
			var watch = Scene.GetSystem<PicassoCharacterWatch>();
			return watch is null ? "" : watch.ArmsModel;
		}
	}

	/// <summary>Whether your picked model's own arms show in place of the game's hands.</summary>
	public bool ModelArmsShown => _modelArms.IsOn;

	/// <summary>The held weapon's key ("" for none) and name.</summary>
	public string HeldKey
	{
		get
		{
			var weapons = Scene.GetSystem<PicassoWeaponSystem>();
			return weapons is null ? "" : weapons.Held;
		}
	}

	public string HeldName()
	{
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		var key = HeldKey;
		return weapons is null || key == "" ? "" : weapons.WeaponName( key );
	}

	/// <summary>The held weapon's own field of view (60 to 120), or 0 with no Sandbox view model in view.</summary>
	public float GameFov => _hands.GameFov;

	/// <summary>Why the arms can't take a finish now ("" when they can).</summary>
	public string ArmsInert => _armsLook.Inert;

	/// <summary>Whether the arms look you wear is for other arms than these (it then does nothing; the settings still apply).</summary>
	public bool ArmsElsewhere => Worn.Arms.Changes() && ArmsModel != "" && !Worn.Arms.Fits( ArmsModel );

	/// <summary>Why each of your arms effects can't run on these arms ("" for one that can), by its place in <see cref="Look"/>.Effects.</summary>
	public string EffectNote( string name )
	{
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return "";
		var index = effects.EffectNames().IndexOf( name );
		if ( index < 0 ) return "Not in your effects any more";
		var part = new PicassoEffectParts().Of( effects.EffectSource( index ) );
		if ( part != "hands" && part != "arms" ) return "On your " + (part == "" ? "whole body" : part) + ", not the hands: it can't run on the arms";
		var arms = _arms;
		if ( arms is not null && arms.IsValid() && arms.Model is not null && !HasHands( arms.Model ) ) return "These arms have no hand bones: skipped";
		return "";
	}

	static bool HasHands( Model model )
	{
		for ( int i = 0; i < model.BoneCount; i++ )
		{
			var bone = model.GetBoneName( i ).ToLowerInvariant();
			if ( bone == "hand_r" || bone == "hand_l" || bone.Contains( "righthand" ) || bone.Contains( "lefthand" ) ) return true;
		}
		return false;
	}

	// ------------------------------------------------------------------ each frame

	// Whether the Workshop's view model picture hooks were handed over
	bool _stillsRegistered;

	/// <summary>One frame's work before the camera stage (the listener calls it at FinishUpdate; checks may time it).</summary>
	public void Frame()
	{
		if ( !PicassoGameScene.Is( Scene ) ) return;
		if ( _dirty && RealTime.Now - _changedAt >= Feel.SaveSeconds ) Save();
		EnsureDriver();
		// The Workshop's pictures of shared view models (ViewLoad's hooks), once
		if ( !_stillsRegistered )
		{
			_stillsRegistered = true;
			PicassoViewModelStills.Register( Scene );
		}

		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		var view = watch is null ? null : watch.ViewObject;
		// Your picked model's own arms in place of the game's hands, when it has arms the weapon can move
		var models = Scene.GetSystem<PicassoModelsSystem>();
		var body = models is null ? null : models.Body;
		if ( body is not null && (watch is null || watch.Body != body.Renderer || !Shown.ModelArms) ) body = null;
		var arms = _modelArms.Show( body, watch is null ? null : watch.Arms );
		_arms = arms;
		_hands.Bind( view, arms );

		var look = Shown;
		var settings = look.For( HeldKey );
		_shown.CopyFrom( settings );
		var camera = Scene.Camera;
		var player = watch is null ? null : watch.Player;
		_hands.Apply( _shown, camera, player is not null && player.ThirdPerson );

		_placement.Walk( player is null ? 0f : player.Velocity.WithZ( 0f ).Length );

		// On the menu's stage in your place while the menu asks for it this frame (and there is a view model to show)
		var asked = _stageAsked;
		_stageAsked = false;
		if ( asked && view is not null && player is not null && camera is not null && camera.IsValid() )
			_stage.Follow( player, view, camera, watch.ViewWeapon, arms, Staging );
		else _stage.End();
		if ( !asked ) EyeView = false;
		_placing = view is not null && (_hands.OwnBob || _shown.Places() || _stage.IsOn);
		_weapon = watch is null ? null : watch.ViewWeapon;

		// The arms look; a rewrite of the arms after Picasso is answered once (the watch backs off a writer that keeps
		// on). Your model's arms that just took your body's look again take the arms look afresh over it
		var armsModel = ArmsModel;
		if ( _modelArms.Redressed ) _armsLook.Forget();
		_armsLook.Show( arms, armsModel, look.Arms );
		if ( watch is not null && watch.ViewVersion != _viewVersion )
		{
			if ( _viewVersion >= 0 && watch.ViewChange == PicassoCharacterChange.Redress ) _armsLook.Answer();
			_viewVersion = watch.ViewVersion;
		}

		// Effects on the arms: in first person only, and not while the arms or the view model are hidden
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is not null )
		{
			var seen = arms is not null && player is not null && !player.ThirdPerson && !_shown.Hide && !_shown.HideArms;
			_effects.Clear();
			if ( seen ) _effects.AddRange( look.Effects );
			var weapon = watch is null ? null : watch.ViewWeapon;
			var model = _hands.Model;
			effects.ShowArmsEffects( _effects, seen ? arms : null, weapon, model is not null ? model.MuzzleGameObject : null );
		}
	}

	/// <summary>
	/// Poses your model's arms from the weapon's animation of this frame and places the view model (the driver calls
	/// it after the camera stage): round the camera, or round your eyes on the menu's stage.
	/// </summary>
	public void Place()
	{
		_modelArms.Pose();
		if ( !_placing ) return;
		var view = _hands.Object;
		var camera = Scene.Camera;
		if ( view is null || camera is null || !camera.IsValid() ) return;
		_stage.Draw( camera );
		var through = !_stage.IsOn || _stage.LooksThrough( camera, EyeView, Staging.EyeReach );
		var eyeAt = through ? camera.WorldPosition : _stage.EyeAt;
		var eye = through ? camera.WorldRotation : _stage.EyeTurn;
		_placement.Place( view, camera, eyeAt, eye, _stage.IsOn, _weapon, _shown, _hands.GameFov, _hands.OwnBob, Feel );
	}

	void EnsureDriver()
	{
		if ( _driver is not null && _driver.IsValid() ) return;
		_driver = new GameObject( true, DriverName );
		_driver.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		_driver.NetworkMode = NetworkMode.Never;
		_driver.Components.Create<PicassoViewModelDriver>( true );
	}

	// ------------------------------------------------------------------ saving

	void SaveSoon()
	{
		_dirty = true;
		_changedAt = RealTime.Now;
		Version++;
	}

	/// <summary>Writes <c>picasso/viewmodel.json</c> now.</summary>
	public void Save()
	{
		_dirty = false;
		_store.Save( Library );
	}

	PicassoViewModelLook Parse( string code )
	{
		var result = _code.Read( code ?? "" );
		return result.Look;
	}

	// The code with every old Minimal in it (everywhere or a weapon's own) made today's; the same text when there is none
	string Migrated( string code )
	{
		var result = _code.Read( code ?? "" );
		if ( !result.IsGood ) return code ?? "";
		var look = result.Look;
		var changed = _presets.Migrate( look.Settings );
		foreach ( var weapon in look.Weapons )
			if ( _presets.Migrate( weapon.Settings ) ) changed = true;
		return changed ? _code.Write( look ) : code ?? "";
	}

	static string Mistake( PicassoViewModelResult result )
	{
		var first = result.FirstError();
		return first is null ? "" : "Line " + first.Line + ", column " + first.Column + ": " + first.Message;
	}
}
