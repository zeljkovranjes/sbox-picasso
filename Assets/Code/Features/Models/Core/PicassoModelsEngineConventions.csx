/// <summary>
/// One game engine's asset conventions, as used to order and prune a mount's model paths before the skeleton check
/// (which still decides). Every string is lowercase. Path pieces (<see cref="Layout"/>, <see cref="Characters"/>,
/// <see cref="Skip"/>) are matched with Contains on the lowercased path ('\\' as '/', "mount://&lt;ident&gt;" cut, a
/// leading '/'); name hints (<see cref="CharacterNames"/>, <see cref="SkipNames"/>) on the file name only: a hint
/// ending in '_' is a prefix, any other hint is matched with Contains. The table is
/// <see cref="PicassoModelsAssetConventions.Engines"/>; sources are listed in the feature's CLAUDE.md.
/// </summary>
public sealed class PicassoModelsEngineConventions
{
	/// <summary>Id: "source1", "goldsrc", "idtech3", "unreal4", "unity", "generic" ...</summary>
	public string Engine { get; set; } = "";
	/// <summary>Display name: "Source 1".</summary>
	public string Title { get; set; } = "";
	/// <summary>s&amp;box mount idents known to be this engine ("hl2", "gmod", "css").</summary>
	public string[] Mounts { get; set; } = new string[0];
	/// <summary>Path pieces whose presence identifies the engine ("/models/props_", "/game/").</summary>
	public string[] Layout { get; set; } = new string[0];
	/// <summary>Source file types that identify it, as kept in mount paths (".mdl", ".md3", ".uasset").</summary>
	public string[] Extensions { get; set; } = new string[0];
	/// <summary>Path pieces of character folders (scanned first).</summary>
	public string[] Characters { get; set; } = new string[0];
	/// <summary>Path pieces of prop, environment, weapon and effect folders (never scanned).</summary>
	public string[] Skip { get; set; } = new string[0];
	/// <summary>File-name prefixes and words hinting a character ("sk_", "male_0", "_skeleton").</summary>
	public string[] CharacterNames { get; set; } = new string[0];
	/// <summary>File-name prefixes and words of things that are not bodies ("sm_", "w_", "v_", "_gib").</summary>
	public string[] SkipNames { get; set; } = new string[0];
	/// <summary>Bone-name hints of its usual rigs ("valvebiped.bip01_", "bip01", "mixamorig:", "spine_01").</summary>
	public string[] SkeletonHints { get; set; } = new string[0];
	/// <summary>True when no folder or naming convention is documented: only the generic rules apply.</summary>
	public bool Generic { get; set; }
}
