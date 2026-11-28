/// <summary>
/// Engine-free checks of the menu's motion maths: the ease-out curve and tween progress, a live number's glide
/// (retargeted mid-way it starts from where it is) and the live-preview slots (a cap, least recently used out first).
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoMotionTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Ease( failures );
		Count( failures );
		Slots( failures );
		return failures;
	}

	static void Ease( List<string> failures )
	{
		Near( failures, "Out( 0 )", PicassoEase.Out( 0f ), 0f );
		Near( failures, "Out( 1 )", PicassoEase.Out( 1f ), 1f );
		Near( failures, "Out( 0.5 )", PicassoEase.Out( 0.5f ), 0.875f );
		Near( failures, "Out past the end", PicassoEase.Out( 2f ), 1f );
		Near( failures, "Out before the start", PicassoEase.Out( -1f ), 0f );
		if ( PicassoEase.Out( 0.25f ) <= 0.25f ) failures.Add( "Ease-out isn't ahead of linear at a quarter" );
		Near( failures, "Progress half way", PicassoEase.Progress( 1f, 1.15f, 0.3f ), 0.5f );
		Near( failures, "Progress with no length", PicassoEase.Progress( 1f, 1f, 0f ), 1f );
	}

	static void Count( List<string> failures )
	{
		var count = new PicassoCountTween( 0.3f );
		count.Snap( 10f );
		Near( failures, "snapped", count.ValueAt( 5f ), 10f );
		if ( count.Moving( 5f ) ) failures.Add( "A snapped number is moving" );
		if ( !count.Set( 20f, 5f ) ) failures.Add( "A new value didn't start a glide" );
		if ( count.Set( 20f, 5.05f ) ) failures.Add( "The same value again restarted the glide" );
		Near( failures, "glide start", count.ValueAt( 5f ), 10f );
		Near( failures, "glide half way", count.ValueAt( 5.15f ), 18.75f );
		Near( failures, "glide end", count.ValueAt( 5.3f ), 20f );
		if ( !count.Moving( 5.2f ) || count.Moving( 5.31f ) ) failures.Add( "Moving is wrong around the glide's end" );

		// Turned round half way: starts from where it is, not from 10 or 20
		count.Snap( 0f );
		count.Set( 100f, 0f );
		var mid = count.ValueAt( 0.15f );
		count.Set( 0f, 0.15f );
		Near( failures, "retarget starts where it is", count.ValueAt( 0.15f ), mid );
		Near( failures, "retarget lands", count.ValueAt( 0.5f ), 0f );
		Near( failures, "target", count.Target, 0f );
	}

	static void Slots( List<string> failures )
	{
		var slots = new PicassoTurntableSlots( 2, 7 );
		if ( slots.Session != 7 ) failures.Add( "The session isn't kept" );
		if ( slots.NewId() != 1 || slots.NewId() != 2 ) failures.Add( "Ids don't count up from 1" );
		if ( !slots.Want( 1 ) || !slots.Want( 2 ) ) failures.Add( "Free slots refused a turntable" );
		if ( slots.Want( 3 ) ) failures.Add( "A third turned with a cap of two" );
		if ( !slots.Want( 1 ) ) failures.Add( "A live one was refused" );
		var stopped = slots.Touch( 3 );
		if ( stopped != 1 ) failures.Add( "Touching a third stopped " + stopped + ", not the least recently used 1" );
		if ( !slots.IsLive( 3 ) || slots.IsLive( 1 ) || slots.Count != 2 ) failures.Add( "After the touch the live ones are wrong" );
		if ( slots.Touch( 2 ) != -1 ) failures.Add( "Touching a live one stopped another" );
		if ( slots.Touch( 1 ) != 3 ) failures.Add( "2 was used after 3, so 3 should stop" );
		slots.Leave( 2 );
		if ( slots.Count != 1 || slots.IsLive( 2 ) ) failures.Add( "Leaving didn't free the slot" );
		if ( !slots.Want( 4 ) ) failures.Add( "A freed slot wasn't given out" );
		slots.Leave( 99 );
		if ( slots.Count != 2 ) failures.Add( "Leaving an unknown id changed the count" );
	}

	static void Near( List<string> failures, string what, float got, float want )
	{
		if ( MathF.Abs( got - want ) > 0.001f ) failures.Add( what + ": " + got + ", not " + want );
	}
}
