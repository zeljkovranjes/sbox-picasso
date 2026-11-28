/// <summary>
/// What a pose, its scene and the emote state sent to others may hold, checked on save, import, the host and every
/// receiver alike: sizes, counts, finite numbers, and model paths and mount idents of a strict shape (a shared string
/// never reaches a loader unchecked; a receiver also loads only models it has). Engine-free.
/// </summary>
public static class PicassoPoseLimits
{
	public const int MostName = 32;
	/// <summary>A pose as JSON (the workshop item), picture included.</summary>
	public const int MostItem = 48 * 1024;
	/// <summary>The picture's PNG bytes; it is 96 by 120 pixels.</summary>
	public const int MostPicture = 12 * 1024;
	public const int PictureWidth = 96;
	public const int PictureHeight = 120;
	public const int MostBones = 160;
	public const int MostMorphs = 96;
	/// <summary>Props in a pose's scene (photo mode and the editor).</summary>
	public const int MostProps = 16;
	/// <summary>Props shown to other players while posing in the world.</summary>
	public const int MostSharedProps = 4;
	public const float MostPropScale = 4f;
	public const float LeastPropScale = 0.1f;
	/// <summary>How far from the character a prop may stand (inches).</summary>
	public const float MostPropReach = 200f;
	/// <summary>The emote state sent to others (characters).</summary>
	public const int MostState = 16000;
	/// <summary>Mounted games a pose may need.</summary>
	public const int MostMounts = 8;
	const int MostPath = 200;
	const int MostIdent = 40;

	/// <summary>Whether <paramref name="ident"/> is a mount or package ident: lower-case letters, digits, '_', '-', '.', 1 to 40, starting with a letter or digit.</summary>
	public static bool IsIdent( string ident )
	{
		if ( string.IsNullOrEmpty( ident ) || ident.Length > MostIdent ) return false;
		for ( int i = 0; i < ident.Length; i++ )
		{
			var c = ident[i];
			var plain = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
			if ( plain ) continue;
			if ( i == 0 || (c != '_' && c != '-' && c != '.') ) return false;
		}
		return !ident.Contains( ".." );
	}

	/// <summary>
	/// Whether <paramref name="path"/> is a model path of the strict shape: "models/…/x.vmdl" (letters, digits, '_', '-',
	/// '.', '/'), optionally after "mount://&lt;ident&gt;/"; no "..", no "//" inside, at most 200 characters.
	/// </summary>
	public static bool IsModelPath( string path )
	{
		if ( string.IsNullOrEmpty( path ) || path.Length > MostPath || !path.EndsWith( ".vmdl" ) || path.Contains( ".." ) ) return false;
		var rest = path;
		if ( path.StartsWith( "mount://" ) )
		{
			var mount = MountOfPath( path );
			if ( mount == "" ) return false;
			rest = path.Substring( 8 + mount.Length + 1 );
		}
		if ( rest.Length < 6 || rest.Contains( "//" ) || rest[0] == '/' ) return false;
		for ( int i = 0; i < rest.Length; i++ )
		{
			var c = rest[i];
			var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.' || c == '/';
			if ( !ok ) return false;
		}
		return true;
	}

	/// <summary>The mount ident of a "mount://&lt;ident&gt;/…" path, "" for any other.</summary>
	public static string MountOfPath( string path )
	{
		if ( string.IsNullOrEmpty( path ) || !path.StartsWith( "mount://" ) ) return "";
		var end = path.IndexOf( '/', 8 );
		if ( end <= 8 ) return "";
		var ident = path.Substring( 8, end - 8 );
		return IsIdent( ident ) ? ident : "";
	}

	static bool Finite( float value ) => float.IsFinite( value ) && MathF.Abs( value ) < 1000000f;

	static bool FiniteAll( float[] values, int count )
	{
		if ( values is null || values.Length != count ) return false;
		foreach ( var value in values )
			if ( !Finite( value ) ) return false;
		return true;
	}

	/// <summary>Why <paramref name="pose"/> can't be kept or used, or "" when it can. <paramref name="shared"/>: shown to others (fewer props).</summary>
	public static string Refusal( PicassoPoseFile pose, bool shared )
	{
		if ( pose is null ) return "There's no pose.";
		if ( pose.Format < 1 ) return "That pose is from an unknown version.";
		if ( (pose.Name ?? "").Length > MostName ) return "The name is too long.";
		if ( pose.Model is null || (pose.Model != "" && !IsModelPath( pose.Model )) ) return "The model it was made on isn't a model path.";
		if ( pose.Bones is null || pose.Bones.Count > MostBones ) return "It has too many bones.";
		foreach ( var bone in pose.Bones )
		{
			if ( bone is null || string.IsNullOrEmpty( bone.B ) || bone.B.Length > 64 || (bone.R ?? "").Length > 64 || !FiniteAll( bone.Q, 4 ) ) return "A bone is malformed.";
			var size = bone.Q[0] * bone.Q[0] + bone.Q[1] * bone.Q[1] + bone.Q[2] * bone.Q[2] + bone.Q[3] * bone.Q[3];
			if ( size < 0.25f || size > 2.25f ) return "A bone's turn is malformed.";
		}
		if ( !FiniteAll( pose.Root, 3 ) || new Vector3( pose.Root[0], pose.Root[1], pose.Root[2] ).Length > MostPropReach ) return "The pelvis moves too far.";
		if ( pose.Face is null || pose.Face.Count > MostMorphs ) return "The face has too many morphs.";
		foreach ( var morph in pose.Face )
			if ( morph is null || string.IsNullOrEmpty( morph.Name ) || morph.Name.Length > 64 || !Finite( morph.Weight ) ) return "A face morph is malformed.";
		if ( pose.Props is null || pose.Props.Count > (shared ? MostSharedProps : MostProps) ) return shared ? "Only " + MostSharedProps + " props can be shown to others." : "A scene holds at most " + MostProps + " props.";
		foreach ( var prop in pose.Props )
		{
			var why = PropRefusal( prop );
			if ( why != "" ) return why;
		}
		if ( pose.Mounts is null || pose.Mounts.Count > MostMounts ) return "It needs too many games.";
		foreach ( var mount in pose.Mounts )
			if ( !IsIdent( mount ) ) return "A game it needs is malformed.";
		if ( pose.Picture is not null && pose.Picture.Length > MostPicture ) return "Its picture is too big.";
		return "";
	}

	/// <summary>Why <paramref name="prop"/> can't be placed, or "".</summary>
	public static string PropRefusal( PicassoPoseProp prop )
	{
		if ( prop is null || !IsModelPath( prop.Model ) ) return "A prop isn't a model path.";
		if ( (prop.Mount ?? "") != MountOfPath( prop.Model ) ) return "A prop's game doesn't match its path.";
		if ( prop.Package is null || (prop.Package != "" && !IsIdent( prop.Package )) ) return "A prop's package is malformed.";
		if ( prop.Bone is null || prop.Bone.Length > 64 ) return "A prop's bone is malformed.";
		if ( !FiniteAll( prop.Position, 3 ) || !FiniteAll( prop.Angles, 3 ) || !Finite( prop.Scale ) || !Finite( prop.Frame ) ) return "A prop's place is malformed.";
		if ( prop.At().Length > MostPropReach ) return "A prop stands too far from the character.";
		if ( prop.Scale < LeastPropScale || prop.Scale > MostPropScale ) return "A prop is too big or too small.";
		if ( (prop.Sequence ?? "").Length > 64 ) return "A prop's animation is malformed.";
		if ( prop.Bones is null || prop.Bones.Count > MostBones ) return "A prop has too many bones.";
		foreach ( var bone in prop.Bones )
			if ( bone is null || string.IsNullOrEmpty( bone.B ) || bone.B.Length > 64 || !FiniteAll( bone.Q, 4 ) ) return "A prop's bone is malformed.";
		return "";
	}

	/// <summary>Makes a pose tidy: quaternions normalised, weights 0 to 1, name trimmed, the mounts it needs collected.</summary>
	public static void Tidy( PicassoPoseFile pose )
	{
		pose.Name = (pose.Name ?? "").Trim();
		if ( pose.Name.Length > MostName ) pose.Name = pose.Name.Substring( 0, MostName ).Trim();
		foreach ( var bone in pose.Bones ) bone.SetTurn( PicassoIkMath.Normalize( bone.Turn() ) );
		foreach ( var morph in pose.Face ) morph.Weight = Math.Clamp( morph.Weight, 0f, 1f );
		foreach ( var prop in pose.Props )
		{
			prop.Scale = Math.Clamp( prop.Scale, LeastPropScale, MostPropScale );
			prop.Frame = Math.Clamp( prop.Frame, 0f, 1f );
		}
		pose.CollectMounts();
	}
}
