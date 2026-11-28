/// <summary>
/// Where a ray lands for a sticker: on what (<see cref="Target"/> and <see cref="Key"/>, as a placement names it, and a
/// title for people), in the world and in that model's own space (bind pose for the body and clothes).
/// </summary>
public sealed class PicassoStickerHit
{
	public int Target { get; set; }
	public string Key { get; set; } = "";
	public string Title { get; set; } = "";
	public Vector3 Position { get; set; }
	public Vector3 Normal { get; set; }
	public Vector3 ModelPosition { get; set; }
	public Vector3 ModelNormal { get; set; }
	public float Distance { get; set; }

	/// <summary>A placement of <paramref name="sticker"/> here, <paramref name="size"/> inches wide, turned <paramref name="turn"/>.</summary>
	public PicassoStickerPlacement Placement( string sticker, float size, float turn )
	{
		var p = new PicassoStickerPlacement();
		p.Sticker = sticker;
		p.Target = Target;
		p.Key = Key;
		Into( p );
		p.Size = size;
		p.Turn = turn;
		return p;
	}

	/// <summary>Moves a placement here (what it is on, and where), keeping its look.</summary>
	public void Into( PicassoStickerPlacement p )
	{
		p.Target = Target;
		p.Key = Key;
		p.Px = ModelPosition.x;
		p.Py = ModelPosition.y;
		p.Pz = ModelPosition.z;
		p.Nx = ModelNormal.x;
		p.Ny = ModelNormal.y;
		p.Nz = ModelNormal.z;
	}
}
