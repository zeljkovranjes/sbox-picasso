/// <summary>
/// Effects running on a scene object (<see cref="PicassoEffectsSystem.ShowOnObject"/>): whose (an id such as
/// "scene-" + the object's id), the object they ride, the outfit and script they came from (so the same texts again
/// change nothing), their runs, the body they are pinned to (every joint at the middle of what the object draws,
/// turning with it), the stand-in wearer their scripts read (no player: no body events, but OnUse, OnTouch and OnShot),
/// what is left of their effects budget this frame, and the prop their scripts change (<see cref="PicassoFxProp"/>) with
/// what the object's renderers had before (put back when the effects stop). Budgeted and capped like another player's
/// effects.
/// </summary>
public sealed class PicassoFxObjectEffects
{
	public string Id { get; set; } = "";
	public GameObject Target { get; set; }
	/// <summary>What the object draws (its first model renderer), looked up once; null for none (its own place).</summary>
	public ModelRenderer Renderer { get; set; }
	public string Outfit { get; set; } = "";
	public string Script { get; set; } = "";
	public List<PicassoEffectRun> Runs { get; set; } = new List<PicassoEffectRun>();
	public PicassoFxBody Body { get; set; } = new PicassoFxBody();
	public PicassoFxActor Actor { get; set; }
	public PicassoFxAllowance Allowance { get; set; } = new PicassoFxAllowance();
	/// <summary>Whether its runs are hidden now (the object beyond the effects reach, or gone off).</summary>
	public bool Hidden { get; set; }

	/// <summary>What its scripts set on the object (shared by every run on it).</summary>
	public PicassoFxProp Prop { get; set; } = new PicassoFxProp();
	/// <summary>The prop's version last put on the renderers (-1: never, nothing touched).</summary>
	public int PropShown { get; set; } = -1;

	/// <summary>The object's model renderers the prop changes (at most 8), and each one's own tint and shown state, taken the first time the prop changes them.</summary>
	public List<ModelRenderer> Drawn { get; set; } = new List<ModelRenderer>();
	public List<Color> OwnTint { get; set; } = new List<Color>();
	public List<bool> OwnEnabled { get; set; } = new List<bool>();
	/// <summary>Each renderer's stand-in under <see cref="Holder"/> while the prop is drawn moved (the object itself never moves), else null.</summary>
	public List<ModelRenderer> Copies { get; set; } = new List<ModelRenderer>();
	/// <summary>The stand-ins' holder, a child of the object placed by the prop's Offset, Turn and Size; null until one is needed.</summary>
	public GameObject Holder { get; set; }

	/// <summary>Events heard in the second since <see cref="HeardSince"/> (at most a few a second).</summary>
	public int Heard { get; set; }
	public float HeardSince { get; set; }
}
