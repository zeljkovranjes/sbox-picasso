/// <summary>
/// One mounted game's scan as kept on this machine (picasso/models-mounts.json, <see cref="PicassoModelsMountScans"/>):
/// the game's model count when scanned and the model count of the games that own part of its files
/// (<see cref="PicassoModelsMountOwners"/>; together its signature: other counts scan it again), the engine its layout
/// read as, the bodies found ("Kind|path", in scan order: character folders first), the paths read and found not to be
/// bodies, whether every candidate was read, and what the scan did (for the report and the probes). Engine-free.
/// </summary>
public sealed class PicassoModelsMountScan
{
	public string Game { get; set; } = "";
	/// <summary>How many models the whole game had when scanned.</summary>
	public int Signature { get; set; } = -1;
	/// <summary>How many models the games that own part of its files had when scanned (0: none).</summary>
	public int Owners { get; set; }
	/// <summary>The scan rules it was made under (<see cref="PicassoModelsMountScans.RulesVersion"/>).</summary>
	public int Rules { get; set; }
	/// <summary>The engine row its layout read as (<see cref="PicassoModelsEngineConventions.Engine"/>).</summary>
	public string Engine { get; set; } = "";
	/// <summary>"Human|mount://…", "Animal|…", "Bird|…", in the order they were found.</summary>
	public List<string> Bodies { get; set; } = new List<string>();
	/// <summary>Paths read and found not to be a body (never read again while the signature holds).</summary>
	public List<string> Rejected { get; set; } = new List<string>();
	/// <summary>Whether every candidate was read (a scan stopped early goes on from where it was).</summary>
	public bool Complete { get; set; }

	/// <summary>Models listed, owned by an earlier game (<see cref="PicassoModelsMountOwners"/>), skipped by their path, read (bones), and found as each kind.</summary>
	public int Seen { get; set; }
	public int Inherited { get; set; }
	public int Skipped { get; set; }
	public int Classified { get; set; }
	public int Humans { get; set; }
	public int Animals { get; set; }
	public int Birds { get; set; }
	/// <summary>Seconds spent listing and reading, and the longest one read took (milliseconds: the worst frame it cost).</summary>
	public float ListSeconds { get; set; }
	public float ReadSeconds { get; set; }
	public float WorstReadMs { get; set; }
	/// <summary>
	/// Frames while it read: how many, the 99th-percentile and the worst frame time (milliseconds), and how many frames a
	/// waiting read was held back because you were using the menu.
	/// </summary>
	public int Frames { get; set; }
	public float FrameP99Ms { get; set; }
	public float FrameWorstMs { get; set; }
	public int HeldFrames { get; set; }

	/// <summary>Empties it for a new scan of a game with <paramref name="signature"/> models.</summary>
	public void Restart( int signature, int owners, int rules )
	{
		Signature = signature;
		Owners = owners;
		Rules = rules;
		Engine = "";
		Bodies.Clear();
		Rejected.Clear();
		Complete = false;
		Seen = 0;
		Inherited = 0;
		Skipped = 0;
		Classified = 0;
		Humans = 0;
		Animals = 0;
		Birds = 0;
		ListSeconds = 0f;
		ReadSeconds = 0f;
		WorstReadMs = 0f;
		Frames = 0;
		FrameP99Ms = 0f;
		FrameWorstMs = 0f;
		HeldFrames = 0;
	}

	/// <summary>Keeps a read model: a body of <paramref name="kind"/> ("Human", "Animal", "Bird"), or rejected for any other.</summary>
	public void Keep( string path, string kind )
	{
		Classified++;
		if ( kind == "Human" || kind == "Animal" || kind == "Bird" )
		{
			Bodies.Add( kind + "|" + path );
			if ( kind == "Human" ) Humans++;
			else if ( kind == "Animal" ) Animals++;
			else Birds++;
		}
		else Rejected.Add( path );
	}

	/// <summary>The path of a <see cref="Bodies"/> line.</summary>
	public static string PathOf( string body )
	{
		var b = body ?? "";
		var bar = b.IndexOf( '|' );
		return bar >= 0 ? b.Substring( bar + 1 ) : b;
	}

	/// <summary>The kind of a <see cref="Bodies"/> line.</summary>
	public static string KindOf( string body )
	{
		var b = body ?? "";
		var bar = b.IndexOf( '|' );
		return bar >= 0 ? b.Substring( 0, bar ) : "";
	}

	/// <summary>One line for the report: models seen, owned by earlier games, skipped by path, read, found by kind, and the time.</summary>
	public string Summary()
	{
		return Game + " (" + Engine + "): seen " + Seen + " of " + Signature + ", other games' " + Inherited + ", skipped by path " + Skipped + ", read " + Classified
			+ ", humans " + Humans + ", animals " + Animals + ", birds " + Birds + ", listing " + ListSeconds.ToString( "0.0" ) + " s, reading "
			+ ReadSeconds.ToString( "0.0" ) + " s, worst read " + WorstReadMs.ToString( "0" ) + " ms, frames " + Frames + " p99 "
			+ FrameP99Ms.ToString( "0" ) + " ms worst " + FrameWorstMs.ToString( "0" ) + " ms, held " + HeldFrames + (Complete ? "" : ", not finished");
	}
}
