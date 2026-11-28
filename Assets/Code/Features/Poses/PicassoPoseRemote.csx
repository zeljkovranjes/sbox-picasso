/// <summary>Another player (or a stand-in) whose emote state this machine shows: their object, body, what was shown, and the body's player, hider and props.</summary>
public sealed class PicassoPoseRemote
{
	public string Id { get; set; } = "";
	/// <summary>Their appearance object (null for a stand-in).</summary>
	public PicassoAppearanceNet Net { get; set; }
	public PlayerController Player { get; set; }
	public SkinnedModelRenderer Body { get; set; }
	/// <summary>The state text shown (reference-compared with the synced one), and a stand-in's own text.</summary>
	public string Shown { get; set; }
	public string StandInText { get; set; }
	public PicassoPoseState State { get; set; } = new PicassoPoseState();
	public PicassoPosePlayer Pose { get; set; } = new PicassoPosePlayer();
	public PicassoPoseHider Hider { get; set; } = new PicassoPoseHider();
	public PicassoPoseProps Props { get; set; } = new PicassoPoseProps();
	public float Distance { get; set; }

	public string Incoming => Net is not null && Net.IsValid() ? Net.Emote : StandInText;

	/// <summary>Takes everything off their body.</summary>
	public void Let()
	{
		Pose.Release();
		Hider.Show();
		Props.Clear();
		Shown = null;
	}
}
