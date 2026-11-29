/// <summary>
/// A colour field: a live swatch (<see cref="PicassoColourSwatch"/>, struck through while the text isn't a colour)
/// that opens the colour picker (<see cref="PicassoColourPanel"/>, every move previewed, Escape reverts), the colour as
/// text to type (hex, a name, rgb( … ): it applies as soon as it reads as a colour), and, when the colour may be unset,
/// a reset icon back to "as made". Values are "#rrggbb", "" for none.
/// </summary>
public sealed class PicassoWeaponColour : Sandbox.UI.Panel
{
	PicassoItemCode _code = new PicassoItemCode();
	PicassoColourSwatch _swatch;
	Sandbox.UI.TextEntry _text;
	PicassoIconButton _clear;
	bool _allowNone;
	string _typed = "";

	/// <summary>The colour shown, "#rrggbb" or "" for none.</summary>
	public string Value { get; private set; } = "";

	/// <summary>Called with the new colour on every change you make (live while the picker moves).</summary>
	public System.Action<string> Changed { get; set; }

	public PicassoWeaponColour( bool allowNone )
	{
		_allowNone = allowNone;
		AddClass( "picasso-weapon-colour" );

		_swatch = AddChild( new PicassoColourSwatch() );
		System.Action open = OpenPicker;
		_swatch.Clicked = open;

		_text = AddChild( new Sandbox.UI.TextEntry() );
		_text.AddClass( "picasso-field" );
		_text.AddClass( "colour-text" );
		_text.Placeholder = allowNone ? "Original colour" : "#ffffff";
		_text.Tooltip = "Type a colour: #FF5A47, red or rgb( 255, 90, 71 )";
		_text.TooltipClass = "picasso-tooltip";

		if ( allowNone )
		{
			System.Action clear = () => Pick( "" );
			_clear = AddChild( new PicassoIconButton( "reset", "Back to its original colour", "", clear ) );
		}
		Mark();
	}

	/// <summary>Shows <paramref name="hex"/> ("" for none) without telling <see cref="Changed"/>.</summary>
	public void Set( string hex )
	{
		Value = _code.Hex( hex ) ?? "";
		_typed = Value;
		_text.Text = Value;
		Mark();
	}

	void Pick( string hex )
	{
		Set( hex );
		Tell();
	}

	// The picker under the field: every move paints live; Escape goes back to the colour it opened on
	void OpenPicker()
	{
		var start = Value;
		System.Action<string> preview = hex =>
		{
			var clean = _code.Hex( hex );
			if ( clean is null ) return;
			if ( clean == Value ) return;
			Value = clean;
			_typed = clean;
			_text.Text = clean;
			Mark();
			Tell();
		};
		PicassoColourPanel.OpenBelow( this, start == "" ? "#ffffff" : start, preview, preview );
	}

	// Typed text applies as soon as it reads as a colour; emptied (where allowed), the colour is unset
	public override void Tick()
	{
		base.Tick();
		var typed = _text.Text ?? "";
		if ( typed == _typed ) return;
		_typed = typed;

		var trimmed = typed.Trim();
		if ( trimmed == "" && _allowNone )
		{
			if ( Value == "" ) return;
			Value = "";
			Mark();
			Tell();
			return;
		}

		var colour = PicassoColours.Parse( trimmed );
		_text.SetClass( "invalid", !colour.HasValue );
		_swatch.Show( trimmed );
		if ( !colour.HasValue ) return;
		var hex = _code.Hex( PicassoColours.Hex( colour.Value ) ) ?? "";
		if ( hex == "" || hex == Value ) return;
		Value = hex;
		SetClass( "unset", false );
		_clear?.SetEnabled( true, "" );
		Tell();
	}

	void Mark()
	{
		_text.SetClass( "invalid", false );
		_swatch.Show( Value );
		if ( Value == "" ) _swatch.Tooltip = "Original colour: none of its own. Click to pick one";
		SetClass( "unset", Value == "" );
		_clear?.SetEnabled( Value != "", "It shows its original colour already" );
	}

	void Tell()
	{
		var changed = Changed;
		if ( changed is not null ) changed.Invoke( Value );
	}
}
