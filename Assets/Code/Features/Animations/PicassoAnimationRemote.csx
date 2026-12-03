/// <summary>Another player whose custom animation this machine shows: their object, body, what was read, and the body's player.</summary>
public sealed class PicassoAnimationRemote
{
	public string Id { get; set; } = "";
	public PicassoAppearanceNet Net { get; set; }
	public PlayerController Controller { get; set; }
	public SkinnedModelRenderer Body { get; set; }
	/// <summary>The animation text shown (reference-compared with the synced one).</summary>
	public string Shown { get; set; }
	public PicassoAnimationPlayer Player { get; set; } = new PicassoAnimationPlayer();
	/// <summary>Their emote state as last read, and whether it shows an emote or pose (then theirs steps aside).</summary>
	public string EmoteShown { get; set; }
	public bool Emoting { get; set; }
	/// <summary>The clip their state plays (null for none).</summary>
	public PicassoAnimationClip Clip { get; set; }

	public void Let()
	{
		Player.Release();
		Shown = null;
		Clip = null;
	}
}
