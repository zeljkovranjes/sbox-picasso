/// <summary>
/// Names a model's finger bones the way the citizen and every Sandbox weapon view model name theirs
/// ("finger_index_meta_R", "finger_index_0_R" … "finger_thumb_2_R"), so a picked model's own fingers can follow the
/// weapon's in first person. Each chain hanging off the hand is one finger, told apart by its names: "thumb", "index",
/// "middle", "ring", "pinky" (or "pinkie", "little"), or Valve's "Finger0" (thumb) to "Finger4" (pinky). A bone with
/// "meta" in its name is the finger's palm bone; the next three are its segments. Chains it can't tell are left out.
/// Engine-free.
/// </summary>
public sealed class PicassoViewModelFingers
{
	const int Segments = 3;

	string[] _digits = new string[] { "thumb", "index", "middle", "ring", "pinky" };

	/// <summary>
	/// The citizen name of every bone under <paramref name="hand"/> that is a finger ("" for the rest), by bone index,
	/// for a model whose bones are <paramref name="names"/> with parents <paramref name="parents"/> (-1: none);
	/// <paramref name="side"/> is "L" or "R".
	/// </summary>
	public List<string> Match( List<string> names, List<int> parents, int hand, string side )
	{
		var found = new List<string>();
		for ( int i = 0; i < names.Count; i++ ) found.Add( "" );
		if ( hand < 0 || hand >= names.Count ) return found;

		for ( int child = 0; child < names.Count; child++ )
		{
			if ( parents[child] != hand ) continue;
			var chain = Chain( names, parents, child );
			var digit = "";
			foreach ( var bone in chain )
			{
				digit = DigitOf( names[bone] );
				if ( digit != "" ) break;
			}
			if ( digit == "" ) continue;

			var segment = 0;
			for ( int k = 0; k < chain.Count && segment < Segments; k++ )
			{
				var bone = chain[k];
				var lower = names[bone].ToLowerInvariant();
				if ( k == 0 && lower.Contains( "meta" ) && digit != "thumb" )
				{
					found[bone] = "finger_" + digit + "_meta_" + side;
					continue;
				}
				found[bone] = "finger_" + digit + "_" + segment + "_" + side;
				segment++;
			}
		}
		return found;
	}

	/// <summary>"thumb", "index", "middle", "ring", "pinky" or "" for a bone named <paramref name="name"/>.</summary>
	public string DigitOf( string name )
	{
		var lower = (name ?? "").ToLowerInvariant();
		foreach ( var digit in _digits )
			if ( lower.Contains( digit ) ) return digit;
		if ( lower.Contains( "pinkie" ) || lower.Contains( "little" ) ) return "pinky";

		// Valve's bipeds: Finger0 is the thumb, Finger4 the pinky (Finger01, Finger02 its segments)
		var at = lower.LastIndexOf( "finger" );
		if ( at < 0 || at + 6 >= lower.Length ) return "";
		var number = lower[at + 6] - '0';
		if ( number < 0 || number >= _digits.Length ) return "";
		return _digits[number];
	}

	// A finger from its first bone down: each bone's first child, as far as it goes
	static List<int> Chain( List<string> names, List<int> parents, int first )
	{
		var chain = new List<int>();
		var at = first;
		while ( at >= 0 && chain.Count < 8 )
		{
			chain.Add( at );
			var next = -1;
			for ( int i = 0; i < names.Count; i++ )
			{
				if ( parents[i] != at ) continue;
				next = i;
				break;
			}
			at = next;
		}
		return chain;
	}
}
