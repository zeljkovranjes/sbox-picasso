/// <summary>
/// "On my screen", for every player, on their own screen only (kept on their machine): effects quality (High as much as
/// the host allows, Normal, Low, Off: everyone's, yours too, never more than the host allows) and, with
/// <c>players</c>, the other players here with their effects or skins hidden for you alone, 20 a page. Built into a
/// section of the Server window (the host's Rules, a player's only view; the host hides one player's things for
/// themselves from that player's page).
/// </summary>
public sealed class PicassoAdminSeeing
{
	PicassoAdminNavigator _screen;
	PicassoSegmented _quality;
	Sandbox.UI.Panel _list;
	PicassoAdminPager _pager;
	int _page;

	public PicassoAdminSeeing( PicassoAdminNavigator screen, PicassoPropertySection section, bool players )
	{
		_screen = screen;

		var qualityRow = section.Add( new PicassoPropertyRow( "Effects quality", "quality" ) );
		qualityRow.AddClass( "wide-row" );
		qualityRow.SetTip( "Shows less of everyone's effects, yours too, on your screen only; never more than the host allows." );
		_quality = qualityRow.AddChild( new PicassoSegmented() );
		_quality.Add( PicassoAdminView.High, "High", "", "As much as the host allows" );
		_quality.Add( PicassoAdminView.Normal, "Normal", "", "" );
		_quality.Add( PicassoAdminView.Low, "Low", "", "" );
		_quality.Add( PicassoAdminView.Off, "Off", "", "No effects on your screen" );
		System.Action<string> quality = value => _screen.Rules.SetQuality( value );
		_quality.Changed = quality;
		if ( !players ) return;

		var playersRow = section.Add( new PicassoPropertyRow( "Players here", "players" ) );
		playersRow.AddClass( "wide-row" );
		playersRow.SetTip( "Hide one player's effects or skins on your screen only." );
		_list = playersRow.AddChild<Sandbox.UI.Panel>( "admin-list" );
		_pager = playersRow.AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( "server/page/seeing", page );
			Refresh();
		};
		_pager.Picked = picked;
		_page = PicassoUiMemory.GetNumber( "server/page/seeing", 0 );
	}

	public bool Turn( int pages ) => _pager is not null && _pager.Turn( pages );

	public void Refresh()
	{
		var server = _screen.Rules;
		var view = server.MyView;
		_quality.Set( view.Quality, false );
		if ( _list is null ) return;

		var others = new List<Connection>();
		foreach ( var connection in Connection.All )
			if ( connection is not null && Connection.Local is not null && !connection.Id.Equals( Connection.Local.Id ) ) others.Add( connection );
		_page = PicassoAdminPaging.Clamp( _page, others.Count );

		_list.DeleteChildren( true );
		if ( others.Count == 0 ) _list.AddChild( new Sandbox.UI.Label( "Nobody else is here." ) ).AddClass( "admin-note" );
		var first = PicassoAdminPaging.First( _page );
		for ( int i = first; i < others.Count && i < first + PicassoAdminPaging.PerPage; i++ )
		{
			var player = PicassoServerRulesSystem.SteamOf( others[i] );
			var name = others[i].DisplayName ?? "";
			var effects = view.Hides( player, PicassoAdminCapability.Effects );
			var skins = view.Hides( player, PicassoAdminCapability.WeaponSkins );
			var detail = effects && skins ? "Effects and skins hidden for you" : effects ? "Effects hidden for you" : skins ? "Skins hidden for you" : "";
			var row = _list.AddChild( new PicassoAdminListRow( player, "", name, detail ) );
			System.Action hideEffects = () => server.HideForMe( player, name, true, !effects );
			row.AddAction( "effects", "", hideEffects ).SetActive( effects, effects ? "Show their effects again" : "Hide their effects for you" );
			System.Action hideSkins = () => server.HideForMe( player, name, false, !skins );
			row.AddAction( "colour", "", hideSkins ).SetActive( skins, skins ? "Show their skins again" : "Hide their skins for you" );
		}
		_pager.Show( _page, PicassoAdminPaging.Pages( others.Count ) );
	}
}
