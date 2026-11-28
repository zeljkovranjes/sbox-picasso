/// <summary>
/// Pages of a list the server hands out with keyset cursors: each answer carries the cursor of the next page ("" at
/// the end), so going back means remembering where every earlier page started. <see cref="Cursor"/> is what to ask
/// for the page shown; <see cref="Answered"/> keeps the next one's cursor. Plain data.
/// </summary>
public sealed class PicassoModerationPages
{
	// Where each page up to the one shown starts ("" for the first)
	List<string> _starts = new List<string> { "" };
	string _next = "";

	/// <summary>The page shown, from 0.</summary>
	public int Page => _starts.Count - 1;

	/// <summary>The cursor to ask for the page shown.</summary>
	public string Cursor => _starts[_starts.Count - 1];

	/// <summary>Whether there is a page after this one.</summary>
	public bool HasNext => _next != "";

	public bool HasPrevious => _starts.Count > 1;

	/// <summary>The page shown was answered: <paramref name="next"/> is the server's cursor of the page after it.</summary>
	public void Answered( string next )
	{
		_next = next ?? "";
	}

	/// <summary>Turns to the next page; false at the end.</summary>
	public bool Forward()
	{
		if ( _next == "" ) return false;
		_starts.Add( _next );
		_next = "";
		return true;
	}

	/// <summary>Turns back a page; false on the first.</summary>
	public bool Back()
	{
		if ( _starts.Count <= 1 ) return false;
		_starts.RemoveAt( _starts.Count - 1 );
		_next = "";
		return true;
	}

	/// <summary>Back to the first page (a new search).</summary>
	public void Reset()
	{
		_starts.Clear();
		_starts.Add( "" );
		_next = "";
	}
}
