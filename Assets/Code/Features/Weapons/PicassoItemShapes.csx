/// <summary>
/// Every item shape worked out so far, by model path, shared by all dressers (yours and other players'). Shapes are
/// worked out a stage at a time (<see cref="Step"/>, two stages a frame), the latest asked for first: what was just
/// shown or picked is what someone is looking at.
/// </summary>
public sealed class PicassoItemShapes
{
	Dictionary<string, PicassoItemShape> _shapes = new Dictionary<string, PicassoItemShape>();
	List<PicassoItemShape> _waiting = new List<PicassoItemShape>();
	Dictionary<string, PicassoItemMappedShape> _mapped = new Dictionary<string, PicassoItemMappedShape>();
	List<PicassoItemMappedShape> _mappedWaiting = new List<PicassoItemMappedShape>();

	/// <summary>The shape of <paramref name="model"/>, being worked out if it isn't ready yet; null for no model.</summary>
	public PicassoItemShape Of( Model model )
	{
		if ( model is null ) return null;
		var path = model.ResourcePath ?? "";
		if ( path == "" ) return null;
		if ( _shapes.ContainsKey( path ) ) return _shapes[path];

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
		if ( _mapped.ContainsKey( key ) ) return _mapped[key];
		var mapped = new PicassoItemMappedShape( model, world );
		_mapped[key] = mapped;
		_mappedWaiting.Insert( 0, mapped );
		return mapped;
	}

	/// <summary>The shape of the model at <paramref name="path"/>, loading the model; null when it doesn't load.</summary>
	public PicassoItemShape OfPath( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return null;
		if ( _shapes.ContainsKey( path ) ) return _shapes[path];
		var model = Model.Load( path );
		return model is null || model.IsError ? null : Of( model );
	}

	/// <summary>The shapes waiting, each "path stage/cursor" (for checks).</summary>
	public string Describe()
	{
		var text = _waiting.Count + " waiting";
		foreach ( var shape in _waiting ) text += "; " + shape.Path + " " + shape.Stage + "/" + shape.Cursor + (shape.Failed ? " failed" : "");
		foreach ( var mapped in _mappedWaiting ) text += "; mapped " + mapped.Path + " " + mapped.Stage + "/" + mapped.Cursor + (mapped.Failed ? " failed" : "");
		return text;
	}

	/// <summary>Works the latest asked-for waiting shape on by two stages (a mapped shape once no plain one waits).</summary>
	public void Step()
	{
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

	const int StagesPerFrame = 2;
}
