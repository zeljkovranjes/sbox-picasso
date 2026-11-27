/// <summary>
/// Where the camera should fly to show an open part: the point to look at, how far away, and from which heading and
/// height. A class of its own because scripts can't pass engine structs through a delegate
/// (System.Action&lt;Vector3, …&gt; is unavailable).
/// </summary>
public sealed class PicassoCalloutFocus
{
	/// <summary>The point to look at, in the world.</summary>
	public Vector3 Target { get; set; }

	/// <summary>How far from it, in inches.</summary>
	public float Distance { get; set; }

	/// <summary>The camera's heading and how far it looks down, in degrees; NaN keeps the current one.</summary>
	public float Yaw { get; set; }
	public float Pitch { get; set; }
}
