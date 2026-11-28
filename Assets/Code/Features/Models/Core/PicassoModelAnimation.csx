/// <summary>How a worn model is made to move (see <see cref="PicassoModelMotion.Plan"/>).</summary>
public enum PicassoModelAnimation
{
	/// <summary>The citizen's bones by name: bone-merged onto the hidden citizen, so the game's own animation moves it.</summary>
	Merge,
	/// <summary>A human with its own skeleton: the citizen's pose copied onto its bones every frame.</summary>
	Retarget,
	/// <summary>Its own animation graph, driven by the player's speed, ground and aim.</summary>
	Graph,
	/// <summary>Its own sequences (idle, walk, run, jump or fly), picked by speed and ground.</summary>
	Sequences,
	/// <summary>No animation of its own and not a human: stands as made, bobbing gently while it moves.</summary>
	Still
}
