/// <summary>
/// One emote or preset pose of the catalog: the model's own sequence (by name) and how it plays. A held pose is a
/// sequence held on one frame (<see cref="Frame"/>, 0 to 1 of its length). Engine-free.
/// </summary>
public sealed class PicassoEmote
{
	/// <summary>Stable key, what the network sends ("wave", "pose-sit").</summary>
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public PicassoEmoteKind Kind { get; set; } = PicassoEmoteKind.Loop;
	/// <summary>The sequence on the model ("bindPose", "IdlePose_Default").</summary>
	public string Sequence { get; set; } = "";
	/// <summary>Picasso's own recording (<c>/poses/emotes/&lt;Track&gt;.json</c>, a <see cref="PicassoEmoteTrack"/>) instead of a sequence; "" for none.</summary>
	public string Track { get; set; } = "";
	/// <summary>Where a held pose sits in its sequence, 0 to 1.</summary>
	public float Frame { get; set; }
	/// <summary>Playback speed (1 as made).</summary>
	public float Speed { get; set; } = 1f;
	/// <summary>The T-pose: the bind pose with the upper arms raised level.</summary>
	public bool ArmsLevel { get; set; }
	/// <summary>Search words beside the name.</summary>
	public string Words { get; set; } = "";

	public bool IsPose => Kind == PicassoEmoteKind.Pose;
}
