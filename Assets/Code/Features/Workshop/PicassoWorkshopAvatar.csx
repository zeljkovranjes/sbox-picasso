/// <summary>
/// An author's Steam avatar in a circle with a fine ring: the engine's <c>avatar:&lt;steamid64&gt;</c> texture (tested
/// 2026-11-24: loads 64×64 from scripts), over the author's initials, which show while it loads or when there is none.
/// Sizes by class: "small" (32px, cards), "medium" (40px, the item page), "large" (96px, profiles).
/// </summary>
public sealed class PicassoWorkshopAvatar : Sandbox.UI.Panel
{
	/// <param name="author">The author's Steam id, as text.</param>
	/// <param name="name">Their name, for the initials.</param>
	/// <param name="size">"small", "medium" or "large".</param>
	public PicassoWorkshopAvatar( string author, string name, string size )
	{
		AddClass( "picasso-avatar" );
		AddClass( size );
		AddChild( new Sandbox.UI.Label( Initials( name ) ) ).AddClass( "initials" );
		if ( !IsSteamId( author ) ) return;

		var picture = AddChild( new Sandbox.UI.Image() );
		picture.AddClass( "picture" );
		picture.SetTexture( "avatar:" + author );
	}

	/// <summary>
	/// Adds <paramref name="name"/> (with class <paramref name="style"/>) to <paramref name="parent"/>: in gold with the
	/// creator's badge when <paramref name="author"/> (the host's Steam id for the share, never a name) is Picasso's creator.
	/// </summary>
	public static Sandbox.UI.Label AddName( Sandbox.UI.Panel parent, string author, string name, string style )
	{
		var label = parent.AddChild( new Sandbox.UI.Label( string.IsNullOrEmpty( name ) ? "someone" : name ) );
		label.AddClass( style );
		if ( author != PicassoShareRules.CreatorSteamId ) return label;
		label.AddClass( "creator" );
		var badge = parent.AddChild<Sandbox.UI.Panel>( "creator-badge" );
		badge.Tooltip = "Picasso's creator";
		return label;
	}

	// One or two letters: the first of the first two words
	static string Initials( string name )
	{
		var initials = "";
		var start = true;
		var text = name ?? "";
		for ( int i = 0; i < text.Length && initials.Length < 2; i++ )
		{
			var c = text[i];
			if ( char.IsLetterOrDigit( c ) && start ) initials += char.ToUpperInvariant( c );
			start = !char.IsLetterOrDigit( c );
		}
		return initials == "" ? "?" : initials;
	}

	static bool IsSteamId( string author )
	{
		if ( string.IsNullOrEmpty( author ) || author.Length > 20 ) return false;
		for ( int i = 0; i < author.Length; i++ )
			if ( author[i] < '0' || author[i] > '9' ) return false;
		return true;
	}
}
