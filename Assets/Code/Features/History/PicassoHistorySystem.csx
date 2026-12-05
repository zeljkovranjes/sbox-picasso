/// <summary>
/// History: what Picasso changed on your character compared with your original one (your own player model and your
/// s&amp;box avatar as the game dresses you), and the way back. <see cref="Differences"/> lists the changes part by part;
/// <see cref="Reset"/> puts one back and leaves everything else as it is; <see cref="ClearEverything"/> puts back all of
/// them in one step. Each goes through its feature's own saving API (kept, and sent to other players by the appearance
/// system, which sends each changed part once, half a second after the last change), with one Undo. Libraries, saved
/// skins and presets, loadouts, history and UI memory are never touched: only what you wear changes.
/// - Look, cosmetics, paint, effects and body stickers are kept per character. A worn Picasso model comes off first
///   and the rest waits (at most <see cref="MostWaitSeconds"/>) until your own model and its things have loaded:
///   Clear everything then clears your own model's; the Model row instead carries your worn effects and Dresser
///   items over to it (the model's look and paint stay in its own files). Undo puts your own model's things back,
///   then the Picasso model.
/// - Not spammable: while a reset waits for the model, while any model loads, and for <see cref="CooldownSeconds"/>
///   after a reset or an Undo, <see cref="Ready"/> is false and every call is refused (never queued). Each reset saves
///   every feature once.
/// - Its toasts replace each other (one History toast at a time). The last Undo is kept until it is used or a newer
///   reset replaces it: a toast without one of its own (a refusal, nothing to clear) still offers it.
/// - Safe: Clear everything writes what it clears to <see cref="BackupPath"/> before clearing anything
///   (<see cref="RestoreBackup"/> puts it back).
/// </summary>
public sealed class PicassoHistorySystem : GameObjectSystem
{
	/// <summary>The longest a reset waits for a Picasso model to come off.</summary>
	public const float MostWaitSeconds = 20f;
	/// <summary>How long after a reset or an Undo the next is refused.</summary>
	public const float CooldownSeconds = 1f;
	// Frames waited once your own model shows, for every feature to load its things
	const int SettleFrames = 3;
	// History's toast slot: a new one replaces the last
	const string ToastSlot = "history";
	const string WaitEverything = "everything";
	const string WaitModel = "model";

	PicassoModelsLoadoutPart _modelPart = new PicassoModelsLoadoutPart();

	// A Picasso model coming off before the rest ("" for none), and what goes with it
	string _waiting = "";
	PicassoHistoryUndo _waitUndo;
	List<string> _carryEffects;
	List<PicassoCosmetic> _carryCosmetics;
	string _waitName = "";
	float _waitSince;
	int _settle;
	float _coolUntil = -1000f;
	Sandbox.UI.Panel _toastOn;

	/// <summary>How many resets and Undos went through (checks).</summary>
	public int Actions { get; private set; }

	/// <summary>What the Undo in the last History toast puts back (null when it offers none): its toast's Undo, for checks.</summary>
	public PicassoHistoryUndo LastUndo { get; private set; }

	public PicassoHistorySystem( Scene scene ) : base( scene )
	{
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 3, Update, "PicassoHistory" );
	}

	/// <summary>Whether a reset waits for a Picasso model to come off.</summary>
	public bool Busy => _waiting != "";

	/// <summary>Whether a reset, Clear everything or Undo goes through now: nothing waiting, no model loading, the cooldown over.</summary>
	public bool Ready => _waiting == "" && RealTime.Now >= _coolUntil && !_modelPart.Busy( Scene );

	/// <summary>
	/// A number that changes whenever anything History lists may have changed (every feature's change count, the model's
	/// state): pages compare it each frame and list again once it settles. No allocation.
	/// </summary>
	public int Stamp()
	{
		long stamp = 17;
		var models = Models;
		stamp = Mix( stamp, models is null ? 0 : models.Changes * 4 + (models.Forced ? 1 : 0) + (models.External ? 2 : 0) );
		var looks = Looks;
		stamp = Mix( stamp, looks is null ? 0 : looks.Changes * 2 + (looks.IsGuest ? 1 : 0) );
		var paint = Paint;
		stamp = Mix( stamp, paint is null ? 0 : paint.Changes );
		var dresser = Dresser;
		stamp = Mix( stamp, dresser is null ? 0 : dresser.Changes );
		var effects = Effects;
		stamp = Mix( stamp, effects is null ? 0 : effects.Changes );
		var weapons = Weapons;
		stamp = Mix( stamp, weapons is null ? 0 : weapons.Changes );
		var viewModels = ViewModels;
		stamp = Mix( stamp, viewModels is null ? 0 : viewModels.Version );
		var stickers = Stickers;
		stamp = Mix( stamp, stickers is null ? 0 : stickers.Changes );
		return (int)stamp;
	}

	static long Mix( long stamp, int value ) => (stamp * 31 + (value & 0x7fffffff)) % 2147483629L;

	// ------------------------------------------------------------------ what changed

	/// <summary>Every change from your original character, by part in the page's order.</summary>
	public List<PicassoHistoryChange> Differences()
	{
		var list = new List<PicassoHistoryChange>();
		AddModel( list );
		AddLook( list );
		var paint = Paint;
		if ( paint is not null && paint.HasPaint ) Add( list, PicassoHistoryWords.Paint, "paint", "", "Body paint" );
		AddCosmetics( list );
		AddEffects( list );
		AddWeapons( list );
		AddStickers( list );
		return list;
	}

	void AddModel( List<PicassoHistoryChange> list )
	{
		var models = Models;
		if ( models is null || models.Forced || models.External || models.Worn is null || models.Worn.IsOriginal ) return;
		var worn = models.Worn;
		var title = (worn.Title ?? "") != "" ? worn.Title : PicassoModelEntry.TitleOf( worn.Model );
		Add( list, PicassoHistoryWords.Model, "model", "", title );
	}

	void AddLook( List<PicassoHistoryChange> list )
	{
		var looks = Looks;
		// Customising someone else's character, Look is theirs: nothing of yours to list
		if ( looks is null || looks.IsGuest ) return;
		var look = looks.Look;
		var part = PicassoHistoryWords.Look;
		if ( look.Morphs.Count > 0 ) Add( list, part, "face", "", "Face shape" );
		if ( look.Body is not null && look.Body.Count > 0 ) Add( list, part, "body", "", "Height and proportions" );
		if ( (look.Skin ?? "") != "" ) Add( list, part, "skin", "", "Skin" );
		foreach ( var group in look.BodyGroups )
			if ( group is not null ) Add( list, part, "group", group.Group, PicassoHistoryWords.Readable( group.Group ) );
		if ( look.Eyes is not null && look.Eyes.IsSet() ) Add( list, part, "eyes", "", "Eyes" );
		foreach ( var paint in look.Paints )
			if ( paint is not null && paint.IsSet() ) Add( list, part, "part", paint.Part, PicassoHistoryWords.Readable( paint.Part ) );
	}

	void AddCosmetics( List<PicassoHistoryChange> list )
	{
		var dresser = Dresser;
		if ( dresser is null ) return;
		var part = PicassoHistoryWords.Cosmetics;
		foreach ( var cosmetic in dresser.Cosmetics.Worn )
		{
			if ( cosmetic is null || (cosmetic.Item ?? "") == "" ) continue;
			var title = CosmeticTitle( dresser, cosmetic.Item );
			if ( !cosmetic.Avatar ) Add( list, part, "worn", cosmetic.Item, title );
			else if ( PicassoAvatarClothes.IsRestyled( cosmetic ) ) Add( list, part, "edited", cosmetic.Item, title );
			// Each hidden part is a change of its own: its reset shows it again
			if ( !cosmetic.HidesAnyPart() ) continue;
			var count = Math.Min( cosmetic.HiddenParts.Count, PicassoCosmetic.MostHidden );
			for ( int i = 0; i < count; i++ )
			{
				var hidden = cosmetic.HiddenParts[i] ?? "";
				if ( hidden == "" || cosmetic.HiddenParts.IndexOf( hidden ) != i ) continue;
				Add( list, part, "hidden", PicassoHistoryWords.HiddenKey( cosmetic.Item, hidden ), PicassoHistoryWords.HiddenPart( title, hidden ) );
			}
		}
		foreach ( var key in dresser.Cosmetics.Removed )
			if ( (key ?? "") != "" ) Add( list, part, "removed", key, CosmeticTitle( dresser, key ) );
	}

	void AddEffects( List<PicassoHistoryChange> list )
	{
		var effects = Effects;
		if ( effects is null ) return;
		foreach ( var id in effects.Library.Worn )
		{
			var index = effects.Library.IndexOf( id );
			if ( index < 0 ) continue;
			Add( list, PicassoHistoryWords.Effects, "effect", id, effects.EffectName( index ) );
		}
	}

	void AddWeapons( List<PicassoHistoryChange> list )
	{
		var weapons = Weapons;
		if ( weapons is not null )
		{
			var dresser = Dresser;
			foreach ( var key in weapons.SkinnedItems() )
			{
				var name = key.EndsWith( ".clothing" ) && dresser is not null ? CosmeticTitle( dresser, key ) : weapons.WeaponName( key );
				Add( list, PicassoHistoryWords.Weapons, "skin", key, name );
			}
		}
		var viewModels = ViewModels;
		if ( viewModels is not null && !viewModels.WearsOriginal() ) Add( list, PicassoHistoryWords.ViewModel, "viewmodel", "", "View model" );
	}

	void AddStickers( List<PicassoHistoryChange> list )
	{
		var stickers = Stickers;
		if ( stickers is null ) return;
		var body = 0;
		var weapons = 0;
		foreach ( var placement in stickers.Mine.Placements )
		{
			if ( placement.Target == PicassoStickerPlacement.TargetWeapon ) weapons++;
			else body++;
		}
		if ( body > 0 ) Add( list, PicassoHistoryWords.Stickers, "stickers-body", "", "On your body" );
		if ( weapons > 0 ) Add( list, PicassoHistoryWords.Stickers, "stickers-weapons", "", "On your weapons" );
	}

	static void Add( List<PicassoHistoryChange> list, string part, string kind, string key, string name )
	{
		var change = new PicassoHistoryChange();
		change.Part = part;
		change.Kind = kind;
		change.Key = key ?? "";
		change.Name = (name ?? "") == "" ? PicassoHistoryWords.Title( PicassoHistoryWords.SectionOf( part ) ) : name;
		list.Add( change );
	}

	static string CosmeticTitle( PicassoDresserSystem dresser, string path )
	{
		var item = dresser.Catalog is null ? null : dresser.Catalog.Find( path );
		return item is not null && (item.Title ?? "") != "" ? item.Title : PicassoHistoryWords.NameOfPath( path );
	}

	// ------------------------------------------------------------------ resets

	/// <summary>
	/// Puts back <paramref name="change"/> alone, everything else left as it is; the toast (with Undo) shows over
	/// <paramref name="toastOn"/>'s menu. False when refused (not <see cref="Ready"/>) or nothing changed.
	/// </summary>
	public bool Reset( PicassoHistoryChange change, Sandbox.UI.Panel toastOn )
	{
		if ( change is null || !Ready ) return false;
		_toastOn = toastOn;
		if ( change.Part == PicassoHistoryWords.Model ) return ResetModel( change );
		var undo = Take( change.Part );
		if ( !ResetOne( change ) ) return false;
		Done();
		Toast( PicassoHistoryWords.Done( change.Kind, change.Name ), "info", undo );
		return true;
	}

	/// <summary>
	/// Clear everything: your own player model, and every change listed cleared from it, in one step with one Undo; a
	/// worn Picasso model comes off first and the rest follows once your own model has loaded. False when refused.
	/// </summary>
	public bool ClearEverything( Sandbox.UI.Panel toastOn )
	{
		if ( !Ready ) return false;
		_toastOn = toastOn;
		var undo = new PicassoHistoryUndo();
		var models = Models;
		if ( models is not null && !models.Forced && !models.External && models.Worn is not null && !models.Worn.IsOriginal )
		{
			undo.Model = _modelPart.Export( Scene );
			models.Original();
			if ( (models.LastError ?? "") == "" )
			{
				Wait( WaitEverything, undo, "" );
				return true;
			}
			undo.Model = "";
			FinishClear( undo, models.LastError );
			return true;
		}
		FinishClear( undo, "" );
		return true;
	}

	/// <summary>Puts back what <paramref name="undo"/> holds: the parts first (only on the character they were taken on), then the model. False when refused.</summary>
	public bool Undo( PicassoHistoryUndo undo )
	{
		if ( undo is null || undo.IsEmpty || !Ready ) return false;
		var same = undo.Character == "" || undo.Character == CurrentCharacter();
		var skipped = false;
		for ( int i = 0; i < undo.Parts.Count; i++ )
		{
			var part = undo.Parts[i];
			if ( !same && PerCharacter( part ) )
			{
				skipped = true;
				continue;
			}
			Restore( part, undo.Texts[i] );
		}
		var note = (undo.Model ?? "") == "" ? "" : _modelPart.Apply( Scene, undo.Model ) ?? "";
		Done();
		// Used: nothing to undo any more (a toast with no Undo of its own offers the last one still kept)
		if ( LastUndo == undo ) LastUndo = null;
		if ( note != "" ) Toast( note, "error", null );
		else Toast( skipped ? PicassoHistoryWords.OtherCharacter : PicassoHistoryWords.UndoneAll, "info", null );
		return true;
	}

	// The Model row: your own model goes on; your worn effects and Dresser items come with you once it has loaded
	bool ResetModel( PicassoHistoryChange change )
	{
		var models = Models;
		if ( models is null || models.Forced || models.External || models.Worn is null || models.Worn.IsOriginal ) return false;
		var undo = new PicassoHistoryUndo();
		undo.Model = _modelPart.Export( Scene );
		_carryEffects = Effects is null ? new List<string>() : new List<string>( Effects.Library.Worn );
		_carryCosmetics = new List<PicassoCosmetic>();
		var dresser = Dresser;
		if ( dresser is not null )
		{
			foreach ( var cosmetic in dresser.Cosmetics.Worn )
				if ( cosmetic is not null && !cosmetic.Avatar ) _carryCosmetics.Add( Json.Deserialize<PicassoCosmetic>( Json.Serialize( cosmetic ) ) );
		}
		models.Original();
		if ( (models.LastError ?? "") != "" )
		{
			Toast( models.LastError, "error", null );
			return false;
		}
		Wait( WaitModel, undo, change.Name );
		return true;
	}

	void Wait( string mode, PicassoHistoryUndo undo, string name )
	{
		_waiting = mode;
		_waitUndo = undo;
		_waitName = name ?? "";
		_waitSince = RealTime.Now;
		_settle = SettleFrames;
	}

	void Update()
	{
		if ( _waiting == "" ) return;
		var waited = RealTime.Now - _waitSince;
		var settled = Settled();
		if ( !settled && waited < MostWaitSeconds ) return;
		var mode = _waiting;
		var undo = _waitUndo;
		_waiting = "";
		_waitUndo = null;
		var models = Models;
		if ( !settled && models is not null && models.Body is not null )
		{
			_coolUntil = RealTime.Now + CooldownSeconds;
			Toast( PicassoHistoryWords.ModelStuck, "error", undo );
			return;
		}
		if ( mode == WaitEverything ) FinishClear( undo, "" );
		else FinishModel( undo );
	}

	// Whether your own model shows and every feature has loaded its things
	bool Settled()
	{
		if ( _modelPart.Busy( Scene ) )
		{
			_settle = SettleFrames;
			return false;
		}
		var models = Models;
		if ( models is not null && models.Body is not null ) return false;
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		if ( watch is null || watch.Body is null ) return false;
		var character = watch.Character;
		var looks = Looks;
		if ( looks is not null && looks.Character != character ) return false;
		var dresser = Dresser;
		if ( dresser is not null && dresser.Character != character ) return false;
		var effects = Effects;
		if ( effects is not null && effects.Library.Character != PicassoEffectLibrary.KeyOf( character ) ) return false;
		var stickers = Stickers;
		if ( stickers is not null && stickers.Store.Character != character ) return false;
		if ( _settle > 0 )
		{
			_settle--;
			return false;
		}
		return true;
	}

	// Clears every part that differs on the character now: each one's state is kept for the Undo and written to the
	// backup file first, then they are cleared
	void FinishClear( PicassoHistoryUndo undo, string note )
	{
		undo.Character = CurrentCharacter();
		var parts = new string[] { PicassoHistoryWords.Look, PicassoHistoryWords.Paint, PicassoHistoryWords.Cosmetics, PicassoHistoryWords.Effects,
			PicassoHistoryWords.Weapons, PicassoHistoryWords.ViewModel, PicassoHistoryWords.Stickers };
		foreach ( var part in parts )
			if ( Differs( part ) ) undo.Keep( part, Export( part ) );
		WriteBackup( undo );
		foreach ( var part in undo.Parts ) Original( part );
		Done();
		if ( undo.IsEmpty ) Toast( note == "" ? PicassoHistoryWords.AlreadyOriginal : note, note == "" ? "info" : "error", null );
		else Toast( PicassoHistoryWords.ClearedWith( note ), "ok", undo );
	}

	/// <summary>Where the last Clear everything keeps what it cleared (overwritten by the next one that clears anything).</summary>
	public const string BackupPath = "picasso/history-backup.json";

	// The last Clear everything's state in the data folder, so it can come back even when its toast is gone; a Clear
	// that clears nothing leaves the last backup as it is
	void WriteBackup( PicassoHistoryUndo undo )
	{
		if ( undo.IsEmpty ) return;
		try
		{
			FileSystem.Data.CreateDirectory( "picasso" );
			FileSystem.Data.WriteAllText( BackupPath, Json.Serialize( undo ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso History: the backup couldn't be written: {e.Message}" );
		}
	}

	/// <summary>Puts back what the last Clear everything cleared, from <see cref="BackupPath"/> (as its Undo does). False when refused or there is none.</summary>
	public bool RestoreBackup()
	{
		if ( !FileSystem.Data.FileExists( BackupPath ) ) return false;
		PicassoHistoryUndo undo = null;
		try
		{
			undo = Json.Deserialize<PicassoHistoryUndo>( FileSystem.Data.ReadAllText( BackupPath ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso History: the backup couldn't be read: {e.Message}" );
			return false;
		}
		return Undo( undo );
	}

	// Your own model has loaded: its own effects and Dresser items are kept for the Undo, then what you wore is added
	void FinishModel( PicassoHistoryUndo undo )
	{
		undo.Character = CurrentCharacter();
		var effectsBefore = Export( PicassoHistoryWords.Effects );
		var cosmeticsBefore = Export( PicassoHistoryWords.Cosmetics );
		if ( CarryEffects() ) undo.Keep( PicassoHistoryWords.Effects, effectsBefore );
		if ( CarryCosmetics() ) undo.Keep( PicassoHistoryWords.Cosmetics, cosmeticsBefore );
		_carryEffects = null;
		_carryCosmetics = null;
		Done();
		Toast( PicassoHistoryWords.Done( "model", _waitName ), "info", undo );
	}

	bool CarryEffects()
	{
		var effects = Effects;
		if ( effects is null || _carryEffects is null ) return false;
		var added = false;
		foreach ( var id in _carryEffects )
		{
			var index = effects.Library.IndexOf( id );
			if ( index < 0 || effects.Library.IsWorn( index ) ) continue;
			if ( effects.Library.Wear( index ) ) added = true;
		}
		if ( added ) effects.Save();
		return added;
	}

	bool CarryCosmetics()
	{
		var dresser = Dresser;
		if ( dresser is null || _carryCosmetics is null ) return false;
		var worn = dresser.Cosmetics.Worn;
		var added = false;
		foreach ( var cosmetic in _carryCosmetics )
		{
			if ( PicassoAvatarClothes.OwnCount( worn ) >= dresser.Rules.Cap ) break;
			var there = false;
			foreach ( var on in worn )
				if ( on is not null && !on.Avatar && on.Item == cosmetic.Item ) there = true;
			if ( there ) continue;
			worn.Add( cosmetic );
			added = true;
		}
		if ( added ) dresser.Save();
		return added;
	}

	void Done()
	{
		_coolUntil = RealTime.Now + CooldownSeconds;
		Actions++;
	}

	// ------------------------------------------------------------------ one change

	bool ResetOne( PicassoHistoryChange change )
	{
		var part = change.Part;
		if ( part == PicassoHistoryWords.Look ) return ResetLook( change );
		if ( part == PicassoHistoryWords.Paint )
		{
			var paint = Paint;
			if ( paint is null || !paint.HasPaint ) return false;
			paint.Import( "" );
			return true;
		}
		if ( part == PicassoHistoryWords.Cosmetics ) return ResetCosmetic( change );
		if ( part == PicassoHistoryWords.Effects )
		{
			var effects = Effects;
			var index = effects is null ? -1 : effects.Library.IndexOf( change.Key );
			if ( index < 0 || !effects.Library.IsWorn( index ) ) return false;
			effects.TakeOff( index );
			return true;
		}
		if ( part == PicassoHistoryWords.Weapons )
		{
			var weapons = Weapons;
			if ( weapons is null || weapons.ActiveSkin( change.Key ) < 0 ) return false;
			weapons.UseSkin( change.Key, -1 );
			return true;
		}
		if ( part == PicassoHistoryWords.ViewModel )
		{
			var viewModels = ViewModels;
			if ( viewModels is null || viewModels.WearsOriginal() ) return false;
			viewModels.UseOriginal();
			return true;
		}
		if ( part == PicassoHistoryWords.Stickers ) return ResetStickers( change.Kind == "stickers-weapons" );
		return false;
	}

	bool ResetLook( PicassoHistoryChange change )
	{
		var looks = Looks;
		if ( looks is null || looks.IsGuest ) return false;
		var look = Json.Deserialize<PicassoLook>( Json.Serialize( looks.Look ) );
		var kind = change.Kind;
		if ( kind == "face" )
		{
			if ( look.Morphs.Count == 0 ) return false;
			look.Morphs.Clear();
		}
		else if ( kind == "body" )
		{
			if ( look.Body is null || look.Body.Count == 0 ) return false;
			look.Body.Clear();
		}
		else if ( kind == "skin" )
		{
			if ( (look.Skin ?? "") == "" ) return false;
			look.Skin = "";
		}
		else if ( kind == "group" )
		{
			var removed = false;
			for ( int i = look.BodyGroups.Count - 1; i >= 0; i-- )
			{
				if ( look.BodyGroups[i] is null || look.BodyGroups[i].Group != change.Key ) continue;
				look.BodyGroups.RemoveAt( i );
				removed = true;
			}
			if ( !removed ) return false;
		}
		else if ( kind == "eyes" )
		{
			if ( look.Eyes is null || !look.Eyes.IsSet() ) return false;
			look.EyesOrNew().Clear();
		}
		else if ( kind == "part" )
		{
			var paint = look.FindPaint( change.Key );
			if ( paint is null || !paint.IsSet() ) return false;
			paint.Clear();
		}
		else return false;
		looks.Wear( look );
		return true;
	}

	bool ResetCosmetic( PicassoHistoryChange change )
	{
		var dresser = Dresser;
		if ( dresser is null ) return false;
		var worn = dresser.Cosmetics.Worn;
		if ( change.Kind == "worn" )
		{
			for ( int i = 0; i < worn.Count; i++ )
			{
				if ( worn[i] is null || worn[i].Avatar || worn[i].Item != change.Key ) continue;
				dresser.TakeOff( i );
				return true;
			}
			return false;
		}
		if ( change.Kind == "edited" )
		{
			for ( int i = 0; i < worn.Count; i++ )
			{
				var cosmetic = worn[i];
				if ( cosmetic is null || !cosmetic.Avatar || cosmetic.Item != change.Key || !PicassoAvatarClothes.IsRestyled( cosmetic ) ) continue;
				// Its hidden parts are rows of their own: they stay hidden
				var made = AsMade( cosmetic );
				made.HiddenParts = cosmetic.HiddenParts ?? new List<string>();
				worn[i] = made;
				dresser.Save();
				return true;
			}
			return false;
		}
		if ( change.Kind == "hidden" )
		{
			var item = PicassoHistoryWords.HiddenItem( change.Key );
			var hidden = PicassoHistoryWords.HiddenPartOf( change.Key );
			for ( int i = 0; i < worn.Count; i++ )
			{
				var cosmetic = worn[i];
				if ( cosmetic is null || cosmetic.Item != item || !cosmetic.Hides( hidden ) ) continue;
				cosmetic.SetShown( hidden, true );
				dresser.Save();
				return true;
			}
			return false;
		}
		if ( change.Kind == "removed" )
		{
			if ( !dresser.Cosmetics.Removed.Contains( change.Key ) ) return false;
			var removed = new List<string>( dresser.Cosmetics.Removed );
			removed.Remove( change.Key );
			dresser.SetAvatarRemoved( removed );
			return true;
		}
		return false;
	}

	// An avatar item as your avatar wears it: no placement, colour, paint, hidden parts or edits
	static PicassoCosmetic AsMade( PicassoCosmetic cosmetic )
	{
		var made = new PicassoCosmetic();
		made.Item = cosmetic.Item;
		made.Package = cosmetic.Package ?? "";
		made.Avatar = true;
		return made;
	}

	// The stickers on your weapons (weapons) or on your body and cosmetics (not) come off
	bool ResetStickers( bool weapons )
	{
		var stickers = Stickers;
		if ( stickers is null ) return false;
		var kept = new PicassoStickerSet();
		var gone = 0;
		foreach ( var placement in stickers.Mine.Placements )
		{
			if ( (placement.Target == PicassoStickerPlacement.TargetWeapon) == weapons ) gone++;
			else kept.Placements.Add( placement );
		}
		if ( gone == 0 ) return false;
		stickers.Import( Json.Serialize( kept ) );
		return true;
	}

	// ------------------------------------------------------------------ whole parts

	bool Differs( string part )
	{
		if ( part == PicassoHistoryWords.Look )
		{
			var looks = Looks;
			return looks is not null && !looks.IsGuest && looks.Look.IsChanged;
		}
		if ( part == PicassoHistoryWords.Paint ) return Paint is not null && Paint.HasPaint;
		if ( part == PicassoHistoryWords.Cosmetics )
		{
			var dresser = Dresser;
			if ( dresser is null ) return false;
			if ( dresser.Cosmetics.Removed.Count > 0 ) return true;
			foreach ( var cosmetic in dresser.Cosmetics.Worn )
				if ( cosmetic is not null && (!cosmetic.Avatar || PicassoAvatarClothes.IsEdited( cosmetic )) ) return true;
			return false;
		}
		if ( part == PicassoHistoryWords.Effects ) return Effects is not null && Effects.Library.Worn.Count > 0;
		if ( part == PicassoHistoryWords.Weapons ) return Weapons is not null && Weapons.SkinnedItems().Count > 0;
		if ( part == PicassoHistoryWords.ViewModel ) return ViewModels is not null && !ViewModels.WearsOriginal();
		if ( part == PicassoHistoryWords.Stickers ) return Stickers is not null && Stickers.Mine.Placements.Count > 0;
		return false;
	}

	// Each part as made, saved once
	void Original( string part )
	{
		if ( part == PicassoHistoryWords.Look ) Looks.Reset();
		else if ( part == PicassoHistoryWords.Paint ) Paint.Import( "" );
		else if ( part == PicassoHistoryWords.Cosmetics )
		{
			// Only your avatar's items, as it wears them; the ones you took off come back on (adopted again next frame)
			var dresser = Dresser;
			var made = new List<PicassoCosmetic>();
			foreach ( var cosmetic in dresser.Cosmetics.Worn )
				if ( cosmetic is not null && cosmetic.Avatar ) made.Add( AsMade( cosmetic ) );
			dresser.Cosmetics.Removed = new List<string>();
			dresser.WearAll( made );
		}
		else if ( part == PicassoHistoryWords.Effects )
		{
			Effects.Library.Worn.Clear();
			Effects.Save();
		}
		else if ( part == PicassoHistoryWords.Weapons )
		{
			var weapons = Weapons;
			foreach ( var key in weapons.SkinnedItems() ) weapons.UseSkin( key, -1 );
		}
		else if ( part == PicassoHistoryWords.ViewModel ) ViewModels.UseOriginal();
		else if ( part == PicassoHistoryWords.Stickers ) Stickers.Import( "" );
	}

	PicassoHistoryUndo Take( string part )
	{
		var undo = new PicassoHistoryUndo();
		undo.Character = CurrentCharacter();
		undo.Keep( part, Export( part ) );
		return undo;
	}

	// A part's state now as text
	string Export( string part )
	{
		if ( part == PicassoHistoryWords.Look ) return Looks is null ? "" : Json.Serialize( Looks.Look );
		if ( part == PicassoHistoryWords.Paint ) return Paint is not null && Paint.HasPaint ? Paint.Snapshot() : "";
		if ( part == PicassoHistoryWords.Cosmetics )
		{
			var dresser = Dresser;
			if ( dresser is null ) return "";
			var kept = new PicassoCosmetics();
			kept.Worn = dresser.Cosmetics.Worn;
			kept.Removed = dresser.Cosmetics.Removed;
			kept.AvatarFrom = dresser.Cosmetics.AvatarFrom;
			return Json.Serialize( kept );
		}
		if ( part == PicassoHistoryWords.Effects ) return Effects is null ? "" : Json.Serialize( Effects.Library.Worn );
		if ( part == PicassoHistoryWords.Weapons )
		{
			var weapons = Weapons;
			var pairs = new List<string>();
			if ( weapons is not null )
			{
				foreach ( var key in weapons.SkinnedItems() )
				{
					pairs.Add( key );
					pairs.Add( weapons.ActiveSkin( key ).ToString() );
				}
			}
			return Json.Serialize( pairs );
		}
		if ( part == PicassoHistoryWords.ViewModel ) return ViewModels is null ? "" : ViewModels.CurrentCode();
		if ( part == PicassoHistoryWords.Stickers ) return Stickers is null ? "" : Json.Serialize( Stickers.Mine );
		return "";
	}

	// Puts a part back to text from Export, saved once
	void Restore( string part, string text )
	{
		text = text ?? "";
		if ( part == PicassoHistoryWords.Look )
		{
			if ( Looks is null ) return;
			var look = text == "" ? null : Json.Deserialize<PicassoLook>( text );
			Looks.Wear( look ?? new PicassoLook() );
		}
		else if ( part == PicassoHistoryWords.Paint )
		{
			var paint = Paint;
			if ( paint is null ) return;
			if ( text != "" ) paint.RestoreSnapshot( text );
			else if ( paint.HasPaint ) paint.Import( "" );
		}
		else if ( part == PicassoHistoryWords.Cosmetics )
		{
			var dresser = Dresser;
			var kept = text == "" ? null : Json.Deserialize<PicassoCosmetics>( text );
			if ( dresser is null || kept is null ) return;
			dresser.Cosmetics.Removed = kept.Removed ?? new List<string>();
			dresser.WearAll( kept.Worn ?? new List<PicassoCosmetic>() );
		}
		else if ( part == PicassoHistoryWords.Effects )
		{
			var effects = Effects;
			var ids = text == "" ? null : Json.Deserialize<List<string>>( text );
			if ( effects is null || ids is null ) return;
			effects.Library.Worn.Clear();
			foreach ( var id in ids )
			{
				var index = effects.Library.IndexOf( id );
				if ( index >= 0 ) effects.Library.Wear( index );
			}
			effects.Save();
		}
		else if ( part == PicassoHistoryWords.Weapons )
		{
			var weapons = Weapons;
			var pairs = text == "" ? null : Json.Deserialize<List<string>>( text );
			if ( weapons is null || pairs is null ) return;
			var wanted = new Dictionary<string, int>();
			for ( int i = 0; i + 1 < pairs.Count; i += 2 ) wanted[pairs[i]] = int.Parse( pairs[i + 1] );
			foreach ( var key in weapons.SkinnedItems() )
				if ( !wanted.ContainsKey( key ) ) weapons.UseSkin( key, -1 );
			// Breen can't read a KeyValuePair's members: walk the keys
			foreach ( var key in wanted.Keys )
				if ( weapons.ActiveSkin( key ) != wanted[key] ) weapons.UseSkin( key, wanted[key] );
		}
		else if ( part == PicassoHistoryWords.ViewModel )
		{
			var viewModels = ViewModels;
			if ( viewModels is not null && viewModels.CurrentCode() != text ) viewModels.SetCode( text );
		}
		else if ( part == PicassoHistoryWords.Stickers )
		{
			// Body and cosmetic stickers only go back on the character they were placed on (the import skips them elsewhere)
			if ( Stickers is not null ) Stickers.Import( text );
		}
	}

	// Kept per character: put back only on the character they were taken on
	static bool PerCharacter( string part ) => part == PicassoHistoryWords.Look || part == PicassoHistoryWords.Paint
		|| part == PicassoHistoryWords.Cosmetics || part == PicassoHistoryWords.Effects;

	string CurrentCharacter()
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		return watch is null || watch.Body is null ? "" : watch.Character;
	}

	// One History toast at a time, over the page's menu, else wherever the loadouts show theirs (the menu, or play).
	// A toast without an Undo of its own (a refusal, nothing to clear, an error) still offers the last Undo kept, so a
	// later click never loses one; only a used Undo or a newer one replaces it.
	void Toast( string text, string kind, PicassoHistoryUndo undo )
	{
		if ( undo is not null && !undo.IsEmpty ) LastUndo = undo;
		var offered = LastUndo;
		System.Action action = null;
		if ( offered is not null )
		{
			action = () =>
			{
				// Refused (too soon, a model loading): the Undo is offered again
				if ( !Undo( offered ) ) Toast( PicassoHistoryWords.Wait, "info", offered );
			};
		}
		var label = action is null ? "" : "Undo";
		if ( _toastOn is not null && _toastOn.IsValid() )
		{
			PicassoToasts.ShowReplacing( _toastOn, ToastSlot, text, kind, label, action );
			return;
		}
		var loadouts = Scene.GetSystem<PicassoLoadoutSystem>();
		if ( loadouts is not null ) loadouts.Notify( text, kind, label, action );
	}

	PicassoModelsSystem Models => Scene.GetSystem<PicassoModelsSystem>();
	PicassoLookSystem Looks => Scene.GetSystem<PicassoLookSystem>();
	PicassoBodyPaintSystem Paint => Scene.GetSystem<PicassoBodyPaintSystem>();
	PicassoDresserSystem Dresser => Scene.GetSystem<PicassoDresserSystem>();
	PicassoEffectsSystem Effects => Scene.GetSystem<PicassoEffectsSystem>();
	PicassoWeaponSystem Weapons => Scene.GetSystem<PicassoWeaponSystem>();
	PicassoViewModelSystem ViewModels => Scene.GetSystem<PicassoViewModelSystem>();
	PicassoStickerSystem Stickers => Scene.GetSystem<PicassoStickerSystem>();
}
