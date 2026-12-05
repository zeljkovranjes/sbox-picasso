/// <summary>
/// Engine-free checks of <see cref="PicassoEffectPlacing"/>: a click on a joint's ring puts a layer on the joint itself
/// (the owner's devil horns kept an offset made on his right hand, 24 inches up, when a double-click brought them back
/// to the crown), a click on a limb writes the spot's joint and offset, and moving the whole effect keeps layers on
/// their own joints where they were. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoEffectPlacingTests
{
	const string Horns = "Effect.Name = \"Devil horns\";\n"
		+ "Effect.Joint = Joint.Crown;\n"
		+ "Effect.Offset = new Vector3( 1, 0, -2 );\n"
		+ "Effect.Bolted = true;\n"
		+ "var size = 5;\n"
		+ "var drawn = Draw( Shapes.Circle );\n"
		+ "drawn.Scale = size;\n"
		+ "drawn.Joint = Joint.RightHand;\n"
		+ "drawn.Offset = new Vector3( 0.5, -1, 24 );\n"
		+ "var sparks = Sprite();\n"
		+ "sparks.Offset = new Vector3( 0, 0, size );\n";

	public static List<string> Run()
	{
		var failures = new List<string>();

		// Back from the hand by the crown's ring: on the crown, the hand's offset gone (the effect's own still applies)
		var back = PicassoEffectPlacing.OnJoint( Horns, "drawn", "Crown" );
		Expect( failures, back, "drawn", "Joint", "Joint.Crown", "the ring click didn't put the horns on the crown" );
		Expect( failures, back, "drawn", "Offset", "", "the ring click kept the offset made on the hand" );
		Expect( failures, back, "Effect", "Offset", "new Vector3( 1, 0, -2 )", "a layer's ring click changed the effect's offset" );

		// A spot on the head: its joint and offset, as given
		var spot = PicassoEffectPlacing.At( back, "drawn", "Head", 1f, 0f, -2.5f );
		Expect( failures, spot, "drawn", "Joint", "Joint.Head", "the spot's joint wasn't written" );
		Expect( failures, spot, "drawn", "Offset", "new Vector3( 1, 0, -2.5 )", "the spot's offset wasn't written" );

		// The whole effect to the neck's ring: the horns on their own crown stay put, the sparks (on the effect's joint) go along
		var crown = PicassoEffectRecipe.Set( back, "drawn", "Offset", null );
		var moved = PicassoEffectPlacing.OnJoint( crown, "Effect", "Neck" );
		Expect( failures, moved, "Effect", "Joint", "Joint.Neck", "the effect didn't move to the neck" );
		Expect( failures, moved, "Effect", "Offset", "", "the effect's ring click kept its offset" );
		Expect( failures, moved, "drawn", "Offset", "new Vector3( 1, 0, -2 )", "the horns on their own crown moved with the effect" );
		Expect( failures, moved, "sparks", "Offset", "new Vector3( 0, 0, size )", "a layer's offset in code was rewritten" );
		Expect( failures, moved, "sparks", "Joint", "", "a layer on the effect's joint got one of its own" );

		// A spot for the whole effect: the layer on its own joint takes the difference
		var chest = PicassoEffectPlacing.At( crown, "Effect", "Chest", 0f, 0f, 3f );
		Expect( failures, chest, "Effect", "Joint", "Joint.Chest", "the effect's spot joint wasn't written" );
		Expect( failures, chest, "drawn", "Offset", "new Vector3( 1, 0, -5 )", "the horns didn't keep their place when the effect moved" );

		// Held to the language's reach
		var far = PicassoEffectRecipe.Set( crown, "Effect", "Offset", PicassoEffectRecipe.Vector( 0f, 0f, 20f ) );
		far = PicassoEffectRecipe.Set( far, "drawn", "Offset", PicassoEffectRecipe.Vector( 0f, 0f, 10f ) );
		Expect( failures, PicassoEffectPlacing.OnJoint( far, "Effect", "Neck" ), "drawn", "Offset", "new Vector3( 0, 0, 24 )", "a kept place went past the reach" );

		// A layer's offset the code decides stays; its joint still moves
		var coded = PicassoEffectRecipe.Set( Horns, "drawn", "Offset", "new Vector3( size, 0, 0 )" );
		var codedBack = PicassoEffectPlacing.OnJoint( coded, "drawn", "Crown" );
		Expect( failures, codedBack, "drawn", "Joint", "Joint.Crown", "a coded offset stopped the joint moving" );
		Expect( failures, codedBack, "drawn", "Offset", "new Vector3( size, 0, 0 )", "a coded offset was rewritten" );

		// The effect to the chest by default writes no joint line when it had none
		var plain = "var glow = Sprite();\nglow.Joint = Joint.Head;\n";
		Expect( failures, PicassoEffectPlacing.OnJoint( plain, "Effect", "Chest" ), "Effect", "Joint", "", "the effect's default joint was written out" );
		return failures;
	}

	// owner.field reads as code ("" when the script doesn't set it at the top)
	static void Expect( List<string> failures, string source, string owner, string field, string code, string failure )
	{
		var f = PicassoEffectRecipe.Read( source ).Field( owner, field );
		var found = f is null || f.Start < 0 ? "" : f.Code;
		if ( found != code ) failures.Add( failure + " (" + owner + "." + field + " = '" + found + "')" );
	}
}
