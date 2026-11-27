/// <summary>
/// Where a face region sits, for ringing it on the character: its centre as distances from the eyes, and its
/// half size. Units are the world's (inches); up and forward follow the character.
/// </summary>
public sealed class PicassoFaceRegion
{
	public string Name { get; set; } = "";
	public float Up { get; set; }
	public float Forward { get; set; }
	public float HalfWidth { get; set; }
	public float HalfHeight { get; set; }
}
