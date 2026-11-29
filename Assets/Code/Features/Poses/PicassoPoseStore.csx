/// <summary>
/// Reading and writing posing's files and texts: your emote settings (<c>picasso/emotes.json</c>), each character's
/// saved poses (<c>picasso/characters/&lt;md5&gt;/poses.json</c>), a pose from shared text (length first, then shape,
/// then the limits; null when anything is off), its fingerprint, and the emote state as sent and read.
/// </summary>
public static class PicassoPoseStore
{
	const string PrefsPath = "picasso/emotes.json";
	const string LibraryName = "poses.json";
	// A character's whole library file at most (200 poses with pictures fit)
	const int MostLibrary = 12 * 1024 * 1024;

	public static PicassoPosePrefs ReadPrefs()
	{
		PicassoPosePrefs prefs = null;
		try
		{
			if ( FileSystem.Data.FileExists( PrefsPath ) ) prefs = Json.Deserialize<PicassoPosePrefs>( FileSystem.Data.ReadAllText( PrefsPath ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read your emote settings: {e.Message}" );
		}
		if ( prefs is null ) prefs = new PicassoPosePrefs();
		prefs.Tidy();
		return prefs;
	}

	public static void WritePrefs( PicassoPosePrefs prefs )
	{
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( PrefsPath, Json.Serialize( prefs ) );
	}

	public static PicassoPoseLibrary ReadLibrary( string character )
	{
		PicassoPoseLibrary library = null;
		if ( !string.IsNullOrEmpty( character ) )
		{
			var text = PicassoCharacterFiles.Read( character, LibraryName );
			if ( !string.IsNullOrEmpty( text ) && text.Length <= MostLibrary )
			{
				try
				{
					library = Json.Deserialize<PicassoPoseLibrary>( text );
				}
				catch ( Exception e )
				{
					Log.Warning( $"Picasso: couldn't read your saved poses: {e.Message}" );
				}
			}
		}
		if ( library is null ) library = new PicassoPoseLibrary();
		library.Tidy();
		return library;
	}

	public static void WriteLibrary( string character, PicassoPoseLibrary library )
	{
		if ( string.IsNullOrEmpty( character ) ) return;
		PicassoCharacterFiles.Write( character, LibraryName, Json.Serialize( library ) );
	}

	/// <summary>A copy of <paramref name="pose"/>.</summary>
	public static PicassoPoseFile Copy( PicassoPoseFile pose ) => Json.Deserialize<PicassoPoseFile>( Json.Serialize( pose ) );

	/// <summary>A pose from shared or saved text: within <see cref="PicassoPoseLimits.MostItem"/>, parsed, tidied and within the limits; else null.</summary>
	public static PicassoPoseFile ReadPose( string json )
	{
		if ( string.IsNullOrEmpty( json ) || json.Length > PicassoPoseLimits.MostItem ) return null;
		try
		{
			var pose = Json.Deserialize<PicassoPoseFile>( json );
			if ( pose is null || pose.Bones is null || pose.Face is null || pose.Props is null || pose.Mounts is null || pose.Root is null ) return null;
			if ( pose.Name is null ) pose.Name = "";
			if ( pose.Model is null ) pose.Model = "";
			if ( pose.Base is null ) pose.Base = "";
			foreach ( var prop in pose.Props )
				if ( prop is not null && prop.Bones is null ) prop.Bones = new List<PicassoPoseBone>();
			if ( PicassoPoseLimits.Refusal( pose, false ) != "" ) return null;
			PicassoPoseLimits.Tidy( pose );
			return pose;
		}
		catch ( Exception e )
		{
			return null;
		}
	}

	/// <summary>The fingerprint of a pose's content: bones, pelvis, face and props (not its name, picture or the model it was made on).</summary>
	public static string Print( PicassoPoseFile pose )
	{
		var content = Json.Serialize( pose.Bones ) + Json.Serialize( pose.Root ) + Json.Serialize( pose.Face ) + Json.Serialize( pose.Props );
		return PicassoFingerprint.Of( content );
	}

	/// <summary>The state as sent: "" when it is all off, null when malformed or over the cap.</summary>
	public static string WriteState( PicassoPoseState state )
	{
		if ( !state.IsActive ) return "";
		if ( state.Refusal() != "" ) return null;
		var text = Json.Serialize( state );
		return text.Length > PicassoPoseLimits.MostState ? null : text;
	}

	/// <summary>A state read from sent text (the length checked first); "" is all off; null when malformed.</summary>
	public static PicassoPoseState ReadState( string text )
	{
		if ( text is null || text.Length > PicassoPoseLimits.MostState ) return null;
		if ( text == "" ) return new PicassoPoseState();
		try
		{
			var state = Json.Deserialize<PicassoPoseState>( text );
			if ( state is null ) return null;
			if ( state.Hidden is null ) state.Hidden = new List<int>();
			if ( state.Emote is null ) state.Emote = "";
			if ( state.Pose is not null )
			{
				var pose = state.Pose;
				if ( pose.Bones is null || pose.Face is null || pose.Props is null || pose.Mounts is null || pose.Root is null ) return null;
				if ( pose.Name is null ) pose.Name = "";
				if ( pose.Model is null ) pose.Model = "";
				if ( pose.Base is null ) pose.Base = "";
				foreach ( var prop in pose.Props )
					if ( prop is not null && prop.Bones is null ) prop.Bones = new List<PicassoPoseBone>();
			}
			return state.Refusal() == "" ? state : null;
		}
		catch ( Exception e )
		{
			return null;
		}
	}
}
