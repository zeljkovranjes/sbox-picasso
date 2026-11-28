/// <summary>
/// The 3D texts of one run (<c>Text( "…", place )</c>, <c>layer.Text</c>): a small pool of objects with a
/// <see cref="TextRenderer"/> under the run's root, at most <see cref="PicassoFxCaps.TextMostAlive"/>, made as they are
/// first needed and kept. Fill a frame with <see cref="Show"/>, then <see cref="Finish"/> hides the rest. Local only
/// (never networked or saved); the texts face the camera and go with the run.
/// </summary>
public sealed class PicassoFxTextDrawer
{
	const int Most = PicassoFxCaps.TextMostAlive;
	// The font size texts are made at; Scale brings them to their height in inches (TextHeight inches tall at Scale 1)
	const float FontSize = 64f;
	const float TextHeight = 64f;

	GameObject _root;
	List<GameObject> _objects = new List<GameObject>();
	List<TextRenderer> _texts = new List<TextRenderer>();
	List<string> _shownText = new List<string>();
	int _used;

	public PicassoFxTextDrawer( GameObject root )
	{
		_root = root;
	}

	/// <summary>Texts shown this frame.</summary>
	public int Used => _used;

	public void Begin() => _used = 0;

	/// <summary>Shows <paramref name="text"/> at <paramref name="at"/>, <paramref name="size"/> inches tall; false when the pool is full or the run has gone.</summary>
	public bool Show( string text, Vector3 at, Color colour, float size )
	{
		if ( _used >= Most || !_root.IsValid() || !PicassoFxCaps.Finite( at ) ) return false;
		if ( _used == _objects.Count ) Make();
		var i = _used++;
		var o = _objects[i];
		var r = _texts[i];
		if ( _shownText[i] != text )
		{
			_shownText[i] = text;
			r.Text = text;
		}
		r.Color = colour;
		r.Scale = Math.Clamp( size, 0.5f, PicassoFxCaps.TextMostSize ) / TextHeight;
		o.WorldPosition = at;
		if ( !o.Enabled ) o.Enabled = true;
		return true;
	}

	/// <summary>Hides the texts not shown this frame.</summary>
	public void Finish()
	{
		for ( int i = _used; i < _objects.Count; i++ ) if ( _objects[i].IsValid() && _objects[i].Enabled ) _objects[i].Enabled = false;
	}

	void Make()
	{
		var o = new GameObject( _root, false, "Picasso effect text" );
		o.NetworkMode = NetworkMode.Never;
		o.Flags = o.Flags | GameObjectFlags.NotSaved;
		var r = o.Components.Create<TextRenderer>();
		r.FontSize = FontSize;
		r.FontWeight = 800;
		r.Billboard = TextRenderer.BillboardMode.Always;
		_objects.Add( o );
		_texts.Add( r );
		_shownText.Add( "" );
	}
}
