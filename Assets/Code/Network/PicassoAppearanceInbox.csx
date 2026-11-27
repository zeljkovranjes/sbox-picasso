/// <summary>
/// The host's queue for one player's appearance object: the newest text of each section waiting to be written (the
/// last one sent wins) and when the object was last written, so it is updated at most
/// <see cref="PicassoAppearanceSystem.UpdatesPerSecond"/> times a second.
/// </summary>
public sealed class PicassoAppearanceInbox
{
	public PicassoAppearanceNet Net { get; set; }
	public string[] Pending { get; set; } = new string[PicassoAppearanceSystem.Sections];
	public bool Waiting { get; set; }
	public float WrittenAt { get; set; } = -1000f;
}
