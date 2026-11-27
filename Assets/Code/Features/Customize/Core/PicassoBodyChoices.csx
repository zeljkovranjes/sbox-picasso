/// <summary>
/// Which body-group choices are looks you may pick. A choice that hides its part (no name, or named as nothing:
/// "none", "hidden", "off", …) is never offered: nobody can make a part of their character invisible.
/// </summary>
public sealed class PicassoBodyChoices
{
	string[] _hiding = new string[] { "none", "hidden", "hide", "off", "empty", "invisible", "nothing", "blank" };

	/// <summary>Whether the choice called <paramref name="name"/> shows its part.</summary>
	public bool Shows( string name )
	{
		if ( string.IsNullOrWhiteSpace( name ) ) return false;

		// Word by word: "hands_none" hides, "nonexistent_hat" doesn't count
		foreach ( var word in name.ToLowerInvariant().Split( '_', '-', ' ', '.' ) )
			foreach ( var hiding in _hiding )
				if ( word == hiding ) return false;
		return true;
	}
}
