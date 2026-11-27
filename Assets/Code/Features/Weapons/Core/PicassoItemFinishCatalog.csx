/// <summary>
/// Every finish a skin can name: the built-in ones (the Player Model Selector's stock finishes from
/// <see cref="PicassoFinishes"/>: Gold, Silver, Chrome, Copper, Bronze, Gloss, Clay, Matte black; then the preset
/// finishes of <see cref="PicassoItemPresets"/>), then a list of custom ones (yours, or another player's from their
/// payload). Built-in names come first and can't be taken by a custom finish.
/// </summary>
public sealed class PicassoItemFinishCatalog
{
	const string ShinyMaterial = "materials/shine.vmat";

	List<PicassoItemFinish> _builtIn = new List<PicassoItemFinish>();
	List<string> _builtInNames = new List<string>();
	PicassoItemCode _code = new PicassoItemCode();
	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();

	/// <summary>The custom finishes looked through after the built-in ones (shared, not copied).</summary>
	public List<PicassoItemFinish> Custom { get; set; } = new List<PicassoItemFinish>();

	/// <summary>Finishes shown for a moment (a workshop finish being tried on), looked through last; never saved.</summary>
	public List<PicassoItemFinish> Trying { get; set; } = new List<PicassoItemFinish>();

	public PicassoItemFinishCatalog( PicassoItemPresets presets )
	{
		foreach ( var finish in new PicassoFinishes().All )
		{
			var stock = new PicassoItemFinish();
			stock.Name = finish.Name;
			stock.Base = finish.Material == ShinyMaterial ? PicassoItemFinish.Shiny : PicassoItemFinish.Plain;
			stock.Colour = _code.HexOf( finish.Red, finish.Green, finish.Blue );
			stock.Metalness = finish.Metalness;
			stock.Roughness = -1f;
			Add( stock );
		}

		foreach ( var preset in presets.All )
		{
			if ( preset.Kind != PicassoItemPreset.FinishKind ) continue;
			var made = new PicassoItemFinish();
			made.Name = preset.Name;
			_finishCode.Read( made, preset.Source );
			Add( made );
		}
	}

	void Add( PicassoItemFinish finish )
	{
		finish.IsStock = true;
		_builtIn.Add( finish );
		_builtInNames.Add( finish.Name );
	}

	/// <summary>The built-in finishes (stock, then presets).</summary>
	public List<PicassoItemFinish> BuiltIn => _builtIn;

	/// <summary>The built-in finishes' names: taken, for custom ones.</summary>
	public List<string> BuiltInNames => _builtInNames;

	/// <summary>The finish called <paramref name="name"/>, built-in first; null when there is none.</summary>
	public PicassoItemFinish Find( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return null;
		foreach ( var finish in _builtIn )
			if ( finish.Name == name ) return finish;
		foreach ( var finish in Custom )
			if ( finish.Name == name ) return finish;
		foreach ( var finish in Trying )
			if ( finish.Name == name ) return finish;
		return null;
	}

	/// <summary>Every finish's name, built-in then custom.</summary>
	public List<string> Names()
	{
		var names = new List<string>( _builtInNames );
		foreach ( var finish in Custom ) names.Add( finish.Name );
		return names;
	}
}
