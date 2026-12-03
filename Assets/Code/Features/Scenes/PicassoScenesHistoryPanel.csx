/// <summary>
/// The host's history of everyone's changes (a popover under its icon): newest first, who did what and how long ago,
/// each with Put back; a player's name offers putting back all their changes at once.
/// </summary>
public sealed class PicassoScenesHistoryPanel : Sandbox.UI.Panel
{
	const int MostShown = 40;

	PicassoScenesSystem _system;
	Sandbox.UI.Panel _list;
	int _shown = -1;

	public static void Open( Sandbox.UI.Panel anchor, PicassoScenesSystem system )
	{
		if ( !system.IsHost ) return;
		var popover = PicassoPopover.Below( anchor );
		popover.AddChild( new PicassoScenesHistoryPanel( system ) );
	}

	public PicassoScenesHistoryPanel( PicassoScenesSystem system )
	{
		_system = system;
		StyleSheet.Load( "/Code/Features/Scenes/PicassoScenes.scss" );
		AddClass( "scenes-history" );
		AddChild( new Sandbox.UI.Label( "Changes" ) ).AddClass( "scenes-title" );
		_list = AddChild<Sandbox.UI.Panel>( "scenes-history-list picasso-scroll" );
	}

	public override void Tick()
	{
		base.Tick();
		var history = _system.Host.History;
		if ( history.Version == _shown ) return;
		_shown = history.Version;
		_list.DeleteChildren( true );
		var now = System.DateTime.UtcNow.Ticks;
		var count = 0;
		for ( int i = history.All.Count - 1; i >= 0 && count < MostShown; i-- )
		{
			var change = history.All[i];
			count++;
			var row = _list.AddChild<Sandbox.UI.Panel>( "scenes-change" );
			row.SetClass( "reverted", change.Reverted );
			var who = row.AddChild( new Sandbox.UI.Label( change.WhoName == "" ? "Someone" : change.WhoName ) );
			who.AddClass( "scenes-change-who" );
			string steam = change.Who;
			string name = change.WhoName;
			System.Action all = () => { RevertAll( steam, name ); };
			who.AddEventListener( "onclick", all );
			who.Tooltip = "Put back all of " + (name == "" ? "their" : name + "'s") + " changes";
			var what = row.AddChild( new Sandbox.UI.Label( change.What + ", " + Ago( now - change.Time ) ) );
			what.AddClass( "scenes-row-name" );
			PicassoText.Clip( what );
			int id = change.Id;
			System.Action back = () => { Revert( id ); };
			var button = row.AddChild( new PicassoIconButton( "undo", "Put back", "", back ) );
			button.SetEnabled( PicassoSceneHistory.CanRevert( change ), change.Reverted ? "Put back already" : "Too large to keep" );
		}
		if ( count == 0 ) _list.AddChild( new Sandbox.UI.Label( "No changes yet." ) ).AddClass( "scenes-help" );
	}

	static string Ago( long ticks )
	{
		var seconds = ticks / 10000000;
		if ( seconds < 60 ) return "just now";
		if ( seconds < 3600 ) return (seconds / 60) + " min ago";
		return (seconds / 3600) + " h ago";
	}

	void Revert( int id )
	{
		System.Action<string> told = answer => { Told( answer, "Put back" ); };
		_system.Send( "op=history.revert;id=" + id + ";", told );
	}

	void RevertAll( string steam, string name )
	{
		System.Action<string> told = answer => { Told( answer, "Put back " + PicassoSceneText.Get( PicassoSceneText.Fields( answer ), "id" ) + " of " + (name == "" ? "their" : name + "'s") + " changes" ); };
		_system.Send( "op=history.player;id=" + PicassoSceneText.Escape( steam ) + ";", told );
	}

	void Told( string answer, string done )
	{
		var f = PicassoSceneText.Fields( answer );
		var ok = PicassoSceneText.Get( f, "r" ) == "ok";
		PicassoToasts.Show( this, ok ? done : PicassoSceneText.Get( f, "t" ), ok ? "ok" : "error", "", null );
	}
}
