/// <summary>What a share holds, readable for a moderator: an effect's code as written, else its JSON, cut to a length that draws.</summary>
public static class PicassoModerationPreview
{
	const int Most = 6000;

	public static string Readable( string item )
	{
		if ( string.IsNullOrEmpty( item ) ) return "(empty)";
		var text = item;
		try
		{
			var node = JsonNode.Parse( item );
			if ( node is JsonObject json && json["Source"] is not null )
			{
				var source = json["Source"].ToString();
				if ( !string.IsNullOrEmpty( source ) ) text = source;
			}
		}
		catch ( System.Exception )
		{
			// Not JSON: shown as it came
		}
		return text.Length > Most ? text.Substring( 0, Most ) + "\n… (" + (text.Length - Most) + " more characters)" : text;
	}
}
