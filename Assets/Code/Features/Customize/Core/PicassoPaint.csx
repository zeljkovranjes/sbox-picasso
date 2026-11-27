/// <summary>
/// One piece's own paint over its skin: the head's ("face"), the chest's (the torso and arms), the legs', the hands',
/// the feet's (also a cosmetic's whole or part colour). A finish (see <see cref="PicassoFinishes"/>; "" for the skin
/// itself), and a colour, a hue round the colour wheel (0 to 1) blended in by Tint (0, the finish's or skin's own
/// colour, to 1); and a motion that moves the colour (the weapon skins' motions: Rainbow, Pulse, Glow, Shimmer, Palette
/// and the clan tag ones; "" for still) at Speed, through Palette ("#rrggbb" each, spaces between; "" for the motion's
/// own). Plain data, saved as JSON with the look.
/// </summary>
public sealed class PicassoPaint
{
	/// <summary>The piece it paints: "face", "chest", "legs", "hands" or "feet".</summary>
	public string Part { get; set; } = "";

	public string Finish { get; set; } = "";
	public float Hue { get; set; } = 0.6f;
	public float Tint { get; set; }

	/// <summary>The motion moving its colour ("" still), how fast (1 the motion's own pace), and its colours.</summary>
	public string Motion { get; set; } = "";
	public float Speed { get; set; } = 1f;
	public string Palette { get; set; } = "";

	/// <summary>Whether it changes anything: a finish, any tint or a motion. A method, so it isn't saved with the paint.</summary>
	public bool IsSet() => Finish != "" || Tint > 0f || Motion != "";

	/// <summary>Takes another piece's paint, so the two match.</summary>
	public void CopyFrom( PicassoPaint other )
	{
		Finish = other.Finish;
		Hue = other.Hue;
		Tint = other.Tint;
		Motion = other.Motion;
		Speed = other.Speed;
		Palette = other.Palette;
	}

	/// <summary>Back to the skin itself.</summary>
	public void Clear()
	{
		Finish = "";
		Tint = 0f;
		Motion = "";
		Speed = 1f;
		Palette = "";
	}
}
