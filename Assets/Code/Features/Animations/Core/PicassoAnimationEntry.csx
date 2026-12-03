/// <summary>
/// One of your saved animations (<c>picasso/animations/library.json</c>): its code and what lists show of it (read
/// from the code when kept). Engine-free.
/// </summary>
public sealed class PicassoAnimationEntry
{
	/// <summary>Stable key while it is kept.</summary>
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	/// <summary>Seconds it lasts at its own speed.</summary>
	public float Seconds { get; set; }
	public bool Loop { get; set; }
	/// <summary>The character model it was made on ("" for any).</summary>
	public string Model { get; set; } = "";
	/// <summary>When it was first kept (ticks).</summary>
	public long Created { get; set; }
	/// <summary>The animation as code (<see cref="PicassoAnimationCode"/>).</summary>
	public string Code { get; set; } = "";

	/// <summary>Takes name, length and looping from <paramref name="clip"/> (read from <see cref="Code"/>).</summary>
	public void Describe( PicassoAnimationClip clip )
	{
		Name = clip.Name;
		Seconds = clip.Speed > 0f ? clip.Seconds / clip.Speed : clip.Seconds;
		Loop = clip.Loop;
	}
}
