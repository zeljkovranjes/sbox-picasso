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
	/// <summary>The thing its scripts read and ask (<c>Thing</c>); filled each frame when <see cref="ThingObject"/> is set.</summary>
	public PicassoFxThing Thing { get; set; } = new PicassoFxThing();
	/// <summary>The game object the thing is (set by <see cref="PicassoEffectsSystem.ObjectThing"/>), null for none.</summary>
	public GameObject ThingObject { get; set; }
	/// <summary>Who spawned it (a connection's id, "" unknown): scripted things are capped per spawner.</summary>
	public string Spawner { get; set; } = "";
	/// <summary>The key its own effects' state is kept under (<see cref="PicassoEffectsEntityFx"/>).</summary>
	public string EntityKey { get; set; } = "";
	public float BornAt { get; set; } = -1f;
	public float GroundAt { get; set; } = -10f;
	public float Ground { get; set; }
	public int EffectSeen { get; set; }
	public float EffectAt { get; set; } = -10f;
	/// <summary>Latched own actions kept up each frame on the owning machine: a thruster's thrust, a wheel's brake.</summary>
	public bool ThrustOn { get; set; }
	public bool BrakeOn { get; set; }
	/// <summary>Shown only while this thing's rules play effect <see cref="PlayIndex"/> (a rule's "play effect"); null: always.</summary>
	public PicassoFxThing PlayOf { get; set; }
	public int PlayIndex { get; set; }
	/// <summary>When it stops by itself (an <c>Effects.Play</c> for some seconds), -1 never.</summary>
	public float Until { get; set; } = -1f;
	/// <summary>Which of its <c>Effects.Play</c> slots was used last.</summary>
	public int PlaySlot { get; set; }

	public int Heard { get; set; }
	public float HeardSince { get; set; }
}
