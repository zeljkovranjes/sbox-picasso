/// <summary>
/// What one machine shows of one Picasso object (<see cref="PicassoScenesView"/>): the state it last showed (revision
/// and texts, so a frame without change compares and returns), the model renderers it tinted with what they had
/// before, and the local parts it made: the held weapon, skin dressers, the pose or animation player, the paint's decals.
/// </summary>
public sealed class PicassoScenesShown
{
	public string Key { get; set; } = "";
	public PicassoSceneObject Object { get; set; }
	public int Revision { get; set; } = -1;
	public PicassoSceneItem Item { get; set; }
	public string LookShown { get; set; } = "";
	public string AnimationShown { get; set; } = "";
	public long AnimStartShown { get; set; }
	public string OwnFxShown { get; set; } = "";
	/// <summary>The arms' aim pose held over a body whose animation doesn't pose them for the weapon ("" none), and its player.</summary>
	public string AimShown { get; set; } = "";
	public PicassoPosePlayer AimPlayer { get; set; }
	/// <summary>The head its look asks for: every choice of the body's Head group, and the one to show (0: as it is).</summary>
	public ulong HeadAll { get; set; }
	public ulong HeadWant { get; set; }
	/// <summary>Held still while someone edits it: its animated bodies and their own playback rates.</summary>
	public bool Held { get; set; }
	public List<SkinnedModelRenderer> HeldBodies { get; set; } = new List<SkinnedModelRenderer>();
	public List<float> HeldRates { get; set; } = new List<float>();
	public string DabsShown { get; set; } = "";
	public string EffectsShown { get; set; } = "";
	public string SkinShown { get; set; }
	public string CosmeticsShown { get; set; } = "";
	public string PaintShown { get; set; } = "";
	public string StandIn { get; set; } = "";

	public List<ModelRenderer> Renderers { get; set; } = new List<ModelRenderer>();
	public List<Color> Tints { get; set; } = new List<Color>();
	public List<Material> Materials { get; set; } = new List<Material>();

	public SkinnedModelRenderer Body { get; set; }
	public GameObject Weapon { get; set; }
	public SkinnedModelRenderer WeaponRenderer { get; set; }
	/// <summary>Frames the weapon has waited for its hand's bone object; past a few it settles for another place.</summary>
	public int WeaponTries { get; set; }
	/// <summary>Where the weapon is held: "hold" (the hold bone), "hand" (the hand bone), "body" (merged on the skeleton), "" for none.</summary>
	public string WeaponOn { get; set; } = "";
	public PicassoItemSkinDresser Skin { get; set; }
	public PicassoItemSkinDresser WeaponSkin { get; set; }
	public PicassoItemLook SkinLook { get; set; }
	public string FxShown { get; set; } = "";
	public PicassoPosePlayer Pose { get; set; }
	public PicassoAnimationPlayer Animation { get; set; }
	public GameObject Decals { get; set; }
	public List<PicassoCosmetic> Cosmetics { get; set; }
	/// <summary>A skin shown in place of the synced one while its code is being typed ("" for none).</summary>
	public string Preview { get; set; } = "";
}
