/// <summary>One body group's picked choice.</summary>
public sealed class PicassoBodyChoice
{
	/// <summary>The body-group name, as the model has it.</summary>
	public string Group { get; set; } = "";

	/// <summary>The choice index within the group.</summary>
	public int Choice { get; set; }
}
