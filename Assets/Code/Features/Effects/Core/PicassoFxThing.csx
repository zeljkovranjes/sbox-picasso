/// <summary>
/// The thing a script or a thing's rules run on, as scripts see it (<c>Thing</c>): what the engine reads of it each
/// frame (<see cref="Speed"/>, <see cref="Active"/>, <see cref="Kind"/>, <see cref="Height"/>, <see cref="Ground"/>,
/// <see cref="Alive"/>), and what the script asks of it for the engine to do after its frame: its own effects'
/// colour or on/off (<see cref="EffectColour"/>, <see cref="EffectOn"/>, moved on by <see cref="EffectVersion"/>), its
/// own actions (<see cref="Actions"/>: "pop", "on", "off", "toggle", "brake"), the rules' effects shown
/// (<see cref="Playing"/>) and presets played for a while (<see cref="Plays"/>). Run anywhere else (on you, in the
/// preview) it is a thing that is still, off and of no kind, and what it asks is never done. Engine-free.
/// </summary>
public sealed class PicassoFxThing
{
	public const int MostActions = 4;
	public const int MostPlaying = 8;
	public const int MostPlays = 2;
	/// <summary>The longest a preset played by <c>Effects.Play</c> shows, seconds.</summary>
	public const float MostPlaySeconds = 10f;
	public static List<string> ActionWords() => new List<string> { "pop", "on", "off", "toggle", "brake" };

	// Read by the engine each frame
	public float Speed { get; set; }
	public bool Active { get; set; }
	public string Kind { get; set; } = "";
	public float Height { get; set; }
	public float Ground { get; set; }
	public float Alive { get; set; }

	/// <summary>Its own effects' colour the script asked for ("#rrggbb"; "" as made) and whether they show; each change moves <see cref="EffectVersion"/>.</summary>
	public string EffectColour { get; private set; } = "";
	public bool EffectOn { get; private set; } = true;
	public int EffectVersion { get; private set; }

	/// <summary>Own actions asked for this frame (at most <see cref="MostActions"/>), cleared by whoever does them.</summary>
	public List<string> Actions { get; private set; } = new List<string>();

	/// <summary>Presets asked for by <c>Effects.Play</c> this frame (names) and for how long, cleared by whoever plays them.</summary>
	public List<string> Plays { get; private set; } = new List<string>();
	public List<float> PlaySeconds { get; private set; } = new List<float>();

	bool[] _playing = new bool[MostPlaying];

	public void SetEffectColour( string hex )
	{
		var clean = PicassoFxEntityDesign.CleanColour( hex ) ?? "";
		if ( clean == EffectColour ) return;
		EffectColour = clean;
		EffectVersion++;
	}

	public void SetEffectOn( bool on )
	{
		if ( on == EffectOn ) return;
		EffectOn = on;
		EffectVersion++;
	}

	/// <summary>Asks for action <paramref name="word"/> (one of <see cref="ActionWords"/>); false when it isn't one or the frame has enough.</summary>
	public bool Ask( string word )
	{
		word = (word ?? "").Trim().ToLowerInvariant();
		if ( !ActionWords().Contains( word ) || Actions.Count >= MostActions || Actions.Contains( word ) ) return false;
		Actions.Add( word );
		return true;
	}

	/// <summary>Asks for preset <paramref name="name"/> to show for <paramref name="seconds"/> (held to 0.1 to <see cref="MostPlaySeconds"/>).</summary>
	public bool Play( string name, float seconds )
	{
		if ( string.IsNullOrWhiteSpace( name ) || Plays.Count >= MostPlays ) return false;
		Plays.Add( name.Trim() );
		PlaySeconds.Add( float.IsFinite( seconds ) ? Math.Clamp( seconds, 0.1f, MostPlaySeconds ) : 2f );
		return true;
	}

	/// <summary>Whether the rules' effect <paramref name="index"/> shows now.</summary>
	public bool Playing( int index ) => index >= 0 && index < MostPlaying && _playing[index];

	public void SetPlaying( int index, bool on )
	{
		if ( index >= 0 && index < MostPlaying ) _playing[index] = on;
	}

	/// <summary>What was asked this frame, done (or not): gone.</summary>
	public void Asked()
	{
		Actions.Clear();
		Plays.Clear();
		PlaySeconds.Clear();
	}
}
