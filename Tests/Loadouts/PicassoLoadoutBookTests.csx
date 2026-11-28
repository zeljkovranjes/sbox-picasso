/// <summary>
/// Engine-free checks of <see cref="PicassoLoadoutBook"/>: clean and unique names, the cap, insert/remove/move, and
/// rebuilding from files (index order, files from another PC, a missing file, name clashes where the newest keeps the
/// name, an id read twice, over the cap). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoLoadoutBookTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Names( failures );
		Editing( failures );
		Rebuilding( failures );
		Copies( failures );
		return failures;
	}

	static PicassoLoadout Make( string id, string name, long created, long updated )
	{
		var loadout = new PicassoLoadout();
		loadout.Id = id;
		loadout.Name = name;
		loadout.Created = created;
		loadout.Updated = updated;
		return loadout;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( what );
	}

	static void Same( List<string> failures, string got, string want, string what )
	{
		if ( got != want ) failures.Add( $"{what}: got \"{got}\", want \"{want}\"" );
	}

	static void Names( List<string> failures )
	{
		Same( failures, PicassoLoadoutBook.CleanName( "  Sniper \t  kit " ), "Sniper kit", "spaces folded" );
		Same( failures, PicassoLoadoutBook.CleanName( "" ), "Loadout", "empty name" );
		Same( failures, PicassoLoadoutBook.CleanName( null ), "Loadout", "null name" );
		Same( failures, PicassoLoadoutBook.CleanName( "a\nb" ), "ab", "control characters dropped" );
		Same( failures, PicassoLoadoutBook.CleanName( new string( 'x', 40 ) ), new string( 'x', 32 ), "capped at 32" );

		var book = new PicassoLoadoutBook();
		book.Insert( -1, Make( "a", "Red", 1, 1 ) );
		Same( failures, book.UniqueName( "red", "" ), "red (copy)", "a taken name (any case)" );
		Same( failures, book.UniqueName( "Red", "a" ), "Red", "its own name is free" );
		book.Insert( -1, Make( "b", "Red", 2, 2 ) );
		Same( failures, book.Loadouts[1].Name, "Red (copy)", "insert makes the name unique" );
		Same( failures, book.UniqueName( "Red", "" ), "Red (copy 2)", "the second copy" );
		Same( failures, book.UniqueName( new string( 'y', 32 ), "" ), new string( 'y', 32 ), "a long free name" );
		book.Insert( -1, Make( "c", new string( 'y', 32 ), 3, 3 ) );
		var long2 = book.UniqueName( new string( 'y', 32 ), "" );
		Check( failures, long2.Length <= 32 && long2.EndsWith( " (copy)" ), $"a long copy stays within 32: {long2}" );
		Same( failures, book.NextName(), "Loadout 1", "the first free number" );
	}

	static void Editing( List<string> failures )
	{
		var book = new PicassoLoadoutBook();
		for ( int i = 0; i < PicassoLoadoutBook.MostLoadouts; i++ ) Check( failures, book.Insert( -1, Make( "id" + i, "L" + i, i, i ) ), $"insert {i}" );
		Check( failures, !book.Insert( -1, Make( "more", "More", 99, 99 ) ), "the 51st is refused" );
		Check( failures, book.IsFull, "full at 50" );
		Check( failures, !book.Insert( 0, Make( "id3", "Dup", 1, 1 ) ), "a taken id is refused" );

		var gone = book.Remove( "id3" );
		Check( failures, gone is not null && gone.Name == "L3" && book.IndexOf( "id3" ) < 0 && book.Count == 49, "remove" );
		Check( failures, book.Insert( 3, gone ) && book.IndexOf( "id3" ) == 3, "undo puts it back in its place" );
		Check( failures, book.Remove( "nope" ) is null, "removing nothing" );

		Check( failures, book.Move( "id0", 5 ) && book.IndexOf( "id0" ) == 5 && book.IndexOf( "id1" ) == 0, "move down" );
		Check( failures, book.Move( "id0", -4 ) && book.IndexOf( "id0" ) == 0, "move clamps to the top" );
		Check( failures, book.Move( "id0", 500 ) && book.IndexOf( "id0" ) == book.Count - 1, "move clamps to the end" );
		Check( failures, book.Order().Count == 50 && book.Order()[49] == "id0", "order" );
	}

	static void Rebuilding( List<string> failures )
	{
		var book = new PicassoLoadoutBook();
		var read = new List<PicassoLoadout>
		{
			Make( "a", "Alpha", 10, 10 ),
			Make( "b", "Beta", 20, 20 ),
			Make( "c", "Gamma", 30, 30 ),
			// From another PC, unlisted: the older one goes first
			Make( "e", "Echo", 50, 50 ),
			Make( "d", "Delta", 40, 40 ),
		};
		var order = new List<string> { "c", "gone", "a", "b" };
		var renamed = book.Rebuild( read, order );
		Same( failures, string.Join( ",", book.Order() ), "c,a,b,d,e", "index order, then new files oldest first, missing file dropped" );
		Check( failures, renamed.Count == 0, "nothing renamed" );

		// Same name on two PCs: the newest (by Updated) keeps it
		var clash = new List<PicassoLoadout>
		{
			Make( "x", "Sniper", 1, 500 ),
			Make( "y", "sniper", 2, 900 ),
			Make( "z", "SNIPER", 3, 100 ),
		};
		renamed = book.Rebuild( clash, new List<string> { "x", "y", "z" } );
		Same( failures, book.Find( "y" ).Name, "sniper", "the newest keeps its name" );
		Same( failures, book.Find( "x" ).Name, "Sniper (copy)", "the next becomes a copy" );
		Same( failures, book.Find( "z" ).Name, "SNIPER (copy 2)", "the oldest becomes copy 2" );
		Check( failures, renamed.Count == 2 && renamed.Contains( "x" ) && renamed.Contains( "z" ), "the renamed ones are reported" );

		// The same id twice keeps the newer
		var twice = new List<PicassoLoadout> { Make( "q", "Old", 1, 1 ), Make( "q", "New", 1, 5 ), null, Make( "", "No id", 1, 1 ) };
		book.Rebuild( twice, null );
		Check( failures, book.Count == 1 && book.Loadouts[0].Name == "New", "an id read twice keeps the newer; no id or null skipped" );

		// More files than the cap: the oldest by Updated left out
		var many = new List<PicassoLoadout>();
		for ( int i = 0; i < 55; i++ ) many.Add( Make( "m" + i, "M" + i, i, 1000 - i ) );
		book.Rebuild( many, null );
		Check( failures, book.Count == 50 && book.IndexOf( "m54" ) < 0 && book.IndexOf( "m49" ) >= 0, "capped at 50, the oldest updates left out" );
	}

	static void Copies( List<string> failures )
	{
		var loadout = Make( "a", "A", 1, 2 );
		loadout.Sections["look"] = "{}";
		loadout.Sections["future"] = "kept";
		var copy = loadout.Copy();
		copy.Sections["look"] = "changed";
		Same( failures, loadout.Section( "look" ), "{}", "a copy's sections are its own" );
		Same( failures, copy.Section( "future" ), "kept", "unknown sections are copied" );
		Check( failures, copy.Has( "look" ) && !copy.Has( "paint" ) && copy.Section( "paint" ) == "", "Has and Section" );
	}
}
