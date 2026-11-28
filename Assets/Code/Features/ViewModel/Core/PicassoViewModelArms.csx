/// <summary>
/// How your first-person arms look: a colour over their own (<see cref="Colour"/>, "#rrggbb"; "" leaves them as made)
/// and a finish (<see cref="Finish"/>, one of <see cref="PicassoFinishes"/>; "" none), made for the arms model
/// <see cref="Model"/>. Arms looks are kept by arms model: on another arms model this one does nothing (the settings
/// still apply), since its materials are another model's.
/// </summary>
public sealed class PicassoViewModelArms
{
	/// <summary>The arms model it was made for ("weapons/shared/first_person/…vmdl"); "" with no look.</summary>
	public string Model { get; set; } = "";
	public string Colour { get; set; } = "";
	public string Finish { get; set; } = "";

	/// <summary>Whether it changes the arms at all.</summary>
	public bool Changes() => Colour != "" || Finish != "";

	/// <summary>Whether it is for arms model <paramref name="model"/> (a look with no model fits any).</summary>
	public bool Fits( string model ) => Model == "" || Model == (model ?? "");

	public PicassoViewModelArms Copy()
	{
		var copy = new PicassoViewModelArms();
		copy.Model = Model;
		copy.Colour = Colour;
		copy.Finish = Finish;
		return copy;
	}

	public bool Same( PicassoViewModelArms other ) => other is not null && Model == other.Model && Colour == other.Colour && Finish == other.Finish;
}
