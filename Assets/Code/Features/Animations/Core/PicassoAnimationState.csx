/// <summary>
/// What other players see of your custom animation (the network's animation section, JSON): the animation's code
/// (<see cref="PicassoAnimationCode"/>, "" for none) and a count that goes up on each new start, so the same animation
/// plays again from its start. Engine-free.
/// </summary>
public sealed class PicassoAnimationState
{
	/// <summary>The animation playing, as code ("" for none).</summary>
	public string Code { get; set; } = "";

	/// <summary>Goes up on every start.</summary>
	public int Serial { get; set; }

	public bool IsActive => !string.IsNullOrEmpty( Code );

	/// <summary>Why it can't be sent or shown, or "".</summary>
	public string Refusal()
	{
		if ( Code is null ) return "The animation is malformed.";
		if ( Code == "" ) return "";
		return PicassoAnimationLimits.Refusal( Code );
	}
}
