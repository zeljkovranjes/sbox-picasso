/// <summary>
/// One opening of appearance code: what you wear now (or an outfit) written as code, read back as you type, shown on
/// your character as a try-on that saves nothing, and kept only on <see cref="Save"/>. <see cref="Revert"/> takes every
/// try-on off, so you look exactly as before. Each part (look, cosmetics, paint, effects, weapon skins) is tried on or
/// saved only when the code's differs from what you wear, so an untouched part never moves (your paint stays at full
/// detail). A look and paint written for another character go on only that character, as outfits do.
/// </summary>
public sealed class PicassoAppearanceCodeSession
{
	Scene _scene;
	PicassoAppearanceReader _reader = new PicassoAppearanceReader();
	PicassoAppearanceWriter _writer = new PicassoAppearanceWriter();
	PicassoAppearanceCatalog _catalog;
	// The outfit opened (a workshop fork or a kept one), null for what you wear
	PicassoOutfit _outfit;
	// The last text read and what it gave (Check and the preview read the same text once)
	string _readText;
	PicassoAppearanceResult _read;

	// What you wear now, part by part, to compare the code's against
	string _wornLook = "";
	string _wornCosmetics = "";
	string _wornPaint = "";
	string _wornEffects = "";
	List<PicassoAppearanceWeapon> _wornWeapons = new List<PicassoAppearanceWeapon>();
	string _wornViewModel = "";
	string _wornStickers = "";

	/// <summary>"Your appearance" or the outfit's name.</summary>
	public string Title { get; private set; } = "";

	/// <summary>What it is, in a line.</summary>
	public string Subtitle { get; private set; } = "";

	/// <summary>The code it opens with.</summary>
	public string Source { get; private set; } = "";

	/// <summary>The line (from 1) of the part it was opened at; 0 for the top.</summary>
	public int FocusLine { get; private set; }

	/// <summary>The reference entries the IDE adds while it is open.</summary>
	public List<PicassoFxDoc> Docs { get; private set; }

	/// <summary>Whether it edits an outfit (saved among your outfits) rather than what you wear.</summary>
	public bool IsOutfit => _outfit is not null;

	/// <summary>A note from the last <see cref="Save"/> (why it couldn't, or what it left alone); "" for none.</summary>
	public string Note { get; private set; } = "";

	/// <summary>How many times the code was tried on (probes).</summary>
	public int Previews { get; private set; }

	/// <param name="outfit">The outfit to open, or null for what you wear now.</param>
	/// <param name="focus">"", "look", "cosmetics", "paint", "effects", "weapons" or "viewmodel".</param>
	public PicassoAppearanceCodeSession( Scene scene, PicassoOutfit outfit, string focus )
	{
		_scene = scene;
		_outfit = outfit;
		var worn = Current();
		Remember( worn );

		var appearance = outfit is null ? worn : FromOutfit( outfit );
		_catalog = Catalog( appearance );
		Docs = new PicassoAppearanceDocs( _catalog ).Entries;
		Source = PicassoAppearanceSections.WithPart( _writer.Write( appearance, _catalog ), focus );
		FocusLine = PicassoAppearanceSections.LineOf( Source, focus );

		var name = outfit is null ? "" : outfit.Name ?? "";
		Title = outfit is null ? "Your appearance" : name == "" ? "Outfit" : name;
		Subtitle = outfit is null ? "What you wear now, as code. It shows on you as you type." : "This outfit as code. It shows on you as you type; Save keeps it among your outfits.";
	}

	PicassoLookSystem Looks => _scene.GetSystem<PicassoLookSystem>();
	PicassoDresserSystem Dresser => _scene.GetSystem<PicassoDresserSystem>();
	PicassoBodyPaintSystem Paint => _scene.GetSystem<PicassoBodyPaintSystem>();
	PicassoEffectsSystem Effects => _scene.GetSystem<PicassoEffectsSystem>();
	PicassoWeaponSystem Weapons => _scene.GetSystem<PicassoWeaponSystem>();
	PicassoOutfitSystem Outfits => _scene.GetSystem<PicassoOutfitSystem>();
	PicassoViewModelSystem ViewModels => _scene.GetSystem<PicassoViewModelSystem>();
	PicassoStickerSystem Stickers => _scene.GetSystem<PicassoStickerSystem>();

	// The stickers as one set's JSON (placed on your character now), "" for none
	string StickersJson( PicassoAppearance appearance )
	{
		if ( appearance.Stickers.Count == 0 ) return "";
		var set = new PicassoStickerSet();
		set.Character = Outfits.Character;
		foreach ( var p in appearance.Stickers ) set.Placements.Add( p );
		return Json.Serialize( set );
	}

	void SaveStickers( PicassoAppearance appearance )
	{
		var stickers = Stickers;
		var json = StickersJson( appearance );
		if ( stickers is null || json == _wornStickers ) return;
		var skipped = stickers.Import( json );
		if ( skipped != "" ) Note = skipped;
	}

	// ---- Reading

	/// <summary>The code read (once per text): the appearance and its mistakes. Never throws.</summary>
	public PicassoAppearanceResult Read( string code )
	{
		code = code ?? "";
		if ( _read is not null && code == _readText ) return _read;
		try
		{
			_read = _reader.Read( code, _catalog );
		}
		catch ( Exception e )
		{
			_read = new PicassoAppearanceResult();
			var error = new PicassoFxError();
			error.Line = 1;
			error.Column = 1;
			error.Message = "This code couldn't be read: " + e.Message;
			_read.Errors.Add( error );
		}
		_readText = code;
		return _read;
	}

	/// <summary>The first mistake in <paramref name="code"/>, or null (the IDE underlines it).</summary>
	public PicassoFxError Check( string code ) => Read( code ).FirstError();

	// ---- Trying on and keeping

	/// <summary>
	/// Shows <paramref name="code"/> on your character, saving nothing: each part whose code differs from what you
	/// wear is tried on, the others show your own. Code with mistakes leaves the last good try-on showing.
	/// </summary>
	public void Preview( string code )
	{
		var result = Read( code );
		if ( !result.IsGood ) return;
		Previews++;

		var appearance = result.Appearance;
		var here = OnThisCharacter( appearance );
		var look = Json.Serialize( appearance.Outfit.Look );
		if ( here && look != _wornLook ) Looks.TryOn( appearance.Outfit.Look );
		else Looks.StopTryOn();

		if ( Json.Serialize( appearance.Outfit.Cosmetics ) != _wornCosmetics ) Dresser.TryOnAll( appearance.Outfit.Cosmetics );
		else Dresser.StopTryOn();

		var paint = here ? PaintJson( appearance ) : _wornPaint;
		if ( paint != _wornPaint ) Paint.TryOn( paint );
		else Paint.StopTryOn();

		var effects = EffectsJson( appearance );
		if ( effects != _wornEffects ) Effects.TryOnOutfit( effects );
		else Effects.StopTryOnOutfit();

		var weapons = Weapons;
		weapons.StopTryOn();
		foreach ( var key in WeaponKeys( appearance ) )
		{
			var wanted = SourceOf( appearance.Weapons, key );
			if ( wanted != SourceOf( _wornWeapons, key ) ) weapons.TryOn( key, wanted );
		}

		var stickers = Stickers;
		if ( stickers is not null && !IsOutfit )
		{
			var wanted = StickersJson( appearance );
			stickers.TryOn( wanted != _wornStickers ? wanted : null );
		}

		// Your view model (not an outfit's: outfits don't carry one) shows in first person, to you alone
		var viewModels = ViewModels;
		if ( viewModels is not null && !IsOutfit )
		{
			if ( (appearance.ViewModel ?? "") != _wornViewModel ) viewModels.TryOnCode( appearance.ViewModel ?? "" );
			else viewModels.StopTryOn();
		}
	}

	/// <summary>Takes every try-on off: you look exactly as you did before (or as last saved).</summary>
	public void Revert()
	{
		Looks.StopTryOn();
		Dresser.StopTryOn();
		Paint.StopTryOn();
		Effects.StopTryOnOutfit();
		Weapons.StopTryOn();
		ViewModels?.StopTryOn();
		Stickers?.TryOn( null );
	}

	/// <summary>
	/// Keeps <paramref name="code"/>: what you wear (or the outfit, kept among your outfits and worn) and the weapons'
	/// skins, then takes the try-ons off. False, with <see cref="Note"/> saying why, when it has mistakes.
	/// </summary>
	public bool Save( string code )
	{
		Note = "";
		var result = Read( code );
		if ( !result.IsGood )
		{
			Note = "Fix the mistakes first. " + PicassoAppearanceSections.Describe( result.FirstError() );
			return false;
		}

		var appearance = result.Appearance;
		if ( IsOutfit ) SaveOutfit( appearance );
		else SaveWorn( appearance );
		SaveWeapons( appearance );
		if ( !IsOutfit ) SaveViewModel( appearance );
		if ( !IsOutfit ) SaveStickers( appearance );

		Revert();
		Remember( Current() );
		return true;
	}

	void SaveWorn( PicassoAppearance appearance )
	{
		var here = OnThisCharacter( appearance );
		var look = Json.Serialize( appearance.Outfit.Look );
		if ( here && look != _wornLook ) Looks.Wear( Json.Deserialize<PicassoLook>( look ) );

		// Your avatar's items taken off: as written, and any avatar item whose line was deleted (as Take off does)
		var removed = new List<string>( appearance.AvatarRemoved ?? new List<string>() );
		foreach ( var was in Dresser.Cosmetics.Worn )
			if ( was.Avatar && PicassoAvatarClothes.AvatarIndex( appearance.Outfit.Cosmetics, was.Item ) < 0 && !removed.Contains( was.Item ?? "" ) ) removed.Add( was.Item ?? "" );

		var cosmetics = Json.Serialize( appearance.Outfit.Cosmetics );
		if ( cosmetics != _wornCosmetics ) Dresser.WearAll( CopyCosmetics( cosmetics ) );
		if ( !SameKeys( removed, Dresser.AvatarRemoved ) ) Dresser.SetAvatarRemoved( removed );

		var paint = PaintJson( appearance );
		if ( here && paint != _wornPaint ) Paint.Import( paint );

		var effects = EffectsJson( appearance );
		if ( effects != _wornEffects ) Effects.Import( effects );

		if ( !here ) Note = $"The look and paint are for {appearance.Outfit.Model}, not this character: they were left as they were.";
	}

	void SaveOutfit( PicassoAppearance appearance )
	{
		var outfits = Outfits;
		var outfit = ToOutfit( appearance );

		// A kept outfit is replaced by its edit; a workshop one is kept as a copy of yours
		var kept = outfits.Outfits;
		for ( int i = 0; i < kept.Count; i++ )
		{
			if ( kept[i].Created != _outfit.Created || kept[i].Name != _outfit.Name ) continue;
			outfits.Delete( i );
			break;
		}

		if ( !outfits.KeepCopy( outfit ) ) Note = outfits.Character == "" ? "No character to keep it for." : "This character keeps 40 outfits at most: delete one first. It is worn, not kept.";
		outfits.Wear( outfit );
		_outfit = outfit;
		if ( outfit.Model != outfits.Character ) Note = $"Kept. Its look and paint are for {outfit.Model}: they go on when you play that character.";
	}

	void SaveWeapons( PicassoAppearance appearance )
	{
		var weapons = Weapons;
		foreach ( var key in WeaponKeys( appearance ) )
		{
			var wanted = Find( appearance.Weapons, key );
			// As made: no skin in use (your skins kept)
			if ( wanted is not null && wanted.Original )
			{
				if ( weapons.ActiveSkin( key ) >= 0 ) weapons.UseSkin( key, -1 );
				continue;
			}
			// A named skin put back to the plain look, and worn
			if ( wanted is not null && wanted.Plain )
			{
				var plain = SkinIndex( key, wanted.Skin ?? "" );
				if ( plain < 0 ) continue;
				if ( weapons.SkinSource( key, plain ) != "" ) weapons.SetSkinSource( key, plain, "" );
				weapons.UseSkin( key, plain );
				continue;
			}
			if ( SourceOf( appearance.Weapons, key ) == SourceOf( _wornWeapons, key ) ) continue;

			if ( wanted is null )
			{
				weapons.UseSkin( key, -1 );
				continue;
			}

			var index = SkinIndex( key, wanted.Skin ?? "" );
			if ( (wanted.Source ?? "") != "" )
			{
				var share = new PicassoItemSkinShare();
				share.Name = (wanted.Skin ?? "") != "" ? wanted.Skin : "From code";
				share.Weapon = key;
				share.Source = wanted.Source;
				index = weapons.ImportSkin( Json.Serialize( share ) );
				if ( index < 0 )
				{
					Note = $"The skin for {weapons.WeaponName( key )} couldn't be kept (too big, or that weapon has as many skins as it can hold).";
					continue;
				}
			}

			weapons.UseSkin( key, index );
		}
	}

	// Your view model is yours alone: kept when its code changed
	void SaveViewModel( PicassoAppearance appearance )
	{
		var viewModels = ViewModels;
		var code = appearance.ViewModel ?? "";
		if ( viewModels is null || code == _wornViewModel ) return;
		var why = viewModels.SetCode( code );
		if ( why != "" ) Note = "The view model wasn't kept: " + why;
	}

	// ---- What you wear, as an appearance

	PicassoAppearance Current()
	{
		var appearance = new PicassoAppearance();
		var outfit = appearance.Outfit;
		outfit.Model = Outfits.Character;
		outfit.Look = Json.Deserialize<PicassoLook>( Json.Serialize( Looks.Look ) ) ?? new PicassoLook();
		outfit.Cosmetics = CopyCosmetics( Json.Serialize( Dresser.Cosmetics.Worn ) );
		appearance.AvatarRemoved = new List<string>( Dresser.AvatarRemoved );
		appearance.Effects = EffectsOf( Effects.Export() );
		if ( Paint.HasPaint ) PaintOf( appearance, Paint.Export() );
		appearance.Weapons = WornWeapons();
		var viewModels = ViewModels;
		appearance.ViewModel = viewModels is null ? "" : viewModels.CurrentCode();
		var stickers = Stickers;
		if ( stickers is not null ) foreach ( var p in stickers.Mine.Placements ) appearance.Stickers.Add( p.Copy() );
		return appearance;
	}

	// The parts of what you wear, to tell which parts code changes
	void Remember( PicassoAppearance worn )
	{
		_wornLook = Json.Serialize( worn.Outfit.Look );
		_wornCosmetics = Json.Serialize( worn.Outfit.Cosmetics );
		_wornPaint = PaintJson( worn );
		_wornEffects = EffectsJson( worn );
		_wornWeapons = worn.Weapons;
		_wornViewModel = worn.ViewModel ?? "";
		_wornStickers = StickersJson( worn );
	}

	static PicassoAppearance FromOutfit( PicassoOutfit outfit )
	{
		var appearance = new PicassoAppearance();
		var copy = Json.Deserialize<PicassoOutfit>( Json.Serialize( outfit ) ) ?? new PicassoOutfit();
		appearance.Effects = EffectsOf( copy.Effects );
		PaintOf( appearance, copy.Paint );
		copy.Effects = "";
		copy.Paint = "";
		appearance.Outfit = copy;
		return appearance;
	}

	static PicassoOutfit ToOutfit( PicassoAppearance appearance )
	{
		var outfit = new PicassoOutfit();
		outfit.Name = appearance.Outfit.Name ?? "";
		outfit.Model = appearance.Outfit.Model ?? "";
		outfit.Look = Json.Deserialize<PicassoLook>( Json.Serialize( appearance.Outfit.Look ) ) ?? new PicassoLook();
		outfit.Cosmetics = CopyCosmetics( Json.Serialize( appearance.Outfit.Cosmetics ) );
		outfit.Effects = appearance.Effects.Count > 0 ? EffectsJson( appearance ) : "";
		outfit.Paint = PaintJson( appearance );
		outfit.Created = appearance.Outfit.Created;
		return outfit;
	}

	// Whether two lists of clothing paths hold the same paths, in any order
	static bool SameKeys( List<string> a, List<string> b )
	{
		if ( a.Count != b.Count ) return false;
		foreach ( var key in a )
			if ( !b.Contains( key ) ) return false;
		return true;
	}

	static List<PicassoCosmetic> CopyCosmetics( string json )
	{
		var copy = Json.Deserialize<PicassoCosmetics>( "{\"Worn\":" + json + "}" );
		return copy is not null && copy.Worn is not null ? copy.Worn : new List<PicassoCosmetic>();
	}

	static List<PicassoEffectShare> EffectsOf( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return new List<PicassoEffectShare>();
		try
		{
			var outfit = Json.Deserialize<PicassoEffectsOutfit>( json );
			if ( outfit is not null && outfit.Effects is not null ) return outfit.Effects;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso code: couldn't read the effects worn: {e.Message}" );
		}
		return new List<PicassoEffectShare>();
	}

	static string EffectsJson( PicassoAppearance appearance )
	{
		var outfit = new PicassoEffectsOutfit();
		outfit.Effects = appearance.Effects;
		return Json.Serialize( outfit );
	}

	// The paint JSON (PicassoPaintSave's shape) into the appearance, each picture kept as its base64 text
	static void PaintOf( PicassoAppearance appearance, string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return;
		try
		{
			var paint = Json.Deserialize<PicassoAppearancePaint>( json );
			if ( paint is null || paint.Layers is null || paint.Layers.Count == 0 ) return;
			appearance.PaintModel = paint.Model ?? "";
			appearance.Pictures = paint.Layers;
			appearance.PaintSheets = paint.Sheets;
			appearance.PaintActiveSheet = paint.ActiveSheet;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso code: couldn't read the paint: {e.Message}" );
		}
	}

	// The appearance's paint as the Paint system's JSON; "" for none
	static string PaintJson( PicassoAppearance appearance )
	{
		if ( !appearance.HasPaint() ) return "";
		var paint = new PicassoAppearancePaint();
		paint.Model = appearance.PaintModel ?? "";
		paint.Layers = appearance.Pictures;
		paint.Sheets = appearance.PaintSheets;
		paint.ActiveSheet = appearance.PaintActiveSheet;
		// Layers kept with their strokes need the format that reads them
		paint.Version = 1;
		foreach ( var layer in paint.Layers )
			if ( layer.Strokes is not null ) paint.Version = PicassoPaintSave.StrokesVersion;
		return Json.Serialize( paint );
	}

	bool OnThisCharacter( PicassoAppearance appearance )
	{
		var model = appearance.Outfit.Model ?? "";
		return model == "" || model == Outfits.Character;
	}

	// ---- Weapons

	List<PicassoAppearanceWeapon> WornWeapons()
	{
		var worn = new List<PicassoAppearanceWeapon>();
		var weapons = Weapons;
		foreach ( var key in weapons.KnownWeapons() )
		{
			var active = weapons.ActiveSkin( key );
			if ( active < 0 && weapons.SkinCount( key ) == 0 ) continue;
			var weapon = new PicassoAppearanceWeapon();
			weapon.Weapon = key;
			// A weapon with skins worn as made says so (.Original())
			if ( active < 0 ) weapon.Original = true;
			else weapon.Skin = weapons.SkinName( key, active );
			worn.Add( weapon );
		}
		return worn;
	}

	// Every weapon the code or what you wear gives a skin
	List<string> WeaponKeys( PicassoAppearance appearance )
	{
		var keys = new List<string>();
		foreach ( var weapon in _wornWeapons )
			if ( !keys.Contains( weapon.Weapon ) ) keys.Add( weapon.Weapon );
		foreach ( var weapon in appearance.Weapons )
			if ( !keys.Contains( weapon.Weapon ) ) keys.Add( weapon.Weapon );
		return keys;
	}

	// The last line naming key (the one that wins), or null
	static PicassoAppearanceWeapon Find( List<PicassoAppearanceWeapon> weapons, string key )
	{
		PicassoAppearanceWeapon found = null;
		foreach ( var weapon in weapons )
			if ( weapon.Weapon == key ) found = weapon;
		return found;
	}

	// The skin code a list gives key: its own code, else the named skin's; "" for none
	string SourceOf( List<PicassoAppearanceWeapon> weapons, string key )
	{
		var weapon = Find( weapons, key );
		if ( weapon is null || weapon.Original || weapon.Plain ) return "";
		if ( (weapon.Source ?? "") != "" ) return weapon.Source;
		var index = SkinIndex( key, weapon.Skin ?? "" );
		return index >= 0 ? Weapons.SkinSource( key, index ) : "";
	}

	int SkinIndex( string key, string name )
	{
		if ( name == "" ) return -1;
		var weapons = Weapons;
		var count = weapons.SkinCount( key );
		for ( int i = 0; i < count; i++ )
			if ( weapons.SkinName( key, i ) == name ) return i;
		return -1;
	}

	// ---- What the code may name

	PicassoAppearanceCatalog Catalog( PicassoAppearance opened )
	{
		var catalog = new PicassoAppearanceCatalog();
		var body = Dresser.Body;
		var model = body.IsValid() ? body.Model : null;
		if ( model is not null )
		{
			catalog.Character = model.ResourcePath ?? "";

			catalog.Skins = new List<string>();
			for ( int i = 0; i < model.MaterialGroupCount; i++ ) catalog.Skins.Add( model.GetMaterialGroupName( i ) );

			catalog.BodyGroups = new List<string>();
			catalog.BodyGroupChoices = new List<int>();
			foreach ( var group in model.BodyParts )
			{
				var choices = 0;
				foreach ( var choice in group.Choices ) choices++;
				catalog.BodyGroups.Add( group.Name );
				catalog.BodyGroupChoices.Add( choices );
			}

			catalog.Morphs = new List<string>();
			foreach ( var morph in body.Morphs.Names ) catalog.Morphs.Add( morph );
		}

		var dresser = Dresser;
		catalog.Items = new List<string>();
		foreach ( var item in dresser.Catalog.Items ) catalog.Items.Add( item.Path );
		foreach ( var cosmetic in dresser.Cosmetics.Worn )
			if ( !catalog.Items.Contains( cosmetic.Item ?? "" ) ) catalog.Items.Add( cosmetic.Item ?? "" );
		foreach ( var path in dresser.AvatarRemoved )
			if ( !catalog.Items.Contains( path ) ) catalog.Items.Add( path );
		foreach ( var cosmetic in opened.Outfit.Cosmetics )
			if ( !catalog.Items.Contains( cosmetic.Item ?? "" ) ) catalog.Items.Add( cosmetic.Item ?? "" );
		// Your avatar's own items don't count against the cap
		catalog.MostCosmetics = dresser.Rules.Cap + dresser.Rules.AvatarCap;

		var effects = Effects;
		catalog.Effects = new List<PicassoEffectShare>();
		foreach ( var effect in effects.Library.Effects )
		{
			var share = new PicassoEffectShare();
			share.Name = effect.Name;
			share.Source = effect.Source;
			share.Params = effect.Params ?? "";
			catalog.Effects.Add( share );
		}

		var weapons = Weapons;
		catalog.Weapons = new List<string>( weapons.KnownWeapons() );
		catalog.WeaponSkins = new List<PicassoItemSkinShare>();
		foreach ( var key in catalog.Weapons )
		{
			var count = weapons.SkinCount( key );
			for ( int i = 0; i < count; i++ )
			{
				var share = new PicassoItemSkinShare();
				share.Weapon = key;
				share.Name = weapons.SkinName( key, i );
				share.Source = weapons.SkinSource( key, i );
				catalog.WeaponSkins.Add( share );
			}
		}
		foreach ( var weapon in opened.Weapons )
			if ( !catalog.Weapons.Contains( weapon.Weapon ) ) catalog.Weapons.Add( weapon.Weapon );

		return catalog;
	}
}
