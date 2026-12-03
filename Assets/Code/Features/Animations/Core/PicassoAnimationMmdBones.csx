/// <summary>
/// The standard MMD body bones an MMD motion (<see cref="PicassoAnimationVmd"/>) moves: each one's name as the file
/// writes it (Shift-JIS bytes), its parent, its rest place on a standard MMD model (MMD units, about 8 cm; left-handed,
/// Y up, facing -Z, the model's left at +X, arms 40 degrees down) and the joint it becomes in the source
/// (Mixamo's names, so the armature reading finds them; "" for bones folded into others: the motion's world turns
/// carry them). Parents come before children. Engine-free.
/// </summary>
public sealed class PicassoAnimationMmdBones
{
	public const int Root = 0;
	public const int Lower = 4;
	public const int LegL = 22;
	public const int KneeL = 23;
	public const int AnkleL = 24;
	public const int ToeL = 25;
	public const int LegR = 26;
	public const int KneeR = 27;
	public const int AnkleR = 28;
	public const int ToeR = 29;
	public const int IkL = 30;
	public const int IkR = 31;

	/// <summary>The bone's Japanese name (docs, checks).</summary>
	public List<string> Names { get; private set; } = new List<string>();
	/// <summary>Its name's Shift-JIS bytes; empty for a bone of Picasso's own (the chest between the upper body and neck).</summary>
	public List<byte[]> Codes { get; private set; } = new List<byte[]>();
	public List<int> Parents { get; private set; } = new List<int>();
	public List<Vector3> Rests { get; private set; } = new List<Vector3>();
	/// <summary>The source joint it becomes, "" for none.</summary>
	public List<string> Joints { get; private set; } = new List<string>();

	public int Count => Names.Count;

	public PicassoAnimationMmdBones()
	{
		Add( "全ての親", "915382c482cc9065", -1, 0f, 0f, 0f, "" );
		Add( "センター", "835a8393835e815b", 0, 0f, 8f, 0f, "" );
		Add( "グルーブ", "834f838b815b8375", 1, 0f, 8.2f, 0f, "" );
		Add( "腰", "8d98", 2, 0f, 11f, 0f, "" );
		Add( "下半身", "89ba94bc9067", 3, 0f, 11.3f, 0f, "Hips" );
		Add( "上半身", "8fe394bc9067", 3, 0f, 11.3f, 0f, "Spine" );
		Add( "上半身2", "8fe394bc906732", 5, 0f, 12.6f, 0f, "Spine1" );
		Add( "胸", "", 6, 0f, 13.9f, 0f, "Spine2" );
		Add( "首", "8ef1", 7, 0f, 15.2f, 0f, "Neck" );
		Add( "頭", "93aa", 8, 0f, 16f, 0f, "Head" );
		Arm( "8db6", 1f, "Left" );
		Arm( "8945", -1f, "Right" );
		Leg( "8db6", 1f, "Left" );
		Leg( "8945", -1f, "Right" );
		Add( "左足ＩＫ", "8db691ab8268826a", 0, 0.95f, 1.2f, 0.2f, "" );
		Add( "右足ＩＫ", "894591ab8268826a", 0, -0.95f, 1.2f, 0.2f, "" );
	}

	// 肩 腕 腕捩 ひじ 手捩 手首 on one side (side's first character's bytes; x's sign)
	void Arm( string side, float x, string joint )
	{
		var j = side == "8db6" ? "左" : "右";
		var chest = 7;
		var shoulder = Count;
		Add( j + "肩", side + "8ca8", chest, 0.25f * x, 15f, 0f, joint + "Shoulder" );
		Add( j + "腕", side + "9872", shoulder, 1.1f * x, 14.9f, 0f, joint + "Arm" );
		Add( j + "腕捩", side + "98729d80", shoulder + 1, 2.02f * x, 14.13f, 0f, "" );
		Add( j + "ひじ", side + "82d082b6", shoulder + 2, 2.94f * x, 13.36f, 0f, joint + "ForeArm" );
		Add( j + "手捩", side + "8ee89d80", shoulder + 3, 3.82f * x, 12.62f, 0f, "" );
		Add( j + "手首", side + "8ee88ef1", shoulder + 4, 4.7f * x, 11.88f, 0f, joint + "Hand" );
	}

	// 足 ひざ 足首 つま先 on one side, under the lower body; the knee a little forward so a straight leg still knows
	// which way it bends
	void Leg( string side, float x, string joint )
	{
		var j = side == "8db6" ? "左" : "右";
		var leg = Count;
		Add( j + "足", side + "91ab", Lower, 0.95f * x, 10.4f, 0f, joint + "UpLeg" );
		Add( j + "ひざ", side + "82d082b4", leg, 0.95f * x, 5.9f, -0.1f, joint + "Leg" );
		Add( j + "足首", side + "91ab8ef1", leg + 1, 0.95f * x, 1.2f, 0.2f, joint + "Foot" );
		Add( j + "つま先", side + "82c282dc90e6", leg + 2, 0.95f * x, 0f, -1.4f, joint + "ToeBase" );
	}

	void Add( string name, string hex, int parent, float x, float y, float z, string joint )
	{
		var code = new byte[hex.Length / 2];
		for ( int i = 0; i < code.Length; i++ ) code[i] = (byte)(Hex( hex[i * 2] ) * 16 + Hex( hex[i * 2 + 1] ));
		Names.Add( name );
		Codes.Add( code );
		Parents.Add( parent );
		Rests.Add( new Vector3( x, y, z ) );
		Joints.Add( joint );
	}

	static int Hex( char c ) => c >= 'a' ? c - 'a' + 10 : c - '0';

	/// <summary>
	/// The bone whose name fills the <paramref name="length"/>-byte field at <paramref name="at"/> in
	/// <paramref name="bytes"/> (its Shift-JIS bytes, then a 0 or the field's end), or -1. <paramref name="hint"/> is
	/// tried first (a file's keys of one bone come together).
	/// </summary>
	public int Match( byte[] bytes, int at, int length, int hint )
	{
		if ( hint >= 0 && Is( hint, bytes, at, length ) ) return hint;
		for ( int b = 0; b < Codes.Count; b++ )
			if ( b != hint && Is( b, bytes, at, length ) ) return b;
		return -1;
	}

	bool Is( int bone, byte[] bytes, int at, int length )
	{
		var code = Codes[bone];
		var n = code.Length;
		if ( n == 0 || n > length || bytes[at] != code[0] ) return false;
		for ( int k = 1; k < n; k++ )
			if ( bytes[at + k] != code[k] ) return false;
		return n == length || bytes[at + n] == 0;
	}
}
