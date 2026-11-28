/// <summary>A fake finish lookup for <see cref="PicassoFxCraftTests"/>: the finishes' colours put, by name.</summary>
public sealed class PicassoFxCraftTestFinishes : PicassoFxCraftFinishes
{
	List<string> _names = new List<string>();
	List<string> _colours = new List<string>();

	public void Put( string name, string colour )
	{
		_names.Add( name );
		_colours.Add( colour );
	}

	public override string ColourOf( string name )
	{
		var at = _names.IndexOf( name );
		return at < 0 ? "" : _colours[at];
	}
}
