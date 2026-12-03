/// <summary>
/// The Server window for a player who isn't hosting, one column: what the host holds back from you here and why (so you
/// know why others don't see something of yours), then On my screen (<see cref="PicassoAdminSeeing"/>): your effects
/// quality and the players whose effects or skins you hide, only on your screen and on every server.
/// </summary>
public sealed class PicassoAdminMine : PicassoAdminScreen
{
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	Sandbox.UI.Panel _heldBack;
	PicassoAdminSeeing _seeing;
	PicassoAdminRows Kit;

	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminMine( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-mine" );
		AddClass( "column" );
		AddClass( "picasso-scroll" );

		var held = Section( "Held back from you here" );
		var row = held.Add( new PicassoPropertyRow( "By the host", "held" ) );
		row.AddClass( "wide-row" );
		_heldBack = row.AddChild<Sandbox.UI.Panel>( "admin-list" );
		var mine = Section( "On my screen" );
		_seeing = new PicassoAdminSeeing( owner, mine, true );
	}

	PicassoPropertySection Section( string title )
	{
		var section = AddChild( new PicassoPropertySection( title, true ) );
		_sections.Add( section );
		return section;
	}

	public override bool Turn( int pages ) => _seeing.Turn( pages );

	public override void Refresh()
	{
		_heldBack.DeleteChildren( true );
		var any = false;
		foreach ( var what in PicassoAdminCapability.All() )
		{
			var why = Server.WhyHidden( what );
			if ( why == "" ) continue;
			any = true;
			_heldBack.AddChild( new PicassoAdminListRow( "", "preview-off", PicassoAdminCapability.Title( what ), why ) );
		}
		if ( !any ) Kit.Note( _heldBack, "Nothing. Everything you make shows to the others here." );
		_seeing.Refresh();
	}

	public override void Search( string query )
	{
		foreach ( var section in _sections ) section.Filter( query );
	}
}
