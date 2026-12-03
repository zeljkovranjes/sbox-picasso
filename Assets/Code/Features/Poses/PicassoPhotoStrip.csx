/// <summary>
/// Photo mode's gallery strip along the bottom: the newest photos as small cards (a click opens one large) and the
/// count, which opens the newest. <see cref="Refresh"/> after a photo is taken or deleted. The pictures are the
/// engine's (<see cref="PicassoPhotos.Load"/>), never disposed here.
/// </summary>
public sealed class PicassoPhotoStrip : Sandbox.UI.Panel
{
	const int Shown = 6;

	/// <summary>Told the photo to show large.</summary>
	public System.Action<string> Opened { get; set; }

	/// <summary>A photo left out (one deleted but still undoable), "" for none.</summary>
	public string Hidden { get; set; } = "";

	public PicassoPhotoStrip()
	{
		AddClass( "photo-strip" );
		Refresh();
	}

	/// <summary>Reads the folder again and shows the newest.</summary>
	public void Refresh()
	{
		DeleteChildren( true );
		var photos = PicassoPhotos.All( Hidden );
		if ( photos.Count == 0 )
		{
			AddChild( new Sandbox.UI.Label( "No photos yet" ) ).AddClass( "photo-strip-empty" );
			return;
		}
		for ( int i = 0; i < Math.Min( Shown, photos.Count ); i++ )
		{
			var file = photos[i];
			var card = AddChild<Sandbox.UI.Panel>( "photo-thumb" );
			var picture = PicassoPhotos.Load( file );
			if ( picture is not null ) card.Style.SetBackgroundImage( picture );
			card.Tooltip = "Open " + file;
			card.TooltipClass = "picasso-tooltip";
			System.Action open = () => Open( file );
			card.AddEventListener( "onclick", open );
		}
		var newest = photos[0];
		System.Action all = () => Open( newest );
		var count = AddChild( new PicassoButton( photos.Count == 1 ? "1 photo" : photos.Count + " photos", "ghost", all ) );
		count.AddClass( "photo-strip-count" );
		count.Tooltip = "Open the newest photo; Left and Right step through them all";
	}

	void Open( string file )
	{
		var opened = Opened;
		if ( opened is not null ) opened( file );
	}
}
