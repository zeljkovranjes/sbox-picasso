/// <summary>
/// Engine-free checks of eye tracks in animation code: fields by name (<see cref="PicassoEyeFields"/>) with their
/// values, colours as #rrggbb, a blend towards a built-in design, the look, easing and repeating, the round trip
/// through writing, and mistakes said plainly. Also face tracks with options. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAnimationEyeTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Fields( failures );
		Blend( failures );
		Look( failures );
		Options( failures );
		Mistakes( failures );
		return failures;
	}

	static PicassoAnimationClip Read( string body, List<string> failures, string what )
	{
		var clip = PicassoAnimationCode.Read( "Animation \"Eyes\"\nlength 2\nloop no\n" + body );
		if ( !clip.IsGood ) failures.Add( what + " didn't read: " + PicassoAnimationCode.Why( clip ) );
		return clip.IsGood ? clip : null;
	}

	// The whole drawing turned 0 to 720 over 2 s; the glow's colour from red to blue
	static void Fields( List<string> failures )
	{
		if ( PicassoEyeFields.IndexOf( "turn" ) < 0 || PicassoEyeFields.IndexOf( "glow.color" ) < 0 || PicassoEyeFields.IndexOf( "layer2.spin" ) < 0 )
		{
			failures.Add( "The eye fields turn, glow.color or layer2.spin aren't there" );
			return;
		}
		var clip = Read( "eye turn ease linear\n\t0 0\n\t2 720\neye glow.color\n\t0 #ff0000\n\t2 #0000ff\n", failures, "Eye fields" );
		if ( clip is null ) return;
		if ( clip.Eyes.Count != 2 ) failures.Add( "Eye fields made " + clip.Eyes.Count + " tracks, not 2" );
		var values = new float[4];
		clip.SampleEye( 0, 1f, values, 0 );
		if ( MathF.Abs( values[0] - 360f ) > 0.5f ) failures.Add( "eye turn at 1 s was " + values[0] + ", not 360" );
		clip.SampleEye( 1, 1f, values, 1 );
		if ( MathF.Abs( values[1] - 0.5f ) > 0.02f || values[2] > 0.01f || MathF.Abs( values[3] - 0.5f ) > 0.02f ) failures.Add( "eye glow.color at 1 s wasn't halfway from red to blue: " + values[1] + " " + values[2] + " " + values[3] );
		var again = PicassoAnimationCode.Read( PicassoAnimationCode.Write( clip, "", 1 ) );
		if ( !again.IsGood || again.Eyes.Count != 2 || again.Eyes[0].Ease != PicassoAnimationTrack.EaseLinear || again.Eyes[1].Values.Count != 6 ) failures.Add( "Eye tracks didn't come back from being written: " + PicassoAnimationCode.Why( again ) );
	}

	static void Blend( List<string> failures )
	{
		var names = PicassoEyeDesigns.Names();
		if ( names.Count == 0 )
		{
			failures.Add( "There are no built-in eye designs to blend towards" );
			return;
		}
		var design = names[names.Count - 1];
		var clip = Read( "eye blend \"" + design + "\" ease smooth\n\t0 0\n\t2 1\n", failures, "An eye blend" );
		if ( clip is null ) return;
		var track = clip.Eyes[0];
		if ( track.Design != design || track.Arity != 1 ) failures.Add( "The eye blend's design wasn't kept: " + track.Design );
		var values = new float[1];
		clip.SampleEye( 0, 0.5f, values, 0 );
		if ( values[0] >= 0.25f || values[0] <= 0f ) failures.Add( "A smooth eye blend at a quarter wasn't eased: " + values[0] );
		var again = PicassoAnimationCode.Read( PicassoAnimationCode.Write( clip, "", 1 ) );
		if ( !again.IsGood || again.Eyes.Count != 1 || again.Eyes[0].Design != design ) failures.Add( "The eye blend didn't come back from being written" );
	}

	static void Look( List<string> failures )
	{
		var clip = Read( "eye look\n\t0 0 0\n\t1 30 -10\n", failures, "An eye look" );
		if ( clip is null ) return;
		var values = new float[2];
		clip.SampleEye( 0, 1f, values, 0 );
		if ( MathF.Abs( values[0] - 30f ) > 0.01f || MathF.Abs( values[1] + 10f ) > 0.01f ) failures.Add( "eye look at 1 s was " + values[0] + " " + values[1] );
		var far = PicassoAnimationCode.Read( "Animation \"x\"\neye look\n\t0 40 0\n" );
		if ( far.IsGood || !PicassoAnimationCode.Why( far ).Contains( "35" ) ) failures.Add( "An eye look past 35 degrees wasn't refused: " + PicassoAnimationCode.Why( far ) );
	}

	// repeat: the track loops on its own; ease step holds; options on a face line
	static void Options( List<string> failures )
	{
		var clip = Read( "eye turn repeat 0.5 ease linear\n\t0 0\n\t0.5 180\nface blink ease step\n\t0 0\n\t1 1\n", failures, "Options" );
		if ( clip is null ) return;
		var values = new float[1];
		clip.SampleEye( 0, 0.75f, values, 0 );
		if ( MathF.Abs( values[0] - 90f ) > 1f ) failures.Add( "A repeating eye turn at 0.75 s (0.25 s into its second round) was " + values[0] + ", not 90" );
		var faces = new float[PicassoAnimationFaces.Count];
		clip.SampleFaces( 0.9f, faces );
		if ( faces[PicassoAnimationFaces.Blink] != 0f ) failures.Add( "A stepped face blink moved before its key: " + faces[PicassoAnimationFaces.Blink] );
		clip.SampleFaces( 1f, faces );
		if ( faces[PicassoAnimationFaces.Blink] != 1f ) failures.Add( "A stepped face blink didn't reach its key" );
		var again = PicassoAnimationCode.Read( PicassoAnimationCode.Write( clip, "", 1 ) );
		if ( !again.IsGood || again.Eyes[0].Repeat != 0.5f || again.Faces[PicassoAnimationFaces.Blink].Ease != PicassoAnimationTrack.EaseStep ) failures.Add( "Options didn't come back from being written" );
	}

	static void Mistakes( List<string> failures )
	{
		Refused( failures, "eye sparkle\n\t0 1\n", "isn't an eye field", "an unknown eye field" );
		Refused( failures, "eye blend \"Nobody's design\"\n\t0 1\n", "built-in eye design", "an unknown design" );
		Refused( failures, "eye glow.color\n\t0 1\n", "colour", "a colour key of one number" );
		Refused( failures, "eye turn ease wobbly\n\t0 1\n", "ease is linear", "an unknown ease" );
		Refused( failures, "eye turn repeat 99\n\t0 1\n", "repeat is a time", "a repeat past 30 s" );
		Refused( failures, "eye glow.strength\n\t0 5\n", "goes from", "a glow past its most" );
		// The keys under a refused line are skipped: one mistake, not one per key
		var one = PicassoAnimationCode.Read( "Animation \"x\"\neye sparkle\n\t0 1\n\t1 0\nface grin\n\t0 1\nhead\n\t0 0 0 0\n" );
		if ( one.Errors.Count != 2 ) failures.Add( "A refused eye and face line each made more than one mistake: " + one.Errors.Count );
		var wrongBone = PicassoAnimationCode.Read( "Animation \"x\"\nhead\n\t0 0 0 0\nhaed\n\t1 10 0 0\n" );
		if ( wrongBone.Bones[PicassoAnimationBones.Head] is not null && wrongBone.Bones[PicassoAnimationBones.Head].Count != 1 ) failures.Add( "Keys under a mistyped bone went to the bone above it" );
	}

	static void Refused( List<string> failures, string body, string says, string what )
	{
		var clip = PicassoAnimationCode.Read( "Animation \"x\"\n" + body );
		var why = PicassoAnimationCode.Why( clip );
		if ( clip.IsGood || !why.Contains( says ) ) failures.Add( "Eyes: " + what + " wasn't refused with \"" + says + "\": " + why );
	}
}
