/// <summary>
/// A body to start from (Slim, Athletic, Heavy, Short, Tall): amounts for some dials. A build (slim, heavy) sets every
/// build dial and leaves the stature alone; a stature (short, tall) the other way round, so one of each can be combined.
/// </summary>
public sealed class PicassoBodyPreset
{
	public string Name { get; set; } = "";
	public string Label { get; set; } = "";

	/// <summary>The dials it owns: set to its amounts, or to 0 where it gives none.</summary>
	public List<string> Owns { get; set; } = new List<string>();

	public List<PicassoBodyAmount> Amounts { get; set; } = new List<PicassoBodyAmount>();

	/// <summary>The amount it gives <paramref name="dial"/>, 0 for none.</summary>
	public float AmountOf( string dial )
	{
		for ( int i = 0; i < Amounts.Count; i++ )
			if ( Amounts[i].Dial == dial ) return Amounts[i].Amount;
		return 0f;
	}
}
