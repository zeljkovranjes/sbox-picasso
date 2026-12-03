/// <summary>
/// Engine-free checks of a preview of the whole effect (<see cref="PicassoFxEffect.PreviewAll"/>): a layer that shows
/// only while moving, one faded by speed and one shown at a moment all show on a body standing still; a moment's burst
/// comes again every <see cref="PicassoFxLook.PreviewBurstSeconds"/>; and without the preview they stay hidden.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxPreviewAllTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var source = "var dust = Sprite();\ndust.When = When.Moving;\nvar streak = Light();\nstreak.FadeWithSpeed = true;\nvar pop = Sprite();\npop.When = When.OnJump;\npop.Burst = 10;\npop.Amount = 0;";
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( "doesn't compile: " + program.Errors[0].Message );
			return failures;
		}
		var effect = new PicassoFxEffect();
		var machine = new PicassoFxMachine( library, program, effect );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( "faults while building: " + machine.Fault );
			return failures;
		}
		var place = new Vector3( 0f, 0f, 40f );

		// Standing still, no preview: none shows
		effect.T = 0.1f;
		Step( effect, place );
		for ( int i = 0; i < effect.Layers.Count; i++ )
		{
			if ( effect.Layers[i].Shown > 0f ) failures.Add( "without the preview, layer " + i + " shouldn't show on a body standing still" );
		}

		// The preview: every one shows, standing still
		effect.PreviewAll = true;
		effect.T = 0.2f;
		Step( effect, place );
		for ( int i = 0; i < effect.Layers.Count; i++ )
		{
			if ( effect.Layers[i].Shown < 1f ) failures.Add( "in the preview, layer " + i + " should show fully: " + effect.Layers[i].Shown );
		}
		var pop = effect.Layers[2];
		var first = pop.ShowUntil;
		if ( first <= 0.2f ) failures.Add( "the moment layer's burst should be due again later: " + first );
		effect.T = 0.3f;
		Step( effect, place );
		if ( pop.ShowUntil != first ) failures.Add( "the burst shouldn't come again before " + PicassoFxLook.PreviewBurstSeconds + " s" );
		effect.T = 0.2f + PicassoFxLook.PreviewBurstSeconds + 0.01f;
		Step( effect, place );
		if ( pop.ShowUntil <= first ) failures.Add( "the burst should come again after " + PicassoFxLook.PreviewBurstSeconds + " s" );
		return failures;
	}

	static void Step( PicassoFxEffect effect, Vector3 place )
	{
		for ( int i = 0; i < effect.Layers.Count; i++ ) PicassoFxLook.Show( effect.Layers[i], effect, PicassoFxJoints.Ground, place, 0.016f );
	}
}
