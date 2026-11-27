/// <summary>
/// One of your own finishes: its name, the material it starts from (Shiny, Plain, Glass), its colour, how metal, rough
/// and self-lit it is. Every change is saved and shows at once on everything using the finish; right-clicking a row asks
/// the page for its menu.
/// </summary>
public sealed class PicassoWeaponFinishEditor : Sandbox.UI.Panel
{
	PicassoWeaponSystem _system;
	int _index;
	Sandbox.UI.TextEntry _name;
	PicassoSegmented _basis;
	PicassoWeaponColour _colour;
	PicassoSlider _metal;
	PicassoSlider _rough;
	PicassoSlider _glow;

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

		var basisRow = Row( "Material", "basis", "What it starts from" );
		_basis = new PicassoSegmented();
		_basis.Add( PicassoItemFinish.Shiny, "Shiny", "", "Metal or lacquer: reflects" );
		_basis.Add( PicassoItemFinish.Plain, "Plain", "", "Paint, plastic, clay" );
		_basis.Add( PicassoItemFinish.Glass, "Glass", "", "See-through" );
		_basis.Set( finish.Base, false );
		basisRow.AddControl( _basis );

		var colourRow = Row( "Colour", "colour", "" );
		_colour = new PicassoWeaponColour( false );
		_colour.Set( finish.Colour );
		colourRow.AddControl( _colour );

		_metal = Slider( "Metalness", finish.Metalness, 1f, "0 paint, 1 bare metal" );
		_rough = Slider( "Roughness", finish.Roughness < 0f ? 0.5f : finish.Roughness, 0.5f, "0 mirror, 1 chalk" );
		_glow = Slider( "Glow", finish.Glow, 0f, "Lights itself in its colour" );

		System.Action<string> textChanged = value => Apply();
		System.Action<float> numberChanged = value => Apply();
		_basis.Changed = textChanged;
		_colour.Changed = textChanged;
		_metal.Changed = numberChanged;
		_rough.Changed = numberChanged;
		_glow.Changed = numberChanged;
	}

	void Apply()
	{
		var finish = _system.Finish( _index );
		if ( finish is null ) return;
		_system.SetFinish( _index, _basis.Value, _colour.Value == "" ? finish.Colour : _colour.Value, _metal.Value, _rough.Value, _glow.Value );
	}

	PicassoPropertyRow Row( string title, string kind, string hint )
	{
		var row = AddChild( new PicassoPropertyRow( title, kind ) );
		if ( hint != "" ) row.SetHint( hint );
		System.Action<PicassoPropertyRow> menu = AskMenu;
		row.MenuRequested = menu;
		return row;
	}

	PicassoSlider Slider( string title, float value, float start, string hint )
	{
		var row = Row( title, "number", hint );
		var slider = row.AddSlider();
		slider.Min = 0f;
		slider.Max = 1f;
		slider.Default = start;
		slider.Set( value, false );
		return slider;
	}

	void AskMenu( PicassoPropertyRow row )
	{
		var menu = RowMenu;
		if ( menu is not null ) menu.Invoke( row );
	}
}
