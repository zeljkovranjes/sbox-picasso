/// <summary>
/// The files effects draw with: Picasso's fx materials (each with its shader and textures) and the sprite pictures.
/// Each is loaded once, in the background (<c>Material.LoadAsync</c>, <c>Texture.LoadAsync</c>), and kept for as long
/// as the scene, so no frame ever waits for a file and taking an effect off never lets the engine unload what the next
/// one needs. A drawer asks every frame it draws (<see cref="MaterialAt"/>, <see cref="TextureAt"/>): null while the
/// file loads, and the layer waits (draws nothing, or keeps its last picture) until it is there.
/// Why (2026-12-05, owner): switching an effect on and off quickly froze his game. Each new run loaded its materials
/// with <c>Material.Load</c> on the main thread, and the engine's log ended on "Loading Resource … (picasso_fx_soft.shader,
/// fx_noise, fx_puff) is waiting for its file to load": the frame blocked on a file load that didn't finish.
/// The game scene's effects system asks for every stock file once it runs (<see cref="Preload"/>).
/// </summary>
public sealed class PicassoFxResources
{
	const string LineMaterial = "materials/fx/picasso_fx_line.vmat";
	const string OverlayMaterial = "materials/fx/picasso_fx_overlay.vmat";

	// Loaded (null: this game doesn't have the file) by path
	Dictionary<string, Material> _materials = new Dictionary<string, Material>();
	Dictionary<string, Texture> _textures = new Dictionary<string, Texture>();
	// Every load started, by path: asked once, never again
	Dictionary<string, Task> _loads = new Dictionary<string, Task>();
	bool _preloaded;

	/// <summary>Material <paramref name="path"/> (a .vmat), or null while it loads or when this game hasn't got it.</summary>
	public Material MaterialAt( string path )
	{
		if ( _materials.ContainsKey( path ) ) return _materials[path];
		if ( !_loads.ContainsKey( path ) ) _loads[path] = LoadMaterial( path );
		return null;
	}

	/// <summary>Texture <paramref name="path"/> (a picture or a .vtex), or null while it loads.</summary>
	public Texture TextureAt( string path )
	{
		if ( _textures.ContainsKey( path ) ) return _textures[path];
		if ( !_loads.ContainsKey( path ) ) _loads[path] = LoadTexture( path );
		return null;
	}

	/// <summary>Whether <paramref name="path"/> has finished loading (it may still be null: not in this game).</summary>
	public bool Loaded( string path ) => _materials.ContainsKey( path ) || _textures.ContainsKey( path );

	/// <summary>How many files are loaded and how many asked for, for checks.</summary>
	public int LoadedCount => _materials.Count + _textures.Count;
	public int AskedCount => _loads.Count;

	/// <summary>Starts loading every stock material and picture effects use (once; later calls do nothing).</summary>
	public void Preload()
	{
		if ( _preloaded ) return;
		_preloaded = true;
		for ( int id = PicassoFxShaders.Default + 1; id < PicassoFxShaders.Count; id++ ) MaterialAt( PicassoFxShaders.MaterialOf( id ) );
		MaterialAt( LineMaterial );
		MaterialAt( OverlayMaterial );
		for ( int picture = 0; picture < PicassoFxLibrary.PictureHeart; picture++ ) TextureAt( PicassoFxSpriteDrawer.PicturePath( picture ) );
	}

	// No await inside try (Breen): a load that throws leaves the path asked and never loaded, so its layer stays waiting
	async Task LoadMaterial( string path )
	{
		// A file this game hasn't got (the addon not mounted) is never asked of the engine, whose error material draws
		// a red checker
		if ( !PicassoShipped.Has( path ) )
		{
			_materials[path] = null;
			return;
		}
		var material = await Material.LoadAsync( path );
		_materials[path] = material;
	}

	async Task LoadTexture( string path )
	{
		var texture = await Texture.LoadAsync( path );
		_textures[path] = texture;
	}
}
