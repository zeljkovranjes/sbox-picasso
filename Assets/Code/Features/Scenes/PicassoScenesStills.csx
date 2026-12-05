/// <summary>
/// The pictures of Scenes' add palette rows and place bar tiles: a game or mounted model's still, made once and kept on
/// this machine (<see cref="PicassoModelsPictures"/>, the Models window's), or an sbox.game package's thumbnail. Asked
/// only for pictures on screen, four times a second; a picture that has its image, or can't get one, drops out. The
/// page steps it every frame and destroys it when it closes.
/// </summary>
public sealed class PicassoScenesStills
{
	const float LookSeconds = 0.25f;
	const string PackagePrefix = "pkg:";

	PicassoModelsPictures _pictures = new PicassoModelsPictures();
	List<Sandbox.UI.Panel> _panels = new List<Sandbox.UI.Panel>();
	List<string> _paths = new List<string>();
	float _lookedAt;

	/// <summary>What gives a placed item's picture: a model path for a still, "pkg:" and an ident for a package's thumbnail, "" for none (an NPC entity, a light).</summary>
	public static string PictureOf( string source )
	{
		var colon = (source ?? "").IndexOf( ':' );
		if ( colon <= 0 ) return "";
		var kind = source.Substring( 0, colon );
		var rest = source.Substring( colon + 1 );
		if ( kind == "mount" || kind == "npcmount" ) return rest;
		if ( kind == "npcpkg" ) return PackagePrefix + rest;
		if ( kind == "prop" || kind == "npc" ) return rest.EndsWith( ".vmdl" ) ? rest : PackagePrefix + rest;
		return "";
	}

	/// <summary>Gives <paramref name="picture"/> the image of <paramref name="what"/> (see <see cref="PictureOf"/>) once it is ready; its children (a placeholder icon) go then.</summary>
	public void Want( Sandbox.UI.Panel picture, string what )
	{
		if ( picture is null || string.IsNullOrEmpty( what ) ) return;
		_panels.Add( picture );
		_paths.Add( what );
	}

	public void Tick()
	{
		_pictures.Step( false );
		var time = RealTime.Now;
		if ( time - _lookedAt < LookSeconds || _panels.Count == 0 ) return;
		_lookedAt = time;
		_pictures.Forget();
		for ( int i = _panels.Count - 1; i >= 0; i-- )
		{
			var picture = _panels[i];
			if ( !picture.IsValid() )
			{
				Drop( i );
				continue;
			}
			if ( !OnScreen( picture ) ) continue;
			var what = _paths[i];
			if ( what.StartsWith( PackagePrefix ) )
			{
				var url = _pictures.Thumb( what.Substring( PackagePrefix.Length ) );
				if ( url == "?" ) continue;
				if ( url != "" ) Show( picture, url );
				Drop( i );
				continue;
			}
			var still = _pictures.Still( what, PicassoModelChoice.GameOf( what ) );
			if ( still is not null )
			{
				picture.DeleteChildren( true );
				picture.Style.SetBackgroundImage( still );
				picture.AddClass( "shown" );
			}
			if ( still is not null || _pictures.Failed( what ) ) Drop( i );
		}
	}

	/// <summary>Shows the image at <paramref name="url"/> on <paramref name="picture"/> in place of its placeholder.</summary>
	public static void Show( Sandbox.UI.Panel picture, string url )
	{
		picture.DeleteChildren( true );
		picture.Style.SetBackgroundImage( url );
		picture.AddClass( "shown" );
	}

	void Drop( int i )
	{
		_panels.RemoveAt( i );
		_paths.RemoveAt( i );
	}

	// Laid out, and inside the list that scrolls it (if any)
	static bool OnScreen( Sandbox.UI.Panel picture )
	{
		var rect = picture.Box.Rect;
		if ( rect.Width <= 0f ) return false;
		var parent = picture.Parent;
		while ( parent is not null && !parent.HasClass( "picasso-scroll" ) ) parent = parent.Parent;
		if ( parent is null ) return true;
		var view = parent.Box.Rect;
		return rect.Bottom >= view.Top && rect.Top <= view.Bottom;
	}

	/// <summary>Frees the stills made here (the page closed).</summary>
	public void Destroy()
	{
		_pictures.Destroy();
		_panels.Clear();
		_paths.Clear();
	}
}
