/// <summary>
/// The game's own HUD (the Sandbox game's <c>HudLayer</c> screens: health, ammo) hidden while anything of Picasso's
/// covers the screen: the one owner of that state, kept by <see cref="PicassoMenuSystem.Hud"/>. Each holder ("menu",
/// "photo") asks with <see cref="Hide"/> (every frame is fine: a hotload drops the old system, which gives the HUD
/// back, and the holder asks the new one) and lets go with <see cref="Show"/>. A HUD made meanwhile (a respawn) is
/// hidden at the next look; once no holder is left each HUD gets back the opacity it had, a frame later, so a
/// hand-over between holders (the menu opening photo mode) never shows it.
/// </summary>
public sealed class PicassoMenuHud
{
	// How often the scene is looked through for HUDs while one is wanted hidden (seconds)
	const float LookSeconds = 0.25f;

	List<string> _holders = new List<string>();
	List<ScreenPanel> _hidden = new List<ScreenPanel>();
	List<float> _opacity = new List<float>();
	float _lookedAt = -1f;

	/// <summary>Whether a holder wants the HUD hidden.</summary>
	public bool Wanted => _holders.Count > 0;

	/// <summary>The HUD screens hidden now (probes).</summary>
	public int HiddenCount => _hidden.Count;

	/// <summary><paramref name="holder"/> wants the game's HUD in <paramref name="scene"/> hidden (hidden at once the first time it asks).</summary>
	public void Hide( string holder, Scene scene )
	{
		if ( _holders.Contains( holder ) ) return;
		_holders.Add( holder );
		_lookedAt = -1f;
		if ( scene is not null ) Update( scene );
	}

	/// <summary><paramref name="holder"/> no longer needs the HUD hidden.</summary>
	public void Show( string holder )
	{
		_holders.Remove( holder );
	}

	/// <summary>Each frame: hides every HUD while a holder wants it (looking for new ones now and then), gives them back once none does.</summary>
	public void Update( Scene scene )
	{
		if ( _holders.Count == 0 )
		{
			if ( _hidden.Count > 0 ) Restore();
			return;
		}
		var now = RealTime.Now;
		if ( _lookedAt >= 0f && now - _lookedAt < LookSeconds ) return;
		_lookedAt = now;
		foreach ( var layer in scene.GetAllComponents<HudLayer>() )
		{
			var panel = layer.GetComponent<ScreenPanel>();
			if ( !panel.IsValid() ) continue;
			var at = _hidden.IndexOf( panel );
			if ( at < 0 )
			{
				_hidden.Add( panel );
				_opacity.Add( panel.Opacity );
			}
			if ( panel.Opacity != 0f ) panel.Opacity = 0f;
		}
	}

	/// <summary>Gives every hidden HUD its opacity back (no holder left, or the system goes).</summary>
	public void Restore()
	{
		for ( int i = 0; i < _hidden.Count; i++ )
			if ( _hidden[i].IsValid() ) _hidden[i].Opacity = _opacity[i];
		_hidden.Clear();
		_opacity.Clear();
		_lookedAt = -1f;
	}
}
