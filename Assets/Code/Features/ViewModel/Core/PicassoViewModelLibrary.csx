/// <summary>
/// What <c>picasso/viewmodel.json</c> keeps: the look you wear (as view model code; "" is the game's own), your named
/// skins, and the one you last used ("" for none, or the original). Names are unique, tidy and at most
/// <see cref="MostName"/> characters.
/// </summary>
public sealed class PicassoViewModelLibrary
{
	public const int MostSkins = 64;
	public const int MostName = 40;

	/// <summary>What you wear, as view model code.</summary>
	public string Current { get; set; } = "";
	public List<PicassoViewModelSkin> Skins { get; set; } = new List<PicassoViewModelSkin>();
	/// <summary>The skin last used by name ("" none).</summary>
	public string Using { get; set; } = "";

	/// <summary>The index of the skin called <paramref name="name"/>, or -1.</summary>
	public int IndexOf( string name )
	{
		for ( int i = 0; i < Skins.Count; i++ )
			if ( Skins[i].Name == name ) return i;
		return -1;
	}

	/// <summary>Keeps <paramref name="code"/> as a new skin called <paramref name="name"/> (made unique); its index, or -1 when full.</summary>
	public int Add( string name, string code )
	{
		if ( Skins.Count >= MostSkins ) return -1;
		var skin = new PicassoViewModelSkin();
		skin.Name = Unique( Tidy( name ), -1 );
		skin.Code = code ?? "";
		Skins.Add( skin );
		return Skins.Count - 1;
	}

	/// <summary>Renames skin <paramref name="index"/> (made unique); its name as kept.</summary>
	public string Rename( int index, string name )
	{
		if ( index < 0 || index >= Skins.Count ) return "";
		var old = Skins[index].Name;
		var made = Unique( Tidy( name ), index );
		Skins[index].Name = made;
		if ( Using == old ) Using = made;
		return made;
	}

	/// <summary>Takes skin <paramref name="index"/> out; it, or null.</summary>
	public PicassoViewModelSkin Remove( int index )
	{
		if ( index < 0 || index >= Skins.Count ) return null;
		var skin = Skins[index];
		Skins.RemoveAt( index );
		if ( Using == skin.Name ) Using = "";
		return skin;
	}

	/// <summary>Puts <paramref name="skin"/> back at <paramref name="index"/> (Undo).</summary>
	public void Restore( PicassoViewModelSkin skin, int index )
	{
		if ( skin is null || Skins.Count >= MostSkins ) return;
		skin.Name = Unique( Tidy( skin.Name ), -1 );
		Skins.Insert( Math.Clamp( index, 0, Skins.Count ), skin );
	}

	/// <summary>Drops what a hand-edited file can hold wrong: nulls, empty or repeated names, too many skins.</summary>
	public void Tidy()
	{
		Current = Current ?? "";
		Using = Using ?? "";
		if ( Skins is null ) Skins = new List<PicassoViewModelSkin>();
		var kept = new List<PicassoViewModelSkin>();
		foreach ( var skin in Skins )
		{
			if ( skin is null || kept.Count >= MostSkins ) continue;
			skin.Code = skin.Code ?? "";
			var name = Tidy( skin.Name );
			var taken = false;
			foreach ( var other in kept ) taken |= other.Name == name;
			if ( taken ) continue;
			skin.Name = name;
			kept.Add( skin );
		}
		Skins = kept;
	}

	/// <summary>A name trimmed, one line, at most <see cref="MostName"/> characters; "View model" when empty.</summary>
	public static string Tidy( string name )
	{
		var text = (name ?? "").Replace( '\n', ' ' ).Replace( '\r', ' ' ).Replace( '\t', ' ' ).Trim();
		if ( text.Length > MostName ) text = text.Substring( 0, MostName ).TrimEnd();
		return text == "" ? "View model" : text;
	}

	// name, or "name 2", "name 3" … when another skin (not skip) has it
	string Unique( string name, int skip )
	{
		var made = name;
		var count = 2;
		while ( Taken( made, skip ) )
		{
			var suffix = " " + count++;
			var stem = name.Length + suffix.Length > MostName ? name.Substring( 0, MostName - suffix.Length ).TrimEnd() : name;
			made = stem + suffix;
		}
		return made;
	}

	bool Taken( string name, int skip )
	{
		for ( int i = 0; i < Skins.Count; i++ )
			if ( i != skip && Skins[i].Name == name ) return true;
		return false;
	}
}
