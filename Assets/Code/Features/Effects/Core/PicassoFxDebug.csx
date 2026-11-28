/// <summary>
/// The authoring overlay's switch (<c>Debug.Show = true</c>, or the code window's toolbar button) and what it counts
/// for the effect's panel. It draws only for the wearer, only while the code window is open; never for others.
/// </summary>
public sealed class PicassoFxDebug
{
	/// <summary>The script asked for the overlay.</summary>
	public bool Show { get; set; }

	/// <summary>Instructions the effect used last frame, and its frame budget.</summary>
	public int Instructions { get; set; }
	public int Budget { get; set; }

	/// <summary>Sprites showing, and how many it may show.</summary>
	public int Sprites { get; set; }
	public int SpriteCap { get; set; }

	/// <summary>Traces, lights and decals it used last frame (decals alive).</summary>
	public int Traces { get; set; }
	public int Lights { get; set; }
	public int Decals { get; set; }

	/// <summary>What its last frame cost, milliseconds (eased).</summary>
	public float Milliseconds { get; set; }
}
