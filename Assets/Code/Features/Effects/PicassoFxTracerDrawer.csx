/// <summary>
/// Draws an effect's tracers (<see cref="PicassoFxTracers"/>): a pool of glowing lines (<see cref="PicassoFxLines"/>,
/// built as they are set, so a tracer leaves the muzzle where it is this frame) made on the first tracer on the
/// effect's root, each set from its streak every frame (tail to head, fading) and hidden when unused.
/// </summary>
public sealed class PicassoFxTracerDrawer
{
	GameObject _root;
	PicassoFxLines _lines;

	public PicassoFxTracerDrawer( GameObject root )
	{
		_root = root;
	}

	public void Draw( PicassoFxTracers tracers, float scale )
	{
		if ( tracers.Count == 0 && _lines is null ) return;
		if ( _lines is null ) Make();

		for ( int i = 0; i < _lines.Count; i++ )
		{
			var shown = i < tracers.Count;
			_lines.Show( i, shown );
			if ( !shown ) continue;

			var from = tracers.From[i];
			var way = tracers.To[i] - from;
			var points = _lines.Points( i );
			points[0] = from + way * tracers.Tail( i );
			points[1] = from + way * tracers.Head( i );
			var c = tracers.Colour[i];
			_lines.Set( i, new Color( c.r, c.g, c.b, c.a * tracers.Alpha( i ) ), tracers.Width[i] * scale );
		}

		_lines.Draw();
	}

	void Make()
	{
		_lines = _root.Components.Create<PicassoFxLines>();
		_lines.Blend( true );
		_lines.Use( PicassoFxTracers.Most );
		for ( int i = 0; i < PicassoFxTracers.Most; i++ ) _lines.Size( i, 2 );
	}
}
