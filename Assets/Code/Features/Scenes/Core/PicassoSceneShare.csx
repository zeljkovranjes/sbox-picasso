/// <summary>
/// One scene in the world: who owns it, what it is called, and who else may add to it and change it: everyone
/// (<see cref="Open"/>), the invited <see cref="Members"/> (Steam ids, with <see cref="Names"/>), or nobody else
/// (<see cref="Closed"/>, which wins). The host may always. Objects carry the scene's <see cref="Id"/>; they count
/// against the owner's caps.
/// </summary>
public sealed class PicassoSceneShare
{
	public const int MostMembers = 16;

	public string Id { get; set; } = "";
	public string Owner { get; set; } = "";
	public string OwnerName { get; set; } = "";
	public string Name { get; set; } = "";
	public bool Open { get; set; }
	public bool Closed { get; set; }
	public List<string> Members { get; set; } = new List<string>();
	public List<string> Names { get; set; } = new List<string>();

	/// <summary>Whether Steam id <paramref name="steam"/> may add to this scene and change its objects.</summary>
	public bool MayEdit( string steam, bool isHost )
	{
		if ( isHost || (steam != "" && steam == Owner) ) return true;
		if ( Closed || steam == "" ) return false;
		return Open || Members.Contains( steam );
	}

	public string Write()
	{
		var members = "";
		var names = "";
		for ( int i = 0; i < Members.Count; i++ )
		{
			members += (i == 0 ? "" : ",") + Members[i];
			names += (i == 0 ? "" : "|") + (i < Names.Count ? Names[i].Replace( "|", "/" ) : "");
		}
		return "id=" + PicassoSceneText.Escape( Id ) + ";o=" + PicassoSceneText.Escape( Owner ) + ";on=" + PicassoSceneText.Escape( OwnerName )
			+ ";n=" + PicassoSceneText.Escape( Name ) + ";f=" + (Open ? "O" : "") + (Closed ? "C" : "") + ".;m=" + members
			+ ";mn=" + PicassoSceneText.Escape( names ) + ";";
	}

	/// <summary>A share from <see cref="Write"/>'s line, made safe; null when it has no id or owner.</summary>
	public static PicassoSceneShare Read( string line )
	{
		var f = PicassoSceneText.Fields( line );
		var share = new PicassoSceneShare();
		share.Id = PicassoSceneText.Get( f, "id" );
		share.Owner = PicassoSceneText.Get( f, "o" );
		if ( !IsId( share.Id ) || !IsSteam( share.Owner ) ) return null;
		share.OwnerName = PicassoSceneRules.CleanName( PicassoSceneText.Get( f, "on" ) );
		share.Name = PicassoSceneRules.CleanName( PicassoSceneText.Get( f, "n" ) );
		var flags = PicassoSceneText.Get( f, "f" );
		share.Open = flags.Contains( "O" );
		share.Closed = flags.Contains( "C" );
		var members = PicassoSceneText.Get( f, "m" );
		var names = PicassoSceneText.Get( f, "mn" ).Split( '|' );
		if ( members != "" )
		{
			var ids = members.Split( ',' );
			for ( int i = 0; i < ids.Length && share.Members.Count < MostMembers; i++ )
			{
				if ( !IsSteam( ids[i] ) || share.Members.Contains( ids[i] ) ) continue;
				share.Members.Add( ids[i] );
				share.Names.Add( i < names.Length ? PicassoSceneRules.CleanName( names[i] ) : "" );
			}
		}
		return share;
	}

	/// <summary>A Steam id: digits only.</summary>
	public static bool IsSteam( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > 24 ) return false;
		for ( int i = 0; i < text.Length; i++ )
			if ( text[i] < '0' || text[i] > '9' ) return false;
		return true;
	}

	/// <summary>A scene id: letters, digits and dashes (a Guid's text).</summary>
	public static bool IsId( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > 40 ) return false;
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( !(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && c != '-' ) return false;
		}
		return true;
	}
}
