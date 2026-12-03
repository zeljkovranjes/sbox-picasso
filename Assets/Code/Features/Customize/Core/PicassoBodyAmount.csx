/// <summary>One body dial's setting in a look: -1 (the least) to 1 (the most), 0 the model as made.</summary>
public sealed class PicassoBodyAmount
{
	/// <summary>The dial's name (<see cref="PicassoBodyDial.Name"/>), e.g. "height".</summary>
	public string Dial { get; set; } = "";

	/// <summary>-1 to 1.</summary>
	public float Amount { get; set; }
}
