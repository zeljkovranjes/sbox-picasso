/// <summary>
/// One statement of item code (see <see cref="PicassoItemCode"/>), taken apart:
/// <c>Skin.Finish = "Gold";</c> is Target "Skin", Field "Finish", Value <c>"Gold"</c>;
/// <c>Part( "Barrel" ).Color = …;</c> (or <c>Skin.Part( "Barrel" ).Color</c>) is Target "Part", PartName "Barrel";
/// <c>Effects.Add( "Halo" );</c> is Target "Effects", Field "Add", Value <c>"Halo"</c>, IsCall;
/// <c>Sticker( "Holo" ).At( … ).Size( … );</c> is Target "Sticker", read whole from <see cref="Text"/>.
/// A statement that isn't item code, read with <see cref="PicassoItemCode.Scripts"/> on, is <see cref="IsScript"/>.
/// </summary>
public sealed class PicassoItemCodeStatement
{
	/// <summary>The line it starts on, from 1.</summary>
	public int Line { get; set; }

	/// <summary>Where it starts in the code: the index of its first character.</summary>
	public int Start { get; set; }

	/// <summary>Where it ends in the code: the index just past its last character (its ';' included).</summary>
	public int End { get; set; }

	/// <summary>Its code as written, comments left out, trimmed, without the ending ';'.</summary>
	public string Text { get; set; } = "";

	public string Target { get; set; } = "";
	public string PartName { get; set; } = "";
	public string Field { get; set; } = "";

	/// <summary>The value's code as written (after "=", or the call's argument), trimmed.</summary>
	public string Value { get; set; } = "";

	public bool IsCall { get; set; }

	/// <summary>Whether it isn't item code: script, kept as written.</summary>
	public bool IsScript { get; set; }
}
