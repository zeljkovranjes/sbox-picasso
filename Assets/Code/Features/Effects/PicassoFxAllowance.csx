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

	/// <summary>Starts a frame with <paramref name="budget"/> (null: no limit).</summary>
	public void Reset( PicassoAdminBudget budget )
	{
		Layers = budget is null ? Plenty : budget.Layers;
		Lights = budget is null ? Plenty : budget.Lights;
		Sprites = budget is null ? Plenty : budget.Sprites;
	}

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

	/// <summary>Takes up to <paramref name="count"/> sprites; how many may show.</summary>
	public int TakeSprites( int count )
	{
		var given = Math.Clamp( count, 0, Sprites );
		Sprites -= given;
		return given;
	}
}
