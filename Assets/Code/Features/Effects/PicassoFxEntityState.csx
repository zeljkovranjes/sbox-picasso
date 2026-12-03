/// <summary>
/// One entity whose own effects a design changes (<see cref="PicassoEffectsEntityFx"/>): its key and thing, the design
/// shown, its groups, and every part's original state, captured before the first change and put back exactly (each
/// particle effect's colour settings, each light's colour, and whether each effect part was enabled).
/// </summary>
public sealed class PicassoFxEntityState
{
	public string Key { get; set; } = "";
	public GameObject Thing { get; set; }
	public string Design { get; set; } = "";
	public List<GameObject> Groups { get; set; } = new List<GameObject>();

	public List<ParticleEffect> Particles { get; set; } = new List<ParticleEffect>();
	public List<int> ParticleGroup { get; set; } = new List<int>();
	public List<bool> ParticleApplyColor { get; set; } = new List<bool>();
	public List<ParticleGradient> ParticleGradients { get; set; } = new List<ParticleGradient>();
	public List<Color> ParticleTint { get; set; } = new List<Color>();

	public List<Light> Lights { get; set; } = new List<Light>();
	public List<int> LightGroup { get; set; } = new List<int>();
	public List<Color> LightColour { get; set; } = new List<Color>();

	/// <summary>Every part an "off" disables (particle effects, emitters and renderers, lights, legacy systems), with whether it was enabled.</summary>
	public List<Component> Parts { get; set; } = new List<Component>();
	public List<int> PartGroup { get; set; } = new List<int>();
	public List<bool> PartEnabled { get; set; } = new List<bool>();

	/// <summary>The groups a Picasso effect replaces now (each runs as object effects under <see cref="SwapId"/>).</summary>
	public List<int> Swapped { get; set; } = new List<int>();

	public string SwapId( int group ) => Key + "/own" + group;

	/// <summary>What the thing's script or rules ask now, over the design: every effect's colour ("" none) and whether they show.</summary>
	public string RuntimeColour { get; set; } = "";
	public bool RuntimeOn { get; set; } = true;
}
