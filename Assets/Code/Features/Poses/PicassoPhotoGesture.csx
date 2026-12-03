/// <summary>
/// One mouse or key move in photo mode, passed from its stage and root to photo mode (scripts take one-argument
/// delegates only): a drag (orbit or pan, the mouse's move), a wheel turn, or a typed key, with Shift and Ctrl.
/// </summary>
public sealed class PicassoPhotoGesture
{
	/// <summary>A drag: orbit (left) or pan (right or middle).</summary>
	public bool Orbit { get; set; }

	/// <summary>A drag's move this frame, screen pixels.</summary>
	public Vector2 Delta { get; set; }

	/// <summary>A wheel turn, up positive.</summary>
	public float Amount { get; set; }

	/// <summary>A typed key's name, lower case.</summary>
	public string Button { get; set; } = "";

	public bool Shift { get; set; }
	public bool Ctrl { get; set; }
}
