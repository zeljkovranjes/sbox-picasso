/// <summary>
/// Hands the held weapon's skin effects (its <c>Effects.Add</c> names) and the skin's script to
/// <see cref="PicassoEffectsSystem.ShowWeaponEffects"/> whenever the held weapon or its own code (the skin in use, a
/// try-on; never your effects' overlay, which the script itself changes) changes; an unchanged frame compares two
/// strings and allocates nothing. No weapon, or a skin without effects and script: none. The script's run is named
/// after the skin (<see cref="PicassoEffectsSystem.WeaponScriptName"/>).
/// </summary>
public sealed class PicassoWeaponEffectsLink
{
	const string TryOnName = "Skin tried on";

	Scene _scene;
	PicassoWeaponSkins _skins;
	string _held;
	string _source;
	List<string> _none = new List<string>();

	public PicassoWeaponEffectsLink( Scene scene, PicassoWeaponSkins skins )
	{
		_scene = scene;
		_skins = skins;
	}

	/// <summary>The effects handed over last (for checks).</summary>
	public List<string> Shown { get; private set; } = new List<string>();

	/// <summary>The skin script handed over last, "" for none (for checks).</summary>
	public string Script { get; private set; } = "";

	/// <summary><paramref name="source"/> is the held weapon's own code (a try-on's or the skin in use's), without the overlay.</summary>
	public void Show( string held, string source )
	{
		if ( held == _held && source == _source ) return;
		var effects = _scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		_held = held;
		_source = source;
		var look = held == "" ? null : _skins.LookOf( source );
		Shown = look is null ? _none : new List<string>( look.Effects );
		Script = look is null ? "" : look.Script ?? "";
		effects.WeaponScriptName = Script == "" ? "" : NameOf( held, source );
		effects.ShowWeaponEffects( Shown, Script );
	}

	// The name of the skin whose code source is: the skin in use on held, else a try-on
	string NameOf( string held, string source )
	{
		var active = _skins.Active( held );
		if ( active >= 0 && _skins.Source( held, active ) == source ) return _skins.Name( held, active );
		return TryOnName;
	}
}
