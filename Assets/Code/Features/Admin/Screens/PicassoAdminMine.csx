/// <summary>
/// On my screen: what you see (<see cref="PicassoAdminSeeing"/>), only on your screen and on every server, for every
/// player, host or not. The tab a player who isn't hosting opens first.
/// </summary>
public sealed class PicassoAdminMine : PicassoAdminScreen
{
	PicassoPropertySection _section;
	PicassoAdminSeeing _seeing;

	public PicassoAdminMine( PicassoAdminNavigator owner )
	{
		AddClass( "admin-mine" );
		AddClass( "column" );
		AddClass( "picasso-scroll" );
		_section = AddChild( new PicassoPropertySection( "What you see", true ) );
		_seeing = new PicassoAdminSeeing( owner, _section );
	}

	public override bool Turn( int pages ) => _seeing.Turn( pages );

	public override void Refresh() => _seeing.Refresh();

	public override void Search( string query )
	{
		_section.Filter( query );
	}
}
