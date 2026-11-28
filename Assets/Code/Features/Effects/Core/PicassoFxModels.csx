/// <summary>
/// The models a layer's sprites can be drawn as (<c>layer.Model = "coin";</c> or its path): only this list, the
/// engine's and the citizen's stock props. A script names one by its short name or its full path; anything else
/// (whatever a script from the network or the workshop says) is refused and the layer stays sprites, so no unknown
/// path is ever loaded.
/// </summary>
public sealed class PicassoFxModels
{
	/// <summary>Short names, in id order.</summary>
	public static List<string> Names() => new List<string>
	{
		"coin", "cube", "sphere", "balloon", "heart balloon", "beach ball", "soda can", "coffee mug", "tankard",
		"hotdog", "ice cream", "chip packet", "newspaper", "crowbar", "wheel", "road cone", "foam hand", "box", "crate",
		"wine glass",
	};

	/// <summary>Paths, in id order (the same as <see cref="Names"/>).</summary>
	public static List<string> Paths() => new List<string>
	{
		"models/citizen_props/coin01.vmdl", "models/dev/box.vmdl", "models/dev/sphere.vmdl",
		"models/citizen_props/balloonregular01.vmdl", "models/citizen_props/balloonheart01.vmdl",
		"models/citizen_props/beachball.vmdl", "models/citizen_props/sodacan01.vmdl",
		"models/citizen_props/coffeemug01.vmdl", "models/citizen_props/beertankard01.vmdl",
		"models/citizen_props/hotdog01.vmdl", "models/citizen_props/icecreamcone01.vmdl",
		"models/citizen_props/chippacket01.vmdl", "models/citizen_props/newspaper01.vmdl",
		"models/citizen_props/crowbar01.vmdl", "models/citizen_props/wheel01.vmdl",
		"models/citizen_props/roadcone01.vmdl", "models/citizen_props/foamhand.vmdl",
		"models/citizen_props/cardboardbox01.vmdl", "models/citizen_props/crate01.vmdl",
		"models/citizen_props/wineglass01.vmdl",
	};

	/// <summary>The id of the model <paramref name="name"/> names (a short name, any case, spaces ignored; or a listed path), or -1.</summary>
	public static int Find( string name )
	{
		if ( name is null ) return -1;
		var key = Key( name );
		if ( key.Length == 0 || key.Length > 96 ) return -1;
		var names = Names();
		var paths = Paths();
		for ( int i = 0; i < names.Count; i++ )
		{
			if ( Key( names[i] ) == key || paths[i] == key || paths[i] == key + ".vmdl" ) return i;
		}
		return -1;
	}

	/// <summary>The path of model <paramref name="id"/>, or "" for none.</summary>
	public static string PathOf( int id )
	{
		var paths = Paths();
		return id >= 0 && id < paths.Count ? paths[id] : "";
	}

	public static string NameOf( int id )
	{
		var names = Names();
		return id >= 0 && id < names.Count ? names[id] : "";
	}

	static string Key( string name ) => name.Trim().Replace( "\\", "/" ).ToLowerInvariant().Replace( " ", "" ).Replace( "_c", "" );
}
