/// <summary>
/// The Stats tab: the workshop's numbers and the automated review's use today (calls against the budget, tokens,
/// word-list-only decisions), asked each time it is shown. The tiles are made with the first answer and count to each
/// new answer's numbers (<see cref="PicassoLiveNumber"/>); an error clears them.
/// </summary>
public sealed class PicassoModerationStatsTab : Sandbox.UI.Panel
{
	PicassoModerationWindow _window;
	Sandbox.UI.Panel _body;
	Dictionary<string, PicassoLiveNumber> _tiles = new Dictionary<string, PicassoLiveNumber>();
	Sandbox.UI.Panel _meterRow;
	int _asked;

	public PicassoModerationStatsTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-column" );
		_body = PicassoModerationUi.Box( this, "mod-detail wide picasso-scroll" );
	}

	public void Refresh()
	{
		var asked = ++_asked;
		if ( _tiles.Count == 0 )
		{
			PicassoModerationUi.Clear( _body );
			PicassoModerationUi.State( _body, "loading", "Counting…" );
		}
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			if ( !reply.Ok || reply.Stats is null )
			{
				_tiles.Clear();
				PicassoModerationUi.Clear( _body );
				PicassoModerationUi.State( _body, "error", reply.Ok ? "No numbers came." : reply.Error );
				return;
			}
			if ( _tiles.Count == 0 ) Build();
			var s = reply.Stats;
			Show( "SHARES", (float)s.Shares, "" );
			Show( "OPEN REPORTS", (float)s.Open, "" );
			Show( "HELD", (float)s.Held, "" );
			Show( "DELETED", (float)s.Deleted, "" );
			Show( "BANS", (float)s.Bans, "" );
			Show( "MODERATORS", (float)s.Moderators, "" );
			Show( "REQUESTS TODAY", (float)s.Requests, "" );
			Show( "JEV CALLS", (float)s.JevCalls, s.JevBudget > 0 ? " / " + s.JevBudget : "" );
			Show( "TOKENS", (float)s.JevTokens, "" );
			Show( "WORD LIST ONLY", (float)s.JevFallbacks, "" );
			Show( "WAITING", (float)s.Pending, "" );
			PicassoModerationUi.Clear( _meterRow );
			if ( s.JevBudget > 0 ) PicassoModerationUi.Meter( _meterRow, "BUDGET USED", (int)(100L * s.JevCalls / s.JevBudget) );
		};
		_window.Client.Ask( "stats", "", heard );
	}

	void Build()
	{
		PicassoModerationUi.Clear( _body );
		PicassoModerationUi.Text( _body, "Workshop", "section-title" );
		var tiles = PicassoModerationUi.Box( _body, "mod-tiles" );
		Tile( tiles, "SHARES" );
		Tile( tiles, "OPEN REPORTS" );
		Tile( tiles, "HELD" );
		Tile( tiles, "DELETED" );
		Tile( tiles, "BANS" );
		Tile( tiles, "MODERATORS" );
		Tile( tiles, "REQUESTS TODAY" );
		PicassoModerationUi.Text( _body, "Automated review today (UTC)", "section-title" );
		var jev = PicassoModerationUi.Box( _body, "mod-tiles" );
		Tile( jev, "JEV CALLS" );
		Tile( jev, "TOKENS" );
		Tile( jev, "WORD LIST ONLY" );
		Tile( jev, "WAITING" );
		_meterRow = PicassoModerationUi.Box( _body, "mod-sublist" );
		System.Action again = Refresh;
		PicassoModerationUi.Box( _body, "mod-actions" ).AddChild( new PicassoButton( "Refresh", "secondary", again ) );
	}

	void Tile( Sandbox.UI.Panel parent, string title )
	{
		var tile = PicassoModerationUi.Box( parent, "mod-tile" );
		var value = tile.AddChild( new PicassoLiveNumber( 0f ) );
		value.AddClass( "tile-value" );
		PicassoModerationUi.Text( tile, title, "tile-title" );
		_tiles[title] = value;
	}

	void Show( string title, float value, string suffix )
	{
		var number = _tiles[title];
		number.Suffix = suffix;
		number.GlideTo( value );
	}
}
