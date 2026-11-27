/// <summary>
/// Keeps your item skins and finishes on disk: <c>picasso/weapons.json</c> in the game's data folder
/// (<c>FileSystem.Data</c>; <c>Game.Cookies</c> is unavailable to scripts). Structural edits save at once
/// (<see cref="Save"/>), slider moves 0.5 s after the last one (<see cref="SaveSoon"/>, written by <see cref="Tick"/>).
/// </summary>
public sealed class PicassoWeaponStore
{
	const string SaveFolder = "picasso";
	const string SavePath = "picasso/weapons.json";
	const float SaveDelaySeconds = 0.5f;

	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();
	bool _savePending;
	float _saveAt;

	/// <summary>Your skins and finishes, as loaded (or empty).</summary>
	public PicassoItemSkinLibrary Library { get; private set; } = new PicassoItemSkinLibrary();

	/// <summary>Goes up on every change (for pages to refresh).</summary>
	public int Changes { get; private set; }

	public PicassoWeaponStore()
	{
		Load();
	}

	/// <summary>Saves a little later (the last of a run of slider moves wins).</summary>
	public void SaveSoon()
	{
		Changes++;
		_savePending = true;
		_saveAt = RealTime.Now + SaveDelaySeconds;
	}

	/// <summary>Writes your skins and finishes now.</summary>
	public void Save()
	{
		Changes++;
		_savePending = false;
		FileSystem.Data.CreateDirectory( SaveFolder );
		FileSystem.Data.WriteAllText( SavePath, Json.Serialize( Library ) );
	}

	/// <summary>Every frame: writes a pending save once it is due.</summary>
	public void Tick()
	{
		if ( _savePending && RealTime.Now >= _saveAt ) Save();
	}

	void Load()
	{
		if ( !FileSystem.Data.FileExists( SavePath ) ) return;
		try
		{
			var saved = Json.Deserialize<PicassoItemSkinLibrary>( FileSystem.Data.ReadAllText( SavePath ) );
			if ( saved is null ) return;
			saved.Tidy();
			foreach ( var finish in saved.Finishes ) _finishCode.Read( finish, finish.Source );
			Library = saved;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso weapons: couldn't read your saved skins ({SavePath}), starting empty: {e.Message}" );
		}
	}
}
