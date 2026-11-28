/// <summary>
/// The surface points of every model effects emit from (<see cref="PicassoFxSurfaceSet"/>), by model path, shared by
/// the scene: a model is sampled once, by whoever needs it first (another player's sampling waits for the frame's
/// heavy step). One model is made at a time, a step a frame however many effects ask (a model left half made for a
/// second gives way to the next asked for). At most <see cref="MostModels"/> kept; past that the oldest is forgotten.
/// A model without a path gets an empty set.
/// </summary>
public sealed class PicassoFxSurfaceSets
{
	public const int MostModels = 64;
	// How long a model being made waits for its asker before another model may start
	const float AbandonedSeconds = 1f;

	Dictionary<string, PicassoFxSurfaceSet> _sets = new Dictionary<string, PicassoFxSurfaceSet>();
	List<string> _order = new List<string>();
	PicassoFxSurfaceSet _empty = new PicassoFxSurfaceSet();
	PicassoFxSurfaceSet _making;
	string _makingKey = "";
	float _steppedAt = -1000f;

	/// <summary>
	/// <paramref name="model"/>'s points (bound to its bones when <paramref name="boned"/>, else in its own space): its
	/// making moved on a step when <paramref name="mayBuild"/>; null until it is done.
	/// </summary>
	public PicassoFxSurfaceSet Of( Model model, bool mayBuild, bool boned )
	{
		if ( model is null ) return null;
		var path = Key( model, boned );
		if ( path == "" ) return _empty;
		if ( _sets.ContainsKey( path ) ) return _sets[path];
		if ( !mayBuild ) return null;

		var now = Time.Now;
		if ( _making is not null && _makingKey != path )
		{
			if ( now - _steppedAt < AbandonedSeconds && now >= _steppedAt ) return null;
			_making = null;
		}
		if ( _steppedAt == now ) return null;
		_steppedAt = now;
		if ( _making is null )
		{
			_making = new PicassoFxSurfaceSet();
			_makingKey = path;
			_making.Start( model, boned );
			return null;
		}
		if ( !_making.Step() ) return null;

		var set = _making;
		_making = null;
		if ( _order.Count >= MostModels )
		{
			_sets.Remove( _order[0] );
			_order.RemoveAt( 0 );
		}
		_sets[path] = set;
		_order.Add( path );
		return set;
	}

	/// <summary>Whether <paramref name="model"/>'s points are made.</summary>
	public bool Has( Model model, bool boned )
	{
		if ( model is null ) return false;
		var path = Key( model, boned );
		return path == "" || _sets.ContainsKey( path );
	}

	static string Key( Model model, bool boned )
	{
		var path = model.ResourcePath ?? "";
		if ( path == "" ) return "";
		return boned ? path : path + "#rigid";
	}
}
