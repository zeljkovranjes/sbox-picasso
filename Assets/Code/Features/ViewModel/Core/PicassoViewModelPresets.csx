/// <summary>
/// The stock view model presets, in the order offered: Default (the game's own), Classic (the weapon in the middle),
/// Minimal (small and low, little motion), Competitive (low field of view, no bob, sway or lag). A preset sets the
/// settings only; the arms look and effects stay yours.
/// </summary>
public sealed class PicassoViewModelPresets
{
	List<PicassoViewModelPreset> _all = new List<PicassoViewModelPreset>();

	public PicassoViewModelPresets()
	{
		Add( "Default", "The game's own: each weapon where it was made to sit", 0f, 0f, 0f, 0f, 1f, 1f, 1f );
		var classic = Add( "Classic", "The weapon in the middle of the screen, a little lower", 0f, 1f, 5.5f, -1.5f, 1f, 1f, 1f );
		classic.Settings.Yaw = 2f;
		// Small and a little lower, but further off rather than nearer: your hands stay in view on every stock weapon
		// (nearer and 2.5" lower took the physgun's hands, which sit on the screen's bottom edge, out of sight)
		var minimal = Add( "Minimal", "Smaller and lower, so it covers less; gentle motion", 0f, 1f, -0.5f, -1f, 0.8f, 0.5f, 0.5f );
		minimal.Settings.Pitch = -2f;
		Add( "Competitive", "Low field of view, no bob, sway or lag: the steadiest view", 60f, 0f, 0f, -1f, 1f, 0f, 0f );
	}

	public List<PicassoViewModelPreset> All => _all;

	/// <summary>The preset called <paramref name="name"/>, or null.</summary>
	public PicassoViewModelPreset Find( string name )
	{
		foreach ( var preset in _all )
			if ( preset.Name == name ) return preset;
		return null;
	}

	/// <summary>The preset whose settings are exactly <paramref name="settings"/>, or null.</summary>
	public PicassoViewModelPreset Matching( PicassoViewModelSettings settings )
	{
		foreach ( var preset in _all )
			if ( preset.Settings.Same( settings ) ) return preset;
		return null;
	}

	/// <summary>
	/// Brings settings saved as the old Minimal (2.5" lower and 1" nearer, which hid the physgun's hands) to today's
	/// Minimal; anything else, even one value tuned by hand, is left alone. True when it changed them.
	/// </summary>
	public bool Migrate( PicassoViewModelSettings settings )
	{
		if ( settings is null ) return false;
		var old = new PicassoViewModelSettings();
		old.Forward = -1f;
		old.Left = -0.5f;
		old.Up = -2.5f;
		old.Pitch = -2f;
		old.Scale = 0.8f;
		old.Bob = 0.5f;
		old.Sway = 0.5f;
		var minimal = Find( "Minimal" );
		if ( minimal is null || !settings.Same( old ) ) return false;
		settings.CopyFrom( minimal.Settings );
		return true;
	}

	PicassoViewModelPreset Add( string name, string summary, float fov, float forward, float left, float up, float scale, float bob, float sway )
	{
		var preset = new PicassoViewModelPreset();
		preset.Name = name;
		preset.Summary = summary;
		var s = preset.Settings;
		s.Fov = fov;
		s.Forward = forward;
		s.Left = left;
		s.Up = up;
		s.Scale = scale;
		s.Bob = bob;
		s.Sway = sway;
		_all.Add( preset );
		return preset;
	}
}
