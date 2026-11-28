/// <summary>
/// The saved effects an effect may blend (<c>Effect.Blend( "calm", "rage", amount )</c>), by name: the wearer's own,
/// found once when the effect is built (yours from your library; another player's from the scripts their effect brought
/// with it, see <see cref="PicassoFxGearBlendText"/>). Never anything looked up while it plays.
/// </summary>
public sealed class PicassoFxGearSources
{
	Dictionary<string, string> _sources = new Dictionary<string, string>();

	/// <summary>Whether the effect and the two it blends are, written together, past <see cref="PicassoFxCompiler.MaxSourceLength"/> (then nothing blends).</summary>
	public bool TooLong { get; set; }

	/// <summary>How long they are together (characters), for the message.</summary>
	public int Length { get; set; }

	public int Count => _sources.Count;

	/// <summary>Keeps <paramref name="source"/> as the saved effect called <paramref name="name"/>.</summary>
	public void Put( string name, string source )
	{
		var key = PicassoFxGearMatch.Clean( name );
		if ( key == "" || source is null ) return;
		_sources[key] = source;
	}

	/// <summary>The script of the saved effect called <paramref name="name"/> (case and spaces aside), or null.</summary>
	public string Of( string name )
	{
		var key = PicassoFxGearMatch.Clean( name );
		return _sources.ContainsKey( key ) ? _sources[key] : null;
	}
}
