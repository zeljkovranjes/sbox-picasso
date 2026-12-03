/// <summary>
/// The sounds an effect can play by name (<c>Sound.Play( "zap" )</c>, <c>layer.Sound = "zap";</c>): Picasso's own
/// bundled set in <c>Assets/sounds/picasso/fx</c> (synthesised by <c>Tools/PicassoEffectSounds</c>, nothing third-party).
/// Only these paths are ever loaded, whatever a script or a share says. Engine-free.
/// </summary>
public sealed class PicassoFxSounds
{
	public const string Folder = "sounds/picasso/fx/";
	public const int Count = 16;

	/// <summary>Each sound's name in scripts, in order (ids are indexes).</summary>
	public static List<string> Names() => new List<string>
	{
		"zap", "laser", "pop", "chime", "whoosh", "sparkle", "thump", "buzz", "coin", "power up", "power down", "boom",
		"click", "heartbeat", "magic", "bell",
	};

	static List<string> Files() => new List<string>
	{
		"zap", "laser", "pop", "chime", "whoosh", "sparkle", "thump", "buzz", "coin", "powerup", "powerdown", "boom",
		"click", "heartbeat", "magic", "bell",
	};

	/// <summary>One line each, for completion and the reference.</summary>
	public static List<string> Summaries() => new List<string>
	{
		"A quick electric zap", "A laser shot", "A small pop", "A bright two-note chime", "Air rushing past",
		"Tiny glittering ticks", "A low thump", "An electric buzz", "A coin pickup", "A rising power-up",
		"A falling power-down", "A deep boom", "A short click", "Two heartbeats", "A magic flourish", "A struck bell",
	};

	/// <summary>How long each one plays, seconds (the bundled files' lengths).</summary>
	public static float SecondsOf( int id )
	{
		var seconds = new List<float> { 0.25f, 0.35f, 0.08f, 1.1f, 0.6f, 0.7f, 0.35f, 0.45f, 0.45f, 0.7f, 0.8f, 1.2f, 0.04f, 0.8f, 1f, 1.2f };
		return id >= 0 && id < seconds.Count ? seconds[id] : 0f;
	}

	/// <summary>The sound called <paramref name="name"/> (any case, spaces optional: "Power Up", "powerup"), or -1.</summary>
	public static int Find( string name )
	{
		if ( name is null ) return -1;
		var key = Key( name );
		if ( key.Length == 0 || key.Length > 40 ) return -1;
		var files = Files();
		for ( int i = 0; i < files.Count; i++ )
		{
			if ( files[i] == key ) return i;
		}
		return -1;
	}

	/// <summary>Sound <paramref name="id"/>'s name, "" for none.</summary>
	public static string NameOf( int id )
	{
		var names = Names();
		return id >= 0 && id < names.Count ? names[id] : "";
	}

	/// <summary>The words for <paramref name="name"/> in a list ("power up" is "Power up"); "" for none or unknown.</summary>
	public static string ShortName( string name )
	{
		var id = Find( name );
		if ( id < 0 ) return "";
		var words = NameOf( id );
		return words.Substring( 0, 1 ).ToUpperInvariant() + words.Substring( 1 );
	}

	/// <summary>The sound event's path for <paramref name="id"/>, "" for none: the only paths an effect plays.</summary>
	public static string PathOf( int id )
	{
		var files = Files();
		return id >= 0 && id < files.Count ? Folder + files[id] + ".sound" : "";
	}

	static string Key( string name ) => name.Trim().ToLowerInvariant().Replace( " ", "" ).Replace( "-", "" ).Replace( "_", "" );
}
