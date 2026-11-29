/// <summary>
/// What the racks read from item models, kept per model for every rack (yours and each other player's): the points
/// auto-fit tests (<see cref="PicassoCosmeticPoints"/>) and the parts a painted item of several materials is put
/// together from (<see cref="PicassoCosmeticGeometry"/>). Each is read a share a frame; items in use are kept, and a
/// few recent ones besides (the parts, whole copies of a model's mesh, for less long).
/// </summary>
public sealed class PicassoCosmeticShapes
{
	// Points: small; kept while fitted items may refit
	const float PointsInUse = 2f;
	const int PointsIdle = 32;
	const float PointsForget = 600f;
	// Parts: a whole mesh copy each; kept only round a paint change
	const float PartsInUse = 2f;
	const int PartsIdle = 2;
	const float PartsForget = 30f;

	Dictionary<string, PicassoCosmeticPoints> _points = new Dictionary<string, PicassoCosmeticPoints>();
	Dictionary<string, PicassoCosmeticGeometry> _parts = new Dictionary<string, PicassoCosmeticGeometry>();
	// Shares of parts read this frame (items painted at once wait their turn), and when idle parts are next let go
	int _partsLeft;
	float _trimAt;
	// Reused when letting go of models
	List<string> _keys = new List<string>();
	List<float> _used = new List<float>();

	/// <summary>Starts a frame: one share of parts may be read in it; every few seconds parts unused too long are let go.</summary>
	public void NewFrame()
	{
		_partsLeft = 1;
		if ( _parts.Count == 0 || RealTime.Now < _trimAt ) return;
		_trimAt = RealTime.Now + 5f;
		TrimParts();
	}

	/// <summary>The points of the item model at <paramref name="path"/> (<paramref name="model"/>), read or being read.</summary>
	public PicassoCosmeticPoints PointsOf( string path, Model model )
	{
		PicassoCosmeticPoints points = null;
		if ( _points.ContainsKey( path ) ) points = _points[path];
		else
		{
			TrimPoints();
			points = new PicassoCosmeticPoints( model );
			_points[path] = points;
		}
		points.Used = RealTime.Now;
		return points;
	}

	/// <summary>
	/// The parts of the item model at <paramref name="path"/> (<paramref name="model"/>), read on first ask a share a
	/// frame across every rack; null until they are all read.
	/// </summary>
	public PicassoCosmeticGeometry PartsOf( string path, Model model )
	{
		PicassoCosmeticGeometry parts = null;
		if ( _parts.ContainsKey( path ) ) parts = _parts[path];
		else
		{
			TrimParts();
			parts = new PicassoCosmeticGeometry( model );
			_parts[path] = parts;
		}
		parts.Used = RealTime.Now;
		if ( !parts.Ready && _partsLeft > 0 )
		{
			_partsLeft--;
			parts.Build();
		}
		return parts.Ready ? parts : null;
	}

	void TrimPoints()
	{
		if ( _points.Count <= PointsIdle ) return;
		_keys.Clear();
		_used.Clear();
		// By key: Breen can't read a KeyValuePair's Value
		foreach ( var key in _points.Keys )
		{
			_keys.Add( key );
			_used.Add( _points[key].Used );
		}
		foreach ( var index in PicassoDresserCacheTrim.Drop( _used, RealTime.Now, PointsInUse, PointsForget, PointsIdle ) ) _points.Remove( _keys[index] );
	}

	void TrimParts()
	{
		_keys.Clear();
		_used.Clear();
		foreach ( var key in _parts.Keys )
		{
			_keys.Add( key );
			_used.Add( _parts[key].Used );
		}
		foreach ( var index in PicassoDresserCacheTrim.Drop( _used, RealTime.Now, PartsInUse, PartsForget, PartsIdle ) ) _parts.Remove( _keys[index] );
	}
}
