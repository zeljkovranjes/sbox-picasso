/// <summary>
/// What a model's armature makes it, as the model selector sorts it (see <see cref="PicassoArmature"/>): a body you
/// can wear (a human, an animal, a bird) or not a body at all (props, vehicles, rigid models), which is never offered.
/// </summary>
public enum PicassoModelKind
{
	/// <summary>Not a body: too few bones, no limbs, or a machine's parts.</summary>
	NotBody,
	/// <summary>Upright, with a spine, a head, arms and legs (extra tails or wings and one missing limb are fine).</summary>
	Human,
	/// <summary>Four legs, or two legs with a tail or a neck, and not upright.</summary>
	Animal,
	/// <summary>Wings and legs.</summary>
	Bird
}
