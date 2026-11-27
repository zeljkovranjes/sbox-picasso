/// <summary>
/// A live colour swatch for a field that holds a colour: it shows what the text says as you type (hex, a name or
/// rgb( … )), and a struck-through swatch with a hint when the text isn't a colour. Give it the field with
/// <see cref="Watch"/>, or the text with <see cref="Show"/>. Clicking it calls <see cref="Clicked"/> (open the
/// picker). Re-reads the text only when it changes.
/// </summary>
public sealed class PicassoColourSwatch : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _fill;
	Sandbox.UI.TextEntry _watched;
	string _shown;

	/// <summary>Whether the last text was a colour.</summary>
	public bool IsValidColour { get; private set; }

	/// <summary>Told when the swatch is clicked.</summary>
	public System.Action Clicked { get; set; }

	public PicassoColourSwatch()
	{
		AddClass( "picasso-swatch" );
		_fill = AddChild<Sandbox.UI.Panel>( "swatch-fill" );
		AddChild<Sandbox.UI.Panel>( "swatch-strike" );
		TooltipClass = "picasso-tooltip";
		Show( "" );
	}

	/// <summary>Follows a text field's text every frame.</summary>
	public void Watch( Sandbox.UI.TextEntry field )
	{
		_watched = field;
	}

	public void Show( string text )
	{
		if ( text == _shown ) return;
		_shown = text;

		var colour = PicassoColours.Parse( text );
		IsValidColour = colour.HasValue;
		SetClass( "invalid", !IsValidColour );
		if ( IsValidColour ) _fill.Style.BackgroundColor = colour.Value;
		Tooltip = IsValidColour ? PicassoColours.Hex( colour.Value ) : "Not a colour yet: try #FAB103, gold or rgb( 250, 177, 3 )";
	}

	public override void Tick()
	{
		base.Tick();
		if ( _watched is not null && _watched.IsValid() ) Show( _watched.Text ?? "" );
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		var clicked = Clicked;
		if ( clicked is not null )
		{
			e.StopPropagation();
			clicked();
		}
	}
}
