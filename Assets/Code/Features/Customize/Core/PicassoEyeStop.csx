/// <summary>
/// One colour stop of an eye's iris gradient (<see cref="PicassoEyeLook.Stops"/>): its colour ("#rrggbb") and where it
/// sits along the gradient, 0 to 1 (radial: centre to edge; angular: once round from the gradient's angle; linear:
/// across the iris along the angle). Plain data saved with the look. Engine-free.
/// </summary>
public sealed class PicassoEyeStop
{
	public string Colour { get; set; } = "";
	public float Position { get; set; }

	public float PositionNow() => Position != Position ? 0f : Math.Clamp( Position, 0f, 1f );
}
