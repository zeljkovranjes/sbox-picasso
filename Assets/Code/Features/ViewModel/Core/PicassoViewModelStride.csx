/// <summary>
/// The view model's bob with your stride, worked out as the Sandbox game does (its <c>Player.GetViewModelBob</c>):
/// a 288" stride, the weapon rising on each step and swaying sideways once per pair, both growing with speed (up to
/// 320"/s). Used in place of the game's own when your bob isn't 1, scaled by it. Allocation-free.
/// </summary>
public sealed class PicassoViewModelStride
{
	const float StrideLength = 288f;
	const float MostSpeed = 320f;
	const float Tau = 6.2831855f;

	float _distance;

	/// <summary>The rise (vertical) and sideways (lateral) bob after the last <see cref="Step"/>.</summary>
	public float Vertical { get; private set; }
	public float Lateral { get; private set; }

	/// <summary>Walks on at <paramref name="speed"/> (inches a second, along the ground) for <paramref name="seconds"/>.</summary>
	public void Step( float speed, float seconds )
	{
		speed = Math.Clamp( speed, 0f, MostSpeed );
		_distance = (_distance + speed * Math.Max( seconds, 0f )) % StrideLength;
		var phase = Tau * (_distance / StrideLength);
		var amplitude = speed * 0.005f;
		Vertical = amplitude * (0.3f + 0.7f * MathF.Sin( phase * 2f ));
		Lateral = amplitude * (0.3f + 0.7f * MathF.Sin( phase ));
	}

	/// <summary>How much of the gap to a turn the view model closes this frame at <paramref name="lag"/> (1 none, near 0 most); <paramref name="rate"/> is how fast lag 1 catches up, per second.</summary>
	public static float Follow( float lag, float seconds, float rate )
	{
		lag = Math.Clamp( lag, 0f, 1f );
		if ( lag <= 0f ) return 1f;
		// Lag 1 closes the gap at rate a second, lag 0.1 at ten times that
		rate = Math.Max( rate, 0.01f ) / lag;
		return 1f - MathF.Exp( -rate * Math.Max( seconds, 0f ) );
	}
}
