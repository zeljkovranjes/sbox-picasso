/// <summary>
/// Your skins of each item (several per item, one in use): made, duplicated, renamed, deleted (and put back),
/// edited as code or as a look, effects attached, shared as JSON <c>{"Name","Weapon","Source","Effects"}</c> and
/// imported without duplicates (by the fingerprint of their code). An exported skin carries the scripts of the effects
/// it attaches; importing it adds them to your effects library through
/// <see cref="PicassoEffectsSystem.ImportEffect"/> (which gives back an identical effect already there, whatever its
/// name, and the skin's code then names that one). Looks read from code are cached by code.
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

	public void SetLook( string key, int index, PicassoItemLook look ) => SetSource( key, index, _skinCode.Write( look ) );

	public string Write( PicassoItemLook look ) => _skinCode.Write( look );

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

	/// <summary>Skin <paramref name="index"/> as JSON with its effects' scripts; "" if there is none or it is longer than <paramref name="most"/>.</summary>
	public string Export( string key, int index, int most )
	{
		var skin = Library.Skin( key, index );
		if ( skin is null ) return "";
		var share = new PicassoItemSkinShare();
		share.Name = skin.Name;
		share.Weapon = key;
		share.Source = skin.Source;

		var effects = Effects;
		var attached = _skinCode.Read( skin.Source ).Effects;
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
	/// Adds an exported skin (and the effects it carries) to its item's skins; its index, or the index of the skin
	/// already there with the same code; -1 when the JSON is invalid or too big, or the item has no room.
	/// </summary>
	public int Import( string json, int most )
	{
		var share = ReadShare( json, most );
		if ( share is null || string.IsNullOrEmpty( share.Weapon ) ) return -1;
		var source = share.Source ?? "";
		if ( source.Length > PicassoItemCode.MaxSource ) return -1;

		source = ImportEffects( share, source );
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

	PicassoItemSkinShare ReadShare( string json, int most )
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
