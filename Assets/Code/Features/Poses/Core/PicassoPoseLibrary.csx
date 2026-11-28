/// <summary>
/// Your saved poses for one character (<c>picasso/characters/&lt;md5&gt;/poses.json</c>), newest last, each with its
/// content's fingerprint so one pose is never kept twice whatever its name. Names are unique (case aside): a clash gets
/// " 2", " 3" …. At most <see cref="MostPoses"/>. Engine-free.
/// </summary>
public sealed class PicassoPoseLibrary
{
	public const int MostPoses = 200;

	public List<PicassoPoseFile> Poses { get; set; } = new List<PicassoPoseFile>();
	/// <summary>Each pose's fingerprint, in the same order.</summary>
	public List<string> Prints { get; set; } = new List<string>();

	public void Tidy()
	{
		if ( Poses is null ) Poses = new List<PicassoPoseFile>();
		if ( Prints is null ) Prints = new List<string>();
		for ( int i = Poses.Count - 1; i >= 0; i-- )
			if ( Poses[i] is null || PicassoPoseLimits.Refusal( Poses[i], false ) != "" ) Poses.RemoveAt( i );
		while ( Prints.Count < Poses.Count ) Prints.Add( "" );
		while ( Prints.Count > Poses.Count ) Prints.RemoveAt( Prints.Count - 1 );
	}

	public int IndexOf( string name )
	{
		var key = (name ?? "").Trim().ToLowerInvariant();
		for ( int i = 0; i < Poses.Count; i++ )
			if ( Poses[i].Name.ToLowerInvariant() == key ) return i;
		return -1;
	}

	public int IndexOfPrint( string print )
	{
		if ( string.IsNullOrEmpty( print ) ) return -1;
		return Prints.IndexOf( print );
	}

	/// <summary>A name like <paramref name="wanted"/> that no other pose has ("Pose" when empty).</summary>
	public string FreeName( string wanted, int except )
	{
		var name = (wanted ?? "").Trim();
		if ( name == "" ) name = "Pose";
		if ( name.Length > PicassoPoseLimits.MostName ) name = name.Substring( 0, PicassoPoseLimits.MostName ).Trim();
		var tried = name;
		for ( int n = 2; n < 1000; n++ )
		{
			var at = IndexOf( tried );
			if ( at < 0 || at == except ) return tried;
			var suffix = " " + n;
			var stem = name.Length + suffix.Length > PicassoPoseLimits.MostName ? name.Substring( 0, PicassoPoseLimits.MostName - suffix.Length ).Trim() : name;
			tried = stem + suffix;
		}
		return tried;
	}

	/// <summary>
	/// Keeps <paramref name="pose"/> (fingerprint <paramref name="print"/>): the index of the same content kept already,
	/// else of the new one (its name made free); -1 when the library is full.
	/// </summary>
	public int Add( PicassoPoseFile pose, string print )
	{
		var same = IndexOfPrint( print );
		if ( same >= 0 ) return same;
		if ( Poses.Count >= MostPoses ) return -1;
		pose.Name = FreeName( pose.Name, -1 );
		Poses.Add( pose );
		Prints.Add( print ?? "" );
		return Poses.Count - 1;
	}

	/// <summary>Puts <paramref name="pose"/> in place of pose <paramref name="index"/> (an edit), keeping its name free.</summary>
	public void Replace( int index, PicassoPoseFile pose, string print )
	{
		if ( index < 0 || index >= Poses.Count ) return;
		pose.Name = FreeName( pose.Name, index );
		Poses[index] = pose;
		Prints[index] = print ?? "";
	}

	public void RemoveAt( int index )
	{
		if ( index < 0 || index >= Poses.Count ) return;
		Poses.RemoveAt( index );
		Prints.RemoveAt( index );
	}

	public void Insert( int index, PicassoPoseFile pose, string print )
	{
		index = Math.Clamp( index, 0, Poses.Count );
		Poses.Insert( index, pose );
		Prints.Insert( index, print ?? "" );
	}
}
