/// <summary>
/// One sticker stuck on something: what (<see cref="Sticker"/>: a stock or saved design by name, or an inline design
/// packed by <see cref="PicassoShapePack"/> when <see cref="Packed"/> is set), on what (<see cref="Target"/>: the body,
/// a worn cosmetic by its clothing path, or a weapon by its world model path, in <see cref="Key"/>), where (a point and
/// the surface's outward normal in that model's own space, bind pose for bodies and clothes), turned how far round
/// that normal (degrees), how wide its art is (inches), mirrored or not, how worn (0 new to 1 scraped through) with its
/// own wear pattern (<see cref="Seed"/>), what it is printed on for this copy (<see cref="Material"/>, -1 the design's
/// own) and the colour it is tinted for this copy (<see cref="Tint"/>, "#rrggbb"; "" the design's own). Layer order is
/// the order in its list.
/// </summary>
public sealed class PicassoStickerPlacement
{
	public const int TargetBody = 0;
	public const int TargetCosmetic = 1;
	public const int TargetWeapon = 2;
	public const float MinSize = 0.3f;
	public const float MaxSize = 24f;

	public string Sticker { get; set; } = "";
	public bool Packed { get; set; }
	public int Target { get; set; }
	public string Key { get; set; } = "";
	public float Px { get; set; }
	public float Py { get; set; }
	public float Pz { get; set; }
	public float Nx { get; set; }
	public float Ny { get; set; }
	public float Nz { get; set; } = 1f;
	public float Turn { get; set; }
	public float Size { get; set; } = 3f;
	public bool Mirror { get; set; }
	public float Wear { get; set; }
	public int Seed { get; set; }
	public int Material { get; set; } = -1;
	/// <summary>This copy's tint, "#rrggbb" (in place of the design's own); "" for the design's.</summary>
	public string Tint { get; set; } = "";

	public PicassoStickerPlacement Copy()
	{
		var p = new PicassoStickerPlacement();
		p.Sticker = Sticker;
		p.Packed = Packed;
		p.Target = Target;
		p.Key = Key;
		p.Px = Px;
		p.Py = Py;
		p.Pz = Pz;
		p.Nx = Nx;
		p.Ny = Ny;
		p.Nz = Nz;
		p.Turn = Turn;
		p.Size = Size;
		p.Mirror = Mirror;
		p.Wear = Wear;
		p.Seed = Seed;
		p.Material = Material;
		p.Tint = Tint;
		return p;
	}

	/// <summary>A copy held to the limits (finite numbers, a unit normal, sizes and wear in range, short texts); null when it can't be.</summary>
	public PicassoStickerPlacement Sanitized()
	{
		if ( Target < TargetBody || Target > TargetWeapon ) return null;
		var p = Copy();
		p.Sticker = Cut( Sticker, Packed ? 8000 : PicassoStickerDesign.MostNameLength );
		p.Key = Cut( Key, 260 );
		p.Px = Finite( Px, 2000f );
		p.Py = Finite( Py, 2000f );
		p.Pz = Finite( Pz, 2000f );
		var nx = Finite( Nx, 1000000f );
		var ny = Finite( Ny, 1000000f );
		var nz = Finite( Nz, 1000000f );
		var length = (float)Math.Sqrt( nx * nx + ny * ny + nz * nz );
		if ( length < 0.001f ) return null;
		p.Nx = nx / length;
		p.Ny = ny / length;
		p.Nz = nz / length;
		p.Turn = Finite( Turn, 3600f );
		p.Size = Math.Clamp( Finite( Size, MaxSize ), MinSize, MaxSize );
		p.Wear = Math.Clamp( Finite( Wear, 1f ), 0f, 1f );
		p.Material = Material >= 0 && Material < PicassoStickerMaterials.Count ? Material : -1;
		p.Tint = PicassoStickerMaterials.IsColour( Tint ) ? Tint.ToLowerInvariant() : "";
		if ( p.Sticker == "" ) return null;
		return p;
	}

	static float Finite( float value, float most )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) ) return 0f;
		return Math.Clamp( value, -most, most );
	}

	static string Cut( string text, int most )
	{
		text = text ?? "";
		return text.Length > most ? text.Substring( 0, most ) : text;
	}
}
