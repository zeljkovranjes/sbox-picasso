/// <summary>
/// The view model's arms, picked beside the wordmark while the View model section is open: the model's own arms or
/// the game's. The same setting as the page's "Model's own arms" row; each follows the other through the system's
/// version. It stands centred in the gap between the wordmark and the section rail (<paramref name="rail"/>).
/// </summary>
public sealed class PicassoViewModelArmsChoice : Sandbox.UI.Panel
{
	// Where the wordmark ends, in menu pixels (PicassoMenu.scss .brand: top 24 + height 32)
	const float BrandBottom = 56f;

	PicassoViewModelSystem _system;
	Sandbox.UI.Panel _rail;
	PicassoSegmented _pick;
	int _versionShown = -1;
	float _gapShown = -1f;

	public PicassoViewModelArmsChoice( Scene scene, Sandbox.UI.Panel rail )
	{
		StyleSheet.Load( "/Code/Features/ViewModel/PicassoViewModelArmsChoice.scss" );
		AddClass( "picasso-viewmodel-arms" );
		_system = scene.GetSystem<PicassoViewModelSystem>();
		_rail = rail;
		AddChild( new Sandbox.UI.Label( "View model" ) ).AddClass( "arms-caption" );
		_pick = AddChild( new PicassoSegmented() );
		_pick.Add( "game", "Default arms", "", "The stock hands" );
		_pick.Add( "model", "Model arms", "", "Your picked model's arms where it has them" );
		System.Action<string> picked = Picked;
		_pick.Changed = picked;
		Follow();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _system is not null && _system.Version != _versionShown ) Follow();
		Place();
	}

	void Picked( string value )
	{
		if ( _system is null ) return;
		_system.Look.ModelArms = value == "model";
		_system.Changed();
		_versionShown = _system.Version;
	}

	void Follow()
	{
		if ( _system is null ) return;
		_versionShown = _system.Version;
		_pick.Set( _system.Look.ModelArms ? "model" : "game", false );
	}

	// Fills the gap from the wordmark's bottom to the rail's top; the content is centred in it
	void Place()
	{
		if ( _rail is null || !_rail.IsValid() || Parent is null ) return;
		var gap = (_rail.Box.Rect.Top - Parent.Box.Rect.Top) * ScaleFromScreen - BrandBottom;
		if ( gap < 0f ) gap = 0f;
		if ( System.MathF.Abs( gap - _gapShown ) < 0.5f ) return;
		_gapShown = gap;
		Style.Height = Sandbox.UI.Length.Pixels( gap );
	}
}
