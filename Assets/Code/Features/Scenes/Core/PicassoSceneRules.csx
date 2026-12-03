/// <summary>
/// The scenes' rules, engine-free: the kinds of object, what each counts against (the server's scene caps: props,
/// npcs, lights, paint, stickers), and the check every item from a file or another machine passes before anything
/// uses it (<see cref="Clean"/>): known kind, a spawn source of a safe shape, finite numbers in range, colours and
/// paths of a safe shape, texts within their caps. The host checks again (models it has, caps, rules) before spawning.
/// </summary>
public static class PicassoSceneRules
{
	public const string Prop = "prop";
	public const string Ragdoll = "ragdoll";
	public const string Npc = "npc";
	public const string Entity = "entity";
	public const string Light = "light";
	public const string Paint = "paint";
	public const string Sticker = "sticker";

	public const int MostItems = 2000;
	public const int MostFileCharacters = 4000000;
	public const int MostName = 40;
	public const int MostPath = 200;
	public const int MostDabs = 400;
	public const int MostSkin = 32000;
	public const int MostAnimation = 48000;
	public const int MostLook = 190000;
	public const int MostLookSection = 72000;
	public const int MostEffects = 72000;
	public const int MostCosmetics = 56000;
	public const int MostPaintCode = 48000;
	/// <summary>How far from the world's middle anything may stand, in inches.</summary>
	public const float Reach = 32768f;
	public const float SmallestScale = 0.05f;
	public const float LargestScale = 16f;

	public static bool IsKind( string kind ) => kind == Prop || kind == Ragdoll || kind == Npc || kind == Entity || kind == Light || kind == Paint || kind == Sticker;

	/// <summary>Whether this kind of object has a body (an NPC look, a weapon, an animation).</summary>
	public static bool IsCharacter( string kind ) => kind == Npc || kind == Ragdoll;

	/// <summary>The server cap a kind counts against: "props", "npcs", "lights", "paint" or "stickers".</summary>
	public static string CapKey( string kind )
	{
		if ( kind == Npc || kind == Entity || kind == Ragdoll ) return "npcs";
		if ( kind == Light ) return "lights";
		if ( kind == Paint ) return "paint";
		if ( kind == Sticker ) return "stickers";
		return "props";
	}

	/// <summary>The cap when the server has none of its own (-1: none).</summary>
	public static int DefaultCap( string capKey )
	{
		if ( capKey == "npcs" ) return 8;
		if ( capKey == "lights" ) return 12;
		if ( capKey == "paint" ) return 40;
		if ( capKey == "stickers" ) return 30;
		return 60;
	}

	public static string CapWord( string capKey )
	{
		if ( capKey == "npcs" ) return "characters";
		if ( capKey == "paint" ) return "paint strokes";
		return capKey;
	}

	/// <summary>Why one more can't be placed (<paramref name="have"/> of <paramref name="cap"/>; -1 is no cap); "" when it can.</summary>
	public static string CapRefusal( string capKey, int have, int cap )
	{
		if ( cap < 0 || have < cap ) return "";
		if ( cap == 0 ) return "The host doesn't allow " + CapWord( capKey ) + " for you on this server.";
		return "You have placed " + have + " of " + cap + " " + CapWord( capKey ) + ". Delete some to place more, or ask the host for a higher limit.";
	}

	// ---- Checking

	/// <summary>
	/// Makes <paramref name="item"/> safe in place (numbers clamped, bad colours, paths and texts emptied); returns why it
	/// has to be dropped ("" to keep it): an unknown kind, a source that can't be spawned, a stroke without dabs.
	/// </summary>
	/// <summary>
	/// <see cref="Clean"/> for a thing adopted from the game (a balloon, a car, a mounted NPC): its source names what it
	/// is (its default's identity) and may not be one Picasso can spawn, but everything else is made safe all the same.
	/// </summary>
	public static string CleanAdopted( PicassoSceneItem item )
	{
		if ( item is null || !IsKind( item.Kind ) ) return "Unknown kind of object.";
		var source = item.Source ?? "";
		if ( SafeSource( item.Kind, source ) ) return Clean( item );
		item.Source = item.Kind == Npc ? "npc:models/citizen/citizen.vmdl" : item.Kind == Entity ? "entity:adopted.prefab" : "prop:models/dev/box.vmdl";
		var bad = Clean( item );
		item.Source = source.Length <= PicassoSceneDefaults.MostIdent ? source : "";
		return bad;
	}

	public static string Clean( PicassoSceneItem item )
	{
		if ( item is null || !IsKind( item.Kind ) ) return "Unknown kind of object.";
		item.Name = CleanName( item.Name );
		item.X = Place( item.X );
		item.Y = Place( item.Y );
		item.Z = Place( item.Z );
		item.Pitch = Angle( item.Pitch );
		item.Yaw = Angle( item.Yaw );
		item.Roll = Angle( item.Roll );
		item.Scale = Between( item.Scale, SmallestScale, LargestScale, 1f );
		item.Source = item.Source ?? "";
		if ( !SafeSource( item.Kind, item.Source ) ) return "This object can't be spawned from its source.";

		item.Tint = SafeColour( item.Tint ) ? item.Tint : "";
		item.Material = SafePath( item.Material, ".vmat" ) ? item.Material : "";
		item.Finish = PicassoFinishCode.Safe( item.Finish ?? "" );
		item.OwnFx = PicassoFxEntityDesign.Safe( item.OwnFx ?? "" );
		item.Weapon = IsCharacter( item.Kind ) && PicassoSceneCatalog.IsWeapon( item.Weapon ) ? item.Weapon : "";
		// A character's skin dresses its weapon; anything else with a model wears it itself
		var skinned = item.Weapon != "" || item.Kind == Prop || item.Kind == Ragdoll || item.Kind == Entity;
		item.Skin = skinned && (item.Skin ?? "").Length <= MostSkin ? item.Skin ?? "" : "";
		if ( !SafeAnimation( item.Animation ) ) item.Animation = "";
		item.AnimationName = item.Animation == "" ? "" : CleanName( item.AnimationName );
		item.LightColour = SafeColour( item.LightColour ) ? item.LightColour : "#ffffff";
		item.Brightness = Between( item.Brightness, 0f, 50f, 1f );
		item.Radius = Between( item.Radius, 16f, 2000f, 400f );
		item.Colour = SafeColour( item.Colour ) ? item.Colour : "#ffffff";
		item.Size = Between( item.Size, 1f, 128f, 8f );
		item.Decal = item.Kind == Sticker && PicassoSceneCatalog.IsSticker( item.Decal ) ? item.Decal : "";
		item.Look = IsCharacter( item.Kind ) && (item.Look ?? "").Length <= MostLook ? item.Look ?? "" : "";
		item.Effects = (item.Effects ?? "").Length <= MostEffects ? item.Effects ?? "" : "";
		item.PaintCode = (item.Kind == Prop || item.Kind == Entity) && (item.PaintCode ?? "").Length <= MostPaintCode ? item.PaintCode ?? "" : "";
		item.Cosmetics = !IsCharacter( item.Kind ) && (item.Cosmetics ?? "").Length <= MostCosmetics ? item.Cosmetics ?? "" : "";

		if ( item.Kind == Paint || item.Kind == Sticker )
		{
			item.Dabs = CleanDabs( item.Dabs );
			if ( item.Dabs == "" ) return "A stroke without paint.";
			if ( item.Kind == Sticker && item.Decal == "" ) return "An unknown sticker.";
		}
		else item.Dabs = "";
		return "";
	}

	/// <summary>A name a player reads: no control characters, trimmed, at most <see cref="MostName"/> characters.</summary>
	public static string CleanName( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return "";
		var b = new System.Text.StringBuilder( name.Length );
		for ( int i = 0; i < name.Length && b.Length < MostName; i++ )
			if ( !char.IsControl( name[i] ) ) b.Append( name[i] );
		return b.ToString().Trim();
	}

	public static float Place( float value ) => Between( value, -Reach, Reach, 0f );

	/// <summary>An angle in -360 to 360 (0 for one that isn't finite).</summary>
	public static float Angle( float value )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) ) return 0f;
		return value % 360f;
	}

	public static float Between( float value, float min, float max, float fallback )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) ) return fallback;
		return Math.Clamp( value, min, max );
	}

	/// <summary>"#rgb", "#rrggbb" or "#rrggbbaa".</summary>
	public static bool SafeColour( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text[0] != '#' ) return false;
		if ( text.Length != 4 && text.Length != 7 && text.Length != 9 ) return false;
		for ( int i = 1; i < text.Length; i++ )
			if ( !Hex( text[i] ) ) return false;
		return true;
	}

	static bool Hex( char c ) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

	/// <summary>A game path of letters, digits, _ - . and /, never .. or a leading /, ending in <paramref name="ending"/>.</summary>
	public static bool SafePath( string path, string ending )
	{
		if ( string.IsNullOrEmpty( path ) || path.Length > MostPath ) return false;
		if ( !path.ToLowerInvariant().EndsWith( ending ) ) return false;
		if ( path[0] == '/' || path.Contains( ".." ) || path.Contains( "//" ) ) return false;
		for ( int i = 0; i < path.Length; i++ )
		{
			var c = path[i];
			if ( !(char.IsLetterOrDigit( c ) && c < 128) && c != '_' && c != '-' && c != '.' && c != '/' ) return false;
		}
		return true;
	}

	/// <summary>An sbox.game package ident: "org.name", optionally "#version".</summary>
	public static bool SafeIdent( string ident )
	{
		if ( string.IsNullOrEmpty( ident ) || ident.Length > 80 ) return false;
		var hash = ident.IndexOf( '#' );
		var name = hash >= 0 ? ident.Substring( 0, hash ) : ident;
		if ( hash >= 0 && PicassoSceneText.Whole( ident.Substring( hash + 1 ), -1 ) < 0 ) return false;
		var dot = name.IndexOf( '.' );
		if ( dot <= 0 || dot == name.Length - 1 || name.IndexOf( '.', dot + 1 ) >= 0 ) return false;
		for ( int i = 0; i < name.Length; i++ )
		{
			var c = name[i];
			if ( !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.' ) return false;
		}
		return true;
	}

	/// <summary>A mounted game's path: "mount://game/..." with a safe path after the game.</summary>
	public static bool SafeMount( string path )
	{
		if ( string.IsNullOrEmpty( path ) || !path.StartsWith( "mount://" ) || path.Length > MostPath ) return false;
		var rest = path.Substring( 8 );
		var slash = rest.IndexOf( '/' );
		if ( slash <= 0 ) return false;
		var after = rest.Substring( slash + 1 );
		var dot = after.LastIndexOf( '.' );
		return dot > 0 && SafePath( after, after.Substring( dot ).ToLowerInvariant() ) && SafePath( rest.Substring( 0, slash ) + ".x", ".x" );
	}

	/// <summary>Whether <paramref name="source"/> is a spawn source of a safe shape for <paramref name="kind"/>.</summary>
	public static bool SafeSource( string kind, string source )
	{
		if ( kind == Light || kind == Paint || kind == Sticker ) return source == "";
		var colon = source.IndexOf( ':' );
		if ( colon <= 0 ) return false;
		var type = source.Substring( 0, colon );
		var path = source.Substring( colon + 1 );
		if ( kind == Prop || kind == Ragdoll )
		{
			if ( type == "prop" ) return SafePath( path, ".vmdl" ) || SafeIdent( path );
			if ( type == "mount" ) return SafeMount( path );
			return false;
		}
		// A character from a player model: the game's own, a mounted game's, or a workshop package (the Models catalog's)
		if ( kind == Npc ) return (type == "npc" && SafePath( path, ".vmdl" )) || (type == "npcmount" && SafeMount( path )) || (type == "npcpkg" && SafeIdent( path ));
		if ( type == "entity" ) return SafePath( path, ".sent" ) || SafePath( path, ".prefab" );
		if ( type == "mountprefab" ) return SafeMount( path );
		return false;
	}

	/// <summary>
	/// The thing as it was made: <paramref name="item"/>'s kind, source, name, place and physics, with nothing of a
	/// design (no tint, material, finish, own-effect change, weapon, code, look, animation, effects, cosmetics or paint).
	/// What "Back to original" goes back to for a thing Picasso spawned.
	/// </summary>
	public static PicassoSceneItem Plain( PicassoSceneItem item )
	{
		var plain = new PicassoSceneItem();
		plain.Kind = item.Kind;
		plain.Source = item.Source;
		plain.Name = item.Name;
		plain.X = item.X;
		plain.Y = item.Y;
		plain.Z = item.Z;
		plain.Pitch = item.Pitch;
		plain.Yaw = item.Yaw;
		plain.Roll = item.Roll;
		plain.Scale = item.Scale;
		plain.Frozen = item.Frozen;
		plain.Gravity = item.Gravity;
		plain.Solid = item.Solid;
		plain.Paused = item.Paused;
		plain.LightColour = item.LightColour;
		plain.Brightness = item.Brightness;
		plain.Radius = item.Radius;
		plain.Colour = item.Colour;
		plain.Size = item.Size;
		plain.Decal = item.Decal;
		return plain;
	}

	/// <summary>Whether <paramref name="item"/> carries any design (what <see cref="Plain"/> leaves out).</summary>
	public static bool IsDesigned( PicassoSceneItem item )
	{
		return item.Tint != "" || item.Material != "" || item.Finish != "" || item.OwnFx != "" || item.Weapon != "" || item.Skin != ""
			|| item.Look != "" || item.Animation != "" || item.Effects != "" || item.Cosmetics != "" || item.PaintCode != "";
	}

	/// <summary>"" (its own idle), "emote:id", "pose:" and a pose, or an animation's code, each within its cap.</summary>
	public static bool SafeAnimation( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return true;
		if ( text.StartsWith( "emote:" ) ) return text.Length <= 70 && SafePath( text.Substring( 6 ) + ".e", ".e" );
		if ( text.StartsWith( "pose:" ) ) return text.Length <= 16000;
		return text.StartsWith( "Animation" ) && text.Length <= MostAnimation;
	}

	/// <summary>
	/// A stroke's dabs made safe: at most <see cref="MostDabs"/> groups of six whole numbers (a place in tenths of an
	/// inch within <see cref="Reach"/>, a direction in thousandths); "" when there are none.
	/// </summary>
	public static string CleanDabs( string dabs )
	{
		if ( string.IsNullOrEmpty( dabs ) ) return "";
		var groups = dabs.Split( '|' );
		var b = new System.Text.StringBuilder( dabs.Length );
		var kept = 0;
		var far = (long)(Reach * 10f);
		for ( int g = 0; g < groups.Length && kept < MostDabs; g++ )
		{
			var parts = groups[g].Split( ',' );
			if ( parts.Length != 6 ) continue;
			var good = true;
			var line = "";
			for ( int i = 0; i < 6 && good; i++ )
			{
				var value = PicassoSceneText.Whole( parts[i], long.MinValue );
				var most = i < 3 ? far : 1000;
				if ( value == long.MinValue || value < -most || value > most ) good = false;
				else line += (i == 0 ? "" : ",") + value;
			}
			if ( !good ) continue;
			if ( kept > 0 ) b.Append( '|' );
			b.Append( line );
			kept++;
		}
		return b.ToString();
	}

	/// <summary>How many dabs a stroke has.</summary>
	public static int DabCount( string dabs ) => string.IsNullOrEmpty( dabs ) ? 0 : dabs.Split( '|' ).Length;
}
