/// <summary>
/// The item shapes worked out, by model path, shared by all dressers (yours and other players'). Shapes are worked out a
/// stage at a time (<see cref="Step"/>, two stages a frame), the latest asked for first: what was just shown or picked
/// is what someone is looking at. Kept while in use (asked for, or marked used by whoever shows them, within
/// <see cref="InUseSeconds"/>) and for the last <see cref="MostUnused"/> others up to <see cref="KeepUnusedSeconds"/>;
/// a shape let go is worked out again when next asked for.
/// </summary>
public sealed class PicassoItemShapes
{
	/// <summary>A shape asked for or marked used this recently is in use.</summary>
	public const float InUseSeconds = 5f;
	/// <summary>Shapes no one uses stay this long at most, and only the most recently used of them.</summary>
	public const float KeepUnusedSeconds = 120f;
	public const int MostUnused = 8;
	// How often the shapes no one uses are looked over (seconds)
	const float SweepSeconds = 2f;

	Dictionary<string, PicassoItemShape> _shapes = new Dictionary<string, PicassoItemShape>();
	List<PicassoItemShape> _waiting = new List<PicassoItemShape>();
	Dictionary<string, PicassoItemMappedShape> _mapped = new Dictionary<string, PicassoItemMappedShape>();
	List<PicassoItemMappedShape> _mappedWaiting = new List<PicassoItemMappedShape>();
	float _sweptAt;
	// Reused by the sweep: the unused ones' keys and when each was last used
	List<string> _unusedKeys = new List<string>();
	List<float> _unusedAt = new List<float>();

	/// <summary>How many shapes and mapped shapes are kept (for checks).</summary>
	public int Count => _shapes.Count + _mapped.Count;

	/// <summary>The shape of <paramref name="model"/>, being worked out if it isn't ready yet; null for no model.</summary>
	public PicassoItemShape Of( Model model )
	{
		if ( model is null ) return null;
		var path = model.ResourcePath ?? "";
		if ( path == "" ) return null;
		if ( _shapes.ContainsKey( path ) )
		{
			var known = _shapes[path];
			known.MarkUsed();
			return known;
		}

		var shape = new PicassoItemShape( model );
		_shapes[path] = shape;
		_waiting.Insert( 0, shape );
		return shape;
	}

	/// <summary>
	/// The parts of animated one-piece <paramref name="model"/> named after <paramref name="world"/>'s (see
	/// <see cref="PicassoItemMappedShape"/>), being worked out if they aren't ready yet; null without either.
	/// </summary>
	public PicassoItemMappedShape MappedOf( Model model, PicassoItemShape world )
	{
		if ( model is null || world is null ) return null;
		var key = (model.ResourcePath ?? "") + "|" + world.Path;
		if ( _mapped.ContainsKey( key ) )
		{
			var known = _mapped[key];
			known.MarkUsed();
			return known;
		}
		var mapped = new PicassoItemMappedShape( model, world );
		_mapped[key] = mapped;
		_mappedWaiting.Insert( 0, mapped );
		return mapped;
	}

	/// <summary>The shape of the model at <paramref name="path"/>, loading the model; null when it doesn't load.</summary>
	public PicassoItemShape OfPath( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return null;
		if ( _shapes.ContainsKey( path ) )
		{
			var known = _shapes[path];
			known.MarkUsed();
			return known;
		}
		var model = Model.Load( path );
		return model is null || model.IsError ? null : Of( model );
	}

	/// <summary>The shapes waiting, each "path stage/cursor" (for checks).</summary>
	public string Describe()
	{
		var text = _waiting.Count + " waiting, " + Count + " kept";
		foreach ( var shape in _waiting ) text += "; " + shape.Path + " " + shape.Stage + "/" + shape.Cursor + (shape.Failed ? " failed" : "");
		foreach ( var mapped in _mappedWaiting ) text += "; mapped " + mapped.Path + " " + mapped.Stage + "/" + mapped.Cursor + (mapped.Failed ? " failed" : "");
		return text;
	}

	/// <summary>Works the latest asked-for waiting shape on by two stages (a mapped shape once no plain one waits), and now and then lets shapes no one uses go.</summary>
	public void Step()
	{
		var now = RealTime.Now;
		if ( now - _sweptAt >= SweepSeconds || now < _sweptAt )
		{
			_sweptAt = now;
			Sweep( now );
		}

		for ( int i = 0; i < StagesPerFrame; i++ )
		{
			if ( _waiting.Count > 0 )
			{
				if ( _waiting[0].Step() ) _waiting.RemoveAt( 0 );
				continue;
			}
			if ( _mappedWaiting.Count == 0 ) return;
			// One waits on its world shape: let the next go first meanwhile
			var mapped = _mappedWaiting[0];
			if ( mapped.Step() ) _mappedWaiting.RemoveAt( 0 );
			else if ( !mapped.World.Ready && _mappedWaiting.Count > 1 )
			{
				_mappedWaiting.RemoveAt( 0 );
				_mappedWaiting.Add( mapped );
			}
		}
	}

	// Shapes worked out (or failed) that no one has used for a while go: all past KeepUnusedSeconds, and beyond the
	// MostUnused most recently used. Whoever still holds one keeps using it; asking again works it out anew.
	void Sweep( float now )
	{
		_unusedKeys.Clear();
		_unusedAt.Clear();
		// By key: Breen can't read a KeyValuePair's Value
		foreach ( var key in _shapes.Keys )
		{
			var shape = _shapes[key];
			if ( (shape.Ready || shape.Failed) && now - shape.UsedAt > InUseSeconds ) Unused( key, shape.UsedAt );
		}
		var shapes = _unusedKeys.Count;
		foreach ( var key in _mapped.Keys )
		{
			var mapped = _mapped[key];
			if ( (mapped.Ready || mapped.Failed) && now - mapped.UsedAt > InUseSeconds ) Unused( key, mapped.UsedAt );
		}

		// Newest first (a few dozen at most, every couple of seconds): the first MostUnused stay unless too old
		for ( int i = 0; i < _unusedKeys.Count; i++ )
		{
			var newer = 0;
			for ( int j = 0; j < _unusedKeys.Count; j++ )
				if ( _unusedAt[j] > _unusedAt[i] || (_unusedAt[j] == _unusedAt[i] && j < i) ) newer++;
			if ( newer < MostUnused && now - _unusedAt[i] <= KeepUnusedSeconds ) continue;
			if ( i < shapes ) _shapes.Remove( _unusedKeys[i] );
			else _mapped.Remove( _unusedKeys[i] );
		}
	}

	void Unused( string key, float usedAt )
	{
		_unusedKeys.Add( key );
		_unusedAt.Add( usedAt );
	}

	const int StagesPerFrame = 2;
}
