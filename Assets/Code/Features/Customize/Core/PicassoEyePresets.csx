/// <summary>
/// The built-in eye designs, each a name (in game terms, at most 48 characters, unique in any case), a group for the
/// Eyes panel's grid, and its appearance code: <c>Look.Eye…</c> lines only (see /tmp/Customize-r12b/EYE-API.md and the
/// code window's reference). Applied through the appearance reader (<see cref="PicassoEyeDesigns.Read"/>), so "Edit as
/// code" shows exactly these lines. Shapes are our own, drawn by Picasso's eye shader. Engine-free.
/// </summary>
public static class PicassoEyePresets
{
	/// <summary>How many designs there are.</summary>
	public static int Count() => 6;

	/// <summary>Design <paramref name="index"/>'s name ("" past the list).</summary>
	public static string NameOf( int index )
	{
		switch ( index )
		{
			case 0: return "Natural brown";
			case 1: return "Sharingan (3 tomoe)";
			case 2: return "Mangekyō (pinwheel)";
			case 3: return "Rinnegan";
			case 4: return "Byakugan";
			case 5: return "Sage Mode";
		}
		return "";
	}

	/// <summary>Design <paramref name="index"/>'s group in the grid: "Natural", "Sharingan", "Mangekyō", "Rinnegan", "Other".</summary>
	public static string GroupOf( int index )
	{
		switch ( index )
		{
			case 0: return "Natural";
			case 1: return "Sharingan";
			case 2: return "Mangekyō";
			case 3: return "Rinnegan";
			case 4: return "Other";
			case 5: return "Other";
		}
		return "";
	}

	/// <summary>Design <paramref name="index"/>'s appearance code ("" past the list).</summary>
	public static string CodeOf( int index )
	{
		switch ( index )
		{
			case 0:
				return """
					Look.EyeIris( "#6b4423", "#3d2513", 0.15, 1, 1 );
					""";
			case 1:
				return """
					Look.EyeIris( "#e0141c", "#9a0a10", 0.15, 1, 0.15 );
					Look.EyeLimbal( "#1a0000", 0.07, 0.3 );
					Look.EyePupil( "round", 0.9, "#050000" );
					Look.EyeLayer( "ring", 1, 0, 0.6, "#0a0000", 0.03 );
					Look.EyeLayer( "tomoe", 3, 0.6, 0.13, "#0a0000", 0, 0, 0.5, 0.7, 90 );
					Look.EyeShine( 0.15, 1, 45 );
					""";
			case 2:
				return """
					Look.EyeIris( "#e3121a", "#8e0a0e", 0.2, 1, 0.1 );
					Look.EyeLimbal( "#120000", 0.06, 0.3 );
					Look.EyePupil( "round", 0.8, "#000000" );
					Look.EyeLayer( "blade", 3, 0.22, 0.7, "#050000", 0, 0, 0.7, 0, 90 );
					Look.EyeLayer( "ring", 1, 0, 0.3, "#050000", 0.05 );
					Look.EyeShine( 0.12, 1, 45 );
					""";
			case 3:
				return """
					Look.EyeIris( "#c9b6e8", "#9c83cf", 0, 1, 0 );
					Look.EyeLimbal( "#5c4785", 0.04, 0.2 );
					Look.EyePupil( "round", 0.45, "#3b2a5c" );
					Look.EyeLayer( "ring", 1, 0, 0.85, "#3b2a5c", 0.025, 0, 0, 4 );
					Look.EyeShine( 0.12, 0.8, 45 );
					""";
			case 4:
				return """
					Look.EyeIris( "#eceaf2", "#d6d2e3", 0, 1, 0.3 );
					Look.EyeLimbal( "#b8b2cc", 0.05, 0.8 );
					Look.EyePupil( "none" );
					Look.EyeVeins( "#9a8fb5", 0.8 );
					Look.EyeShine( 0.1, 0.6, 45 );
					""";
			case 5:
				return """
					Look.EyeIris( "#f2d23c", "#d9a21b", 0.3, 1, 0 );
					Look.EyeLimbal( "#5a3a05", 0.06, 0.3 );
					Look.EyePupil( "bar", 1.1, "#1a1205" );
					Look.EyeShine( 0.12, 1, 45 );
					""";
		}
		return "";
	}

	/// <summary>The design called <paramref name="name"/> (any case, spaces at the ends ignored), or -1.</summary>
	public static int IndexOf( string name )
	{
		var wanted = (name ?? "").Trim();
		if ( wanted == "" || wanted.Length > 48 ) return -1;
		for ( int i = 0; i < Count(); i++ )
			if ( string.Equals( NameOf( i ), wanted, StringComparison.OrdinalIgnoreCase ) ) return i;
		return -1;
	}

	/// <summary>Whether <paramref name="name"/> names a built-in design.</summary>
	public static bool Has( string name ) => IndexOf( name ) >= 0;

	/// <summary>Every design's name, in order.</summary>
	public static List<string> Names()
	{
		var names = new List<string>();
		for ( int i = 0; i < Count(); i++ ) names.Add( NameOf( i ) );
		return names;
	}
}
