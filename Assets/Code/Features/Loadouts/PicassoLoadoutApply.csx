/// <summary>
/// One loadout going on, a step a frame: its sections in the parts' order; while a part is <see cref="PicassoLoadoutPart.Busy"/>
/// (the player model loading and switching) the rest waits, at most <see cref="MostWaitSeconds"/>. A section made for
/// the body's model (look, paint) goes on only when the body is that character; a section the server turns off for you
/// or that this version doesn't know is skipped. What was skipped is collected in <see cref="Notes"/>.
/// </summary>
public sealed class PicassoLoadoutApply
{
	/// <summary>The longest a busy section holds the rest back.</summary>
	public const float MostWaitSeconds = 20f;

	Scene _scene;
	List<PicassoLoadoutPart> _parts;
	int _next;
	float _waitSince = -1f;
	PicassoLoadoutPart _waitingOn;

	/// <summary>What goes on.</summary>
	public PicassoLoadout Loadout { get; private set; }

	/// <summary>Whether it is an Undo (no Undo of its own then).</summary>
	public bool IsUndo { get; private set; }

	/// <summary>What everything included was before (for Undo); null for an Undo.</summary>
	public PicassoLoadout Before { get; private set; }

	/// <summary>What was skipped and why, one sentence each.</summary>
	public List<string> Notes { get; private set; } = new List<string>();

	/// <summary>The sections that went on.</summary>
	public int Applied { get; private set; }

	public bool Done { get; private set; }

	/// <param name="parts">Every registered part, in order.</param>
	/// <param name="before">A snapshot of what is worn now, for Undo; null for an Undo.</param>
	public PicassoLoadoutApply( Scene scene, PicassoLoadout loadout, List<PicassoLoadoutPart> parts, PicassoLoadout before, bool isUndo )
	{
		_scene = scene;
		Loadout = loadout;
		_parts = parts;
		Before = before;
		IsUndo = isUndo;

		// Sections nobody here knows (a newer version's, a feature this game doesn't have) are kept, and named
		foreach ( var key in loadout.SectionKeys() )
		{
			var known = false;
			foreach ( var part in parts )
				if ( part.Key() == key ) known = true;
			if ( !known ) Notes.Add( $"\"{key}\" isn't in this version of Picasso: left out." );
		}
	}

	/// <summary>Puts the next sections on (as many as don't have to wait); true once all have.</summary>
	public bool Step()
	{
		if ( Done ) return true;

		if ( _waitingOn is not null )
		{
			var busy = false;
			try
			{
				busy = _waitingOn.Busy( _scene );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso loadouts: {_waitingOn.Key()} failed while loading: {e.Message}" );
			}
			if ( busy && RealTime.Now - _waitSince < MostWaitSeconds ) return false;
			if ( busy ) Notes.Add( $"{_waitingOn.Title()} took too long to load: the rest went on without waiting." );
			_waitingOn = null;
		}

		while ( _next < _parts.Count )
		{
			var part = _parts[_next];
			_next++;
			var key = part.Key();
			if ( !Loadout.Has( key ) ) continue;

			var why = Refusal( part );
			if ( why != "" )
			{
				Notes.Add( $"{part.Title()} left out: {why}" );
				continue;
			}

			var note = "";
			try
			{
				note = part.Apply( _scene, Loadout.Section( key ) ) ?? "";
			}
			catch ( Exception e )
			{
				note = $"{part.Title()} couldn't go on: {e.Message}";
			}
			Applied++;
			if ( note != "" ) Notes.Add( note );

			var busy = false;
			try
			{
				busy = part.Busy( _scene );
			}
			catch ( Exception )
			{
				busy = false;
			}
			if ( busy )
			{
				_waitingOn = part;
				_waitSince = RealTime.Now;
				return false;
			}
		}

		Done = true;
		return true;
	}

	// Why a section can't go on here: the server turns it off for you, or it was made on another character
	string Refusal( PicassoLoadoutPart part )
	{
		var capability = part.Capability();
		var rules = _scene.GetSystem<PicassoServerRulesSystem>();
		if ( capability != "" && rules is not null )
		{
			var why = rules.Refusal( capability, Connection.Local ) ?? "";
			if ( why != "" ) return why;
		}

		if ( part.ForCharacter() )
		{
			var watch = _scene.GetSystem<PicassoCharacterWatch>();
			var current = watch is null || watch.Body is null ? "" : watch.Character;
			var madeFor = Loadout.Character ?? "";
			if ( !PicassoCharacterBinding.Fits( madeFor, current ) ) return $"made on {PicassoCharacterName.Of( madeFor )}, and you are {PicassoCharacterName.Of( current )}.";
		}
		return "";
	}
}
