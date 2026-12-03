/// <summary>
/// One row or card of the Effects workspace (an effect of yours or a preset on the shelf, a layer, a saved version):
/// the whole row is the target. A click calls <see cref="Clicked"/>, a right-click <see cref="MenuRequested"/> (its
/// context menu at the cursor).
/// </summary>
public sealed class PicassoEffectsRow : Sandbox.UI.Panel
{
	/// <summary>Told when the row is clicked (not its toggle, which keeps its own click).</summary>
	public System.Action Clicked { get; set; }

	/// <summary>Told when the row is right-clicked.</summary>
	public System.Action MenuRequested { get; set; }

	public PicassoEffectsRow()
	{
		AddClass( "fx-row" );
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		var clicked = Clicked;
		if ( clicked is not null ) clicked();
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		var menu = MenuRequested;
		if ( menu is null ) return;
		menu();
		e.StopPropagation();
	}
}
