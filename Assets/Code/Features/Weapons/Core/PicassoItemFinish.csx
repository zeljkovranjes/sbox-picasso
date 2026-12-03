/// <summary>
/// A finish an item's paint can use, like the stock Gold: an engine material to start from (shiny, plain, or see-through
/// glass), coloured, made as metal, as rough and as self-lit as you like. Your own finishes are kept as their code
/// (<see cref="Source"/>, read by <see cref="PicassoItemFinishSource"/>); the stock and preset ones are built in.
/// </summary>
public sealed class PicassoItemFinish
{
	public const string Shiny = "Shiny";
	public const string Plain = "Plain";
	public const string Glass = "Glass";

	/// <summary>Its name, unique among stock, preset and your own finishes: what skins call it by.</summary>
	public string Name { get; set; } = "";

	/// <summary>Its code (your own finishes); what the fields below are read from.</summary>
	public string Source { get; set; } = "";

	/// <summary>The material it starts from: <see cref="Shiny"/>, <see cref="Plain"/> or <see cref="Glass"/>.</summary>
	public string Base { get; set; } = Shiny;

	/// <summary>Its own colour, "#rrggbb", until a skin colours it.</summary>
	public string Colour { get; set; } = "#ffffff";

	/// <summary>How metal it is, 0 to 1.</summary>
	public float Metalness { get; set; } = 1f;

	/// <summary>How rough it is, 0 (mirror) to 1; below 0 keeps the base material's own.</summary>
	public float Roughness { get; set; } = -1f;

	/// <summary>How much it lights itself in its colour, 0 (not) to 1 (a neon tube).</summary>
	public float Glow { get; set; }

	/// <summary>Iridescence, holographic foil, a layer and a motion (Features/Finishes): drawn by the finish shader when any is set.</summary>
	public PicassoFinishExtras Extras { get; set; } = new PicassoFinishExtras();

	/// <summary>Whether it is built in (stock or preset: never saved or shared).</summary>
	public bool IsStock { get; set; }

	/// <summary>Sets every field from <paramref name="other"/> but the name and code.</summary>
	public void CopyLook( PicassoItemFinish other )
	{
		Base = other.Base;
		Colour = other.Colour;
		Metalness = other.Metalness;
		Roughness = other.Roughness;
		Glow = other.Glow;
		Extras.CopyFrom( other.Extras );
	}

	/// <summary>Text telling this finish's look from another's, for sharing what draws it.</summary>
	public string Key() => Base + "|" + Colour + "|" + Metalness + "|" + Roughness + "|" + Glow + "|" + Extras.Key();
}
