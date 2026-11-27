/// <summary>
/// The shared presets (<see cref="PicassoItemPresets"/>) put to use on an item: the code that shows one (try-on), using
/// one (a skin preset becomes one of the item's skins, once; a finish preset becomes the whole item's finish in the skin
/// in use), and forking one into your own skin or finish to edit its code.
/// </summary>
public sealed class PicassoWeaponPresetUse
{
	PicassoItemPresets _presets;
	PicassoWeaponSkins _skins;
	PicassoWeaponFinishes _finishes;

	public PicassoWeaponPresetUse( PicassoItemPresets presets, PicassoWeaponSkins skins, PicassoWeaponFinishes finishes )
	{
		_presets = presets;
		_skins = skins;
		_finishes = finishes;
	}

	public string SkinSource( string name )
	{
		var preset = _presets.Find( name );
		if ( preset is null ) return "";
		if ( preset.Kind == PicassoItemPreset.SkinKind ) return preset.Source;
		var look = new PicassoItemLook();
		look.Whole.Finish = preset.Name;
		return _skins.Write( look );
	}

	public int Use( string key, string name, int most )
	{
		var preset = _presets.Find( name );
		if ( preset is null || string.IsNullOrEmpty( key ) ) return -1;
		if ( preset.Kind == PicassoItemPreset.SkinKind )
		{
			var share = new PicassoItemSkinShare();
			share.Name = preset.Name;
			share.Weapon = key;
			share.Source = preset.Source;
			var index = _skins.Import( Json.Serialize( share ), most );
			if ( index >= 0 ) _skins.Use( key, index );
			return index;
		}

		var active = _skins.Active( key );
		if ( active < 0 )
		{
			active = _skins.Create( key, preset.Name );
			if ( active < 0 ) return -1;
			_skins.Use( key, active );
		}
		var look = _skins.Look( key, active );
		look.Whole.Finish = preset.Name;
		_skins.SetLook( key, active, look );
		return active;
	}

	public int Fork( string key, string name )
	{
		var preset = _presets.Find( name );
		if ( preset is null ) return -1;
		if ( preset.Kind == PicassoItemPreset.FinishKind ) return _finishes.Add( preset.Name + " copy", preset.Source );
		return _skins.Add( key, preset.Name + " copy", preset.Source );
	}
}
