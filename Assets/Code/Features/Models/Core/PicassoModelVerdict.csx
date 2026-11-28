/// <summary>
/// What reading one model's armature found (kept in picasso/models-cache.json by <see cref="PicassoModelVerdicts"/>):
/// its kind and why, its bone count, how it will be animated, and when it was last asked for. Engine-free.
/// </summary>
public sealed class PicassoModelVerdict
{
	/// <summary>The model's key (see <see cref="PicassoModelChoice.Key"/>).</summary>
	public string Key { get; set; } = "";

	/// <summary><see cref="PicassoModelKind"/> by name.</summary>
	public string Kind { get; set; } = "";

	public string Reason { get; set; } = "";

	public int Bones { get; set; }

	/// <summary>How the body moves (see <see cref="PicassoModelAnimation"/>), by name.</summary>
	public string Animation { get; set; } = "";

	/// <summary>The model's path once loaded.</summary>
	public string Model { get; set; } = "";

	/// <summary>A counter value: higher is more recent (the cache drops the lowest when full).</summary>
	public long Used { get; set; }

	/// <summary>Whether it can be worn.</summary>
	public bool Wearable => Kind == "Human" || Kind == "Animal" || Kind == "Bird";
}
