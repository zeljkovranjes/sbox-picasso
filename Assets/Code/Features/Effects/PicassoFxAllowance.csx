/// <summary>
/// What is left this frame of one player's effects budget (<see cref="PicassoAdminBudget"/>: layers, lights, sprites
/// out at once), taken by their runs in order: past it the last layers and lights wait and sprites thin out. Without a
/// budget, nothing is held back.
/// </summary>
public sealed class PicassoFxAllowance
{
	const int Plenty = 1000000;

	public int Layers { get; set; } = Plenty;
	public int Lights { get; set; } = Plenty;
	public int Sprites { get; set; } = Plenty;
	/// <summary>Sprites its runs may still simulate this frame (<see cref="PicassoFxCaps.PlayerSimulated"/>, whatever the budget).</summary>
	public int Simulated { get; set; } = PicassoFxCaps.PlayerSimulated;
	/// <summary>Beams its runs may still draw, and afterimage copies they may still show, this frame (the caps at the host's level; whoever runs them sets them after <see cref="Reset"/>).</summary>
	public int Beams { get; set; } = PicassoFxCaps.BeamsPerPlayer;
	public int Ghosts { get; set; } = PicassoFxCaps.GhostsPerPlayer;

	/// <summary>Starts a frame with <paramref name="budget"/> (null: no limit).</summary>
	public void Reset( PicassoAdminBudget budget )
	{
		Layers = budget is null ? Plenty : budget.Layers;
		Lights = budget is null ? Plenty : budget.Lights;
		Sprites = budget is null ? Plenty : budget.Sprites;
		Simulated = PicassoFxCaps.PlayerSimulated;
		Beams = PicassoFxCaps.BeamsPerPlayer;
		Ghosts = PicassoFxCaps.GhostsPerPlayer;
	}

	/// <summary>Takes one beam; false when none are left.</summary>
	public bool TakeBeam()
	{
		if ( Beams <= 0 ) return false;
		Beams--;
		return true;
	}

	/// <summary>Takes up to <paramref name="count"/> afterimage copies; how many may show.</summary>
	public int TakeGhosts( int count )
	{
		var given = Math.Clamp( count, 0, Ghosts );
		Ghosts -= given;
		return given;
	}

	/// <summary>Gives back <paramref name="count"/> copies taken but not shown.</summary>
	public void GiveGhosts( int count ) => Ghosts += Math.Max( 0, count );

	/// <summary>Takes one layer of <paramref name="kind"/>; false when the budget has none left for it.</summary>
	public bool TakeLayer( int kind )
	{
		if ( Layers <= 0 ) return false;
		if ( kind == PicassoFxLayer.KindLight )
		{
			if ( Lights <= 0 ) return false;
			Lights--;
		}

		Layers--;
		return true;
	}

	/// <summary>Takes <paramref name="count"/> sprites to simulate; false (nothing taken) when not that many are left.</summary>
	public bool TakeSimulated( int count )
	{
		if ( count > Simulated ) return false;
		Simulated -= Math.Max( 0, count );
		return true;
	}

	/// <summary>Takes up to <paramref name="count"/> sprites; how many may show.</summary>
	public int TakeSprites( int count )
	{
		var given = Math.Clamp( count, 0, Sprites );
		Sprites -= given;
		return given;
	}
}
