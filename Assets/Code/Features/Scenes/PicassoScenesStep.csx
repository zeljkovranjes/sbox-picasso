/// <summary>
/// One step of the editor's own undo (Ctrl+Z / Ctrl+Y, yours only): its words and, per object it touched, what was done
/// ("move", "set", "text" with its field, "spawn", "delete", "map") with the record before and after. An object made
/// again by an undo gets a new key; <see cref="Remap"/> follows it in every step.
/// </summary>
public sealed class PicassoScenesStep
{
	public string Label { get; set; } = "";
	public string SceneId { get; set; } = "";
	public List<string> Keys { get; set; } = new List<string>();
	public List<string> Ops { get; set; } = new List<string>();
	public List<string> Fields { get; set; } = new List<string>();
	public List<string> Befores { get; set; } = new List<string>();
	public List<string> Afters { get; set; } = new List<string>();

	public void Add( string key, string op, string field, string before, string after )
	{
		Keys.Add( key ?? "" );
		Ops.Add( op ?? "" );
		Fields.Add( field ?? "" );
		Befores.Add( before ?? "" );
		Afters.Add( after ?? "" );
	}

	public void Remap( string from, string to )
	{
		for ( int i = 0; i < Keys.Count; i++ )
			if ( Keys[i] == from ) Keys[i] = to;
	}
}
