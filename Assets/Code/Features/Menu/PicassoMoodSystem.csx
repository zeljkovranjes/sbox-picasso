/// <summary>
/// The menu's mood: the picked section's light colours and UI accent (<see cref="PicassoMenuMoodSettings"/>), eased
/// over 400ms on a change, and where the studio's key light comes from on screen. The menu sets it every frame
/// (<see cref="Follow"/>); the studio's lights and backdrop, the menu's stylesheet (`.mood-&lt;name&gt;` and
/// `.key-left`/`.key-right` on the menu root) and any control read it. Reading allocates nothing.
/// Get it with <c>scene.GetSystem&lt;PicassoMoodSystem&gt;()</c>.
/// </summary>
public sealed class PicassoMoodSystem : GameObjectSystem
{
	public PicassoMoodSystem( Scene scene ) : base( scene )
	{
	}

	/// <summary>The mood's name: "home" (nothing picked), "paint", "dresser", "customize", "effects", "weapons", "viewmodel", "workshop", "server" or "models". Changes at once.</summary>
	public string Name { get; private set; } = "home";

	/// <summary>Whether the menu is in its dark theme (the accent follows it).</summary>
	public bool Dark { get; private set; } = true;

	/// <summary>The UI accent for the theme (marks, fills, focus, selection), eased.</summary>
	public Color Accent { get; private set; } = new Color( 1f, 1f, 1f );

	/// <summary>The studio key light's colour, eased.</summary>
	public Color Light { get; private set; } = new Color( 1f, 0.9f, 0.78f );

	/// <summary>The rim light's colour, eased.</summary>
	public Color Rim { get; private set; } = new Color( 0.78f, 0.86f, 1f );

	/// <summary>The fill light's colour, eased.</summary>
	public Color Fill { get; private set; } = new Color( 0.62f, 0.68f, 0.85f );

	/// <summary>Where the key light comes from on screen, seen from your character: a unit vector, x right, y down.</summary>
	public Vector2 KeyDirection { get; private set; } = new Vector2( -0.8f, -0.6f );

	/// <summary>Bumps once per change of mood or theme (not per eased frame): cache what you derive from the mood per value.</summary>
	public int Changes { get; private set; }

	/// <summary>How far (0–1) the current change has eased.</summary>
	public float Blend { get; private set; } = 1f;

	bool _known;
	float _changedAt;
	Color _fromAccent;
	Color _fromLight;
	Color _fromRim;
	Color _fromFill;

	/// <summary>
	/// Moves the mood to <paramref name="name"/>'s in the dark or light theme (a change starts a new ease from where the
	/// colours are now) and eases on. Call every frame while the menu is open.
	/// </summary>
	public void Follow( string name, bool dark, PicassoMenuMoodSettings moods )
	{
		if ( moods is null ) return;
		var wanted = name is null || name == "" ? "home" : name;
		var mood = moods.For( wanted );

		if ( !_known )
		{
			// The first frame: no ease from the defaults
			_known = true;
			Name = wanted;
			Dark = dark;
			Accent = dark ? mood.Accent : mood.AccentLight;
			Light = mood.Key;
			Rim = mood.Rim;
			Fill = mood.Fill;
			Blend = 1f;
			Changes++;
			return;
		}

		if ( wanted != Name || dark != Dark )
		{
			Name = wanted;
			Dark = dark;
			_fromAccent = Accent;
			_fromLight = Light;
			_fromRim = Rim;
			_fromFill = Fill;
			_changedAt = RealTime.Now;
			Blend = 0f;
			Changes++;
		}

		// Eased while changing; held on the mood's own colours after (so they tune live)
		if ( Blend < 1f ) Blend = PicassoMenuEase.Progress( RealTime.Now - _changedAt, moods.EaseSeconds );
		var t = PicassoMenuEase.InOut( Blend );
		Accent = Color.Lerp( _fromAccent, dark ? mood.Accent : mood.AccentLight, t );
		Light = Color.Lerp( _fromLight, mood.Key, t );
		Rim = Color.Lerp( _fromRim, mood.Rim, t );
		Fill = Color.Lerp( _fromFill, mood.Fill, t );
	}

	/// <summary>Sets where the key light comes from on screen (the studio, every frame).</summary>
	public void SetKeyDirection( Vector2 direction )
	{
		if ( direction.Length < 0.0001f ) return;
		KeyDirection = direction.Normal;
	}
}
