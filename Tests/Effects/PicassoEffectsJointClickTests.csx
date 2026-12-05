/// <summary>
/// Engine-free checks of <see cref="PicassoEffectsJointClick"/>: a click keeps a layer on its body part at once, a
/// single click never takes it to another part (the owner's devil horns went from his head to his right hand that
/// way), and a double-click on the same joint does. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoEffectsJointClickTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var click = new PicassoEffectsJointClick();

		if ( !click.Moves( "horns", "Crown", "Head", 10f ) ) failures.Add( "the crown to the head (one part) didn't move at once" );
		if ( click.Moves( "horns", "Crown", "RightHand", 20f ) ) failures.Add( "one click took the horns from the head to the right hand" );
		if ( !click.Moves( "horns", "Crown", "RightHand", 20.3f ) ) failures.Add( "a double-click on the right hand didn't move the horns" );

		if ( click.Moves( "horns", "Crown", "RightHand", 30f ) ) failures.Add( "a click after a done move counted as its double-click" );
		if ( click.Moves( "horns", "Crown", "RightHand", 31f ) ) failures.Add( "two clicks a second apart moved the horns" );
		if ( click.Moves( "horns", "Crown", "LeftHand", 31.2f ) ) failures.Add( "clicks on two different joints made a double-click" );
		if ( click.Moves( "tail", "Crown", "LeftHand", 31.3f ) ) failures.Add( "a click with another layer picked finished the first one's double-click" );

		if ( click.PartOf( "RightHand" ) != "hands" ) failures.Add( "the right hand's part was " + click.PartOf( "RightHand" ) );
		if ( click.PartOf( "Nowhere" ) != "" ) failures.Add( "an unknown joint had a part" );
		if ( click.SamePart( "Nowhere", "Nowhere" ) ) failures.Add( "two unknown joints counted as one part" );
		if ( !click.SamePart( "Weapon", "RightHand" ) ) failures.Add( "the weapon and the right hand weren't one part" );
		return failures;
	}
}
