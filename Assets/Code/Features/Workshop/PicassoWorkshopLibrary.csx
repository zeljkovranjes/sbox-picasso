/// <summary>
/// The host's library, in its local data (<c>picasso/workshop.json</c>): the shares (items included, newest first, at
/// most the server's setting, 2,000 by default) and the vote and report tables (<see cref="Tally"/>). Saved at once on a
/// publish or delete, a few seconds later after votes. A file from before format 2 loads as it is, is copied aside
/// once (<c>picasso/workshop-format0.json</c>), and its shares get their fingerprints and search metadata a few a frame;
/// <see cref="Ready"/> is false until then. The host loads it over its first frames (<see cref="Tick"/>): the file read in
/// one, parsed in the next, put in order in a third, so no frame does it all; anything asking sooner gets the rest at once.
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
	// Loading over frames: 0 not begun, 1 the file's text read, 2 parsed (its text kept only to copy an old file aside)
	int _loadStep;
	string _loadText;
	PicassoShareList _loadSaved;

	/// <summary>Who voted and reported, by share.</summary>
	public PicassoShareTally Tally { get; private set; } = new PicassoShareTally();

	/// <summary>Every share, newest first (what is left of the load done at once when asked before it finished).</summary>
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

	/// <summary>Each frame on the host: the next step of the load, then converting an old library's shares and saving what is due.</summary>
	public void Tick( double now )
	{
		if ( _shares is null )
		{
			LoadStep();
			return;
		}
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

	// The whole load (what is left of it), at once
	void Load()
	{
		while ( _shares is null ) LoadStep();
	}

	// One step of the load: read the file, parse it, put its shares in order with their votes and reports
	void LoadStep()
	{
		try
		{
			if ( _loadStep == 0 )
			{
				_loadStep = 1;
				if ( !FileSystem.Data.FileExists( LibraryPath ) ) EndLoad();
				else _loadText = FileSystem.Data.ReadAllText( LibraryPath );
				return;
			}
			if ( _loadStep == 1 )
			{
				_loadStep = 2;
				_loadSaved = Json.Deserialize<PicassoShareList>( _loadText );
				// Only an old file's text is needed again (copied aside once): the rest is let go now
				if ( _loadSaved is null || _loadSaved.Shares is null || _loadSaved.Format >= _rules.Format ) _loadText = null;
				if ( _loadSaved is null || _loadSaved.Shares is null ) EndLoad();
				return;
			}
			Ordered();
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read the workshop's library ({LibraryPath}): {e.Message}" );
			if ( _shares is null ) EndLoad();
		}
		finally
		{
			// A failed step ends the load with what it has
			if ( _shares is not null )
			{
				_loadText = null;
				_loadSaved = null;
			}
		}
	}

	// The parsed file's shares, newest first, with their votes and reports
	void Ordered()
	{
		var saved = _loadSaved;
		var text = _loadText;
		EndLoad();
		foreach ( var share in saved.Shares )
		{
			if ( share is null || string.IsNullOrEmpty( share.Id ) || share.Item is null ) continue;
			if ( share.Fingerprint is null ) share.Fingerprint = "";
			if ( share.Target is null ) share.Target = "";
			if ( _rules.Refusal( share ) != "" ) continue;
			_rules.Insert( _shares, share );
			if ( share.Fingerprint == "" ) _unconverted++;
		}
		Tally.Load( saved.Votes, saved.Reports, saved.Uses, _shares );
		var now = System.DateTime.UtcNow.Ticks;
		foreach ( var share in _shares ) Tally.Count( share, now );

		if ( saved.Format < _rules.Format && !FileSystem.Data.FileExists( OldLibraryPath ) ) FileSystem.Data.WriteAllText( OldLibraryPath, text );
	}

	// The load is over: an empty library to fill (or to keep, when there was nothing to read)
	void EndLoad()
	{
		_shares = new List<PicassoShare>();
		_unconverted = 0;
		_loadStep = 3;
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
		saved.Uses = Tally.AllUses();
		FileSystem.Data.CreateDirectory( LibraryFolder );
		FileSystem.Data.WriteAllText( LibraryPath, Json.Serialize( saved ) );
	}
}
