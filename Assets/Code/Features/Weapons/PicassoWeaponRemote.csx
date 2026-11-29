/// <summary>
/// Another player's item skins as their payload brought them (<see cref="PicassoWeaponSystem.ShowOn"/>): the skin code
/// in use per item and their own finishes as sent, the part of them the server's rules and your choices let show, and
/// the dresser on the weapon in their hands.
/// </summary>
public sealed class PicassoWeaponRemote
{
	public GameObject Player { get; set; }
	public PlayerInventory Inventory { get; set; }
	/// <summary>The world model of the weapon in their hands, and its renderer, as last looked up.</summary>
	public GameObject World { get; set; }
	public SkinnedModelRenderer Renderer { get; set; }

	/// <summary>The skin code per item key as sent.</summary>
	public Dictionary<string, string> Sent { get; set; } = new Dictionary<string, string>();

	/// <summary>Their finishes as sent.</summary>
	public List<PicassoItemFinish> SentFinishes { get; set; } = new List<PicassoItemFinish>();

	/// <summary>Their sticker designs as sent: code by design name.</summary>
	public Dictionary<string, string> Designs { get; set; } = new Dictionary<string, string>();

	/// <summary>The skin code per item key that shows here (held back by the rules: left out; effects held back: taken out, the script with them; paint held back: strokes taken out).</summary>
	public Dictionary<string, string> Sources { get; set; } = new Dictionary<string, string>();

	/// <summary>Their finishes that resolve here (none while the rules hold their finishes back).</summary>
	public PicassoItemFinishCatalog Finishes { get; set; }
	public PicassoItemSkinDresser Dresser { get; set; }

	/// <summary>Bumped when a new payload arrives or the rules change what shows, so the dresser shows it again.</summary>
	public int Version { get; set; }

	/// <summary>What their effects lay over their skins now (<see cref="PicassoWeaponSystem.ShowEffectParts"/>).</summary>
	public PicassoItemSkinOverlay Overlay { get; set; } = new PicassoItemSkinOverlay();

	/// <summary>The key of the weapon in their hands as last looked up, "" for none.</summary>
	public string Held { get; set; } = "";

	/// <summary>Whether their weapon skins, and their cosmetic skins, show here (their effects' overlay with them).</summary>
	public bool WeaponSkinsShow { get; set; } = true;
	public bool CosmeticSkinsShow { get; set; } = true;

	/// <summary>The rules' version <see cref="Sources"/> was filtered against (-1: not yet).</summary>
	public int RulesVersion { get; set; } = -1;
}
