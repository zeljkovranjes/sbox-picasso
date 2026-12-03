/// <summary>
/// The props a skin can put in a part's place (<c>Part( "Magazine" ).Prop = "Soda can";</c>): the stock models the
/// effects' layers take (<see cref="PicassoFxModels"/>), so one known list guards every model path a skin, a share or
/// another player's payload can make anyone load. Names are matched in any case, spaces ignored; a skin keeps the
/// listed name, written with a capital (<see cref="Title"/>). Engine-free.
/// </summary>
public sealed class PicassoItemProps
{
	/// <summary>The listed name <paramref name="name"/> stands for (any case, or a listed path), written with a capital; "" when it isn't one.</summary>
	public static string Find( string name )
	{
		var id = PicassoFxModels.Find( name );
		return id < 0 ? "" : Title( PicassoFxModels.NameOf( id ) );
	}

	/// <summary>The model path of the prop called <paramref name="name"/>; "" when it isn't listed (nothing is loaded then).</summary>
	public static string PathOf( string name ) => PicassoFxModels.PathOf( PicassoFxModels.Find( name ) );

	/// <summary>Every prop's name, written with a capital, in the list's order.</summary>
	public static List<string> Names()
	{
		var names = new List<string>();
		foreach ( var name in PicassoFxModels.Names() ) names.Add( Title( name ) );
		return names;
	}

	/// <summary>A name with its first letter a capital ("soda can" is "Soda can").</summary>
	public static string Title( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return "";
		return char.ToUpperInvariant( name[0] ) + name.Substring( 1 );
	}
}
