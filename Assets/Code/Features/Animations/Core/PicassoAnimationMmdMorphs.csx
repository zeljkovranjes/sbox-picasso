/// <summary>
/// The common MMD face morphs an MMD motion (<see cref="PicassoAnimationVmd"/>) keys and the Picasso face shapes
/// (<see cref="PicassoAnimationFaces"/>) each one becomes, at a weight: the eyes (まばたき blink, 笑い, the winks,
/// じと目...), the mouth's vowels for lip sync (あ い う え お) and the mouth's and brows' moods (ω, ∧, にやり, 困る,
/// 怒り...). Morphs not listed are skipped. Engine-free.
/// </summary>
public sealed class PicassoAnimationMmdMorphs
{
	/// <summary>The morph's Japanese name (docs, checks).</summary>
	public List<string> Names { get; private set; } = new List<string>();
	/// <summary>Its name's Shift-JIS bytes.</summary>
	public List<byte[]> Codes { get; private set; } = new List<byte[]>();
	/// <summary>The shapes it moves: shape, then weight, for each (two shapes at most).</summary>
	public List<int> FirstShapes { get; private set; } = new List<int>();
	public List<float> FirstWeights { get; private set; } = new List<float>();
	public List<int> SecondShapes { get; private set; } = new List<int>();
	public List<float> SecondWeights { get; private set; } = new List<float>();

	public int Count => Names.Count;

	public PicassoAnimationMmdMorphs()
	{
		Add( "まばたき", "82dc82ce82bd82ab", "blink", 1f, "", 0f );
		Add( "笑い", "8fce82a2", "blink", 0.8f, "smile", 0.3f );
		Add( "ウィンク", "834583428393834e", "blink_L", 1f, "", 0f );
		Add( "ウィンク右", "834583428393834e8945", "blink_R", 1f, "", 0f );
		Add( "ウィンク２", "834583428393834e8251", "blink_L", 1f, "smile", 0.2f );
		Add( "ｳｨﾝｸ２右", "b3a8ddb882518945", "blink_R", 1f, "smile", 0.2f );
		Add( "はぅ", "82cd82a3", "wince", 1f, "blink", 0.8f );
		Add( "じと目", "82b682c696da", "blink", 0.4f, "", 0f );
		Add( "なごみ", "82c882b282dd", "blink", 0.6f, "smile", 0.2f );
		Add( "びっくり", "82d182c182ad82e8", "surprise", 0.6f, "", 0f );
		Add( "あ", "82a0", "a", 1f, "", 0f );
		Add( "あ２", "82a08251", "a", 1f, "", 0f );
		Add( "い", "82a2", "i", 1f, "", 0f );
		Add( "う", "82a4", "u", 1f, "", 0f );
		Add( "え", "82a6", "e", 1f, "", 0f );
		Add( "お", "82a8", "o", 1f, "", 0f );
		Add( "▲", "81a3", "open", 0.6f, "", 0f );
		Add( "∧", "81c8", "frown", 0.6f, "", 0f );
		Add( "ω", "83d6", "smile", 0.6f, "pout", 0.2f );
		Add( "にやり", "82c982e282e8", "smile", 0.6f, "", 0f );
		Add( "口角上げ", "8cfb8a708fe382b0", "smile", 0.5f, "", 0f );
		Add( "口角下げ", "8cfb8a7089ba82b0", "frown", 0.5f, "", 0f );
		Add( "真面目", "905e96ca96da", "angry", 0.4f, "", 0f );
		Add( "困る", "8da282e9", "sad", 1f, "", 0f );
		Add( "怒り", "937b82e8", "angry", 1f, "", 0f );
		Add( "上", "8fe3", "surprise", 0.5f, "", 0f );
		Add( "下", "89ba", "frown", 0.3f, "", 0f );
		Add( "にこり", "82c982b182e8", "smile", 0.3f, "", 0f );
	}

	void Add( string name, string hex, string first, float firstWeight, string second, float secondWeight )
	{
		var code = new byte[hex.Length / 2];
		for ( int i = 0; i < code.Length; i++ ) code[i] = (byte)(Hex( hex[i * 2] ) * 16 + Hex( hex[i * 2 + 1] ));
		Names.Add( name );
		Codes.Add( code );
		FirstShapes.Add( PicassoAnimationFaces.IndexOf( first ) );
		FirstWeights.Add( firstWeight );
		SecondShapes.Add( second == "" ? -1 : PicassoAnimationFaces.IndexOf( second ) );
		SecondWeights.Add( secondWeight );
	}

	static int Hex( char c ) => c >= 'a' ? c - 'a' + 10 : c - '0';

	/// <summary>The morph whose name fills the 15-byte field at <paramref name="at"/> in <paramref name="bytes"/>, or -1.</summary>
	public int Match( byte[] bytes, int at )
	{
		for ( int m = 0; m < Codes.Count; m++ )
		{
			var code = Codes[m];
			var n = code.Length;
			if ( bytes[at] != code[0] ) continue;
			var same = true;
			for ( int k = 1; k < n && same; k++ ) same = bytes[at + k] == code[k];
			if ( same && (n == 15 || bytes[at + n] == 0) ) return m;
		}
		return -1;
	}
}
