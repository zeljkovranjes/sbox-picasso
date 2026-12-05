/// <summary>
/// Customize as a workspace (the section rail hidden): your character in the middle with its callouts
/// (<see cref="PicassoCallouts"/>: the hover data labels on every part), the Body side at the right edge
/// (<see cref="PicassoBodyDock"/>: three panels, Body, Proportions and Skin), and in the bar Customise eyes, the look as
/// code and customising together. Picking a callout flies the camera to the part, folds the Body side away and opens
/// the part's cards beside it (<see cref="PicassoPartPanel"/>), with handles on the body for its proportions; Escape
/// or its close icon goes back to the callouts (from Customise eyes, back to the eye presets first), Escape again
/// leaves. A body made taller than its model (the morpher) is framed whole: the camera stands back until its head is
/// in view (<see cref="PicassoLookSystem.Growth"/>), and flies home when the page closes.
/// </summary>
public sealed class PicassoCustomizePage : PicassoWorkspace
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoCustomize.scss";

	Scene _scene;
	PicassoLookSystem _looks;
	PicassoCallouts _callouts;
	PicassoBodyDock _dock;
	bool _dockHidden;
	// Customise eyes in the bar (shown while your model has eyes), and an editor asked for before the Eyes part opened
	PicassoIconButton _eyeTool;
	SkinnedModelRenderer _eyesBody;
	bool _eyeEditorAsked;
	System.Action<PicassoCalloutFocus> _focusCamera;
	System.Action _unfocusCamera;
	// The growth the camera was last framed for (1: home, as the menu framed your model), and when the growth last
	// changed: a drag changes it every frame, the camera moves once it settles
	float _framedFor = 1f;
	float _seenGrowth = 1f;
	float _grewAt;
	// Framed by this page: the camera goes home when it closes
	bool _framed;

	// Taller than this and the camera stands back; how much room round the body, and how long the growth must settle
	const float FrameAbove = 1.03f;
	const float FrameMargin = 1.6f;
	const float SettleSeconds = 0.3f;
	const float FlightSeconds = 0.6f;

	public PicassoCustomizePage( Scene scene, PicassoCalloutSettings settings, PicassoLookSystem looks,
		System.Action<PicassoCalloutFocus> focusCamera, System.Action unfocusCamera, System.Action<bool> hideCosmetics )
	{
		_scene = scene;
		_looks = looks;
		_focusCamera = focusCamera;
		_unfocusCamera = unfocusCamera;
		Title = "Customize";
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-customize" );
		// A part closing flies back to the whole body: home, or framed for its growth
		System.Action back = FrameWhole;
		var parts = new PicassoCalloutParts();
		parts.AddEyes();
		_callouts = Stage.AddChild( new PicassoCallouts( scene, settings, looks, parts, null, focusCamera, back, hideCosmetics ) );

		System.Action eyes = OpenEyeEditor;
		_eyeTool = BarTools.AddChild( new PicassoIconButton( "eye", "Customise your eyes: colour, iris, trace, draw, save and publish", "", eyes ) );
		_eyeTool.AddClass( "hidden" );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "look" );
		BarTools.AddChild( new PicassoIconButton( "code", "Edit your look as code", "", code ) );
		// Customise together (co-editing): invite a player near you, or see whose character you customise
		BarTools.AddChild( new PicassoCoEditButton( "customize" ) );
	}

	/// <summary>The 3D view's mouse and keys while the page is open: none of its own (the handles and panels take theirs).</summary>
	public PicassoWorldInput World { get; set; }

	/// <summary>Whether a part is open.</summary>
	public bool HasOpenPart => _callouts.HasOpenPart;

	/// <summary>Closes the open part (the camera flies back).</summary>
	public void ClosePart() => _callouts.ClosePart();

	/// <summary>Opens a part by its name once it is on screen.</summary>
	public void OpenPartNamed( string name ) => _callouts.OpenPartNamed( name );

	/// <summary>The open part's panel, or null.</summary>
	public Sandbox.UI.Panel OpenPanel => _callouts.OpenPanel;

	/// <summary>Opens the Eyes part on Customise eyes (once the eyes are on screen when no part is open).</summary>
	public void OpenEyeEditor()
	{
		if ( _callouts.OpenPanel is PicassoPartPanel panel && panel.EditsEyes )
		{
			panel.ShowEyeEditor();
			return;
		}
		_eyeEditorAsked = true;
		_callouts.OpenPartNamed( "Eyes" );
	}

	/// <summary>
	/// How far right of the screen's middle your character should stand, in screen pixels: with a part open, the part
	/// and its panel together in the middle; else your character in the middle of the room left of the Body dock.
	/// </summary>
	public float FocusShift
	{
		get
		{
			if ( _callouts.HasOpenPart ) return _callouts.FocusShift;
			if ( _dock is null || _dockHidden ) return 0f;
			var dockLeft = _dock.Box.Rect.Left;
			if ( dockLeft <= 0f ) return 0f;
			return -(Box.Rect.Right - dockLeft) * 0.5f;
		}
	}

	/// <summary>Escape: from Customise eyes back to the eye presets, else closes the open part (true); false lets the menu fold the section.</summary>
	public bool Back()
	{
		if ( !_callouts.HasOpenPart ) return false;
		if ( _callouts.OpenPanel is PicassoPartPanel panel && panel.Back() ) return true;
		_callouts.ClosePart();
		return true;
	}

	public override void Tick()
	{
		base.Tick();
		// The Body side, once there is a body to read (the menu builds the page again for another character)
		var body = _scene.GetSystem<PicassoCharacterWatch>().Body;
		if ( _dock is null && body.IsValid() && body.Model is not null )
			_dock = WorkspaceMain.AddChild( new PicassoBodyDock( _looks, _looks.RigOf( body.Model ), body ) );
		// Customise eyes in the bar only for a model with eyes
		if ( body != _eyesBody )
		{
			_eyesBody = body;
			_eyeTool.SetClass( "hidden", !(body.IsValid() && PicassoEyesView.Supports( body )) );
		}
		// The Eyes part asked for from the bar opens on its editor
		if ( _eyeEditorAsked && _callouts.HasOpenPart )
		{
			_eyeEditorAsked = false;
			if ( _callouts.OpenPanel is PicassoPartPanel opened && opened.EditsEyes ) opened.ShowEyeEditor();
		}

		FollowGrowth();

		// A part open has the screen to itself
		var hide = _callouts.HasOpenPart;
		if ( hide == _dockHidden || _dock is null ) return;
		_dockHidden = hide;
		_dock.SetClass( "hidden", hide );
	}

	// With no part open: once the body's growth settles somewhere new, the camera frames it again
	void FollowGrowth()
	{
		var growth = _looks.Growth;
		if ( MathF.Abs( growth - _seenGrowth ) > 0.001f )
		{
			_seenGrowth = growth;
			_grewAt = RealTime.Now;
		}
		if ( _callouts.HasOpenPart || MathF.Abs( growth - _framedFor ) < 0.02f || RealTime.Now - _grewAt < SettleSeconds ) return;
		FrameWhole();
	}

	// The whole body in view: home when it is as tall as made (or shorter), else stood back so its head is in frame
	void FrameWhole()
	{
		var growth = _looks.Growth;
		_framedFor = growth;
		var body = _scene.GetSystem<PicassoCharacterWatch>().Body;
		var camera = _scene.Camera;
		if ( growth <= FrameAbove || !body.IsValid() || body.Model is null || !camera.IsValid() )
		{
			_framed = false;
			_unfocusCamera();
			return;
		}

		// The character as posed (its proportions, cosmetics and what it holds), centred and its height in the view
		var box = PicassoCharacterBounds.Of( body );
		var half = camera.FieldOfView * 0.5f * MathF.PI / 180f;
		if ( camera.FovAxis == CameraComponent.Axis.Horizontal && Screen.Width > 0f ) half = MathF.Atan( MathF.Tan( half ) * Screen.Height / Screen.Width );
		var shot = new PicassoCalloutFocus();
		shot.Target = box.Center;
		shot.Distance = box.Size.z * FrameMargin / (2f * MathF.Tan( half ));
		shot.Yaw = float.NaN;
		shot.Pitch = float.NaN;
		_framed = true;
		_focusCamera( shot );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		// Home again for the next section
		if ( _framed ) _unfocusCamera();
		_framed = false;
	}
}
