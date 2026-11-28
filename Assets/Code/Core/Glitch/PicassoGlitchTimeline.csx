/// <summary>
/// The glitch swap's timing (<see cref="PicassoGlitchSwap"/>, played by the character switch and the live previews), as
/// the overlay shader's values for one moment. Every value is 0 to 1 unless said. Engine-free.
/// - <b>Playing</b> (<see cref="Total"/> seconds, the Houdini look-dev's curves): the old body breaks into a sparse
///   mosaic, <see cref="Drop"/> of its blocks turning to holes (a few flicker in from 0.07 s, about 40% by 0.26 s, 65%
///   at the swap), matching the share of the silhouette the look-dev's frames show at each time (its holes and its
///   slices together, about 88, 60, 37 and 62% at 0.20, 0.26, 0.33 and 0.39 s); the pattern jumps at the swap and the
///   new body re-forms from the other blocks (none in both) by about 0.52 s, with slices, datamosh, scanlines and a
///   red and cyan fringe, then the RGB split settles in a short swing. <see cref="Cover"/> (1 from
///   <see cref="CoverFull"/> to <see cref="CoverHold"/>, gone by <see cref="CoverGone"/>) is when paint and body
///   effects are held back, and what the plain variant draws whole.
/// - <b>Waiting</b> (a model still downloading): the body stays whole; a brief, faint glitch passes over it every
///   <see cref="BurstEvery"/> seconds; it fades out when the model fails.
/// - <b>Calm</b> (the menu's reduce-motion): a <see cref="CalmTotal"/> second veil (the body's picture softened, up to
///   whole at the swap and back), nothing else; no waiting glitch. It rises once and falls once, so nothing flashes.
/// - <see cref="Veil"/> is also what level of detail 2 draws, from <see cref="Cover"/>.
/// The pattern steps <see cref="StepsPerSecond"/> times a second while it plays (<see cref="Seed"/>): the slices
/// jump, the blocks' order never changes, so no large area flickers.
/// </summary>
public sealed class PicassoGlitchTimeline
{
	public const float Total = 0.72f;
	public const float SwapAt = 0.34f;
	public const float Decay = 0.24f;
	/// <summary>The overlay's blocks cover the whole body from here...</summary>
	public const float CoverFull = 0.26f;
	/// <summary>...to here (across the swap), and are gone from it here.</summary>
	public const float CoverHold = 0.42f;
	public const float CoverGone = 0.58f;
	public const float CalmTotal = 0.36f;
	public const float CalmSwapAt = 0.18f;
	/// <summary>The waiting glitch: how often it passes, and for how long.</summary>
	public const float BurstEvery = 1.6f;
	public const float BurstSeconds = 0.18f;
	public const float FadeSeconds = 0.35f;
	public const float StepsPerSecond = 12f;
	/// <summary>The share of the body's blocks that are holes: <see cref="DropMost"/> times the glitch's strength to
	/// <see cref="DropPower"/>, most at the swap. Fitted to the look-dev's frames (Houdini, measured 2026-11-28): the
	/// overlay's bands never leave the body while it is covered, so its holes alone open what the look-dev's holes and
	/// slices open together.</summary>
	public const float DropMost = 0.66f;
	public const float DropPower = 1.6f;
	// The pattern's jump at the swap
	const float SwapStep = 50f;

	/// <summary>Bands of the body shifted sideways.</summary>
	public float Slice { get; private set; }
	/// <summary>The RGB split: the silhouette's fringe and the channel-split blocks; negative while the settle swings back.</summary>
	public float Split { get; private set; }
	/// <summary>The share of the body's blocks the overlay draws (1: the whole silhouette).</summary>
	public float Cover { get; private set; }
	/// <summary>The share of the body's blocks that are holes, the scene behind showing (never more than <see cref="Cover"/>).</summary>
	public float Drop { get; private set; }
	/// <summary>Datamosh: macroblocks taking their picture from a little way off.</summary>
	public float Mosh { get; private set; }
	/// <summary>The pixel-sort tear: a few bands stretch, streaks glow.</summary>
	public float Sort { get; private set; }
	public float Scan { get; private set; }
	/// <summary>The dropout's glowing block edges.</summary>
	public float Edge { get; private set; }
	/// <summary>The calm veil (reduce motion; level of detail 2): the body's picture softened.</summary>
	public float Veil { get; private set; }
	/// <summary>The pattern's step (a whole number).</summary>
	public float Seed { get; private set; }
	/// <summary>Seconds into playing or waiting (for checks).</summary>
	public float At { get; private set; }
	/// <summary>Reduce motion: the veil only.</summary>
	public bool Calm { get; private set; }
	/// <summary>Whether anything shows now (the overlay is drawn only then).</summary>
	public bool Active { get; private set; }
	/// <summary>Whether the new body is the one shown (past the swap).</summary>
	public bool Swapped { get; private set; }
	/// <summary>Whether it has finished.</summary>
	public bool Done { get; private set; }

	/// <summary>The values <paramref name="t"/> seconds into playing (<paramref name="calm"/>: reduce motion).</summary>
	public void Playing( float t, bool calm )
	{
		Calm = calm;
		At = t;
		var total = calm ? CalmTotal : Total;
		var swap = calm ? CalmSwapAt : SwapAt;
		Done = t >= total;
		Swapped = t >= swap;
		Active = !Done;
		Clear();
		if ( calm )
		{
			Seed = 0f;
			Veil = Done ? 0f : Swapped ? 1f - Ease( (t - swap) / (total - swap) ) : Ease( t / swap );
			return;
		}
		Seed = MathF.Floor( MathF.Max( t, 0f ) * StepsPerSecond ) + (Swapped ? SwapStep : 0f);
		if ( Done ) return;
		var g = Glitch( t );
		Cover = t < CoverFull ? Ease( t / CoverFull ) : t < CoverHold ? 1f : 1f - Ease( (t - CoverHold) / (CoverGone - CoverHold) );
		Veil = Cover;
		Slice = g;
		Drop = MathF.Min( DropMost * MathF.Pow( g, DropPower ), Cover );
		Mosh = g;
		Scan = g;
		Edge = g;
		Sort = Bell( (t - swap + 0.07f) / 0.16f );
		// The settle: after the glitch clears, the split swings once each way and dies away
		var settleFrom = swap + Decay * 0.6f;
		var settle = t >= settleFrom ? 0.45f * MathF.Exp( -(t - settleFrom) * 14f ) * MathF.Cos( (t - settleFrom) * 45f ) : 0f;
		Split = g * 0.8f + settle;
	}

	/// <summary>
	/// The values <paramref name="t"/> seconds into waiting; <paramref name="fading"/> seconds into fading out (-1: not).
	/// </summary>
	public void Waiting( float t, float fading, bool calm )
	{
		Calm = calm;
		At = t;
		Swapped = false;
		Clear();
		var fade = fading < 0f ? 1f : Math.Clamp( 1f - fading / FadeSeconds, 0f, 1f );
		Done = fading >= FadeSeconds;
		// The first pass comes soon after the pick, then one every BurstEvery seconds
		var into = (t + BurstEvery - 0.2f) % BurstEvery;
		var burst = calm || Done || into >= BurstSeconds ? 0f : Bell( into / BurstSeconds ) * fade;
		Slice = 0.22f * burst;
		Split = 0.35f * burst;
		Scan = 0.3f * burst;
		Mosh = 0.15f * burst;
		Cover = 0.12f * burst;
		Seed = MathF.Floor( MathF.Max( t, 0f ) * StepsPerSecond );
		Active = burst > 0f;
	}

	/// <summary>The glitch's strength <paramref name="t"/> seconds into playing: up to 1 at the swap, then away.</summary>
	public static float Glitch( float t )
	{
		var g = t < SwapAt ? Ease( t / SwapAt ) : 1f - Ease( (t - SwapAt) / Decay );
		return g * g;
	}

	/// <summary>Smooth in and out, 0 to 1.</summary>
	public static float Ease( float x )
	{
		var c = Math.Clamp( x, 0f, 1f );
		return c * c * (3f - 2f * c);
	}

	// 0 at both ends, 1 in the middle
	static float Bell( float x )
	{
		var c = Math.Clamp( x, 0f, 1f );
		return MathF.Sin( c * MathF.PI );
	}

	void Clear()
	{
		Slice = 0f;
		Split = 0f;
		Cover = 0f;
		Drop = 0f;
		Mosh = 0f;
		Sort = 0f;
		Scan = 0f;
		Edge = 0f;
		Veil = 0f;
	}
}
