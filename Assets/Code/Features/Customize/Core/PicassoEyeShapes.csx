/// <summary>
/// The names of the shapes an eye layer draws (<see cref="PicassoEyeLayer.Shape"/>) and of the pupil's shapes, as the
/// appearance code writes them, with their numbers in Picasso's eye shader. Engine-free.
/// </summary>
public static class PicassoEyeShapes
{
	/// <summary>How many layer shapes there are.</summary>
	public const int Count = 39;

	/// <summary>How many pupil shapes there are.</summary>
	public const int PupilCount = 7;

	/// <summary>Layer shape <paramref name="index"/>'s name ("" past the list).</summary>
	public static string NameOf( int index )
	{
		switch ( index )
		{
			case 0: return "circle";
			case 1: return "dot";
			case 2: return "ring";
			case 3: return "arc";
			case 4: return "petal";
			case 5: return "blade";
			case 6: return "triangle";
			case 7: return "star";
			case 8: return "spiral";
			case 9: return "tomoe";
			case 10: return "bar";
			case 11: return "cross";
			case 12: return "square";
			case 13: return "diamond";
			case 14: return "polygon";
			case 15: return "hexagon";
			case 16: return "heart";
			case 17: return "crescent";
			case 18: return "teardrop";
			case 19: return "flower";
			case 20: return "gear";
			case 21: return "hook";
			case 22: return "ripple";
			case 23: return "rays";
			case 24: return "chevron";
			case 25: return "zigzag";
			case 26: return "plus";
			case 27: return "x";
			case 28: return "bolt";
			case 29: return "almond";
			case 30: return "shuriken";
			case 31: return "roundstar";
			case 32: return "keyhole";
			case 33: return "line";
			case 34: return "ellipse";
			case 35: return "dotring";
			case 36: return "hatch";
			case 37: return "chord";
			case 38: return "path";
		}
		return "";
	}

	/// <summary>The layer shape called <paramref name="name"/> (any case), or -1.</summary>
	public static int IndexOf( string name )
	{
		var wanted = (name ?? "").Trim().ToLowerInvariant();
		for ( int i = 0; i < Count; i++ )
			if ( NameOf( i ) == wanted ) return i;
		return -1;
	}

	/// <summary>Every layer shape's name, comma separated (for a mistake's message and the docs).</summary>
	public static string All()
	{
		var text = "";
		for ( int i = 0; i < Count; i++ ) text += (i == 0 ? "" : ", ") + NameOf( i );
		return text;
	}

	/// <summary>Pupil shape <paramref name="index"/>'s name ("" past the list).</summary>
	public static string PupilNameOf( int index )
	{
		switch ( index )
		{
			case 0: return "round";
			case 1: return "slit";
			case 2: return "bar";
			case 3: return "cross";
			case 4: return "star";
			case 5: return "ring";
			case 6: return "none";
		}
		return "";
	}

	/// <summary>The pupil shape called <paramref name="name"/> (any case), or -1.</summary>
	public static int PupilIndexOf( string name )
	{
		var wanted = (name ?? "").Trim().ToLowerInvariant();
		for ( int i = 0; i < PupilCount; i++ )
			if ( PupilNameOf( i ) == wanted ) return i;
		return -1;
	}

	/// <summary>Every pupil shape's name, comma separated.</summary>
	public static string PupilAll()
	{
		var text = "";
		for ( int i = 0; i < PupilCount; i++ ) text += (i == 0 ? "" : ", ") + PupilNameOf( i );
		return text;
	}
}
