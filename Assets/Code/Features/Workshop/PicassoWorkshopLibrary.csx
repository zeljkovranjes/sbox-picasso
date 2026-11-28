/// <summary>
/// The host's library, in its local data (<c>picasso/workshop.json</c>): the shares (items included, newest first, at
/// most the server's setting, 2,000 by default) and the vote and report tables (<see cref="Tally"/>). Saved at once on a
/// publish or delete, a few seconds later after votes. A file from before format 2 loads as it is, is copied aside
/// once (<c>picasso/workshop-format0.json</c>), and its shares get their fingerprints and search metadata a few a frame;
/// <see cref="Ready"/> is false until then.
/// </summary>
public sealed class PicassoWorkshopLibrary
{
	const string LibraryPath = "picasso/workshop.json";
	const string LibraryFolder = "picasso";
	const string OldLibraryPath = "picasso/workshop-format0.json";
	// Characters of an old library fingerprinted a frame (some 60 script instructions each: 64 KB is ~4M of the 10M budget)
	const int ConvertedPerFrame = 64 * 1024;
	// Changes are saved this many seconds after the first unsaved one
	const double SaveAfterSeconds = 5.0;

	PicassoShareRules _rules = new PicassoShareRules();
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	List<PicassoShare> _shares;
	int _unconverted;
	bool _unsaved;
	double _unsavedSince;

	/// <summary>Who voted and reported, by share.</summary>
	public PicassoShareTally Tally { get; private set; } = new PicassoShareTally();

	/// <summary>Every share, newest first (loaded on first use).</summary>
	public List<PicassoShare> Shares
	{
		get
		{
			if ( _shares is null ) Load();
			return _shares;
		}
	}

	/// <summary>Whether every share has its fingerprint (an old library is being converted until then).</summary>
	public bool Ready => _shares is not null && _unconverted == 0;

	/// <summary>Whether the library has been loaded.</summary>
	public bool Loaded => _shares is not null;

	/// <summary>Share <paramref name="id"/>, or null.</summary>
	public PicassoShare Find( string id )
	{
		foreach ( var share in Shares )
			if ( share.Id == id ) return share;
		return null;
	}

	/// <summary>Adds <paramref name="share"/> (newest first), drops the oldest past <paramref name="most"/>, saves.</summary>
	public void Add( PicassoShare share, int most )
	{
		_rules.Insert( Shares, share );
		while ( Shares.Count > Math.Max( 1, most ) )
		{
			Tally.Forget( Shares[Shares.Count - 1].Id );
			Shares.RemoveAt( Shares.Count - 1 );
		}
		Save();
	}

	/// <summary>Deletes share <paramref name="id"/> for good, its votes and reports too, and saves.</summary>
	public void Remove( string id )
	{
		// By index: List.Remove would compare script objects, which Breen can't
		for ( int i = Shares.Count - 1; i >= 0; i-- )
			if ( Shares[i].Id == id ) Shares.RemoveAt( i );
		Tally.Forget( id );
		Save();
	}

	/// <summary>Saves within a few seconds (votes, held time).</summary>
	public void SaveSoon( double now )
	{
		if ( !_unsaved ) _unsavedSince = now;
		_unsaved = true;
	}

	/// <summary>Each frame on the host: converts an old library's shares, saves what is due.</summary>
	public void Tick( double now )
	{
		if ( _shares is null ) return;
		if ( _unconverted > 0 ) ConvertSome();
		if ( _unsaved && now - _unsavedSince >= SaveAfterSeconds ) Save();
	}

	// Fingerprints and describes an old library's shares, about ConvertedPerFrame characters a frame
	void ConvertSome()
	{
		var left = ConvertedPerFrame;
		for ( int i = 0; i < _shares.Count && left > 0; i++ )
		{
			var share = _shares[i];
			if ( share.Fingerprint != "" ) continue;

			var printable = _contents.Printable( share ) ?? share.Item;
			share.Fingerprint = PicassoFingerprint.Of( printable );
			_contents.Describe( share );
			left -= printable.Length;
			_unconverted--;
		}
		if ( _unconverted > 0 ) return;

		_unconverted = 0;
		Save();
	}

	void Load()
	{
		_shares = new List<PicassoShare>();
		_unconverted = 0;
		if ( !FileSystem.Data.FileExists( LibraryPath ) ) return;

		try
		{
			var text = FileSystem.Data.ReadAllText( LibraryPath );
			var saved = Json.Deserialize<PicassoShareList>( text );
			if ( saved is null || saved.Shares is null ) return;

			foreach ( var share in saved.Shares )
			{
				if ( share is null || string.IsNullOrEmpty( share.Id ) || share.Item is null ) continue;
				if ( share.Fingerprint is null ) share.Fingerprint = "";
				if ( share.Target is null ) share.Target = "";
				if ( _rules.Refusal( share ) != "" ) continue;
				_rules.Insert( _shares, share );
				if ( share.Fingerprint == "" ) _unconverted++;
			}
			Tally.Load( saved.Votes, saved.Reports, _shares );
			var now = System.DateTime.UtcNow.Ticks;
			foreach ( var share in _shares ) Tally.Count( share, now );

			if ( saved.Format < _rules.Format && !FileSystem.Data.FileExists( OldLibraryPath ) ) FileSystem.Data.WriteAllText( OldLibraryPath, text );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read the workshop's library ({LibraryPath}): {e.Message}" );
		}
	}

	/// <summary>Writes the library now.</summary>
	public void Save()
	{
		_unsaved = false;
		if ( _shares is null ) return;
		var saved = new PicassoShareList();
		saved.Format = _rules.Format;
		saved.Shares = _shares;
		saved.Votes = Tally.AllVotes();
		saved.Reports = Tally.AllReports();
		FileSystem.Data.CreateDirectory( LibraryFolder );
		FileSystem.Data.WriteAllText( LibraryPath, Json.Serialize( saved ) );
	}
}
