/// <summary>
/// One model being made ready to wear (yours or another player's): fetched and mounted from sbox.game, loaded from a
/// mounted game the game's way (<c>MountSpawner</c>), or loaded by path; then read (<see cref="PicassoModelsReader"/>).
/// Filled in by <see cref="PicassoModelsSystem"/>'s loader; polled each frame (script tasks give no results).
/// </summary>
public sealed class PicassoModelsRequest
{
	public int Id { get; set; }

	public PicassoModelChoice Choice { get; set; }

	/// <summary>Whose it is: "" for yours, else the player's connection id.</summary>
	public string Owner { get; set; } = "";

	/// <summary>When it was asked for (RealTime.Now).</summary>
	public float Asked { get; set; }

	/// <summary>Whether it was dropped (a newer pick, the player left): its result is thrown away.</summary>
	public bool Cancelled { get; set; }

	/// <summary>Whether it has started loading, and finished (with <see cref="Model"/> or <see cref="Error"/>).</summary>
	public bool Started { get; set; }
	public bool Done { get; set; }

	/// <summary>The loaded model, null on failure.</summary>
	public Model Model { get; set; }

	/// <summary>The model's armature and plan once read.</summary>
	public PicassoModelsReader Reader { get; set; }

	/// <summary>Why it failed ("" while fine).</summary>
	public string Error { get; set; } = "";

	/// <summary>The package's download size in megabytes (workshop only, 0 until known).</summary>
	public float Megabytes { get; set; }

	/// <summary>The loading task (for its fault).</summary>
	public Task Task { get; set; }

	/// <summary>Its place in a download gate (null when nothing is downloaded: a mount, a cached package).</summary>
	public PicassoDownloadTicket Ticket { get; set; }

	/// <summary>Whether its download gate refused it (<see cref="Error"/> says why): nothing was downloaded.</summary>
	public bool Refused { get; set; }

	/// <summary>
	/// Whether its failure would happen again this session (not a model, over the size cap, no model in its package, its
	/// game not installed, not a body): another player wearing it isn't fetched again.
	/// </summary>
	public bool Lasting { get; set; }

	/// <summary>Whether it is ready to wear.</summary>
	public bool Ready => Done && Model is not null && Error == "";
}
