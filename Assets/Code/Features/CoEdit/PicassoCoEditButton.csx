/// <summary>
/// "Edit together" in a section's workspace bar (Paint, Dresser, Customize): the person icon, with a small number of
/// guests beside it while anyone edits with you (or "Guest" while you edit someone else's character). It opens
/// <see cref="PicassoCoEditPanel"/> below it.
/// </summary>
public sealed class PicassoCoEditButton : Sandbox.UI.Panel
{
	string _feature;
	PicassoCoEditSystem _system;
	PicassoIconButton _icon;
	Sandbox.UI.Label _count;
	int _shownChanges = -1;

	public PicassoCoEditButton( string feature )
	{
		_feature = feature;
		StyleSheet.Load( "/Code/Features/CoEdit/PicassoCoEdit.scss" );
		AddClass( "coedit-button" );
		// A method group can't go straight into a constructor in Breen: through a local
		System.Action open = Open;
		_icon = AddChild( new PicassoIconButton( "person", "Edit together", "", open ) );
		_count = AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "coedit-count" );
	}

	void Open()
	{
		var system = CoEdit();
		if ( system is null ) return;
		var popover = PicassoPopover.Below( this );
		popover.AddChild( new PicassoCoEditPanel( system, _feature ) );
	}

	PicassoCoEditSystem CoEdit()
	{
		if ( _system is null ) _system = Game.ActiveScene is null ? null : Game.ActiveScene.GetSystem<PicassoCoEditSystem>();
		return _system;
	}

	public override void Tick()
	{
		base.Tick();
		var system = CoEdit();
		if ( system is null || system.Changes == _shownChanges ) return;
		_shownChanges = system.Changes;
		var joined = system.Joined;
		var mine = system.Mine;
		var guests = mine is null ? 0 : mine.Guests.Count;
		_count.Text = joined is not null ? "Guest" : guests > 0 ? guests.ToString() : "";
		SetClass( "active", joined is not null || guests > 0 );
		_icon.Tooltip = joined is not null ? "You're editing " + (joined.OwnerName == "" ? "a player" : joined.OwnerName) + "'s character" : guests > 0 ? guests + (guests == 1 ? " player edits" : " players edit") + " with you" : "Edit together";
	}
}
