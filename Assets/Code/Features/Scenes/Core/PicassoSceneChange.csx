/// <summary>
/// One change in the history the host keeps: who made it and when, in which scene, to which object (its key, or
/// "map:" and a map object's key), what it was in words, and the object's record before and after, so the host can
/// put it back. <see cref="Op"/>: "spawn", "delete", "set", "move", "text" (one heavy text, <see cref="Field"/>) or
/// "map". Engine-free.
/// </summary>
public sealed class PicassoSceneChange
{
	public int Id { get; set; }
	public long Time { get; set; }
	public string Who { get; set; } = "";
	public string WhoName { get; set; } = "";
	public string SceneId { get; set; } = "";
	public string Key { get; set; } = "";
	public string Op { get; set; } = "";
	public string Field { get; set; } = "";
	public string What { get; set; } = "";
	public string Before { get; set; } = "";
	public string After { get; set; } = "";
	/// <summary>Whether it was put back already.</summary>
	public bool Reverted { get; set; }
}
