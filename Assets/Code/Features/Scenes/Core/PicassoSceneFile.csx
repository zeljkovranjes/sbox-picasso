/// <summary>
/// A saved scene, kept on the player's own computer only (<c>picasso/scenes/&lt;name&gt;.txt</c>, never uploaded or
/// published): its name, the map it was made on, its origin (where it stood: inches, and the yaw it faced) and its
/// items relative to that origin. Loading on the same map puts it back where it was; elsewhere it goes where the player
/// puts it. A World (<see cref="IsWorld"/>) is the map-wide kind: it also holds changes to the map's own objects
/// (<see cref="Edits"/>), loads only on its own map, in place, and only the host loads it (replacing the World there
/// is). Written and read by <see cref="PicassoSceneText"/>.
/// </summary>
public sealed class PicassoSceneFile
{
	public int Version { get; set; } = PicassoSceneText.Version;
	public string Name { get; set; } = "";
	public string Map { get; set; } = "";
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Yaw { get; set; }
	public long Created { get; set; }
	public long Updated { get; set; }
	public List<PicassoSceneItem> Items { get; set; } = new List<PicassoSceneItem>();
	public bool IsWorld { get; set; }
	public PicassoSceneMapEdits Edits { get; set; } = new PicassoSceneMapEdits();

	/// <summary>How many items count against <paramref name="capKey"/>.</summary>
	public int Count( string capKey )
	{
		var count = 0;
		for ( int i = 0; i < Items.Count; i++ )
			if ( PicassoSceneRules.CapKey( Items[i].Kind ) == capKey ) count++;
		return count;
	}
}
