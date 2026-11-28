/// <summary>
/// Engine-free checks of what another player's effects may carry: list counts, script and name lengths, which events
/// travel, event texts, and shot points (finite, near the body).
/// </summary>
public static class PicassoEffectsNetLimitsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		if ( !PicassoEffectsNetLimits.SharesFit( null, 4 ) ) failures.Add( "No list didn't fit" );
		var shares = new List<PicassoEffectShare>();
		for ( int i = 0; i < 4; i++ ) shares.Add( Share( "Halo", 100 ) );
		if ( !PicassoEffectsNetLimits.SharesFit( shares, PicassoEffectsNetLimits.MostWorn ) ) failures.Add( "Four effects didn't fit" );
		shares.Add( Share( "Fifth", 10 ) );
		if ( PicassoEffectsNetLimits.SharesFit( shares, PicassoEffectsNetLimits.MostWorn ) ) failures.Add( "Five effects fitted in four" );

		var one = new List<PicassoEffectShare> { Share( "Big", PicassoEffectsNetLimits.MostSource ) };
		if ( !PicassoEffectsNetLimits.SharesFit( one, 4 ) ) failures.Add( "A script at the limit didn't fit" );
		one[0] = Share( "Big", PicassoEffectsNetLimits.MostSource + 1 );
		if ( PicassoEffectsNetLimits.SharesFit( one, 4 ) ) failures.Add( "A script over the limit fitted" );
		one[0] = Share( new string( 'n', PicassoEffectsNetLimits.MostName + 1 ), 10 );
		if ( PicassoEffectsNetLimits.SharesFit( one, 4 ) ) failures.Add( "A name over the limit fitted" );

		if ( !PicassoEffectsNetLimits.Relayed( PicassoFxEvent.Shoot ) || !PicassoEffectsNetLimits.Relayed( PicassoFxEvent.Key ) ) failures.Add( "Shots or keys weren't relayed" );
		if ( !PicassoEffectsNetLimits.Relayed( PicassoFxEvent.KeyUp ) ) failures.Add( "A key let go wasn't relayed" );
		if ( PicassoEffectsNetLimits.Relayed( PicassoFxEvent.Kill ) || PicassoEffectsNetLimits.Relayed( PicassoFxEvent.Hurt ) || PicassoEffectsNetLimits.Relayed( 0 ) || PicassoEffectsNetLimits.Relayed( 99 ) ) failures.Add( "Another kind was relayed" );
		if ( !PicassoEffectsNetLimits.KeyFits( "g" ) || !PicassoEffectsNetLimits.KeyFits( "G" ) || !PicassoEffectsNetLimits.KeyFits( "7" ) ) failures.Add( "A letter or number key didn't fit" );
		if ( PicassoEffectsNetLimits.KeyFits( "shift" ) || PicassoEffectsNetLimits.KeyFits( "" ) || PicassoEffectsNetLimits.KeyFits( null ) || PicassoEffectsNetLimits.KeyFits( "!" ) ) failures.Add( "Another key's text fitted" );

		if ( !PicassoEffectsNetLimits.TextFits( "physgun" ) || !PicassoEffectsNetLimits.TextFits( "" ) ) failures.Add( "A short text didn't fit" );
		if ( PicassoEffectsNetLimits.TextFits( null ) || PicassoEffectsNetLimits.TextFits( new string( 'k', 25 ) ) ) failures.Add( "A long or missing text fitted" );

		var body = new Vector3( 100f, 200f, 0f );
		if ( !PicassoEffectsNetLimits.ShotFits( body, body + new Vector3( 19000f, 0f, 0f ), body ) ) failures.Add( "A shot within reach didn't fit" );
		if ( PicassoEffectsNetLimits.ShotFits( body, body + new Vector3( 20001f, 0f, 0f ), body ) ) failures.Add( "A shot beyond reach fitted" );
		if ( PicassoEffectsNetLimits.ShotFits( new Vector3( float.NaN, 0f, 0f ), body, body ) ) failures.Add( "A NaN point fitted" );
		if ( PicassoEffectsNetLimits.ShotFits( body, new Vector3( float.PositiveInfinity, 0f, 0f ), body ) ) failures.Add( "An infinite point fitted" );

		return failures;
	}

	static PicassoEffectShare Share( string name, int length )
	{
		var share = new PicassoEffectShare();
		share.Name = name;
		share.Source = new string( 'x', length );
		return share;
	}
}
