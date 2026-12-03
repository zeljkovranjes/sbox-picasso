/// <summary>
/// Another player's worn effects as this client runs them: whose (their connection id), their controller (for the
/// scripts' inputs; null for a stand-in body) and body, how much of them is worked on (their
/// <see cref="PicassoAppearanceSight"/>), the scripts (at most <see cref="PicassoEffectsSystem.RemoteCap"/>), the runs
/// started so far, where the joints are on that body, whether the runs are hidden (beyond the effects range), the
/// player watched for events (<see cref="PicassoFxActor"/>), the server's rules for them (scripts on or off, the effects
/// budget), when the network last let them go (a death or a leave: kept a while so a respawn carries on), and the
/// events they sent lately (a rate limit).
/// </summary>
public sealed class PicassoEffectsRemote
{
	public string Id { get; set; } = "";
	public PlayerController Player { get; set; }
	/// <summary>A stand-in's (a still's, a photo's or a scene character's body, no player): stopped at once when forgotten, nothing to play out.</summary>
	public bool StandIn { get; set; }
	/// <summary>A tag every run's objects carry (a still camera's, <see cref="PicassoEffectsSystem.TagRemote"/>), "" for none.</summary>
	public string Tag { get; set; } = "";
	public SkinnedModelRenderer Body { get; set; }
	public PicassoAppearanceSight Sight { get; set; }
	public List<string> Sources { get; set; } = new List<string>();
	/// <summary>Each worn script's knob overrides (<see cref="PicassoFxParams"/>' text), in the same order.</summary>
	public List<string> Params { get; set; } = new List<string>();
	public List<PicassoEffectRun> Runs { get; set; } = new List<PicassoEffectRun>();
	/// <summary>Their held weapon's shown skin effects (at most <see cref="PicassoEffectsSystem.WeaponCap"/>) and their runs.</summary>
	public List<string> WeaponSources { get; set; } = new List<string>();
	public List<string> WeaponParams { get; set; } = new List<string>();
	public List<PicassoEffectRun> WeaponRuns { get; set; } = new List<PicassoEffectRun>();
	public PicassoFxBody Fx { get; set; } = new PicassoFxBody();
	public bool Hidden { get; set; }
	public PicassoFxActor Actor { get; set; }
	public bool ScriptsRun { get; set; } = true;
	public PicassoAdminBudget Budget { get; set; }
	public PicassoFxAllowance Allowance { get; set; } = new PicassoFxAllowance();
	/// <summary>When the network let them go (<see cref="PicassoEffectsSystem.ForgetRemote"/>); -1 while shown.</summary>
	public float ForgottenAt { get; set; } = -1f;
	/// <summary>Events heard from them (<see cref="PicassoEffectsSystem.Heard"/>) in the second since <see cref="HeardSince"/>.</summary>
	public int Heard { get; set; }
	public float HeardSince { get; set; }
	/// <summary>The skin changes their effects asked for last (see <see cref="PicassoEffectsSystem"/>).</summary>
	public int SkinStamp { get; set; }
	/// <summary>When their item skins last took their effects' changes (-1: never), and the changes waiting for their turn (null: none).</summary>
	public float SkinItemsAt { get; set; } = -1f;
	public List<PicassoFxSkinPart> SkinItemsWaiting { get; set; }
}
