/// <summary>
/// The host's queue for one player's appearance object: the newest text of each section waiting to be written (the
/// last one sent wins), the player's own newest text of each section (kept while the host writes a part it set on
/// them in its place, so reverting gives theirs back), and when the object was last written, so it is updated at most
/// <see cref="PicassoAppearanceSystem.UpdatesPerSecond"/> times a second.
/// </summary>
public sealed class PicassoAppearanceInbox
{
	public PicassoAppearanceNet Net { get; set; }
	public string[] Pending { get; set; } = new string[PicassoAppearanceSystem.Sections];
	/// <summary>The player's own newest text of each section (null: none taken yet).</summary>
	public string[] Own { get; set; } = new string[PicassoAppearanceSystem.Sections];
	public bool Waiting { get; set; }
	public float WrittenAt { get; set; } = -1000f;
}
