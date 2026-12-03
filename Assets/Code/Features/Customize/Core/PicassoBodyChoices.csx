/// <summary>
/// Which body-group choices are looks, and which hide their part (no name, or named as nothing: "none", "hidden",
/// "off", …). A group with a hiding choice offers it once, as None (the owner's ask, 2026-12-03: take a body group
/// off the character); the looks are the rest.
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
