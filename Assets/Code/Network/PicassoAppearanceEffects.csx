/// <summary>
/// The effects section sent to other players: the worn effects (<see cref="PicassoEffectsSystem.RemoteCap"/> at most,
/// read like an outfit's <c>Effects</c>) and the held weapon's shown skin effects (<see cref="PicassoEffectsSystem.WeaponCap"/>
/// at most), kept apart so the server's rules can drop either and a weapon change doesn't restart the worn ones.
/// </summary>
public sealed class PicassoAppearanceEffects
{
	public List<PicassoEffectShare> Effects { get; set; } = new List<PicassoEffectShare>();
	public List<PicassoEffectShare> Weapon { get; set; } = new List<PicassoEffectShare>();
}
