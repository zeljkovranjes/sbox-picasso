/// <summary>
/// Your skins of each item (several per item, one in use): made, duplicated, renamed, deleted (and put back),
/// edited as code or as a look (a look is written back with <see cref="PicassoItemSkinSource.Rewrite"/>, so the skin's
/// script and comments stay), effects attached, stickers placed, shared as JSON
/// <c>{"Name","Weapon","Source","Effects","Designs"}</c> and imported without duplicates (by the fingerprint of their
/// code). An exported skin carries the scripts of the effects it attaches and your own sticker designs its stickers
/// name; importing it adds them to your effects library through <see cref="PicassoEffectsSystem.ImportEffect"/> (which
/// gives back an identical effect already there, whatever its name, and the skin's code then names that one) and to
/// your sticker designs through <see cref="PicassoStickerSystem.ImportDesign"/> (renamed in the code the same way).
/// Looks read from code are cached by code.
/// </summary>
public sealed class PicassoWeaponSkins
{
	const int MaxCachedLooks = 128;

	Scene _scene;
	PicassoWeaponStore _store;
	PicassoItemSkinSource _skinCode = new PicassoItemSkinSource();
	Dictionary<string, PicassoItemLook> _looks = new Dictionary<string, PicassoItemLook>();

	public PicassoWeaponSkins( Scene scene, PicassoWeaponStore store )
	{
		_scene = scene;
		_store = store;
	}

	PicassoItemSkinLibrary Library => _store.Library;

	public int Count( string key )
	{
		var set = Library.Find( key );
		return set is null ? 0 : set.Skins.Count;
	}

	public string Name( string key, int index )
	{
		var skin = Library.Skin( key, index );
		return skin is null ? "" : skin.Name;
	}

	public int Active( string key )
	{
		var set = Library.Find( key );
		return set is null ? -1 : set.Active;
	}

	public void Use( string key, int index )
	{
		var set = Library.Ensure( key );
		if ( set is null ) return;
		set.Active = index >= 0 && index < set.Skins.Count ? index : -1;
		_store.Save();
	}

	public int Create( string key, string name )
	{
		var index = Library.AddSkin( key, name, "" );
		if ( index >= 0 ) _store.Save();
		return index;
	}

	public int Add( string key, string name, string source )
	{
		var index = Library.AddSkin( key, name, source );
		if ( index >= 0 ) _store.Save();
		return index;
	}

	public int Duplicate( string key, int index )
	{
		var skin = Library.Skin( key, index );
		if ( skin is null ) return -1;
		return Add( key, skin.Name + " copy", skin.Source );
	}

	public void Rename( string key, int index, string name )
	{
		var skin = Library.Skin( key, index );
		if ( skin is null ) return;
		skin.Name = PicassoItemSkinLibrary.CleanName( name );
		_store.Save();
	}

	public void Delete( string key, int index )
	{
		Library.RemoveSkin( key, index );
		_store.Save();
	}

	/// <summary>Puts a deleted skin back at <paramref name="index"/>, in use again when it was (Undo).</summary>
	public void Restore( string key, int index, string name, string source, bool wasActive )
	{
		var set = Library.Ensure( key );
		if ( set is null || set.Skins.Count >= PicassoItemSkinLibrary.MaxSkinsPerItem ) return;
		var skin = new PicassoItemSkin();
		skin.Name = PicassoItemSkinLibrary.CleanName( name );
		skin.Source = source ?? "";
		var at = Math.Clamp( index, 0, set.Skins.Count );
		set.Skins.Insert( at, skin );
		if ( set.Active >= at ) set.Active++;
		if ( wasActive ) set.Active = at;
		_store.Save();
	}

	public string Source( string key, int index )
	{
		var skin = Library.Skin( key, index );
		return skin is null ? "" : skin.Source;
	}

	public void SetSource( string key, int index, string source )
	{
		var skin = Library.Skin( key, index );
		if ( skin is null || skin.Source == (source ?? "") ) return;
		skin.Source = source ?? "";
		_store.SaveSoon();
	}

	public PicassoItemLook Look( string key, int index ) => _skinCode.Read( Source( key, index ) );

	public List<string> Errors( string key, int index )
	{
		_skinCode.Read( Source( key, index ) );
		return new List<string>( _skinCode.Errors );
	}

	/// <summary>What the look's reader can't use in <paramref name="source"/> ("Line N: …" each).</summary>
	public List<string> ErrorsOf( string source )
	{
		_skinCode.Read( source ?? "" );
		return new List<string>( _skinCode.Errors );
	}

	public void SetLook( string key, int index, PicassoItemLook look ) => SetSource( key, index, _skinCode.Rewrite( Source( key, index ), look ) );

	public string Write( PicassoItemLook look ) => _skinCode.Write( look );

	/// <summary>The skin in use on <paramref name="key"/>, made (named <paramref name="name"/>) and used when the original is in use; -1 when the item has no room.</summary>
	public int ForEdit( string key, string name )
	{
		if ( string.IsNullOrEmpty( key ) ) return -1;
		var active = Active( key );
		if ( active >= 0 && active < Count( key ) ) return active;
		var index = Create( key, name );
		if ( index >= 0 ) Use( key, index );
		return index;
	}

	// ---- Stickers

	/// <summary>Copies of skin <paramref name="index"/>'s stickers, each with <see cref="PicassoStickerPlacement.Key"/> set to <paramref name="key"/>.</summary>
	public List<PicassoStickerPlacement> Stickers( string key, int index )
	{
		var copies = new List<PicassoStickerPlacement>();
		if ( Library.Skin( key, index ) is null ) return copies;
		var look = Look( key, index );
		if ( look.Stickers is null ) return copies;
		foreach ( var sticker in look.Stickers )
		{
			if ( sticker is null ) continue;
			var copy = sticker.Copy();
			copy.Target = PicassoStickerPlacement.TargetWeapon;
			copy.Key = key;
			copies.Add( copy );
		}
		return copies;
	}

	/// <summary>
	/// Sets skin <paramref name="index"/>'s stickers to <paramref name="stickers"/> (held to the limits; packed or invalid
	/// ones left out, at most <see cref="PicassoItemLook.MaxStickers"/>), its script and the rest of its look kept.
	/// </summary>
	public void SetStickers( string key, int index, List<PicassoStickerPlacement> stickers )
	{
		if ( Library.Skin( key, index ) is null ) return;
		var look = Look( key, index );
		var kept = new List<PicassoStickerPlacement>();
		if ( stickers is not null )
		{
			foreach ( var sticker in stickers )
			{
				if ( kept.Count >= PicassoItemLook.MaxStickers ) break;
				if ( sticker is null || sticker.Packed ) continue;
				var clean = sticker.Sanitized();
				if ( clean is null ) continue;
				clean.Target = PicassoStickerPlacement.TargetWeapon;
				clean.Key = "";
				kept.Add( clean );
			}
		}
		look.Stickers = kept;
		SetLook( key, index, look );
	}

	public string ActiveSource( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return "";
		var set = Library.Find( key );
		if ( set is null || set.Active < 0 || set.Active >= set.Skins.Count ) return "";
		return set.Skins[set.Active].Source;
	}

	/// <summary>The look <paramref name="source"/> reads as, cached by code (shared: don't change it); null for "".</summary>
	public PicassoItemLook LookOf( string source )
	{
		if ( string.IsNullOrEmpty( source ) ) return null;
		if ( _looks.ContainsKey( source ) ) return _looks[source];
		if ( _looks.Count >= MaxCachedLooks ) _looks.Clear();
		var look = _skinCode.Read( source );
		_looks[source] = look;
		return look;
	}

	// ---- Effects

	/// <summary>Attaches a library effect; false when it is attached already or the skin carries <see cref="PicassoItemLook.MaxEffects"/>.</summary>
	public bool Attach( string key, int index, string effect )
	{
		var look = Look( key, index );
		if ( string.IsNullOrEmpty( effect ) || look.Effects.Contains( effect ) || look.Effects.Count >= PicassoItemLook.MaxEffects ) return false;
		look.Effects.Add( effect );
		SetLook( key, index, look );
		return true;
	}

	public void Detach( string key, int index, string effect )
	{
		var look = Look( key, index );
		if ( !look.Effects.Remove( effect ) ) return;
		SetLook( key, index, look );
	}

	PicassoEffectsSystem Effects => _scene.GetSystem<PicassoEffectsSystem>();

	public List<string> LibraryEffects()
	{
		var effects = Effects;
		return effects is null ? new List<string>() : effects.EffectNames();
	}

	// ---- Sharing

	/// <summary>Skin <paramref name="index"/> as JSON with its effects' scripts and your sticker designs; "" if there is none or it is longer than <paramref name="most"/>.</summary>
	public string Export( string key, int index, int most )
	{
		var skin = Library.Skin( key, index );
		if ( skin is null ) return "";
		var share = new PicassoItemSkinShare();
		share.Name = skin.Name;
		share.Weapon = key;
		share.Source = skin.Source;

		var look = _skinCode.Read( skin.Source );
		share.Designs = DesignsOf( look );
		var effects = Effects;
		var attached = look.Effects;
		if ( effects is not null && attached.Count > 0 )
		{
			var names = effects.EffectNames();
			foreach ( var name in attached )
			{
				var at = names.IndexOf( name );
				if ( at < 0 ) continue;
				var carried = new PicassoItemSkinEffect();
				carried.Name = name;
				carried.Source = effects.EffectSource( at );
				share.Effects.Add( carried );
			}
		}

		var json = Json.Serialize( share );
		return json.Length > most ? "" : json;
	}

	/// <summary>
	/// Your own sticker designs <paramref name="look"/>'s stickers name, with their code (stock or unknown names carry
	/// none), each once.
	/// </summary>
	public List<PicassoItemStickerDesign> DesignsOf( PicassoItemLook look )
	{
		var designs = new List<PicassoItemStickerDesign>();
		if ( look is null || look.Stickers is null || look.Stickers.Count == 0 ) return designs;
		var stickers = _scene.GetSystem<PicassoStickerSystem>();
		if ( stickers is null ) return designs;
		foreach ( var sticker in look.Stickers )
		{
			if ( sticker is null || sticker.Packed || string.IsNullOrEmpty( sticker.Sticker ) || Carries( designs, sticker.Sticker ) ) continue;
			var code = stickers.OwnDesignCode( sticker.Sticker );
			if ( string.IsNullOrEmpty( code ) ) continue;
			var design = new PicassoItemStickerDesign();
			design.Name = sticker.Sticker;
			design.Code = code;
			designs.Add( design );
		}
		return designs;
	}

	static bool Carries( List<PicassoItemStickerDesign> designs, string name )
	{
		foreach ( var design in designs )
			if ( design.Name == name ) return true;
		return false;
	}

	/// <summary>Whether <paramref name="design"/> can be kept or shown: a name and code within the sticker code's limits.</summary>
	public static bool DesignFits( PicassoItemStickerDesign design )
	{
		return design is not null && !string.IsNullOrWhiteSpace( design.Name ) && design.Name.Length <= PicassoStickerDesign.MostNameLength
			&& !string.IsNullOrWhiteSpace( design.Code ) && design.Code.Length <= PicassoStickerCode.MostLength;
	}

	/// <summary>
	/// Adds an exported skin (and the effects and sticker designs it carries) to its item's skins; its index, or the
	/// index of the skin already there with the same code; -1 when the JSON is invalid or too big, or the item has no room.
	/// </summary>
	public int Import( string json, int most )
	{
		var share = ReadShare( json, most );
		if ( share is null || string.IsNullOrEmpty( share.Weapon ) ) return -1;
		var source = share.Source ?? "";
		if ( source.Length > PicassoItemCode.MaxSource ) return -1;

		source = ImportEffects( share, source );
		source = ImportDesigns( share, source );
		var same = Library.SameSkin( share.Weapon, source );
		if ( same >= 0 ) return same;
		return Add( share.Weapon, share.Name, source );
	}

	// Each carried effect into your library (an identical one already there is used as it is); the skin's code then
	// names the library's effect
	string ImportEffects( PicassoItemSkinShare share, string source )
	{
		var effects = Effects;
		if ( effects is null || share.Effects is null ) return source;
		foreach ( var carried in share.Effects )
		{
			if ( carried is null || string.IsNullOrWhiteSpace( carried.Source ) ) continue;
			var index = effects.ImportEffect( Json.Serialize( carried ) );
			if ( index < 0 ) continue;
			source = _skinCode.RenameEffect( source, carried.Name ?? "", effects.EffectName( index ) );
		}
		return source;
	}

	// Each carried sticker design into your designs (the same code reuses yours); the skin's stickers then name the
	// design as it is kept
	string ImportDesigns( PicassoItemSkinShare share, string source )
	{
		if ( share.Designs is null || share.Designs.Count == 0 ) return source;
		var stickers = _scene.GetSystem<PicassoStickerSystem>();
		if ( stickers is null ) return source;
		var count = 0;
		foreach ( var design in share.Designs )
		{
			if ( count >= PicassoItemLook.MaxStickers ) break;
			if ( !DesignFits( design ) ) continue;
			count++;
			var kept = stickers.ImportDesign( design.Name, design.Code );
			if ( string.IsNullOrEmpty( kept ) || kept == design.Name ) continue;
			source = RenameSticker( source, design.Name, kept );
		}
		return source;
	}

	// source with every sticker naming design from naming to instead, its script and comments kept
	string RenameSticker( string source, string from, string to )
	{
		var look = _skinCode.Read( source );
		if ( look.Stickers is null ) return source;
		var renamed = false;
		foreach ( var sticker in look.Stickers )
		{
			if ( sticker is null || sticker.Sticker != from ) continue;
			sticker.Sticker = to;
			renamed = true;
		}
		return renamed ? _skinCode.Rewrite( source, look ) : source;
	}

	/// <summary>A skin share read from <paramref name="json"/> (<see cref="Export"/>'s), or null when it is invalid or longer than <paramref name="most"/>.</summary>
	public PicassoItemSkinShare ReadShare( string json, int most )
	{
		if ( string.IsNullOrWhiteSpace( json ) || json.Length > most ) return null;
		try
		{
			return Json.Deserialize<PicassoItemSkinShare>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso weapons: couldn't read a skin to import: {e.Message}" );
			return null;
		}
	}
}
