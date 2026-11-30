/// <summary>
/// The game's first-person view model as Picasso finds it (through <see cref="PicassoCharacterWatch"/>: whatever view
/// model and arms the game uses now; nothing is replaced). Turns the game's own bob and sway to your amounts on the
/// Sandbox <c>ViewModel</c> (its <c>MovementBob</c>, <c>LookInertia</c>, <c>LookInertiaAmount</c>: written only when
/// they differ, each put back as found when your amount is the game's own, the view model changes or Picasso lets go)
/// and hides the arms or the whole view model from your camera by tag (the crosshair stays).
/// </summary>
public sealed class PicassoViewModelHands
{
	/// <summary>Tags the camera leaves out: on the view model (hide it all) and on the arms (hide the arms).</summary>
	public const string HiddenTag = "picasso-viewmodel-hidden";
	public const string ArmsHiddenTag = "picasso-arms-hidden";

	GameObject _object;
	ViewModel _model;
	GameObject _armsObject;
	// The game's own, as found
	bool _bob;
	bool _inertia;
	float _inertiaAmount;
	bool _hid;
	bool _armsHid;

	/// <summary>The view model object, the Sandbox view model on it (null for a mounted weapon without one).</summary>
	public GameObject Object => _object is not null && _object.IsValid() ? _object : null;
	public ViewModel Model => _model is not null && _model.IsValid() ? _model : null;

	/// <summary>Whether Picasso works the bob out itself (your bob isn't the game's own, which is off meanwhile).</summary>
	public bool OwnBob { get; private set; }

	/// <summary>The weapon's own field of view (the game's, 60 to 120), or 0 without a Sandbox view model.</summary>
	public float GameFov => Model is not null ? Math.Clamp( Model.FieldOfView, 60f, 120f ) : 0f;

	/// <summary>Follows the view model <paramref name="view"/> and its arms <paramref name="arms"/> (either may be null).</summary>
	public void Bind( GameObject view, SkinnedModelRenderer arms )
	{
		var armsObject = arms is not null && arms.IsValid() ? arms.GameObject : null;
		if ( view == _object && armsObject == _armsObject ) return;
		if ( view != _object )
		{
			Release();
			_object = view;
			_model = view is not null && view.IsValid() ? view.Components.Get<ViewModel>( FindMode.EverythingInSelfAndDescendants ) : null;
			if ( Model is not null )
			{
				_bob = _model.MovementBob;
				_inertia = _model.LookInertia;
				_inertiaAmount = _model.LookInertiaAmount;
			}
		}
		else ShowArms( false );
		_armsObject = armsObject;
	}

	/// <summary>
	/// Puts <paramref name="settings"/>' bob, sway and hiding on the view model, for <paramref name="camera"/>. With
	/// <paramref name="still"/> (third person, the menu's studio among them) the look sway is off: the view model is out
	/// of sight, and Sandbox would otherwise keep swaying it from the camera's turns, so coming back to your eyes from a
	/// camera that faced elsewhere swung it in from the side for a tenth of a second. Off clears that history.
	/// </summary>
	public void Apply( PicassoViewModelSettings settings, CameraComponent camera, bool still )
	{
		var model = Model;
		OwnBob = model is not null && settings.Bob != 1f;
		if ( model is not null )
		{
			var bob = OwnBob ? false : _bob;
			if ( model.MovementBob != bob ) model.MovementBob = bob;
			var inertia = !still && (settings.Sway == 1f ? _inertia : settings.Sway > 0f);
			var amount = settings.Sway == 1f ? _inertiaAmount : (_inertia ? _inertiaAmount : 1f) * settings.Sway;
			if ( model.LookInertia != inertia ) model.LookInertia = inertia;
			if ( model.LookInertiaAmount != amount ) model.LookInertiaAmount = amount;
		}

		if ( Object is not null && _hid != settings.Hide )
		{
			_hid = settings.Hide;
			_object.Tags.Set( HiddenTag, _hid );
		}
		if ( _armsObject is not null && _armsObject.IsValid() && _armsHid != settings.HideArms )
		{
			_armsHid = settings.HideArms;
			_armsObject.Tags.Set( ArmsHiddenTag, _armsHid );
		}

		if ( camera is not null && camera.IsValid() && (settings.Hide || settings.HideArms) )
		{
			var tags = camera.RenderExcludeTags;
			if ( !tags.Has( HiddenTag ) ) tags.Add( HiddenTag );
			if ( !tags.Has( ArmsHiddenTag ) ) tags.Add( ArmsHiddenTag );
		}
	}

	/// <summary>Puts the game's own bob and sway back, and shows what was hidden.</summary>
	public void Release()
	{
		var model = Model;
		if ( model is not null )
		{
			if ( model.MovementBob != _bob ) model.MovementBob = _bob;
			if ( model.LookInertia != _inertia ) model.LookInertia = _inertia;
			if ( model.LookInertiaAmount != _inertiaAmount ) model.LookInertiaAmount = _inertiaAmount;
		}
		if ( _hid && Object is not null ) _object.Tags.Set( HiddenTag, false );
		ShowArms( false );
		_hid = false;
		OwnBob = false;
		_object = null;
		_model = null;
		_armsObject = null;
	}

	void ShowArms( bool hidden )
	{
		if ( _armsHid && _armsObject is not null && _armsObject.IsValid() ) _armsObject.Tags.Set( ArmsHiddenTag, hidden );
		_armsHid = hidden;
	}
}
