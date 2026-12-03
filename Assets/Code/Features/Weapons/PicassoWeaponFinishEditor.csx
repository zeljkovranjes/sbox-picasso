/// <summary>
/// One of your own finishes: its name, then the finish editor (<see cref="PicassoFinishPanel"/>: presets, material,
/// colour, metalness, roughness, glow, iridescence, holographic, a layer and its motion). Every change is saved and
/// shows at once on everything using the finish; right-clicking the name row asks the page for its menu.
/// </summary>
public sealed class PicassoWeaponFinishEditor : Sandbox.UI.Panel
{
	PicassoWeaponSystem _system;
	int _index;
	Sandbox.UI.TextEntry _name;

	/// <summary>Called after it was renamed (the page shows the new name).</summary>
	public System.Action Renamed { get; set; }

	/// <summary>Called when a row is right-clicked.</summary>
	public System.Action<PicassoPropertyRow> RowMenu { get; set; }

	public PicassoWeaponFinishEditor( PicassoWeaponSystem system, int index )
	{
		_system = system;
		_index = index;
		AddClass( "picasso-weapon-finish" );
		var finish = system.Finish( index );
		if ( finish is null ) return;

		var nameRow = Row( "Name", "text", "Skins name it in their code: renaming updates them" );
		_name = new Sandbox.UI.TextEntry();
		_name.AddClass( "picasso-field" );
		_name.Text = finish.Name;
		nameRow.AddControl( _name );
		System.Action<Sandbox.UI.PanelEvent> rename = e =>
		{
			if ( (_name.Text ?? "").Trim() == "" ) _name.Text = _system.FinishName( _index );
			_system.RenameFinish( _index, _name.Text );
			_name.Text = _system.FinishName( _index );
			var renamed = Renamed;
			if ( renamed is not null ) renamed.Invoke();
		};
		_name.AddEventListener( "onblur", rename );
		_name.AddEventListener( "onsubmit", rename );

		// Everything else (material, colour, metalness, roughness, glow, effects, layer, motion, presets): the finish
		// editor, live; each change is written as the finish's code
		System.Action<PicassoItemFinish> changed = f => _system.SetFinishSource( _index, new PicassoItemFinishSource().Write( f ) );
		AddChild( new PicassoFinishPanel( finish, changed ) );
	}

	PicassoPropertyRow Row( string title, string kind, string hint )
	{
		var row = AddChild( new PicassoPropertyRow( title, kind ) );
		if ( hint != "" ) row.SetHint( hint );
		System.Action<PicassoPropertyRow> menu = AskMenu;
		row.MenuRequested = menu;
		return row;
	}

	void AskMenu( PicassoPropertyRow row )
	{
		var menu = RowMenu;
		if ( menu is not null ) menu.Invoke( row );
	}
}
