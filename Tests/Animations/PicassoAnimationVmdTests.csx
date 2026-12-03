/// <summary>
/// Engine-free checks of MMD motions (<see cref="PicassoAnimationVmd"/>): small VMD files built byte by byte here
/// (Shift-JIS bone and morph names, floats, MMD's interpolation bytes), as base64, read and retargeted onto the
/// citizen-like rest. The left arm raised, a foot lifted by leg IK, the center's travel, blinks and vowels as face
/// tracks, the Bezier curves, the old header, the 30 s cut and refusals. Also face tracks in the code itself.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAnimationVmdTests
{
	// Shift-JIS names
	const string ArmL = "8db69872";
	const string Upper = "8fe394bc9067";
	const string Hair = "94af";
	const string IkL = "8db691ab8268826a";
	const string Center = "835a8393835e815b";
	const string Blink = "82dc82ce82bd82ab";
	const string A = "82a0";
	// The MMD rest's hip height (lower body 11.3, ankles 1.2)
	const float MmdHips = 10.1f;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Curves( failures );
		Arm( failures );
		Ik( failures );
		Travel( failures );
		Faces( failures );
		OldHeader( failures );
		Cut( failures );
		Refusals( failures );
		FaceCode( failures );
		return failures;
	}

	static void Curves( List<string> failures )
	{
		var linear = Curve( 20, 20, 107, 107 );
		if ( MathF.Abs( PicassoAnimationVmdTrack.Curve( linear, 0, 0.5f ) - 0.5f ) > 0.001f ) failures.Add( "A straight MMD curve wasn't even at its half" );
		var ease = Curve( 64, 0, 64, 127 );
		var early = PicassoAnimationVmdTrack.Curve( ease, 3, 0.25f );
		var half = PicassoAnimationVmdTrack.Curve( ease, 3, 0.5f );
		if ( early >= 0.2f ) failures.Add( "An eased MMD curve didn't start slow: " + early );
		if ( MathF.Abs( half - 0.5f ) > 0.02f ) failures.Add( "A symmetric eased MMD curve wasn't halfway at its half: " + half );
	}

	// Frame 0 the rest; frame 30 the left arm turned 130 about Z (from 40 down to straight up); a hair key skipped
	static void Arm( List<string> failures )
	{
		var keys = new List<byte>();
		Key( keys, ArmL, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		Key( keys, Hair, 0, 0f, 0f, 0f, 0f, 0f, 0.5f, 0.866f );
		Key( keys, Upper, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		Key( keys, ArmL, 30, 0f, 0f, 0f, 0f, 0f, 0.9063f, 0.4226f );
		var text = File( "0002", keys, 4, new List<byte>(), 0 );
		if ( PicassoAnimationImport.Detect( text ) != PicassoAnimationImport.Vmd ) failures.Add( "An MMD motion wasn't told apart" );
		var import = Convert( text, "MMD arm", failures );
		if ( import is null ) return;
		if ( import.Format != PicassoAnimationImport.Vmd || import.Skeleton != "" ) failures.Add( "The MMD motion read as " + import.Skeleton + " " + import.Format );
		var clip = import.Clip;
		if ( MathF.Abs( clip.Seconds - 1f ) > 0.01f ) failures.Add( "The MMD arm lasted " + clip.Seconds );
		if ( !import.Code.Contains( "From an MMD motion" ) ) failures.Add( "The MMD code's note didn't say MMD" );
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];
		clip.Loop = false;
		// The MMD rest's arms, 40 degrees down to each side, as the take has them
		var down = new Vector3( 0f, 0.766f, -0.643f );
		clip.Sample( 0f, turns );
		var arm = Limb( rest, turns, PicassoAnimationBones.UpperArmL );
		if ( (arm - down).Length > 0.05f ) failures.Add( "MMD frame 0: the left arm wasn't 40 degrees down to the left: " + arm );
		clip.Sample( 1f, turns );
		arm = Limb( rest, turns, PicassoAnimationBones.UpperArmL );
		if ( (arm - new Vector3( 0f, 0f, 1f )).Length > 0.05f ) failures.Add( "MMD at 1 s: the left arm wasn't straight up: " + arm );
		var right = Limb( rest, turns, PicassoAnimationBones.UpperArmR );
		if ( (right - new Vector3( 0f, -0.766f, -0.643f )).Length > 0.05f ) failures.Add( "MMD at 1 s: the right arm moved: " + right );
	}

	// The left foot's IK bone lifted 3 units at frame 30: the knee bends forward and the ankle rises
	static void Ik( List<string> failures )
	{
		var keys = new List<byte>();
		Key( keys, IkL, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		Key( keys, IkL, 30, 0f, 3f, 0f, 0f, 0f, 0f, 1f );
		var import = Convert( File( "0002", keys, 2, new List<byte>(), 0 ), "MMD leg IK", failures );
		if ( import is null ) return;
		var clip = import.Clip;
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];
		clip.Sample( 0f, turns );
		var before = PicassoAnimationCodeTests.Places( rest, turns );
		var thigh0 = Limb( rest, turns, PicassoAnimationBones.ThighL );
		clip.Sample( 1f, turns );
		var after = PicassoAnimationCodeTests.Places( rest, turns );
		var thigh = Limb( rest, turns, PicassoAnimationBones.ThighL );
		var calf = Limb( rest, turns, PicassoAnimationBones.CalfL );
		if ( thigh.x < thigh0.x + 0.2f ) failures.Add( "MMD IK: the left knee didn't come forward: thigh " + thigh0 + " to " + thigh );
		if ( calf.x > thigh.x ) failures.Add( "MMD IK: the left shin didn't fold back under the knee: " + calf );
		var rise = (after[PicassoAnimationBones.AnkleL].z - after[PicassoAnimationBones.Pelvis].z) - (before[PicassoAnimationBones.AnkleL].z - before[PicassoAnimationBones.Pelvis].z);
		var want = 3f / MmdHips * rest.Height;
		if ( MathF.Abs( rise - want ) > want * 0.2f ) failures.Add( "MMD IK: the left ankle rose " + rise + ", not about " + want );
		var otherThigh = Limb( rest, turns, PicassoAnimationBones.ThighR );
		if ( (otherThigh - rest.Direction( PicassoAnimationBones.ThighR )).Length > 0.05f ) failures.Add( "MMD IK: the right leg moved: " + otherThigh );
	}

	// The center 2 units forward (MMD's -Z) at frame 30: the pelvis travels forward, scaled by the hip heights
	static void Travel( List<string> failures )
	{
		var keys = new List<byte>();
		Key( keys, Center, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		Key( keys, Center, 30, 0f, 0f, -2f, 0f, 0f, 0f, 1f );
		var import = Convert( File( "0002", keys, 2, new List<byte>(), 0 ), "MMD center", failures );
		if ( import is null ) return;
		var clip = import.Clip;
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];
		clip.Travel = true;
		clip.Sample( 1f, turns );
		var want = 2f / MmdHips * rest.Height;
		if ( MathF.Abs( clip.Root.x - want ) > want * 0.15f || MathF.Abs( clip.Root.y ) > 0.3f ) failures.Add( "MMD center: the pelvis moved " + clip.Root + ", not about " + want + " forward" );
	}

	// まばたき 0 at frame 0, 1 at frame 15, 0 at frame 30; あ 1 at frame 30
	static void Faces( List<string> failures )
	{
		var keys = new List<byte>();
		Key( keys, Upper, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		var morphs = new List<byte>();
		Morph( morphs, Blink, 0, 0f );
		Morph( morphs, Blink, 15, 1f );
		Morph( morphs, Blink, 30, 0f );
		Morph( morphs, A, 0, 0f );
		Morph( morphs, A, 30, 1f );
		Morph( morphs, Hair, 10, 1f );
		var import = Convert( File( "0002", keys, 1, morphs, 6 ), "MMD face", failures );
		if ( import is null ) return;
		var clip = import.Clip;
		if ( clip.Faces[PicassoAnimationFaces.Blink] is null || clip.Faces[PicassoAnimationFaces.IndexOf( "a" )] is null ) failures.Add( "MMD face: the blink or the vowel made no face track" );
		if ( !import.Code.Contains( "face blink" ) ) failures.Add( "MMD face: the code has no face blink" );
		var amounts = new float[PicassoAnimationFaces.Count];
		clip.SampleFaces( 0.5f, amounts );
		if ( MathF.Abs( amounts[PicassoAnimationFaces.Blink] - 1f ) > 0.05f ) failures.Add( "MMD face: the eyes weren't closed at 0.5 s: " + amounts[PicassoAnimationFaces.Blink] );
		clip.Loop = false;
		clip.SampleFaces( 1f, amounts );
		if ( MathF.Abs( amounts[PicassoAnimationFaces.IndexOf( "a" )] - 1f ) > 0.05f || amounts[PicassoAnimationFaces.Blink] > 0.05f ) failures.Add( "MMD face: at 1 s the mouth wasn't open on a, or the eyes not open" );
		if ( clip.FaceCount != 2 ) failures.Add( "MMD face: " + clip.FaceCount + " face tracks, not 2" );
	}

	// "Vocaloid Motion Data 0001": a 10-byte model name
	static void OldHeader( List<string> failures )
	{
		var keys = new List<byte>();
		Key( keys, ArmL, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		Key( keys, ArmL, 15, 0f, 0f, 0f, 0f, 0f, 0.9063f, 0.4226f );
		var import = Convert( File( "0001", keys, 2, new List<byte>(), -1 ), "An old MMD motion", failures );
		if ( import is not null && MathF.Abs( import.Clip.Seconds - 0.5f ) > 0.01f ) failures.Add( "The old MMD motion lasted " + import.Clip.Seconds );
	}

	// A key at 60 s: cut at 30 s, the arm halfway there; and the file as certutil writes it (lines, BEGIN and END)
	static void Cut( List<string> failures )
	{
		var keys = new List<byte>();
		Key( keys, ArmL, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		Key( keys, ArmL, 1800, 0f, 0f, 0f, 0f, 0f, 0.9063f, 0.4226f );
		Key( keys, ArmL, 2400, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		var flat = File( "0002", keys, 3, new List<byte>(), 0 );
		var wrapped = new System.Text.StringBuilder();
		wrapped.Append( "-----BEGIN CERTIFICATE-----\r\n" );
		for ( int i = 0; i < flat.Length; i += 64 ) wrapped.Append( flat.Substring( i, Math.Min( 64, flat.Length - i ) ) ).Append( "\r\n" );
		wrapped.Append( "-----END CERTIFICATE-----\r\n" );
		var text = wrapped.ToString();
		if ( PicassoAnimationImport.Detect( text ) != PicassoAnimationImport.Vmd ) failures.Add( "An MMD motion from certutil wasn't told apart" );
		var import = Convert( text, "A long MMD motion from certutil", failures );
		if ( import is null ) return;
		if ( MathF.Abs( import.Clip.Seconds - 30f ) > 0.01f ) failures.Add( "The long MMD motion lasted " + import.Clip.Seconds + ", not 30" );
		if ( !import.Code.Contains( "Cut to the first 30 seconds" ) ) failures.Add( "The long MMD motion's note didn't say it was cut" );
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];
		import.Clip.Sample( 30f, turns );
		var arm = Limb( rest, turns, PicassoAnimationBones.UpperArmL );
		// Half of 130 degrees up from 40 down: 25 degrees above level
		if ( (arm - new Vector3( 0f, 0.906f, 0.423f )).Length > 0.08f ) failures.Add( "The long MMD motion's arm at 30 s wasn't halfway up: " + arm );
	}

	static void Refusals( List<string> failures )
	{
		var keys = new List<byte>();
		Key( keys, ArmL, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		Key( keys, ArmL, 30, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		var cut = new PicassoAnimationImport( File( "0002", keys, 5, new List<byte>(), -1 ), PicassoAnimationRest.Standard(), "" );
		cut.RunAll();
		if ( !cut.Error.Contains( "cut off" ) ) failures.Add( "A cut-off MMD motion wasn't refused for it: " + cut.Error );
		var hair = new List<byte>();
		Key( hair, Hair, 0, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		var none = new PicassoAnimationImport( File( "0002", hair, 1, new List<byte>(), 0 ), PicassoAnimationRest.Standard(), "" );
		none.RunAll();
		if ( !none.Error.Contains( "no body bone" ) ) failures.Add( "An MMD motion of hair alone wasn't refused: " + none.Error );
		var junk = new PicassoAnimationImport( "Vm9jYWxvaWQgTW90aW9uIERhdGEgMDAwOQ==", PicassoAnimationRest.Standard(), "" );
		junk.RunAll();
		if ( junk.Error == "" ) failures.Add( "A VMD of an unknown version wasn't refused" );
	}

	// Face tracks written by hand: read, sampled, written back; mistakes said plainly; old code has no face
	static void FaceCode( List<string> failures )
	{
		var clip = PicassoAnimationCode.Read( "Animation \"Talk\"\nlength 1\nface a\n\t0 0\n\t0.5 1\n\t1 0\nface blink 0.2 1\n" );
		if ( !clip.IsGood ) failures.Add( "Face code didn't read: " + PicassoAnimationCode.Why( clip ) );
		else
		{
			var amounts = new float[PicassoAnimationFaces.Count];
			clip.Loop = false;
			clip.SampleFaces( 0.25f, amounts );
			if ( MathF.Abs( amounts[PicassoAnimationFaces.IndexOf( "a" )] - 0.5f ) > 0.01f ) failures.Add( "face a at 0.25 s was " + amounts[PicassoAnimationFaces.IndexOf( "a" )] );
			if ( MathF.Abs( amounts[PicassoAnimationFaces.Blink] - 1f ) > 0.001f ) failures.Add( "A one-key face blink didn't hold" );
			var again = PicassoAnimationCode.Read( PicassoAnimationCode.Write( clip, "", 1 ) );
			if ( !again.IsGood || again.FaceCount != 2 || again.Faces[PicassoAnimationFaces.IndexOf( "a" )].Count != 3 ) failures.Add( "Face code didn't come back from being written" );
		}
		var over = PicassoAnimationCode.Read( "Animation \"x\"\nface smile\n\t0 1.5\n" );
		if ( over.IsGood || !PicassoAnimationCode.Why( over ).Contains( "0 (none) to 1" ) ) failures.Add( "A face amount over 1 wasn't refused: " + PicassoAnimationCode.Why( over ) );
		var unknown = PicassoAnimationCode.Read( "Animation \"x\"\nface grin\n\t0 1\n" );
		if ( unknown.IsGood || !PicassoAnimationCode.Why( unknown ).Contains( "blink_L" ) ) failures.Add( "An unknown face shape wasn't refused with the list: " + PicassoAnimationCode.Why( unknown ) );
		var three = PicassoAnimationCode.Read( "Animation \"x\"\nface smile\n\t0 1 0 0\n" );
		if ( three.IsGood ) failures.Add( "A face key of four numbers wasn't refused" );
		// Every shape moves both the cartoon citizen's face and the human citizen's
		for ( int k = 0; k < PicassoAnimationFaces.Count; k++ )
		{
			var morphs = PicassoAnimationFaces.MorphsOf( k );
			var human = morphs.Contains( "jaw" + "Open" ) || morphs.Contains( "eyeBlink" ) || morphs.Contains( "mouth" ) || morphs.Contains( "brow" ) || morphs.Contains( "cheekPuff" );
			if ( !human ) failures.Add( "Face shape " + PicassoAnimationFaces.NameOf( k ) + " moves no human citizen morph" );
			if ( k >= 3 && !(morphs.Contains( "openjaw" ) || morphs.Contains( "lip" ) || morphs.Contains( "brow" ) || morphs.Contains( "cheekinflate" ) || morphs.Contains( "Lip" )) ) failures.Add( "Face shape " + PicassoAnimationFaces.NameOf( k ) + " moves no cartoon citizen morph" );
			var parts = morphs.Split( ' ' );
			if ( parts.Length % 2 != 0 ) failures.Add( "Face shape " + PicassoAnimationFaces.NameOf( k ) + "'s morphs aren't in pairs" );
		}
		// Other models' faces: VRM, MMD and plain names, matched without case or separators
		if ( PicassoAnimationFaces.Key( "Fcl_EYE_Close" ) != "fcleyeclose" || PicassoAnimationFaces.Key( "vrc.v_aa" ) != "vrcvaa" ) failures.Add( "Morph names weren't matched without case and separators" );
		var blinks = PicassoAnimationFaces.MorphsOf( PicassoAnimationFaces.Blink );
		if ( !blinks.Contains( "Fcl_EYE_Close" ) || !blinks.Contains( "まばたき" ) || !blinks.Contains( "blink" ) ) failures.Add( "Blink doesn't name the VRM and MMD blinks: " + blinks );
		var vowel = PicassoAnimationFaces.MorphsOf( PicassoAnimationFaces.IndexOf( "a" ) );
		if ( !vowel.Contains( "Fcl_MTH_A" ) || !vowel.Contains( "あ" ) || !vowel.Contains( " aa " ) ) failures.Add( "The vowel a doesn't name the VRM and MMD mouths: " + vowel );
		var old = PicassoAnimationCode.Read( PicassoAnimationDocs.Starter( "Wave" ) );
		if ( !old.IsGood || old.FaceCount != 0 ) failures.Add( "Code without a face changed reading" );
	}

	// ------------------------------------------------------------------ helpers

	static PicassoAnimationImport Convert( string text, string what, List<string> failures )
	{
		var job = new PicassoAnimationImport( text, PicassoAnimationRest.Standard(), "" );
		job.RunAll();
		if ( !job.Done || job.Error != "" )
		{
			failures.Add( what + " didn't convert: " + job.Error );
			return null;
		}
		if ( job.Clip is null || !job.Clip.IsGood )
		{
			failures.Add( what + "'s code didn't read back" );
			return null;
		}
		return job;
	}

	static Vector3 Limb( PicassoAnimationRest rest, Rotation[] turns, int bone )
	{
		var places = PicassoAnimationCodeTests.Places( rest, turns );
		return (places[PicassoAnimationBones.AimOf( bone )] - places[bone]).Normal;
	}

	// A VMD as base64: the header, a model name, the bone keys, then (morphCount >= 0) the morphs and empty camera,
	// light, shadow and IK sections
	static string File( string version, List<byte> keys, int keyCount, List<byte> morphs, int morphCount )
	{
		var bytes = new List<byte>();
		var head = "Vocaloid Motion Data " + version;
		for ( int i = 0; i < 30; i++ ) bytes.Add( i < head.Length ? (byte)head[i] : (byte)0 );
		var name = version == "0001" ? 10 : 20;
		for ( int i = 0; i < name; i++ ) bytes.Add( (byte)0 );
		Int( bytes, keyCount );
		bytes.AddRange( keys );
		if ( morphCount >= 0 )
		{
			Int( bytes, morphCount );
			bytes.AddRange( morphs );
			for ( int s = 0; s < 4; s++ ) Int( bytes, 0 );
		}
		return Base64( bytes );
	}

	static void Key( List<byte> into, string name, int frame, float x, float y, float z, float qx, float qy, float qz, float qw )
	{
		Name( into, name, 15 );
		Int( into, frame );
		Float( into, x );
		Float( into, y );
		Float( into, z );
		Float( into, qx );
		Float( into, qy );
		Float( into, qz );
		Float( into, qw );
		var curve = Curve( 20, 20, 107, 107 );
		for ( int i = 0; i < 64; i++ ) into.Add( i < 16 ? curve[i] : (byte)0 );
	}

	static void Morph( List<byte> into, string name, int frame, float weight )
	{
		Name( into, name, 15 );
		Int( into, frame );
		Float( into, weight );
	}

	// The 16 curve bytes with the same curve for X, Y, Z and the turn
	static byte[] Curve( int x1, int y1, int x2, int y2 )
	{
		var curve = new byte[16];
		for ( int c = 0; c < 4; c++ )
		{
			curve[c] = (byte)x1;
			curve[c + 4] = (byte)y1;
			curve[c + 8] = (byte)x2;
			curve[c + 12] = (byte)y2;
		}
		return curve;
	}

	static void Name( List<byte> into, string hex, int length )
	{
		var n = hex.Length / 2;
		for ( int i = 0; i < length; i++ )
		{
			if ( i >= n )
			{
				into.Add( (byte)0 );
				continue;
			}
			var hi = hex[i * 2];
			var lo = hex[i * 2 + 1];
			into.Add( (byte)((hi >= 'a' ? hi - 'a' + 10 : hi - '0') * 16 + (lo >= 'a' ? lo - 'a' + 10 : lo - '0')) );
		}
	}

	static void Int( List<byte> into, int value )
	{
		for ( int k = 0; k < 4; k++ ) into.Add( (byte)((value >> (8 * k)) & 0xFF) );
	}

	// A float's IEEE 754 bits, worked out by hand (exact for the values used here)
	static void Float( List<byte> into, float value )
	{
		var bits = 0;
		if ( value != 0f )
		{
			var sign = value < 0f ? 1 : 0;
			var a = MathF.Abs( value );
			var e = 0;
			while ( a >= 2f )
			{
				a /= 2f;
				e++;
			}
			while ( a < 1f )
			{
				a *= 2f;
				e--;
			}
			var fraction = (int)MathF.Round( (a - 1f) * 8388608f );
			if ( fraction >= 8388608 )
			{
				fraction = 0;
				e++;
			}
			bits = (sign << 31) | ((e + 127) << 23) | fraction;
		}
		Int( into, bits );
	}

	static string Base64( List<byte> bytes )
	{
		var table = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i < bytes.Count; i += 3 )
		{
			var b0 = bytes[i];
			var b1 = i + 1 < bytes.Count ? bytes[i + 1] : 0;
			var b2 = i + 2 < bytes.Count ? bytes[i + 2] : 0;
			var three = (b0 << 16) | (b1 << 8) | b2;
			text.Append( table[(three >> 18) & 63] ).Append( table[(three >> 12) & 63] );
			text.Append( i + 1 < bytes.Count ? table[(three >> 6) & 63] : '=' );
			text.Append( i + 2 < bytes.Count ? table[three & 63] : '=' );
		}
		return text.ToString();
	}
}
