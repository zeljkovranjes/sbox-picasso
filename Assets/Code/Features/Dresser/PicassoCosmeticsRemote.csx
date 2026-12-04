/// <summary>
/// Another player's cosmetics as this client shows them: whose (their connection id), the body they dress, what they
/// wear (heard over the network), the rack wearing it there, how much of them is worked on (their
/// <see cref="PicassoAppearanceSight"/>), and whether the items show (they hide beyond its detail range).
/// </summary>
public sealed class PicassoCosmeticsRemote
{
	public string Id { get; set; } = "";
	public SkinnedModelRenderer Body { get; set; }
	/// <summary>Goes up whenever a new worn list is heard (a co-editing guest's Dresser follows it).</summary>
	public int Version { get; set; }
	public List<PicassoCosmetic> Worn { get; set; } = new List<PicassoCosmetic>();
	public PicassoCosmeticRack Rack { get; set; }
	public PicassoAppearanceSight Sight { get; set; }
	public bool Shown { get; set; } = true;

	/// <summary>Their avatar items they took off (clothing paths, heard with their cosmetics): hidden on their body here too.</summary>
	public List<string> Removed { get; set; } = new List<string>();

	/// <summary>Their avatar's clothing on their body, as the game dressed it here.</summary>
	public PicassoAvatarWardrobe Wardrobe { get; set; }

	/// <summary>Their mouth held still while a balaclava or mask covers it.</summary>
	public PicassoDresserMouth Mouth { get; set; } = new PicassoDresserMouth();
}
