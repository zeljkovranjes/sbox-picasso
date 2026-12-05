/// <summary>
/// Engine-free checks of a cosmetic's hidden parts (<see cref="PicassoCosmetic.HiddenParts"/>): every part shows until
/// one is hidden, hiding and showing again change only that part, the count and names are bounded (also against a list
/// from a file or another player), a hidden part counts as an edit of an avatar item, a guest's edit carries them,
/// appearance code writes them as <c>.Shown( part, false )</c> and reads them back, and History's words find them again.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCosmeticShownTests
{
	const string Helmet = "models/citizen_clothes/hat/tactical_helmet/tactical_helmet.clothing";
	const string Lense = "tactical_helmet_lense";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Flag( failures );
		Bounds( failures );
		Edits( failures );
		Code( failures );
		History( failures );
		return failures;
	}

	static void Flag( List<string> failures )
	{
		var helmet = new PicassoCosmetic();
		if ( helmet.HidesAnyPart() || helmet.Hides( Lense ) ) failures.Add( "A new cosmetic hid a part: every part shows by default" );
		if ( !helmet.SetShown( Lense, false ) || !helmet.Hides( Lense ) || !helmet.HidesAnyPart() ) failures.Add( "Hiding the lense didn't hide it" );
		if ( helmet.Hides( "tactical_helmet" ) ) failures.Add( "Hiding the lense hid another part too" );
		if ( helmet.SetShown( Lense, false ) || helmet.HiddenParts.Count != 1 ) failures.Add( "Hiding a hidden part again changed something" );
		if ( !helmet.SetShown( Lense, true ) || helmet.Hides( Lense ) || helmet.HidesAnyPart() ) failures.Add( "Showing the lense again didn't show it" );
		if ( helmet.SetShown( Lense, true ) ) failures.Add( "Showing a part already shown changed something" );

		// A list as JSON may give it: missing, or holding empty names and repeats
		var odd = new PicassoCosmetic();
		odd.HiddenParts = null;
		if ( odd.Hides( Lense ) || odd.HidesAnyPart() ) failures.Add( "A cosmetic without a hidden list hid something" );
		if ( !odd.SetShown( Lense, false ) || !odd.Hides( Lense ) ) failures.Add( "A cosmetic without a hidden list couldn't hide a part" );
		odd.HiddenParts = new List<string> { "", Lense, Lense };
		if ( !odd.SetShown( Lense, true ) || odd.Hides( Lense ) ) failures.Add( "Showing a part listed twice left it hidden" );
		if ( odd.HidesAnyPart() ) failures.Add( "An empty name counted as a hidden part" );
		if ( odd.Hides( "" ) ) failures.Add( "The empty name was hidden" );
	}

	static void Bounds( List<string> failures )
	{
		var many = new PicassoCosmetic();
		if ( many.SetShown( "", false ) ) failures.Add( "A part without a name was hidden" );
		if ( many.SetShown( new string( 'a', PicassoCosmetic.MostPartName + 1 ), false ) ) failures.Add( "A part name past the longest was hidden" );
		for ( int i = 0; i < PicassoCosmetic.MostHidden; i++ )
			if ( !many.SetShown( "part" + i, false ) ) failures.Add( $"Part {i} of {PicassoCosmetic.MostHidden} couldn't be hidden" );
		if ( many.SetShown( "one_more", false ) || many.Hides( "one_more" ) ) failures.Add( $"More than {PicassoCosmetic.MostHidden} parts were hidden" );

		// A longer list (an old file, another player) counts only its first MostHidden
		var sent = new PicassoCosmetic();
		for ( int i = 0; i < 100; i++ ) sent.HiddenParts.Add( "part" + i );
		if ( !sent.Hides( "part0" ) || sent.Hides( "part" + PicassoCosmetic.MostHidden ) ) failures.Add( $"A long hidden list didn't count only its first {PicassoCosmetic.MostHidden}" );
	}

	static void Edits( List<string> failures )
	{
		var avatar = new PicassoCosmetic();
		avatar.Item = Helmet;
		avatar.Avatar = true;
		avatar.SetShown( Lense, false );
		if ( !PicassoAvatarClothes.IsEdited( avatar ) ) failures.Add( "An avatar item with a hidden part didn't count as edited" );
		if ( PicassoAvatarClothes.IsRestyled( avatar ) ) failures.Add( "A hidden part alone counted as moved, sized or coloured" );

		// A guest's edit carries the hidden parts: sane names, once each, at most MostHidden
		var guest = new PicassoCosmetic();
		guest.Item = Helmet;
		guest.HiddenParts.Add( "" );
		guest.HiddenParts.Add( new string( 'x', PicassoCosmetic.MostPartName + 1 ) );
		guest.HiddenParts.Add( Lense );
		guest.HiddenParts.Add( Lense );
		for ( int i = 0; i < 40; i++ ) guest.HiddenParts.Add( "part" + i );
		var mine = new PicassoCosmetic();
		mine.Item = Helmet;
		mine.SetShown( "kept_hidden_before", false );
		if ( !new PicassoDresserCoEditText().Copy( guest, mine ) ) failures.Add( "A guest's edit with hidden parts was refused" );
		else
		{
			if ( mine.HiddenParts.Count != PicassoCosmetic.MostHidden || mine.HiddenParts[0] != Lense || mine.Hides( "kept_hidden_before" ) )
				failures.Add( $"A guest's hidden parts didn't land as sent: {mine.HiddenParts.Count}, first '{(mine.HiddenParts.Count > 0 ? mine.HiddenParts[0] : "")}'" );
		}
		var shown = new PicassoCosmetic();
		shown.HiddenParts = null;
		new PicassoDresserCoEditText().Copy( shown, mine );
		if ( mine.HidesAnyPart() ) failures.Add( "A guest showing every part left one hidden" );
	}

	static void Code( List<string> failures )
	{
		// Written as .Shown( part, false ) on its cosmetic and read back the same; a cosmetic hiding nothing writes none
		var appearance = new PicassoAppearance();
		var helmet = new PicassoCosmetic();
		helmet.Item = Helmet;
		helmet.Free = true;
		helmet.SetShown( Lense, false );
		helmet.SetShown( "strap \"long\"", false );
		appearance.Outfit.Cosmetics.Add( helmet );
		var plain = new PicassoCosmetic();
		plain.Item = Helmet;
		appearance.Outfit.Cosmetics.Add( plain );
		var code = new PicassoAppearanceWriter().Write( appearance, null );
		if ( code.IndexOf( ".Shown( \"" + Lense + "\", false );" ) < 0 ) failures.Add( $"A hidden part wasn't written as .Shown( part, false ):\n{code}" );
		var result = new PicassoAppearanceReader().Read( code, null );
		if ( !result.IsGood ) failures.Add( $"Code with hidden parts doesn't read: {result.FirstError()}\n{code}" );
		else
		{
			var worn = result.Appearance.Outfit.Cosmetics;
			if ( worn.Count != 2 || worn[0].HiddenParts.Count != 2 || !worn[0].Hides( Lense ) || !worn[0].Hides( "strap \"long\"" ) || worn[1].HidesAnyPart() )
				failures.Add( $"Hidden parts didn't read back as written:\n{code}" );
		}

		// Shown again with true; .Original() shows every part
		var again = Read( "var hat = Wear( \"" + Helmet + "\" );\nhat.Shown( \"" + Lense + "\", false );\nhat.Shown( \"" + Lense + "\", true );" );
		if ( again is null || again.HidesAnyPart() ) failures.Add( ".Shown( part, true ) didn't show a hidden part again" );
		var original = Read( "var hat = Wear( \"" + Helmet + "\" );\nhat.Shown( \"" + Lense + "\", false );\nhat.Original();" );
		if ( original is null || original.HidesAnyPart() ) failures.Add( ".Original() left a part hidden" );

		// Mistakes are refused with a reason
		foreach ( var bad in new string[] { "hat.Shown( \"" + Lense + "\" );", "hat.Shown( \"" + Lense + "\", 0 );", "hat.Shown( \"\", false );", "hat.Shown( false, \"" + Lense + "\" );" } )
			if ( Read( "var hat = Wear( \"" + Helmet + "\" );\n" + bad ) is not null ) failures.Add( $"'{bad}' read: it takes a part's name and true or false" );
		var tooMany = "var hat = Wear( \"" + Helmet + "\" );\n";
		for ( int i = 0; i <= PicassoCosmetic.MostHidden; i++ ) tooMany += "hat.Shown( \"part" + i + "\", false );\n";
		if ( Read( tooMany ) is not null ) failures.Add( $"Code hiding more than {PicassoCosmetic.MostHidden} parts read" );
	}

	// The first cosmetic of <paramref name="code"/>, or null when it doesn't read
	static PicassoCosmetic Read( string code )
	{
		var result = new PicassoAppearanceReader().Read( code, null );
		if ( !result.IsGood || result.Appearance.Outfit.Cosmetics.Count == 0 ) return null;
		return result.Appearance.Outfit.Cosmetics[0];
	}

	static void History( List<string> failures )
	{
		var key = PicassoHistoryWords.HiddenKey( Helmet, Lense );
		if ( PicassoHistoryWords.HiddenItem( key ) != Helmet || PicassoHistoryWords.HiddenPartOf( key ) != Lense ) failures.Add( $"A hidden part's History key didn't find its item and part again: '{key}'" );
		if ( PicassoHistoryWords.HiddenItem( Helmet ) != "" ) failures.Add( "A plain path read as a hidden part's key" );
		var row = PicassoHistoryWords.HiddenPart( "Tactical helmet", Lense );
		if ( row != "Tactical helmet: Tactical helmet lense hidden" ) failures.Add( $"A hidden part's History row read '{row}'" );
		var done = PicassoHistoryWords.Done( "hidden", row );
		if ( done != "Tactical helmet: Tactical helmet lense shown again" ) failures.Add( $"A hidden part's reset toast read '{done}'" );
	}
}
