/// <summary>
/// One photo large over photo mode's view: a header (back, the photo's name, "3 of 23", previous, next, delete) over
/// the photo. Left and Right step, Delete deletes (Undo in the toast), Escape goes back to the camera. A deleted photo
/// is only hidden (<see cref="Deleting"/>)
/// until the next delete or <see cref="Commit"/> (photo mode leaving), so Undo just shows it again.
/// </summary>
public sealed class PicassoPhotoViewer : Sandbox.UI.Panel
{
	List<string> _photos = new List<string>();
	int _at;
	Texture _big;
	Sandbox.UI.Panel _picture;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _place;
	PicassoIconButton _previous;
	PicassoIconButton _next;

	/// <summary>The photo deleted last, hidden until it is deleted for good ("" for none).</summary>
	public string Deleting { get; private set; } = "";

	/// <summary>Told when it closes (back, Escape, the last photo deleted).</summary>
	public System.Action Closed { get; set; }

	/// <summary>Told when a photo was deleted or put back (the strip reads the folder again).</summary>
	public System.Action PhotosChanged { get; set; }

	public PicassoPhotoViewer()
	{
		AddClass( "photo-viewer" );
		var head = AddChild<Sandbox.UI.Panel>( "photo-viewer-head" );
		System.Action back = Close;
		head.AddChild( new PicassoIconButton( "arrow-left", "Back to the camera", "Esc", back ) ).AddClass( "photo-viewer-back" );
		_name = head.AddChild( new Sandbox.UI.Label( "" ) );
		_name.AddClass( "photo-viewer-name" );
		PicassoText.Clip( _name );
		_place = head.AddChild( new Sandbox.UI.Label( "" ) );
		_place.AddClass( "photo-viewer-place" );
		System.Action previous = () => Step( -1 );
		_previous = head.AddChild( new PicassoIconButton( "chevron-left", "Newer photo", "Left", previous ) );
		System.Action next = () => Step( 1 );
		_next = head.AddChild( new PicassoIconButton( "chevron-right", "Older photo", "Right", next ) );
		System.Action delete = Delete;
		head.AddChild( new PicassoIconButton( "delete", "Delete photo", "Delete", delete ) ).AddClass( "photo-viewer-delete" );
		_picture = AddChild<Sandbox.UI.Panel>( "photo-viewer-picture" );
	}

	public bool IsOpen => HasClass( "shown" );

	/// <summary>Shows photo <paramref name="file"/> (the newest when it is gone).</summary>
	public void Open( string file )
	{
		_photos = PicassoPhotos.All( Deleting );
		_at = Math.Max( 0, _photos.IndexOf( file ) );
		SetClass( "shown", true );
		Show();
	}

	/// <summary>Back to the camera: the photo's texture is freed.</summary>
	public void Close()
	{
		if ( !IsOpen ) return;
		SetClass( "shown", false );
		Free();
		var closed = Closed;
		if ( closed is not null ) closed();
	}

	/// <summary>Keys while it shows: true when it used the key.</summary>
	public bool Key( string button )
	{
		if ( !IsOpen ) return false;
		if ( button == "left" ) Step( -1 );
		else if ( button == "right" ) Step( 1 );
		else if ( button == "delete" ) Delete();
		else if ( button == "escape" ) Close();
		else return false;
		return true;
	}

	void Step( int by )
	{
		if ( _photos.Count == 0 ) return;
		var to = Math.Clamp( _at + by, 0, _photos.Count - 1 );
		if ( to == _at ) return;
		_at = to;
		Show();
	}

	void Show()
	{
		Free();
		if ( _photos.Count == 0 )
		{
			Close();
			return;
		}
		_at = Math.Clamp( _at, 0, _photos.Count - 1 );
		var file = _photos[_at];
		_big = PicassoPhotos.Load( file );
		if ( _big is not null ) _picture.Style.SetBackgroundImage( _big );
		_name.Text = file;
		_place.Text = (_at + 1) + " of " + _photos.Count;
		_previous.SetEnabled( _at > 0, "This is the newest" );
		_next.SetEnabled( _at < _photos.Count - 1, "This is the oldest" );
	}

	void Delete()
	{
		if ( _photos.Count == 0 ) return;
		// The one before goes for good: only the last delete can be undone
		Commit();
		var name = _photos[_at];
		Deleting = name;
		_photos.RemoveAt( _at );
		Told();
		System.Action undo = () =>
		{
			if ( Deleting != name ) return;
			Deleting = "";
			Told();
			if ( IsOpen ) Open( name );
		};
		PicassoToasts.Show( this, "Deleted " + name, "ok", "Undo", undo );
		Show();
	}

	/// <summary>Deletes the hidden photo for good (the next delete, photo mode leaving).</summary>
	public void Commit()
	{
		if ( Deleting == "" ) return;
		PicassoPhotos.Delete( Deleting );
		Deleting = "";
	}

	void Told()
	{
		var changed = PhotosChanged;
		if ( changed is not null ) changed();
	}

	// The picture goes from the panel (the texture is the engine's: never disposed)
	void Free()
	{
		_picture.Style.BackgroundImage = null;
		_big = null;
	}
}
