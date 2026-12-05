/// <summary>
/// Scenes' place bar: a slim glass bar at the bottom middle of the stage, the way into a scene. Prop and Character open
/// the add palette over it (<see cref="PicassoScenesPalette"/>), Light starts placing a light; after a hairline, the
/// last things you placed (up to six, remembered) as small pictures: a click places one again. What you pick follows
/// the mouse until you click where it goes. Hidden while painting or sticking.
/// </summary>
public sealed class PicassoScenesShelf : Sandbox.UI.Panel
{
	PicassoScenesPage _page;
	Sandbox.UI.Panel _line;
	Sandbox.UI.Panel _recent;
	int _recentShown = -1;

	public PicassoScenesShelf( PicassoScenesPage page )
	{
		_page = page;
		AddClass( "scenes-shelf" );
		Kind( "prop", "Prop", "Add a prop (Shift+A)", "prop" );
		Kind( "person", "Character", "Add a character", "character" );
		Kind( "glow", "Light", "Add a light", "light" );
		_line = AddChild<Sandbox.UI.Panel>( "scenes-shelf-line" );
		_recent = AddChild<Sandbox.UI.Panel>( "scenes-shelf-recent" );
	}

	void Kind( string icon, string label, string tip, string what )
	{
		var button = AddChild<Sandbox.UI.Panel>( "scenes-shelf-kind" );
		PicassoIcons.Add( button, icon );
		button.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "scenes-shelf-label" );
		button.Tooltip = tip;
		button.TooltipClass = "picasso-tooltip";
		var page = _page;
		System.Action open = () => { page.OpenAdd( what, button ); };
		button.AddEventListener( "onclick", open );
	}

	/// <summary>Shows the page's recent things again when they changed. Call every frame.</summary>
	public void Follow()
	{
		if ( _page.RecentVersion == _recentShown ) return;
		_recentShown = _page.RecentVersion;
		_recent.DeleteChildren( true );
		var recent = _page.Recent;
		_line.SetClass( "hidden", recent.Count == 0 );
		for ( int i = 0; i < recent.Count; i++ )
		{
			var item = recent[i];
			var tile = _recent.AddChild<Sandbox.UI.Panel>( "scenes-shelf-tile" );
			var picture = tile.AddChild<Sandbox.UI.Panel>( "scenes-shelf-picture" );
			PicassoIcons.Add( picture, PicassoScenesRow.IconOf( item.Kind ) );
			_page.Stills.Want( picture, PicassoScenesStills.PictureOf( item.Source ) );
			tile.Tooltip = item.Name;
			tile.TooltipClass = "picasso-tooltip";
			var page = _page;
			var again = item;
			System.Action place = () => { page.PlaceAgain( again ); };
			tile.AddEventListener( "onclick", place );
		}
	}
}
