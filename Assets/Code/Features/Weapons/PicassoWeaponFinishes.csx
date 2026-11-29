/// <summary>
/// Your own finishes beside the stock and preset ones (<see cref="PicassoItemFinishCatalog"/>): made, edited, renamed
/// (every skin using one follows), deleted, shared as JSON <c>{"Name","Source"}</c> and imported without duplicates
/// (by the fingerprint of their code), and tried on unsaved (the workshop's try-on). <see cref="Version"/> goes up
/// whenever what a finish name shows changes, so dressers show it again.
/// </summary>
public sealed class PicassoWeaponFinishes
{
	PicassoWeaponStore _store;
	PicassoItemCode _code = new PicassoItemCode();
	PicassoItemSkinSource _skinCode = new PicassoItemSkinSource();
	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();

	public PicassoWeaponFinishes( PicassoWeaponStore store, PicassoItemPresets presets )
	{
		_store = store;
		Catalog = new PicassoItemFinishCatalog( presets );
		Catalog.Custom = store.Library.Finishes;
	}

	/// <summary>Every finish by name: stock, preset, yours, and the ones tried on.</summary>
	public PicassoItemFinishCatalog Catalog { get; private set; }

	/// <summary>Goes up when any finish changes (dressers show it again).</summary>
	public int Version { get; private set; }

	/// <summary>Something else changed what finishes show (another player's, an effect's overlay).</summary>
	public void Bump() => Version++;

	List<PicassoItemFinish> Mine => _store.Library.Finishes;

	public int Count => Mine.Count;

	public bool Valid( int index ) => index >= 0 && index < Mine.Count;

	public string Name( int index ) => Valid( index ) ? Mine[index].Name : "";

	public PicassoItemFinish Get( int index ) => Valid( index ) ? Mine[index] : null;

	public string Export( int index, int most )
	{
		if ( !Valid( index ) ) return "";
		var share = new PicassoItemFinishShare();
		share.Name = Mine[index].Name;
		share.Source = Mine[index].Source;
		var json = Json.Serialize( share );
		return json.Length > most ? "" : json;
	}

	public int Import( string json, int most )
	{
		var share = Read( json, most, "import" );
		if ( share is null ) return -1;
		var same = _store.Library.SameFinish( share.Source ?? "" );
		if ( same >= 0 ) return same;
		return Add( share.Name, share.Source ?? "" );
	}

	/// <summary>A new finish of yours, a shiny orange metal to start from; its index or -1 when you have the most.</summary>
	public int Create( string name )
	{
		var finish = new PicassoItemFinish();
		finish.Base = PicassoItemFinish.Shiny;
		finish.Colour = "#ff7a1a";
		finish.Metalness = 0.8f;
		finish.Roughness = 0.3f;
		return Add( name, _finishCode.Write( finish ) );
	}

	/// <summary>A copy of your finish <paramref name="index"/> named as a copy; its index or -1.</summary>
	public int Duplicate( int index )
	{
		if ( !Valid( index ) ) return -1;
		return Add( Mine[index].Name + " copy", Mine[index].Source );
	}

	public int Add( string name, string source )
	{
		if ( Mine.Count >= PicassoItemSkinLibrary.MaxFinishes ) return -1;
		var finish = new PicassoItemFinish();
		finish.Name = _store.Library.UniqueFinishName( name, Catalog.BuiltInNames, -1 );
		_finishCode.Read( finish, source );
		Mine.Add( finish );
		Version++;
		_store.Save();
		return Mine.Count - 1;
	}

	public void Set( int index, string basis, string colour, float metalness, float roughness, float glow )
	{
		if ( !Valid( index ) ) return;
		var finish = Mine[index];
		finish.Base = basis == PicassoItemFinish.Plain || basis == PicassoItemFinish.Glass ? basis : PicassoItemFinish.Shiny;
		finish.Colour = _code.Hex( colour ) ?? finish.Colour;
		finish.Metalness = Math.Clamp( metalness, 0f, 1f );
		finish.Roughness = roughness < 0f ? -1f : Math.Min( roughness, 1f );
		finish.Glow = Math.Clamp( glow, 0f, 1f );
		_finishCode.Write( finish );
		Version++;
		_store.SaveSoon();
	}

	public void SetSource( int index, string source )
	{
		if ( !Valid( index ) ) return;
		_finishCode.Read( Mine[index], source );
		Version++;
		_store.SaveSoon();
	}

	/// <summary>Renames your finish (a name taken gets a number), and every skin using it with it.</summary>
	public void Rename( int index, string name )
	{
		if ( !Valid( index ) ) return;
		var finish = Mine[index];
		var old = finish.Name;
		finish.Name = _store.Library.UniqueFinishName( name, Catalog.BuiltInNames, index );
		if ( finish.Name == old ) return;

		foreach ( var set in _store.Library.Items )
		{
			foreach ( var skin in set.Skins )
			{
				if ( !skin.Source.Contains( old ) ) continue;
				var look = _skinCode.Read( skin.Source );
				var used = false;
				if ( look.Whole.Finish == old )
				{
					look.Whole.Finish = finish.Name;
					used = true;
				}
				foreach ( var part in look.Parts )
				{
					if ( part.Finish != old ) continue;
					part.Finish = finish.Name;
					used = true;
				}
				if ( used ) skin.Source = _skinCode.Rewrite( skin.Source, look );
			}
		}
		Version++;
		_store.Save();
	}

	/// <summary>Deletes your finish; skins naming it show their colour without it.</summary>
	public void Delete( int index )
	{
		if ( !Valid( index ) ) return;
		Mine.RemoveAt( index );
		Version++;
		_store.Save();
	}

	/// <summary>Puts a deleted finish back at <paramref name="index"/> (Undo).</summary>
	public void Restore( int index, PicassoItemFinish finish )
	{
		if ( finish is null || Mine.Count >= PicassoItemSkinLibrary.MaxFinishes ) return;
		finish.Name = _store.Library.UniqueFinishName( finish.Name, Catalog.BuiltInNames, -1 );
		Mine.Insert( Math.Clamp( index, 0, Mine.Count ), finish );
		Version++;
		_store.Save();
	}

	/// <summary>Registers an exported finish until <see cref="StopTrying"/>; the name a skin gives it, "" when invalid.</summary>
	public string TryOn( string json, int most )
	{
		var share = Read( json, most, "try on" );
		if ( share is null ) return "";
		var reserved = new List<string>( Catalog.BuiltInNames );
		foreach ( var trying in Catalog.Trying ) reserved.Add( trying.Name );
		var finish = new PicassoItemFinish();
		finish.Name = _store.Library.UniqueFinishName( share.Name ?? "", reserved, -1 );
		_finishCode.Read( finish, share.Source ?? "" );
		Catalog.Trying.Add( finish );
		Version++;
		return finish.Name;
	}

	public void StopTrying()
	{
		if ( Catalog.Trying.Count == 0 ) return;
		Catalog.Trying.Clear();
		Version++;
	}

	PicassoItemFinishShare Read( string json, int most, string doing )
	{
		if ( string.IsNullOrWhiteSpace( json ) || json.Length > most ) return null;
		PicassoItemFinishShare share = null;
		try
		{
			share = Json.Deserialize<PicassoItemFinishShare>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso weapons: couldn't read a finish to {doing}: {e.Message}" );
		}
		if ( share is null || (share.Source ?? "").Length > PicassoItemCode.MaxSource ) return null;
		return share;
	}
}
