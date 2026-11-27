/// <summary>
/// Hands the held weapon's shown skin effects to <see cref="PicassoEffectsSystem.ShowWeaponEffects"/> whenever the
/// held weapon or the code shown on it (its skin in use, a try-on) changes; an unchanged frame compares two strings and
/// allocates nothing. No weapon, or a skin without effects: none.
/// </summary>
public sealed class PicassoWeaponEffectsLink
{
	Scene _scene;
	string _held;
	string _source;
	List<string> _none = new List<string>();

	public PicassoWeaponEffectsLink( Scene scene )
	{
		_scene = scene;
	}

	/// <summary>The effects handed over last (for checks).</summary>
	public List<string> Shown { get; private set; } = new List<string>();

	public void Show( string held, string source, PicassoItemLook look )
	{
		if ( held == _held && source == _source ) return;
		var effects = _scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		_held = held;
		_source = source;
		Shown = held == "" || look is null ? _none : new List<string>( look.Effects );
		effects.ShowWeaponEffects( Shown );
	}
}
