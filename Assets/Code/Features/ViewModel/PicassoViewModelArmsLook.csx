/// <summary>
/// Puts your arms look (<see cref="PicassoViewModelArms"/>) on whatever arms the game shows: a colour over their own
/// (the renderer's tint), a finish made the Customize way from the arms' own material (found by name: the one that
/// isn't a shadow, helper or test material), keeping its bumps. Only on the arms model the look was made for; the
/// arms go back exactly as found when the look stops fitting, changes to none, or Picasso lets go. Writes only on a
/// change, or once when something else rewrote the arms after it (<see cref="Answer"/>).
/// </summary>
public sealed class PicassoViewModelArmsLook
{
	const string TintAttribute = "g_vColorTint";

	PicassoFinishes _finishes = new PicassoFinishes();
	SkinnedModelRenderer _arms;
	Color _ownTint;
	Material _ownOverride;
	Material _own;
	bool _shown;
	string _colourShown = "";
	string _finishShown = "";
	Material _made;
	string _madeFor = "";

	/// <summary>Why the arms can't take a finish ("" when they can), for the page.</summary>
	public string Inert { get; private set; } = "No arms in view: hold a weapon in first person";

	/// <summary>Shows <paramref name="look"/> on <paramref name="arms"/> (model <paramref name="model"/>) when it fits.</summary>
	public void Show( SkinnedModelRenderer arms, string model, PicassoViewModelArms look )
	{
		if ( arms != _arms ) Bind( arms );
		if ( _arms is null || !_arms.IsValid() ) return;

		var fits = look.Changes() && look.Fits( model );
		var colour = fits ? look.Colour : "";
		var finish = fits && _own is not null ? look.Finish : "";
		if ( _shown && colour == _colourShown && finish == _finishShown ) return;
		Put( colour, finish );
	}

	/// <summary>Something else rewrote the arms after Picasso: takes what they show now as their own and puts the look on again, once.</summary>
	public void Answer()
	{
		if ( _arms is null || !_arms.IsValid() || !_shown ) return;
		if ( _colourShown == "" && _finishShown == "" )
		{
			_ownTint = _arms.Tint;
			_ownOverride = _arms.MaterialOverride;
			return;
		}
		Put( _colourShown, _finishShown );
	}

	/// <summary>Puts the arms back as found.</summary>
	public void Release()
	{
		if ( _shown && _arms is not null && _arms.IsValid() )
		{
			_arms.Tint = _ownTint;
			_arms.MaterialOverride = _ownOverride;
		}
		_arms = null;
		_own = null;
		_shown = false;
	}

	/// <summary>
	/// Lets go of the arms without putting anything back: their own look was just put on again (your model's arms
	/// take your body's again); the next <see cref="Show"/> takes it as theirs and puts the arms look over it.
	/// </summary>
	public void Forget()
	{
		_arms = null;
		_own = null;
		_shown = false;
	}

	void Bind( SkinnedModelRenderer arms )
	{
		Release();
		_arms = arms is not null && arms.IsValid() ? arms : null;
		_colourShown = "";
		_finishShown = "";
		if ( _arms is null )
		{
			Inert = "No arms in view: hold a weapon in first person";
			return;
		}
		_ownTint = _arms.Tint;
		_ownOverride = _arms.MaterialOverride;
		_own = OwnMaterial( _arms.Model );
		Inert = _own is null ? "These arms have no material of their own to finish (only their colour changes)" : "";
	}

	void Put( string colour, string finish )
	{
		_shown = true;
		_colourShown = colour;
		_finishShown = finish;
		if ( colour == "" && finish == "" )
		{
			_arms.Tint = _ownTint;
			_arms.MaterialOverride = _ownOverride;
			return;
		}

		var tint = colour == "" ? _ownTint : (Color.Parse( colour ) ?? _ownTint);
		_arms.Tint = tint;
		var made = finish == "" ? null : Made( finish );
		_arms.MaterialOverride = made is not null ? made : _ownOverride;
	}

	// The finish made over the arms' own material, once per finish
	Material Made( string name )
	{
		if ( _made is not null && _madeFor == name ) return _made;
		var finish = _finishes.Find( name );
		if ( finish is null || _own is null ) return null;
		var made = Material.Load( finish.Material )?.CreateCopy();
		if ( made is null ) return null;
		made.Set( "g_flMetalness", finish.Metalness );
		made.Set( TintAttribute, new Color( finish.Red, finish.Green, finish.Blue, 1f ) );
		var normal = _own.GetTexture( "g_tNormal" );
		if ( normal is not null && normal.IsValid ) made.Set( "g_tNormal", normal );
		_made = made;
		_madeFor = name;
		return made;
	}

	// The arms' own material, by name: the first that isn't a shadow, helper or test material
	static Material OwnMaterial( Model model )
	{
		if ( model is null ) return null;
		foreach ( var material in model.Materials )
		{
			if ( material is null ) continue;
			var name = (material.Name ?? "").ToLowerInvariant();
			if ( name.Contains( "shadow" ) || name.Contains( "helper" ) || name.Contains( "testgrid" ) || name.Contains( "tester" ) ) continue;
			return material;
		}
		return null;
	}
}
