/// <summary>
/// Another player's model as this machine shows it (see <see cref="PicassoModelsSystem.ShowRemote"/>): their
/// controller and citizen renderer, the Body section last handed on, the load in progress, whether their citizen
/// stands in (<see cref="Fallback"/>, with their citizen sections) and the transition on their body.
/// </summary>
public sealed class PicassoModelsRemote
{
	public string Id { get; set; } = "";
	public PlayerController Player { get; set; }
	public SkinnedModelRenderer Renderer { get; set; }
	public PicassoModelsBodySection Section { get; set; }
	public PicassoModelsRequest Request { get; set; }

	/// <summary>Whether their citizen shows in place of their model (not loaded yet, or not available here).</summary>
	public bool Fallback { get; set; }

	/// <summary>Bumped whenever <see cref="Fallback"/> changes.</summary>
	public int Version { get; set; }

	/// <summary>Whether their section goes on again (a new body after a respawn).</summary>
	public bool Retry { get; set; }

	/// <summary>Not tried again before this (RealTime.Now): after their download was over the limit.</summary>
	public float RetryAt { get; set; }

	public PicassoModelsTransition Transition { get; set; } = new PicassoModelsTransition();
}
