/// <summary>
/// How many glitch swaps in one scene may draw from the frame buffer copy at once (<see cref="Most"/>): yours and other
/// players' switches together. A swap takes a place when its copies go on (<see cref="Take"/>) and gives it back when
/// they come off (<see cref="Give"/>); one without a place draws the plain variant, which reads nothing from the
/// screen. Previews (their own scenes) always draw the plain variant.
/// </summary>
public sealed class PicassoGlitchBudget : GameObjectSystem
{
	/// <summary>Swaps drawing from the frame buffer copy at once.</summary>
	public const int Most = 2;

	List<PicassoGlitchSwap> _holders = new List<PicassoGlitchSwap>();

	public PicassoGlitchBudget( Scene scene ) : base( scene )
	{
	}

	/// <summary>Swaps holding a place now (for probes).</summary>
	public int Held => _holders.Count;

	/// <summary>Gives <paramref name="swap"/> a place (true), or none when <see cref="Most"/> already hold one (false).</summary>
	public bool Take( PicassoGlitchSwap swap )
	{
		if ( _holders.Contains( swap ) ) return true;
		if ( _holders.Count >= Most ) return false;
		_holders.Add( swap );
		return true;
	}

	/// <summary>Gives back <paramref name="swap"/>'s place, if it had one.</summary>
	public void Give( PicassoGlitchSwap swap )
	{
		_holders.Remove( swap );
	}
}
