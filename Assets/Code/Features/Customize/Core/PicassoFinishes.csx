/// <summary>
/// The finishes a part's skin can be given, in the order they are offered: the Player Model Selector's stock finishes
/// (its MaterialFinish and FinishMaterials), with the same recipes, so a part looks the same in both. Metal and gloss
/// finishes are made from the engine's shine.vmat, the others from its default.vmat. The selector's Hidden isn't
/// offered: nobody can make a part of their character invisible.
/// </summary>
public sealed class PicassoFinishes
{
	const string Shiny = "materials/shine.vmat";
	const string Plain = "materials/default.vmat";

	List<PicassoFinish> _all = new List<PicassoFinish>();

	public PicassoFinishes()
	{
		Add( "Gold", Shiny, 1f, 0.77f, 0.3f, 1f );
		Add( "Silver", Shiny, 0.85f, 0.87f, 0.9f, 1f );
		Add( "Chrome", Shiny, 1f, 1f, 1f, 1f );
		Add( "Copper", Shiny, 0.85f, 0.45f, 0.27f, 1f );
		Add( "Bronze", Shiny, 0.55f, 0.36f, 0.18f, 1f );
		Add( "Gloss", Shiny, 1f, 1f, 1f, 0f );
		Add( "Clay", Plain, 1f, 1f, 1f, 0f );
		// The plain material coloured black: the engine's own black_matte.vmat draws with the error shader
		Add( "Matte black", Plain, 0.08f, 0.08f, 0.08f, 0f );
	}

	public List<PicassoFinish> All => _all;

	/// <summary>The finish called <paramref name="name"/>, or null for none (your own skin).</summary>
	public PicassoFinish Find( string name )
	{
		foreach ( var finish in _all )
			if ( finish.Name == name ) return finish;
		return null;
	}

	PicassoFinish Add( string name, string material, float red, float green, float blue, float metalness )
	{
		var finish = new PicassoFinish();
		finish.Name = name;
		finish.Material = material;
		finish.Red = red;
		finish.Green = green;
		finish.Blue = blue;
		finish.Metalness = metalness;
		_all.Add( finish );
		return finish;
	}
}
