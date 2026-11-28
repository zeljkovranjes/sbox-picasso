/// <summary>
/// Your outfits, per character (player model): <see cref="Keep"/> takes everything the character looks like now (your
/// look, cosmetics, effects and paint) as a named outfit; <see cref="Wear"/> puts one back on. Each character's are
/// kept in its own folder (see <see cref="PicassoCharacterFiles"/>), so a character only ever sees its own; to change
/// another's, switch to that character.
/// </summary>
public sealed class PicassoOutfitSystem : GameObjectSystem
{
	const string FileName = "outfits.json";
	// The most outfits a character keeps
	const int MostKept = 40;

	string _loadedFor = null;
	List<PicassoOutfit> _outfits = new List<PicassoOutfit>();
	PicassoShareRules _rules = new PicassoShareRules();

	public PicassoOutfitSystem( Scene scene ) : base( scene )
	{
	}

	PicassoLookSystem Looks => Scene.GetSystem<PicassoLookSystem>();
	PicassoDresserSystem Dresser => Scene.GetSystem<PicassoDresserSystem>();
	PicassoEffectsSystem Effects => Scene.GetSystem<PicassoEffectsSystem>();
	PicassoBodyPaintSystem Paint => Scene.GetSystem<PicassoBodyPaintSystem>();

	/// <summary>The character you're on (its model's path, see <see cref="PicassoCharacterWatch"/>); "" while there is no body.</summary>
	public string Character
	{
		get
		{
			var watch = Scene.GetSystem<PicassoCharacterWatch>();
			return watch.Body is not null ? watch.Character : "";
		}
	}

	/// <summary>The outfits kept for the character you're on, newest first.</summary>
	public List<PicassoOutfit> Outfits
	{
		get
		{
			var character = Character;
			if ( character != _loadedFor ) Load( character );
			return _outfits;
		}
	}

	/// <summary>Whether another outfit can be kept for this character.</summary>
	public bool CanKeep => Outfits.Count < MostKept && Character != "";

	/// <summary>Everything the character you're on looks like now, as an outfit named <paramref name="name"/>.</summary>
	public PicassoOutfit Capture( string name )
	{
		var outfit = new PicassoOutfit();
		outfit.Name = _rules.Name( name );
		outfit.Model = Character;
		outfit.Look = Json.Deserialize<PicassoLook>( Json.Serialize( Looks.Look ) );
		outfit.Cosmetics = Json.Deserialize<PicassoCosmetics>( Json.Serialize( Dresser.Cosmetics ) ).Worn;
		outfit.Effects = Effects.Export();
		outfit.Paint = Paint.Export();
		outfit.Created = System.DateTime.UtcNow.Ticks;
		return outfit;
	}

	/// <summary>Keeps what the character looks like now as a new outfit; returns it, or null when none can be kept.</summary>
	public PicassoOutfit Keep( string name )
	{
		if ( !CanKeep ) return null;

		var outfit = Capture( name );
		Outfits.Insert( 0, outfit );
		Save();
		return outfit;
	}

	/// <summary>
	/// Keeps a copy of <paramref name="outfit"/> (one from the workshop) among this character's outfits, unless the same
	/// one (its name and time aside) is kept already. The copy is yours: nothing about it depends on the share. False
	/// when it can't be kept (no character, or no room).
	/// </summary>
	public bool KeepCopy( PicassoOutfit outfit )
	{
		if ( outfit is null ) return false;
		var wanted = Sameness( outfit );
		foreach ( var kept in Outfits )
			if ( Sameness( kept ) == wanted ) return true;
		if ( !CanKeep ) return false;

		var copy = Json.Deserialize<PicassoOutfit>( Json.Serialize( outfit ) );
		copy.Name = _rules.Name( copy.Name );
		copy.Created = System.DateTime.UtcNow.Ticks;
		Outfits.Insert( 0, copy );
		Save();
		return true;
	}

	// An outfit as JSON without its name and time, to tell whether two are the same
	static string Sameness( PicassoOutfit outfit )
	{
		var name = outfit.Name;
		var created = outfit.Created;
		outfit.Name = "";
		outfit.Created = 0;
		var json = Json.Serialize( outfit );
		outfit.Name = name;
		outfit.Created = created;
		return json;
	}

	/// <summary>
	/// Puts <paramref name="outfit"/> on the character you're on. Its cosmetics and effects go on any character; its
	/// look and paint only on the character it was made on (another model's body groups, skin and paint don't fit).
	/// </summary>
	public void Wear( PicassoOutfit outfit )
	{
		if ( outfit is null ) return;

		Dresser.WearAll( outfit.Cosmetics );
		Effects.Import( outfit.Effects );
		if ( !PicassoCharacterBinding.Same( outfit.Model, Character ) ) return;

		Looks.Wear( Json.Deserialize<PicassoLook>( Json.Serialize( outfit.Look ) ) );
		Paint.Import( outfit.Paint );
	}

	/// <summary>Renames the outfit at <paramref name="index"/>.</summary>
	public void Rename( int index, string name )
	{
		if ( index < 0 || index >= Outfits.Count ) return;
		Outfits[index].Name = _rules.Name( name );
		Save();
	}

	/// <summary>Forgets the outfit at <paramref name="index"/>.</summary>
	public void Delete( int index )
	{
		if ( index < 0 || index >= Outfits.Count ) return;
		Outfits.RemoveAt( index );
		Save();
	}

	void Save()
	{
		if ( _loadedFor is null || _loadedFor == "" ) return;
		var kept = new PicassoOutfitList();
		kept.Outfits = _outfits;
		PicassoCharacterFiles.Write( _loadedFor, FileName, Json.Serialize( kept ) );
	}

	void Load( string character )
	{
		_loadedFor = character;
		_outfits = new List<PicassoOutfit>();
		if ( character == "" ) return;

		var text = PicassoCharacterFiles.Read( character, FileName );
		if ( text is null ) return;

		try
		{
			var kept = Json.Deserialize<PicassoOutfitList>( text );
			if ( kept is not null && kept.Outfits is not null ) _outfits = kept.Outfits;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read this character's outfits: {e.Message}" );
		}
	}
}
