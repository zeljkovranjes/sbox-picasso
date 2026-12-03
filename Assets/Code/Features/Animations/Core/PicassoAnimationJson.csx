/// <summary>
/// A JSON value, as much of JSON as a pasted glTF needs: objects, arrays, texts, numbers, true, false and null. Read
/// by <see cref="PicassoAnimationJsonReader"/> (a slice at a time), or all at once with <see cref="Parse"/>.
/// Engine-free.
/// </summary>
public sealed class PicassoAnimationJson
{
	public const int Null = 0;
	public const int Bool = 1;
	public const int Number = 2;
	public const int Text = 3;
	public const int Array = 4;
	public const int Object = 5;

	public int Kind { get; set; }
	public double Value { get; set; }
	public string Words { get; set; } = "";
	public List<PicassoAnimationJson> Items { get; set; } = new List<PicassoAnimationJson>();
	public List<string> Keys { get; set; } = new List<string>();

	/// <summary>The member <paramref name="key"/> of an object, or null.</summary>
	public PicassoAnimationJson Get( string key )
	{
		if ( Kind != Object ) return null;
		var at = Keys.IndexOf( key );
		return at < 0 ? null : Items[at];
	}

	/// <summary>Item <paramref name="index"/> of an array, or null.</summary>
	public PicassoAnimationJson At( int index ) => Kind == Array && index >= 0 && index < Items.Count ? Items[index] : null;

	public int Count => Items.Count;

	/// <summary>Member <paramref name="key"/> as a number, else <paramref name="otherwise"/>.</summary>
	public double NumberOf( string key, double otherwise )
	{
		var value = Get( key );
		return value is not null && value.Kind == Number ? value.Value : otherwise;
	}

	/// <summary>Member <paramref name="key"/> as text, else "".</summary>
	public string TextOf( string key )
	{
		var value = Get( key );
		return value is not null && value.Kind == Text ? value.Words : "";
	}

	/// <summary>Reads <paramref name="text"/> at once; null when it isn't JSON.</summary>
	public static PicassoAnimationJson Parse( string text )
	{
		var reader = new PicassoAnimationJsonReader( text );
		reader.RunAll();
		return reader.Failed ? null : reader.Root;
	}
}
