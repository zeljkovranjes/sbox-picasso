/// <summary>
/// One shared material per distinct finish code (<see cref="Shared"/>): every prop wearing the same finish draws with the
/// same material, made the first time it is asked for and kept (up to <see cref="MostKept"/>, the oldest dropped first).
/// The code is made safe first (<see cref="PicassoFinishCode.Safe"/>), so codes from other players only ever pick from
/// known names and clamped numbers. Static access for callers without the scene: <see cref="PicassoFinishMaterials"/>.
/// </summary>
public sealed class PicassoFinishSystem : GameObjectSystem
{
	/// <summary>How many finish materials are kept at once.</summary>
	public const int MostKept = 64;

	Dictionary<string, Material> _byCode = new Dictionary<string, Material>();
	List<string> _order = new List<string>();

	public PicassoFinishSystem( Scene scene ) : base( scene )
	{
	}

	/// <summary>How many finish materials are kept (for checks).</summary>
	public int Count => _byCode.Count;

	/// <summary>The shared material for finish code <paramref name="code"/>; null when it doesn't read as a finish.</summary>
	public Material Shared( string code )
	{
		if ( string.IsNullOrWhiteSpace( code ) ) return null;
		if ( _byCode.ContainsKey( code ) ) return _byCode[code];

		var finish = PicassoFinishCode.Parse( code );
		var made = finish is null ? null : PicassoFinishMaterial.Make( finish );
		if ( made is null ) return null;
		if ( _order.Count >= MostKept )
		{
			_byCode.Remove( _order[0] );
			_order.RemoveAt( 0 );
		}
		_byCode[code] = made;
		_order.Add( code );
		return made;
	}

	/// <summary>Forgets every kept material (things wearing one keep it until they are shown again).</summary>
	public void Clear()
	{
		_byCode.Clear();
		_order.Clear();
	}
}
