/// <summary>
/// <c>Body.Dissolve( seconds )</c> and <c>Body.Materialise( seconds )</c> on the wearer's own body: a glowing
/// silhouette (the body overlay's dissolve look, in the overlay's colour) covers the body, the body goes, and the
/// silhouette burns away; materialising runs it backwards. One at a time; 0.1 to 3 seconds; a dissolved body stays
/// gone until it materialises or the effect stops (whoever runs the effect puts it back then).
/// </summary>
public sealed class PicassoFxBodyFade
{
	public const int None = 0;
	public const int Dissolving = 1;
	public const int Materialising = 2;

	// The share of the time the silhouette takes to cover the body, before the body goes (dissolving) or after it comes (materialising)
	const float Cover = 0.25f;

	/// <summary>What it is doing now.</summary>
	public int Kind { get; private set; } = None;

	/// <summary>Whether the body is hidden now.</summary>
	public bool BodyHidden { get; private set; }

	/// <summary>Whether it drives the body overlay now, and how much of the silhouette shows (0 to 1).</summary>
	public bool Drives { get; private set; }
	public float Amount { get; private set; }

	float _start;
	float _seconds = 1f;

	/// <summary>Starts dissolving (<paramref name="materialise"/> false) or materialising at effect time <paramref name="now"/> over <paramref name="seconds"/>.</summary>
	public void Start( bool materialise, float seconds, float now )
	{
		_seconds = float.IsFinite( seconds ) ? Math.Clamp( seconds, PicassoFxCaps.FadeLeastSeconds, PicassoFxCaps.FadeMostSeconds ) : 1f;
		_start = now;
		Kind = materialise ? Materialising : Dissolving;
		Step( now );
	}

	/// <summary>Moves it on to effect time <paramref name="now"/>.</summary>
	public void Step( float now )
	{
		if ( Kind == None )
		{
			Drives = false;
			Amount = 0f;
			return;
		}
		var p = Math.Clamp( (now - _start) / _seconds, 0f, 1f );
		if ( Kind == Dissolving )
		{
			// Covered, then the body goes, then the silhouette burns away
			BodyHidden = p >= Cover;
			Amount = p < Cover ? 1f : 1f - (p - Cover) / (1f - Cover);
		}
		else
		{
			// The silhouette builds up, the body comes, then the silhouette fades off it
			BodyHidden = p < 1f - Cover;
			Amount = p < 1f - Cover ? p / (1f - Cover) : 1f - (p - (1f - Cover)) / Cover;
		}
		Drives = true;
		if ( p >= 1f )
		{
			Kind = None;
			Drives = false;
			Amount = 0f;
		}
	}

	/// <summary>Stops at once with the body shown (the effect stopped).</summary>
	public void Reset()
	{
		Kind = None;
		Drives = false;
		Amount = 0f;
		BodyHidden = false;
	}
}
