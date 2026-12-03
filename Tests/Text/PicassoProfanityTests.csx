/// <summary>
/// Engine-free checks of <see cref="PicassoProfanity"/> over the server's own list (<see cref="PicassoProfanityWords"/>):
/// the owner's examples ("this is fire" and "this is not good" pass; "this is dogshit" and "sh1t" don't), a curse and a
/// neutral phrase in Spanish, German and Russian, the server's own agreed cases (Polish, Turkish, Swedish, Chinese,
/// Japanese, Korean among them), "classic", "assassin" and "Scunthorpe" passing, and a listed word
/// caught capitalised, letter by letter, dotted, with repeated letters, fullwidth and with a zero-width space, with the
/// flagged word's place. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoProfanityTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var words = new PicassoProfanityWords();
		if ( words.LeetFrom.Length != words.LeetTo.Length ) failures.Add( "Profanity: LeetFrom and LeetTo differ in length" );
		if ( words.LookFrom.Length != words.LookTo.Length ) failures.Add( "Profanity: LookFrom and LookTo differ in length" );
		var check = new PicassoProfanity( words );

		foreach ( var clean in new string[] { "this is fire", "this is not good", "classic", "assassin", "Scunthorpe", "Hitchcock", "5 * 3",
			"classic Hitchcock assassin", "shiitake hat", "妈妈的帽子", "やくそくのぼうし", "el cono naranja", "bike pedal", "fan art",
			"no me gusta mucho", "nicht so gut", "неплохо", "A cool halo for the classic look", "", "   ", "shitake soup", "he sniggered",
			"pé de pato", "kill the boss", "fu shi", "very good", "Admin panel help" } )
		{
			if ( check.Flags( clean ) ) failures.Add( "Profanity: “" + clean + "” was flagged" );
		}
		foreach ( var curse in new string[] { "this is dogshit", "sh1t", "sh*t", "f***", "esto es una mierda", "das ist scheiße", "это говно",
			"this is sh1t", "f*** this", "das ist SCHEISSE", "kurwa mać", "siktir git", "jävla skit", "他妈的", "クソが", "씨발", "f.u.c.k", "FuUuCk", "ｓｈｉｔ",
			"fu ck", "fuc k", "sh it", "y o u f u c k", "kill yourself", "KILL  YOUR SELF", "hijo de puta", "pvta", "fvck", "fück", "fuck!!", "ʙɪᴛᴄʜ" } )
			Flagged( failures, check, curse, "“" + curse + "”" );

		// One listed word, written every way the rules undo
		var word = "shit";
		Flagged( failures, check, "nice SHIT hat", "a curse in capitals" );
		Flagged( failures, check, "s h i t", "a curse letter by letter" );
		Flagged( failures, check, "s.h.i.t", "a curse dotted" );
		Flagged( failures, check, "shiiiit", "a curse with a repeated letter" );
		Flagged( failures, check, Fullwidth( word ), "a fullwidth curse" );
		Flagged( failures, check, "sh\u200Bit", "a curse with a zero-width space" );

		// The flagged word's place, in the text as typed
		check.Flags( "my shit hat" );
		if ( check.FlaggedStart != 3 || check.FlaggedLength != 4 ) failures.Add( "Profanity: flagged at " + check.FlaggedStart + "+" + check.FlaggedLength + ", not 3+4" );
		check.Flags( "fine" );
		if ( check.FlaggedStart != -1 ) failures.Add( "Profanity: a clean text kept the last flag's place" );

		// Display names claiming a role
		foreach ( var name in new string[] { "Admin", "Picasso M0derator", "a d m i n", "Official", "SuperAdmin" } )
			if ( !check.ClaimsStaff( name ) ) failures.Add( "Profanity: the name “" + name + "” claims no role" );
		foreach ( var name in new string[] { "Picasso Test", "Modest Mouse", "Supporter", "Badminton" } )
			if ( check.ClaimsStaff( name ) ) failures.Add( "Profanity: the name “" + name + "” claims a role" );

		// Words the workshop's staff allowed pass as whole words only, read the folded way; a new list replaces the old
		var allowing = new PicassoProfanity( words );
		allowing.Allow( new List<string> { "SHIT" } );
		if ( allowing.Flags( "nice shit hat" ) ) failures.Add( "Profanity: a staff-allowed word was flagged" );
		if ( allowing.Flags( "nice sh1t hat" ) ) failures.Add( "Profanity: a staff-allowed word in leetspeak was flagged" );
		Flagged( failures, allowing, "this is dogshit", "a longer word with an allowed word's stem" );
		Flagged( failures, allowing, "nice fuck hat", "another listed word beside an allowed one" );
		allowing.Allow( null );
		Flagged( failures, allowing, "nice shit hat", "a word no longer allowed" );
		return failures;
	}

	static void Flagged( List<string> failures, PicassoProfanity check, string text, string what )
	{
		if ( !check.Flags( text ) ) failures.Add( "Profanity: " + what + " passed" );
	}

	static string Fullwidth( string word )
	{
		var text = "";
		for ( int i = 0; i < word.Length; i++ ) text += (char)(word[i] + 0xFEE0);
		return text;
	}
}
