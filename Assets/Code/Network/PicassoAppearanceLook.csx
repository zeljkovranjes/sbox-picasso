/// <summary>The look section sent to other players: the character (model path) it is for, and the look.</summary>
public sealed class PicassoAppearanceLook
{
	public string Character { get; set; } = "";
	public PicassoLook Look { get; set; } = new PicassoLook();
}
