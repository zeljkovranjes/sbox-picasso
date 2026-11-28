/// <summary>
/// A whole view model look (what you wear, or a saved skin): the settings every weapon takes, any weapon's own
/// settings in place of them, the arms look (kept by arms model), the effects on the arms by library name, and effects
/// brought along with their scripts (a share: <c>ViewModel.Effect( name, script )</c>).
/// </summary>
public sealed class PicassoViewModelLook
{
	/// <summary>The most weapons with their own settings, and the most effects on the arms.</summary>
	public const int MostWeapons = 32;
	public const int MostEffects = 4;

	public PicassoViewModelSettings Settings { get; set; } = new PicassoViewModelSettings();
	public List<PicassoViewModelWeapon> Weapons { get; set; } = new List<PicassoViewModelWeapon>();
	public PicassoViewModelArms Arms { get; set; } = new PicassoViewModelArms();
	/// <summary>Your picked model's own arms in first person in place of the stock hands (off by default).</summary>
	public bool ModelArms { get; set; }
	/// <summary>Your effects on the arms, by library name.</summary>
	public List<string> Effects { get; set; } = new List<string>();
	/// <summary>Effects carried with their scripts (a share); added to your library when used.</summary>
	public List<PicassoEffectShare> Carried { get; set; } = new List<PicassoEffectShare>();

	/// <summary>The settings weapon <paramref name="key"/> takes: its own, else the look's.</summary>
	public PicassoViewModelSettings For( string key )
	{
		var own = Own( key );
		return own is not null ? own.Settings : Settings;
	}

	/// <summary>Weapon <paramref name="key"/>'s own entry, or null.</summary>
	public PicassoViewModelWeapon Own( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return null;
		foreach ( var weapon in Weapons )
			if ( weapon.Key == key ) return weapon;
		return null;
	}

	/// <summary>Gives weapon <paramref name="key"/> its own settings, starting from the look's (or takes them away).</summary>
	public PicassoViewModelWeapon SetOwn( string key, bool own )
	{
		var found = Own( key );
		if ( !own )
		{
			if ( found is not null ) Weapons.Remove( found );
			return null;
		}
		if ( found is not null || string.IsNullOrEmpty( key ) || Weapons.Count >= MostWeapons ) return found;
		found = new PicassoViewModelWeapon();
		found.Key = key;
		found.Settings = Settings.Copy();
		Weapons.Add( found );
		return found;
	}

	/// <summary>Whether it is the game's own view model: nothing changed anywhere.</summary>
	public bool IsOriginal() => Settings.IsOriginal() && Weapons.Count == 0 && !Arms.Changes() && Effects.Count == 0 && Carried.Count == 0 && !ModelArms;

	public PicassoViewModelLook Copy()
	{
		var copy = new PicassoViewModelLook();
		copy.Settings = Settings.Copy();
		foreach ( var weapon in Weapons )
		{
			var own = new PicassoViewModelWeapon();
			own.Key = weapon.Key;
			own.Settings = weapon.Settings.Copy();
			copy.Weapons.Add( own );
		}
		copy.Arms = Arms.Copy();
		copy.ModelArms = ModelArms;
		copy.Effects.AddRange( Effects );
		foreach ( var carried in Carried )
		{
			var share = new PicassoEffectShare();
			share.Name = carried.Name;
			share.Source = carried.Source;
			copy.Carried.Add( share );
		}
		return copy;
	}
}
