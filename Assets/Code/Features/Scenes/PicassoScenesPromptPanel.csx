/// <summary>
/// The "Modify with Picasso" prompt in play (its own <c>ScreenPanel</c>, over the game, never in the menu): a small
/// reticle on what you look at and, beside it, its name and what Shift with the menu key does, in the design system's
/// type. <see cref="PicassoScenesPrompt"/> places it each frame.
/// </summary>
public sealed class PicassoScenesPromptPanel : PanelComponent
{
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string StyleSheetPath = "/Code/Features/Scenes/PicassoScenes.scss";

	Sandbox.UI.Panel _holder;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _action;
	Sandbox.UI.Label _key;
	Sandbox.UI.Panel _second;
	Sandbox.UI.Label _secondAction;
	Sandbox.UI.Label _secondKey;
	string _shownSecond = "";
	string _shownName = "";
	string _shownAction = "";
	string _shownKey = "";
	bool _shown;

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		Panel.AddClass( "picasso-scenes-prompt-screen" );
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );
		_holder = Panel.AddChild<Sandbox.UI.Panel>( "scenes-prompt" );
		_holder.AddChild<Sandbox.UI.Panel>( "scenes-prompt-reticle" );
		var words = _holder.AddChild<Sandbox.UI.Panel>( "scenes-prompt-words" );
		_name = words.AddChild( new Sandbox.UI.Label( "" ) );
		_name.AddClass( "scenes-prompt-name" );
		PicassoText.Clip( _name );
		var row = words.AddChild<Sandbox.UI.Panel>( "scenes-prompt-row" );
		_action = row.AddChild( new Sandbox.UI.Label( "" ) );
		_action.AddClass( "scenes-prompt-action" );
		_key = row.AddChild( new Sandbox.UI.Label( "" ) );
		_key.AddClass( "scenes-prompt-key" );
		_second = words.AddChild<Sandbox.UI.Panel>( "scenes-prompt-row" );
		_secondAction = _second.AddChild( new Sandbox.UI.Label( "" ) );
		_secondAction.AddClass( "scenes-prompt-action" );
		_secondKey = _second.AddChild( new Sandbox.UI.Label( "" ) );
		_secondKey.AddClass( "scenes-prompt-key" );
		_second.Style.Display = DisplayMode.None;
	}

	/// <summary>Shows the prompt with its reticle at <paramref name="screen"/> (screen pixels).</summary>
	public void Show( Vector2 screen, string name, string action, string key )
	{
		if ( _holder is null ) return;
		if ( name != _shownName )
		{
			_shownName = name;
			_name.Text = name;
		}
		if ( action != _shownAction )
		{
			_shownAction = action;
			_action.Text = action;
		}
		if ( key != _shownKey )
		{
			_shownKey = key;
			_key.Text = key;
		}
		var scale = Panel.ScaleFromScreen;
		_holder.Style.Left = Sandbox.UI.Length.Pixels( MathF.Round( screen.x * scale ) );
		_holder.Style.Top = Sandbox.UI.Length.Pixels( MathF.Round( screen.y * scale ) );
		if ( !_shown )
		{
			_shown = true;
			_holder.SetClass( "shown", true );
		}
	}

	/// <summary>A second action under the first ("Back to original" and its keys); "" hides it.</summary>
	public void ShowSecond( string action, string key )
	{
		if ( _second is null || action == _shownSecond ) return;
		_shownSecond = action;
		_secondAction.Text = action;
		_secondKey.Text = key;
		_second.Style.Display = action == "" ? DisplayMode.None : DisplayMode.Flex;
	}

	/// <summary>Whether the prompt shows now.</summary>
	public bool Shown => _shown;

	public void Hide()
	{
		if ( !_shown || _holder is null ) return;
		_shown = false;
		_holder.SetClass( "shown", false );
	}
}
