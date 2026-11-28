/// <summary>
/// One sprite or trail layer a script makes at its top (<c>var sparks = Sprite();</c>) and the shader its code gives it,
/// as the Effects page's shader picker reads it (<see cref="PicassoFxShaderPicks"/>).
/// </summary>
public sealed class PicassoFxShaderPick
{
	/// <summary>The layer's name in the script.</summary>
	public string Layer { get; set; } = "";
	/// <summary>"Sprite" or "Trail".</summary>
	public string Kind { get; set; } = "Sprite";
	/// <summary>The shader the script sets (<see cref="PicassoFxShaders"/>; Default when it sets none, or names none).</summary>
	public int Shader { get; set; }
	/// <summary>Whether the code decides it some other way than one plain line at the top (in a function, from a variable, twice): the picker then leaves it to the code.</summary>
	public bool SetInCode { get; set; }
}
