/// <summary>
/// A spawn the host is waiting on: the request (who, its serial, the scene, the item, whether it sits on the surface it
/// was placed on), and the Sandbox spawner loading its model or prefab. <see cref="PicassoScenesHost"/> finishes it once
/// the spawner is done, or refuses it after <see cref="PicassoScenesHost.LoadSeconds"/>.
/// </summary>
public sealed class PicassoScenesSpawn
{
	public Connection Caller { get; set; }
	public int Serial { get; set; }
	public PicassoSceneShare Share { get; set; }
	public PicassoSceneItem Item { get; set; }
	public bool Sit { get; set; }
	public float Since { get; set; }
	public PropSpawner Prop { get; set; }
	public MountSpawner Mount { get; set; }
	public EntitySpawner Entity { get; set; }
	public MountPrefabSpawner MountPrefab { get; set; }

	/// <summary>Whether its spawner finished loading (well or not).</summary>
	public bool Loaded
	{
		get
		{
			if ( Prop is not null ) return Prop.Loading.IsCompleted;
			if ( Mount is not null ) return Mount.Loading.IsCompleted;
			if ( Entity is not null ) return Entity.Loading.IsCompleted;
			if ( MountPrefab is not null ) return MountPrefab.Loading.IsCompleted;
			return true;
		}
	}
}
