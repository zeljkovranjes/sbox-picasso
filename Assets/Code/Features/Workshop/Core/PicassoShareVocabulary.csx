/// <summary>
/// The values the workshop's search can suggest for each filter, gathered from the listing a player holds (authors'
/// names, characters, weapons, cosmetics, effects and finishes in it) beside the fixed ones (kinds, body parts, "this",
/// "held", "worn", time spans). Rebuilt when the listing changes, not as you type. Engine-free.
/// </summary>
public sealed class PicassoShareVocabulary
{
	PicassoShareRules _rules = new PicassoShareRules();
	List<string> _authors = new List<string>();
	List<string> _characters = new List<string>();
	List<string> _weapons = new List<string>();
	List<string> _cosmetics = new List<string>();
	List<string> _effects = new List<string>();
	List<string> _finishes = new List<string>();
	List<string> _kinds = new List<string>();
	List<string> _parts = new List<string>();
	List<string> _code = new List<string>();
	List<string> _votes = new List<string>();
	List<string> _within = new List<string>();
	List<string> _none = new List<string>();

	public PicassoShareVocabulary()
	{
		_kinds.AddRange( new string[] { "outfit", "effect", "weapon-skin", "cosmetic-skin", "weapon-effect", "finish", "sticker", "pose", "animation" } );
		_parts.AddRange( new string[] { "head", "face", "torso", "arms", "hands", "legs", "feet" } );
		_code.AddRange( new string[] { "yes", "no" } );
		_votes.AddRange( new string[] { "1", "5", "10", "25" } );
		_within.AddRange( new string[] { "day", "week", "month", "all" } );
	}

	/// <summary>Gathers the values out of <paramref name="listed"/> (the shares you can see, yours included).</summary>
	public void Build( List<PicassoShare> listed )
	{
		Reset( _authors, "" );
		Reset( _characters, "this" );
		Reset( _weapons, "held" );
		Reset( _cosmetics, "worn" );
		Reset( _effects, "" );
		Reset( _finishes, "" );
		foreach ( var share in listed )
		{
			Add( _authors, share.AuthorName );
			Add( _characters, _rules.NameOfPath( share.Model ) );
			if ( share.Kind == PicassoShareRules.SkinKind || share.Kind == PicassoShareRules.WeaponEffectKind ) Add( _weapons, _rules.NameOfPath( share.Target ) );
			if ( share.Kind == PicassoShareRules.CosmeticSkinKind ) Add( _cosmetics, _rules.NameOfPath( share.Target ) );
			AddEach( _cosmetics, share.Items, true );
			AddEach( _effects, share.Effects, false );
			AddEach( _finishes, share.Finishes, false );
		}
	}

	/// <summary>The values <paramref name="key"/> can take; none for an unknown key.</summary>
	public List<string> ValuesOf( string key )
	{
		if ( key == "author" ) return _authors;
		if ( key == "kind" ) return _kinds;
		if ( key == "character" ) return _characters;
		if ( key == "weapon" ) return _weapons;
		if ( key == "cosmetic" ) return _cosmetics;
		if ( key == "effect" ) return _effects;
		if ( key == "part" ) return _parts;
		if ( key == "finish" ) return _finishes;
		if ( key == "code" ) return _code;
		if ( key == "votes" ) return _votes;
		if ( key == "within" ) return _within;
		return _none;
	}

	static void Reset( List<string> values, string first )
	{
		values.Clear();
		if ( first != "" ) values.Add( first );
	}

	static void Add( List<string> values, string value )
	{
		if ( !string.IsNullOrEmpty( value ) && !values.Contains( value ) ) values.Add( value );
	}

	// Each '|'-separated name in <paramref name="names"/>; paths by their file's name
	void AddEach( List<string> values, string names, bool paths )
	{
		if ( string.IsNullOrEmpty( names ) ) return;
		foreach ( var name in names.Split( '|' ) ) Add( values, paths ? _rules.NameOfPath( name ) : name );
	}
}
