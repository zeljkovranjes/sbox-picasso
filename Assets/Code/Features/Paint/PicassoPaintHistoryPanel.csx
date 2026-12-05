/// <summary>
/// The Paint workspace's History list (its own panel on the right side, folded at first): the steps you can undo, newest first (in view without
/// scrolling), over "Opened"; the step you are at full white with its line, the ones undone (above it) dimmed. A click
/// goes back (or forward again) to just after that step; Ctrl+Z and Ctrl+Y walk it one step. Rebuilt only when the
/// history changes; a new step fades in at the top.
/// </summary>
public sealed class PicassoPaintHistoryPanel : Sandbox.UI.Panel
{
	PicassoBodyPaintSystem _paint;
	Sandbox.UI.Panel _list;
	int _shown = -1;
	int _countShown;

	public PicassoPaintHistoryPanel( PicassoBodyPaintSystem paint )
	{
		_paint = paint;
		AddClass( "paint-history" );
		_list = AddChild<Sandbox.UI.Panel>( "history-list picasso-scroll" );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _paint.HistoryVersion == _shown ) return;
		_shown = _paint.HistoryVersion;
		Build();
	}

	void Build()
	{
		var count = _paint.HistoryCount;
		var done = _paint.HistoryDone;
		var grew = count > _countShown;
		_countShown = count;
		_list.DeleteChildren( true );
		for ( int i = count - 1; i >= 0; i-- )
		{
			var row = Row( _paint.HistoryLabel( i ), i + 1, done );
			if ( grew && i == count - 1 ) row.AddClass( "row-in" );
		}
		Row( "Opened", 0, done );
		_list.ScrollOffset = Vector2.Zero;
	}

	Sandbox.UI.Panel Row( string label, int steps, int done )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "history-row" );
		row.SetClass( "current", steps == done );
		row.SetClass( "undone", steps > done );
		var text = row.AddChild( new Sandbox.UI.Label( label ) );
		text.AddClass( "history-label" );
		PicassoText.Clip( text );
		row.Tooltip = steps == done ? "You are here" : steps > done ? "Undone: click to do it again" : "Click to go back to just after this";
		row.TooltipClass = "picasso-tooltip";
		int to = steps;
		System.Action go = () => _paint.HistoryTo( to );
		row.AddEventListener( "onclick", go );
		return row;
	}
}
