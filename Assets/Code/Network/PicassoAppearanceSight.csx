/// <summary>
/// How much of another player's appearance this client works on, from where their body is against the camera,
/// worked out once a frame per player by <see cref="PicassoAppearanceSystem"/> and read by every feature:
/// - on screen and within <see cref="EffectsRange"/>: everything, effects ticked;
/// - within <see cref="DetailRange"/>: look, cosmetics and paint kept up while on screen; effects hidden past
///   <see cref="EffectsRange"/>;
/// - further: cosmetics hidden, paint and effects let go (made again, one heavy step a frame, on coming back);
/// - off screen (and further than <see cref="AlwaysSeen"/>): nothing done per frame, what was shown stays.
/// </summary>
public sealed class PicassoAppearanceSight
{
	/// <summary>Effects run within this many inches, and are hidden beyond it.</summary>
	public const float EffectsRange = 1500f;
	/// <summary>Look, cosmetics and paint are kept within this many inches; beyond, cosmetics hide and paint and effects are let go.</summary>
	public const float DetailRange = 3000f;
	/// <summary>A body this close counts as on screen whichever way the camera looks (its shadow, a turn of the head).</summary>
	public const float AlwaysSeen = 150f;
	// How far up the body its middle is, in inches
	const float MiddleHeight = 36f;

	/// <summary>How far the body is from the camera, in inches.</summary>
	public float Distance { get; private set; }

	/// <summary>Whether the body is in front of the camera, within its view (plus a margin).</summary>
	public bool OnScreen { get; private set; } = true;

	/// <summary>Look, cosmetic placement and paint are kept up this frame.</summary>
	public bool Detailed => OnScreen && Distance <= DetailRange;

	/// <summary>Cosmetics stay shown, and paint and effects stay made.</summary>
	public bool Kept => Distance <= DetailRange;

	/// <summary>Effects show (hidden past <see cref="EffectsRange"/>).</summary>
	public bool ShowsEffects => Distance <= EffectsRange;

	/// <summary>Effects are ticked this frame.</summary>
	public bool RunsEffects => OnScreen && Distance <= EffectsRange;

	/// <summary>
	/// Works it out for a body at <paramref name="feet"/>, seen from <paramref name="eye"/> looking along
	/// <paramref name="forward"/>; <paramref name="cosine"/> is the cosine of half the view plus a margin.
	/// </summary>
	public void Update( Vector3 eye, Vector3 forward, float cosine, Vector3 feet )
	{
		var to = feet + Vector3.Up * MiddleHeight - eye;
		var distance = to.Length;
		Distance = distance;
		OnScreen = distance <= AlwaysSeen || Vector3.Dot( to, forward ) >= cosine * distance;
	}

	/// <summary>No camera: everything counts as near and on screen.</summary>
	public void Everything()
	{
		Distance = 0f;
		OnScreen = true;
	}
}
