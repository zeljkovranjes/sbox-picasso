/// <summary>
/// Engine-free checks of the workshop's rules: one vote per player (the same vote again takes it back), the report
/// hold rule (5 reporters and 20% of voters and reporters), rate limits, the profanity filter, sizes and per-kind caps,
/// duplicates by fingerprint, the search language and its suggestions, and the orders.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoWorkshopRulesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var rules = new PicassoShareRules();
		Votes( failures );
		Holds( failures );
		Limits( failures );
		Profanity( failures );
		Sizes( failures, rules );
		Duplicates( failures, rules );
		Searches( failures, rules );
		Orders( failures, rules );
		Inserts( failures, rules );
		ViewModels( failures, rules );
		Stickers( failures, rules );
		Animations( failures, rules );
		Uses( failures );
		Shelf( failures );
		return failures;
	}

	// View model kinds: 16,000 characters, a target that may be empty, and the "For my model" filter
	static void ViewModels( List<string> failures, PicassoShareRules rules )
	{
		var skin = Share( "v", PicassoShareRules.ViewModelKind, "me", 1 );
		skin.Item = new string( 'a', 16000 );
		if ( rules.Refusal( skin ) != "" ) failures.Add( "ViewModel: 16,000 characters refused" );
		skin.Item = new string( 'a', 16001 );
		if ( rules.Refusal( skin ) == "" ) failures.Add( "ViewModel: 16,001 characters allowed" );
		if ( !rules.HasTarget( PicassoShareRules.ViewModelEffectKind ) || rules.KindName( PicassoShareRules.ViewModelKind, false ) != "view model skin" ) failures.Add( "ViewModel: kind names or target" );
		var arms = Share( "w", PicassoShareRules.ViewModelEffectKind, "me", 1 );
		arms.Target = "arms/a.vmdl";
		var any = Share( "x", PicassoShareRules.ViewModelKind, "me", 1 );
		var outfit = Share( "y", PicassoShareRules.OutfitKind, "me", 1 );
		outfit.Model = "models/b.vmdl";
		var query = new PicassoShareQuery();
		query.ForArms = "arms/b.vmdl";
		query.ForModel = "models/a.vmdl";
		if ( rules.Shows( arms, query ) || !rules.Shows( any, query ) || rules.Shows( outfit, query ) ) failures.Add( "ViewModel: For my model shows the wrong shares" );
		query.ForArms = "arms/a.vmdl";
		query.ForModel = "models/b.vmdl";
		if ( !rules.Shows( arms, query ) || !rules.Shows( outfit, query ) ) failures.Add( "ViewModel: For my model hides a match" );
	}

	// Stickers: code as text starting with "Sticker", 16 KB at most, no address, "kind:stickers" in search
	static void Stickers( List<string> failures, PicassoShareRules rules )
	{
		var sticker = Share( "s", PicassoShareRules.StickerKind, "me", 1 );
		sticker.Item = "Sticker.Name( \"Star\" );";
		if ( !rules.IsKind( PicassoShareRules.StickerKind ) || rules.Refusal( sticker ) != "" ) failures.Add( "Sticker: its code refused" );
		if ( rules.KindName( PicassoShareRules.StickerKind, false ) != "sticker" || rules.KindName( PicassoShareRules.StickerKind, true ) != "stickers" ) failures.Add( "Sticker: kind names" );
		sticker.Item = "Sticker" + new string( 'a', 16 * 1024 - 7 );
		if ( rules.Refusal( sticker ) != "" ) failures.Add( "Sticker: 16 KB refused" );
		sticker.Item += "a";
		if ( rules.Refusal( sticker ) == "" ) failures.Add( "Sticker: over 16 KB allowed" );
		sticker.Item = "{\"Source\":\"x\"}";
		if ( rules.Refusal( sticker ) == "" ) failures.Add( "Sticker: code not starting with Sticker allowed" );
		sticker.Item = "Sticker.Name( \"see HTTP here\" );";
		if ( rules.Refusal( sticker ) == "" ) failures.Add( "Sticker: http allowed" );
		sticker.Item = "Sticker.Name( \"a://b\" );";
		if ( rules.Refusal( sticker ) == "" ) failures.Add( "Sticker: :// allowed" );
		if ( new PicassoShareSearch().KindOf( "stickers" ) != PicassoShareRules.StickerKind ) failures.Add( "Sticker: kind:stickers not read" );
	}

	// Animations: code starting with the word "Animation", 48 KB at most, 50 published per author (unpublished ones aside)
	static void Animations( List<string> failures, PicassoShareRules rules )
	{
		var animation = Share( "a", PicassoShareRules.AnimationKind, "me", 1 );
		animation.Item = "Animation \"Wave\"\nKey( 0 );";
		if ( rules.Refusal( animation ) != "" ) failures.Add( "Animation: its code refused" );
		animation.Item = "Animations are fun";
		if ( rules.Refusal( animation ) == "" ) failures.Add( "Animation: a longer first word allowed" );
		animation.Item = "Animation" + new string( ' ', 48 * 1024 - 9 );
		if ( rules.Refusal( animation ) != "" ) failures.Add( "Animation: 48 KB refused" );
		animation.Item += " ";
		if ( rules.Refusal( animation ) == "" ) failures.Add( "Animation: over 48 KB allowed" );
		var kept = new List<PicassoShare>();
		for ( int i = 0; i < 50; i++ ) kept.Add( Share( "k" + i, PicassoShareRules.AnimationKind, "me", i ) );
		kept.Add( Share( "other", PicassoShareRules.AnimationKind, "you", 1 ) );
		if ( rules.AnimationCapRefusal( kept, "me" ) == "" ) failures.Add( "Animation: a 51st allowed" );
		if ( rules.AnimationCapRefusal( kept, "you" ) != "" ) failures.Add( "Animation: another author's cap counted" );
		kept[0].Hidden = true;
		if ( rules.AnimationCapRefusal( kept, "me" ) != "" ) failures.Add( "Animation: an unpublished one counted against the cap" );
	}

	// Uses: one per player, never the author's, counted in the share and the trend; forgotten with the share
	static void Uses( List<string> failures )
	{
		var tally = new PicassoShareTally();
		var share = Share( "u", PicassoShareRules.EffectKind, "author", 1 );
		var now = 100 * 10000000L;
		if ( !tally.Use( share, "p1", now ) || tally.Use( share, "p1", now ) || tally.Use( share, "author", now ) ) failures.Add( "Uses: not once per player, or the author's counted" );
		tally.Use( share, "p2", now );
		if ( share.Uses != 2 || share.Trend < 1.9f ) failures.Add( "Uses: count " + share.Uses + ", trend " + share.Trend );
		var reloaded = new PicassoShareTally();
		var shares = new List<PicassoShare>();
		shares.Add( share );
		var saved = tally.AllUses();
		saved.Add( saved[0] );
		reloaded.Load( null, null, saved, shares );
		reloaded.Count( share, now );
		if ( share.Uses != 2 ) failures.Add( "Uses: a saved duplicate counted twice" );
	}

	// Favourites and used: newest first, toggled, capped, written and read back, unreadable lines skipped
	static void Shelf( List<string> failures )
	{
		var shelf = new PicassoShareShelf();
		if ( !shelf.ToggleFavourite( "a" ) || !shelf.ToggleFavourite( "b" ) || shelf.Favourites[0] != "b" ) failures.Add( "Shelf: favourites not newest first" );
		if ( shelf.ToggleFavourite( "a" ) || shelf.IsFavourite( "a" ) ) failures.Add( "Shelf: a second toggle didn't take it off" );
		for ( int i = 0; i < PicassoShareShelf.Most + 5; i++ ) shelf.NoteUsed( "u" + i );
		shelf.NoteUsed( "u" + PicassoShareShelf.Most );
		if ( shelf.Used.Count != PicassoShareShelf.Most || shelf.Used[0] != "u" + PicassoShareShelf.Most ) failures.Add( "Shelf: used not capped or not moved to the front" );
		var read = new PicassoShareShelf();
		read.Read( shelf.Write() + "X nope\nF bad id\nF \n" );
		if ( read.Favourites.Count != 1 || read.Favourites[0] != "b" || read.Used.Count != PicassoShareShelf.Most || read.Used[0] != shelf.Used[0] ) failures.Add( "Shelf: didn't read back as written" );
	}

	static PicassoShare Share( string id, string kind, string author, long created )
	{
		var share = new PicassoShare();
		share.Id = id;
		share.Kind = kind;
		share.Author = author;
		share.AuthorName = "Author " + author;
		share.Name = "Share " + id;
		share.Created = created;
		share.Item = "{}";
		return share;
	}

	static void Votes( List<string> failures )
	{
		var tally = new PicassoShareTally();
		var share = Share( "a", PicassoShareRules.EffectKind, "me", 1 );
		var now = 10000000L * 1000;
		if ( !tally.Cast( share, "p1", 1, now ) || share.Ups != 1 ) failures.Add( "An up vote didn't count" );
		tally.Cast( share, "p1", 5, now );
		if ( share.Ups != 0 ) failures.Add( "The same vote again didn't take it back (ups " + share.Ups + ")" );
		tally.Cast( share, "p1", 1, now );
		tally.Cast( share, "p1", -1, now );
		if ( share.Ups != 0 || share.Downs != 1 ) failures.Add( "Turning a vote down didn't move it (" + share.Ups + "/" + share.Downs + ")" );
		tally.Cast( share, "p2", 1, now );
		tally.Cast( share, "p3", 1, now );
		if ( share.Score() != 1 ) failures.Add( "Three players' votes scored " + share.Score() + ", not 1" );
		if ( tally.VoteOf( "a", "p1" ) != -1 ) failures.Add( "A player's vote wasn't remembered" );
		if ( tally.VotedBy( "p2", 1 ).Count != 1 ) failures.Add( "VotedBy missed an up vote" );
		if ( share.Trend <= 0f ) failures.Add( "Fresh votes made no trend" );
		tally.Count( share, now + 10000000L * 8 * 86400 );
		if ( share.Trend != 0f ) failures.Add( "Votes older than a week still trended" );
	}

	static void Holds( List<string> failures )
	{
		var tally = new PicassoShareTally();
		var share = Share( "h", PicassoShareRules.OutfitKind, "me", 1 );
		for ( int i = 0; i < 4; i++ ) tally.Report( share, "r" + i, "spam", 1 );
		if ( tally.ShouldHold( "h", 5 ) ) failures.Add( "Four reporters held a share" );
		if ( tally.Report( share, "r0", "broken", 1 ) ) failures.Add( "A player reported the same share twice" );
		tally.Report( share, "r4", "offensive", 1 );
		if ( !tally.ShouldHold( "h", 5 ) ) failures.Add( "Five reporters with no voters didn't hold" );
		if ( share.Reported != 5 ) failures.Add( "The report count was " + share.Reported );
		// 5 reporters among 26 people (21 voters who didn't report) are under 20%
		for ( int i = 0; i < 21; i++ ) tally.Cast( share, "v" + i, 1, 1 );
		if ( tally.ShouldHold( "h", 5 ) ) failures.Add( "Five reporters under 20% of everyone held a share" );
		tally.ClearReports( share );
		if ( share.Reported != 0 || tally.ShouldHold( "h", 5 ) ) failures.Add( "Cleared reports still counted" );
	}

	static void Limits( List<string> failures )
	{
		var rules = new PicassoShareRules();
		var votes = rules.VoteLimiter();
		var allowed = 0;
		for ( int i = 0; i < 15; i++ ) if ( votes.Allows( "p", 100.0 + i * 0.1 ) ) allowed++;
		if ( allowed != 10 ) failures.Add( "Votes allowed in 10 s: " + allowed + ", not 10" );
		if ( !votes.Allows( "q", 101.0 ) ) failures.Add( "One player's limit held back another" );
		if ( !votes.Allows( "p", 110.5 ) ) failures.Add( "The vote limit didn't end after its window" );
		var changes = rules.ChangeLimiter();
		allowed = 0;
		for ( int i = 0; i < 8; i++ ) if ( changes.Allows( "p", 1.0 ) ) allowed++;
		if ( allowed != 6 ) failures.Add( "Changes allowed in 30 s: " + allowed + ", not 6" );
		var reports = rules.ReportLimiter();
		var daily = rules.DailyReportLimiter();
		allowed = 0;
		for ( int i = 0; i < 30; i++ )
		{
			var at = i * 700.0;
			if ( reports.Allows( "p", at ) && daily.Allows( "p", at ) ) allowed++;
		}
		if ( allowed != 20 ) failures.Add( "Reports allowed in a day: " + allowed + ", not 20" );
	}

	static void Profanity( List<string> failures )
	{
		var filter = new PicassoShareProfanity();
		foreach ( var bad in new string[] { "fuuuck this", "f.u.c.k", "Sh1t skin", "b i t c h" } )
			if ( !filter.Finds( bad ) ) failures.Add( "The filter let “" + bad + "” through" );
		foreach ( var fine in new string[] { "Scunthorpe glow", "Class assassin", "Neon Jacket", "" } )
			if ( filter.Finds( fine ) ) failures.Add( "The filter refused “" + fine + "”" );
	}

	static void Sizes( List<string> failures, PicassoShareRules rules )
	{
		var effect = Share( "e", PicassoShareRules.EffectKind, "me", 1 );
		effect.Item = new string( 'x', 32 * 1024 + 1 );
		if ( rules.Refusal( effect ) == "" ) failures.Add( "An effect over 32 KB was taken" );
		var outfit = Share( "o", PicassoShareRules.OutfitKind, "me", 1 );
		outfit.Model = "models/citizen/citizen.vmdl";
		outfit.Item = new string( 'x', 90 * 1024 );
		if ( rules.Refusal( outfit ) != "" ) failures.Add( "A 90 KB outfit was refused: " + rules.Refusal( outfit ) );
		outfit.Item = new string( 'x', 96 * 1024 + 1 );
		if ( rules.Refusal( outfit ) == "" ) failures.Add( "An outfit over 96 KB was taken" );
		if ( rules.MostRecord > 128 * 1024 ) failures.Add( "A record may outgrow a 128 KB row" );
		var skin = Share( "s", PicassoShareRules.SkinKind, "me", 1 );
		if ( rules.Refusal( skin ) == "" ) failures.Add( "A weapon skin without its weapon was taken" );
		var unknown = Share( "u", "hat", "me", 1 );
		if ( rules.Refusal( unknown ) == "" ) failures.Add( "An unknown kind was taken" );
		// No cap per player: the rules have none to ask (a player's hundredth outfit on one character is refused only for
		// being a duplicate or by the publishing rate)
		var many = new List<PicassoShare>();
		for ( int i = 0; i < 100; i++ )
		{
			var mine = Share( "m" + i, PicassoShareRules.OutfitKind, "me", i );
			mine.Model = "models/citizen/citizen.vmdl";
			mine.Fingerprint = "f" + i;
			many.Add( mine );
		}
		var hundredth = Share( "h", PicassoShareRules.OutfitKind, "me", 200 );
		hundredth.Model = "models/citizen/citizen.vmdl";
		hundredth.Fingerprint = "new";
		foreach ( var kept in many )
			if ( rules.IsDuplicate( kept, hundredth ) || rules.IsSameName( kept, hundredth, "me" ) ) failures.Add( "A new outfit after 100 of one player's was refused" );
		var name = rules.Name( "  A\tname   with\u0001  spaces that runs far past thirty-two  " );
		if ( name.Length > 32 || name.Contains( "\t" ) || name.Contains( "  " ) ) failures.Add( "A name wasn't tidied: “" + name + "”" );
	}

	static void Duplicates( List<string> failures, PicassoShareRules rules )
	{
		var print = PicassoFingerprint.Of( "Light( 1 );\n\n  Glow( 2 );" );
		if ( print != PicassoFingerprint.Of( "Light( 1 ); Glow( 2 );" ) ) failures.Add( "Spacing changed a fingerprint" );
		var effect = Share( "a", PicassoShareRules.EffectKind, "me", 1 );
		effect.Fingerprint = print;
		var weaponEffect = Share( "b", PicassoShareRules.WeaponEffectKind, "you", 2 );
		weaponEffect.Fingerprint = print;
		if ( !rules.IsDuplicate( effect, weaponEffect ) ) failures.Add( "The same script as a weapon effect wasn't a duplicate" );
		var skin = Share( "c", PicassoShareRules.SkinKind, "me", 1 );
		skin.Fingerprint = "f";
		skin.Target = "w1";
		var other = Share( "d", PicassoShareRules.SkinKind, "me", 1 );
		other.Fingerprint = "f";
		other.Target = "w2";
		if ( rules.IsDuplicate( skin, other ) ) failures.Add( "The same skin on another weapon was a duplicate" );
		other.Target = "w1";
		if ( !rules.IsDuplicate( skin, other ) ) failures.Add( "The same skin on the same weapon wasn't a duplicate" );
		// Near-identical names: case and spaces aside, one author, one kind, one target
		var named = Share( "n", PicassoShareRules.SkinKind, "me", 1 );
		named.Name = "Neon Jacket";
		named.Target = "w1";
		var renamed = Share( "r", PicassoShareRules.SkinKind, "me", 2 );
		renamed.Name = "neon  JACKET";
		renamed.Target = "w1";
		if ( !rules.IsSameName( named, renamed, "me" ) ) failures.Add( "A near-identical name wasn't refused" );
		renamed.Target = "w2";
		if ( rules.IsSameName( named, renamed, "me" ) ) failures.Add( "The same name on another weapon was refused" );
		renamed.Target = "w1";
		if ( rules.IsSameName( named, renamed, "you" ) ) failures.Add( "Another author's same name was refused" );
		renamed.Name = "Neon Jackets";
		if ( rules.IsSameName( named, renamed, "me" ) ) failures.Add( "A different name was refused" );
	}

	static void Searches( List<string> failures, PicassoShareRules rules )
	{
		var listed = new List<PicassoShare>();
		var outfit = Share( "o", PicassoShareRules.OutfitKind, "1", 3 );
		outfit.AuthorName = "Picasso Painter";
		outfit.Model = "models/citizen/citizen.vmdl";
		outfit.Effects = "Neon Halo|Sparks";
		outfit.Items = "models/hats/top_hat.clothing";
		listed.Add( outfit );
		var skin = Share( "s", PicassoShareRules.SkinKind, "2", 2 );
		skin.AuthorName = "Rival";
		skin.Target = "weapons/physgun/w_physgun.vmdl";
		skin.Finishes = "Gold";
		listed.Add( skin );
		var effect = Share( "e", PicassoShareRules.EffectKind, "1", 1 );
		effect.AuthorName = "Picasso Painter";
		effect.Effects = "Neon Halo";
		effect.HasCode = true;
		effect.Part = "head";
		listed.Add( effect );

		var search = new PicassoShareSearch();
		if ( Found( rules, search, listed, "author:picasso" ) != "o,e" ) failures.Add( "author: found " + Found( rules, search, listed, "author:picasso" ) );
		if ( Found( rules, search, listed, "effect:\"neon halo\"" ) != "o,e" ) failures.Add( "effect: found " + Found( rules, search, listed, "effect:\"neon halo\"" ) );
		if ( Found( rules, search, listed, "character:citizen" ) != "o" ) failures.Add( "character: found " + Found( rules, search, listed, "character:citizen" ) );
		if ( Found( rules, search, listed, "weapon:physgun" ) != "s" ) failures.Add( "weapon: found " + Found( rules, search, listed, "weapon:physgun" ) );
		if ( Found( rules, search, listed, "kind:style" ) != "o" ) failures.Add( "kind:style found " + Found( rules, search, listed, "kind:style" ) );
		if ( Found( rules, search, listed, "kind:weapon-skin finish:gold" ) != "s" ) failures.Add( "kind+finish found " + Found( rules, search, listed, "kind:weapon-skin finish:gold" ) );
		if ( Found( rules, search, listed, "cosmetic:top_hat" ) != "o" ) failures.Add( "cosmetic: found " + Found( rules, search, listed, "cosmetic:top_hat" ) );
		if ( Found( rules, search, listed, "code:yes part:head" ) != "e" ) failures.Add( "code+part found " + Found( rules, search, listed, "code:yes part:head" ) );
		if ( Found( rules, search, listed, "rival" ) != "s" ) failures.Add( "a free word found " + Found( rules, search, listed, "rival" ) );
		if ( Found( rules, search, listed, "nothing-like-this" ) != "" ) failures.Add( "an unknown word found something" );

		var words = new PicassoShareVocabulary();
		words.Build( listed );
		var suggestions = new List<PicassoShareSuggestion>();
		search.Suggest( "auth", words, suggestions );
		if ( suggestions.Count == 0 || suggestions[0].Completion != "author:" ) failures.Add( "“auth” didn't suggest author:" );
		search.Suggest( "glow author:pic", words, suggestions );
		if ( suggestions.Count == 0 || suggestions[0].Label != "author:Picasso Painter" ) failures.Add( "author:pic didn't suggest the author" );
		else if ( search.Complete( "glow author:pic", suggestions[0] ) != "glow author:\"Picasso Painter\" " ) failures.Add( "Completing gave “" + search.Complete( "glow author:pic", suggestions[0] ) + "”" );
		search.Suggest( "weapon:", words, suggestions );
		if ( suggestions.Count < 2 || suggestions[0].Label != "weapon:held" || suggestions[1].Label != "weapon:w_physgun" && suggestions[1].Label.IndexOf( "physgun" ) < 0 ) failures.Add( "weapon: suggested " + suggestions.Count + " values" );
		var tokens = search.Tokens( "glow author:\"Picasso Painter\"" );
		if ( tokens.Count != 2 || search.Without( "glow author:\"Picasso Painter\"", tokens[1] ) != "glow" ) failures.Add( "A filter chip couldn't be taken out of the search" );
	}

	static string Found( PicassoShareRules rules, PicassoShareSearch search, List<PicassoShare> listed, string text )
	{
		var query = new PicassoShareQuery();
		search.Fill( search.Tokens( text ), query );
		query.Character = query.Character.Replace( ' ', '_' );
		var found = "";
		foreach ( var share in listed )
			if ( rules.Shows( share, query ) ) found += (found == "" ? "" : ",") + share.Id;
		return found;
	}

	static void Orders( List<string> failures, PicassoShareRules rules )
	{
		var list = new List<PicassoShare>();
		var low = Share( "low", PicassoShareRules.EffectKind, "1", 3 );
		var high = Share( "high", PicassoShareRules.EffectKind, "1", 1 );
		high.Ups = 4;
		high.Trend = 2f;
		var mid = Share( "mid", PicassoShareRules.EffectKind, "1", 2 );
		mid.Ups = 2;
		mid.Trend = 3f;
		rules.Insert( list, high );
		rules.Insert( list, low );
		rules.Insert( list, mid );
		if ( list[0].Id != "low" || list[2].Id != "high" ) failures.Add( "Insert didn't keep newest first" );
		rules.Sort( list, PicassoShareRules.Top );
		if ( list[0].Id != "high" || list[1].Id != "mid" ) failures.Add( "Top didn't put the most votes first" );
		rules.Sort( list, PicassoShareRules.Trending );
		if ( list[0].Id != "mid" ) failures.Add( "Trending didn't put the trend first" );
		low.Uses = 9;
		rules.Sort( list, PicassoShareRules.Popular );
		if ( list[0].Id != "low" || list[1].Id != "high" ) failures.Add( "Popular didn't put the most used first, then the most votes" );
		// One 5-star review is below twenty at 4.5; no reviews is last
		low.Rating = 5f;
		low.Ratings = 1;
		mid.Rating = 4.5f;
		mid.Ratings = 20;
		rules.Sort( list, PicassoShareRules.Rated );
		if ( list[0].Id != "mid" || list[1].Id != "low" || list[2].Id != "high" ) failures.Add( "Top rated didn't weigh how many reviewed it" );
	}

	// Insert by halving puts every share where the old walk from the front did (ties: after those already in), in any
	// arrival order; IndexOf finds each by id, among ties too, and says -1 for one not there
	static void Inserts( List<string> failures, PicassoShareRules rules )
	{
		var times = new long[] { 5, 9, 1, 5, 5, 7, 0, 9, 3, 5, 12, 1, 7, 7, 2, 9 };
		var orders = new string[] { "as given", "oldest first", "newest first" };
		for ( int order = 0; order < orders.Length; order++ )
		{
			var arriving = new List<PicassoShare>();
			for ( int i = 0; i < times.Length; i++ ) arriving.Add( Share( "s" + i, PicassoShareRules.EffectKind, "1", times[i] ) );
			if ( order == 1 ) arriving.Sort( ( a, b ) => a.Created.CompareTo( b.Created ) );
			if ( order == 2 ) arriving.Sort( ( a, b ) => b.Created.CompareTo( a.Created ) );
			var halved = new List<PicassoShare>();
			var walked = new List<PicassoShare>();
			foreach ( var share in arriving )
			{
				rules.Insert( halved, share );
				var at = 0;
				while ( at < walked.Count && walked[at].Created >= share.Created ) at++;
				walked.Insert( at, share );
			}
			var same = halved.Count == walked.Count;
			for ( int i = 0; same && i < halved.Count; i++ ) same = halved[i].Id == walked[i].Id;
			if ( !same ) failures.Add( "Insert: not where the walk from the front put them (" + orders[order] + ")" );
			var found = true;
			for ( int i = 0; i < halved.Count; i++ ) found = found && rules.IndexOf( halved, halved[i] ) == i;
			if ( !found ) failures.Add( "IndexOf: a share wasn't found where it is (" + orders[order] + ")" );
		}
		var list = new List<PicassoShare>();
		rules.Insert( list, Share( "a", PicassoShareRules.EffectKind, "1", 4 ) );
		if ( rules.IndexOf( list, Share( "b", PicassoShareRules.EffectKind, "1", 4 ) ) != -1 ) failures.Add( "IndexOf: found a share that isn't there" );
		// Out of order (a time changed in place): still found
		rules.Insert( list, Share( "c", PicassoShareRules.EffectKind, "1", 2 ) );
		list[1].Created = 8;
		if ( rules.IndexOf( list, list[1] ) != 1 ) failures.Add( "IndexOf: missed a share out of order" );
		var many = new List<PicassoShare>();
		for ( int i = 0; i < 2000; i++ ) rules.Insert( many, Share( "m" + i, PicassoShareRules.EffectKind, "1", 2000 - i ) );
		if ( many[0].Id != "m0" || many[1999].Id != "m1999" || rules.IndexOf( many, many[1234] ) != 1234 ) failures.Add( "Insert: 2,000 newest first aren't in order" );
	}
}
