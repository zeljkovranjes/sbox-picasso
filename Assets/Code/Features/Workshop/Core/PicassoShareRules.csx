/// <summary>
/// The workshop's rules, the Player Model Selector's where it has them:
/// - kinds: outfits, effects, weapon skins, cosmetic skins, weapon effects (effects meant for weapons), finishes, view
///   model skins and view model effects (appearance code as text, at most 16,000 characters; Target the arms model made
///   for, "" fits any arms; a view model effect's Part is "hands");
/// - a name is at most 32 characters, a description 160, trimmed, control characters and runs of spaces taken out, and
///   no profanity (<see cref="PicassoShareProfanity"/>, checked by the host);
/// - an outfit's own JSON is at most 96 KB, an effect's, skin's, weapon effect's or finish's 32 KB, and a whole
///   record (the share with its item, as saved) at most 120 KB, so each fits one 128 KB database row with room; votes
///   and reports live in tables of their own (<see cref="PicassoShareTally"/>), so no record grows with popularity;
/// - there is no cap per player: only the publishing rate (the server's rules) and the most the server keeps (2,000 by
///   default, a host setting; the cloud workshop's server has its own);
/// - nothing is published twice, whoever published it and whether listed or not: the same script (or outfit) has one
///   fingerprint (<see cref="PicassoFingerprint"/>, the effects library's), whatever its name or spacing; and one author
///   has no two near-identical names (case and spaces aside) of one kind on one character, weapon or cosmetic;
/// - lists run newest first, top voted first, or trending first (votes of the last 7 days, newer counting more);
/// - an author may unpublish their share (hidden from everyone else, kept to publish again) or delete it for good;
/// - reports: one per player per share, never on your own; a share is held (hidden) once at least 5 players (the
///   server policy's number) reported it and they are at least 20% of everyone who voted on or reported it; held for 24
///   hours (the policy's) of the host's running time without its author's edit, it is deleted; the author's first edit
///   clears its reports; the host may restore it;
/// - per player: 10 votes in 10 seconds, 30 asks (lists, items) in 10 seconds, 6 changes (publish, edit, unpublish,
///   delete) in 30 seconds, 5 reports in 10 minutes and 20 a day.
/// </summary>
public sealed class PicassoShareRules
{
	public const string OutfitKind = "outfit";
	public const string EffectKind = "effect";
	public const string SkinKind = "skin";
	public const string CosmeticSkinKind = "cosmetic-skin";
	public const string WeaponEffectKind = "weapon-effect";
	public const string FinishKind = "finish";
	public const string ViewModelKind = "viewmodel";
	public const string ViewModelEffectKind = "viewmodel-effect";
	/// <summary>A pose (Poses' PicassoPoseFile as JSON, picture included); Model = what it was made on; Items = the games it needs.</summary>
	public const string PoseKind = "pose";
	/// <summary>A sticker design: its code as text (Stickers' PicassoStickerCode, starting with "Sticker"), no address in it.</summary>
	public const string StickerKind = "sticker";
	/// <summary>An animation: its code as text (Animations' PicassoAnimationCode, first line <c>Animation "Name"</c>); Model = the character it was made on ("" any).</summary>
	public const string AnimationKind = "animation";
	/// <summary>Eyes: Customize's PicassoEyes as JSON with its drawing (colours, numbers and shape names only, no path or script), at most 12 KB.</summary>
	public const string EyesKind = "eyes";

	/// <summary>Most recent first.</summary>
	public const string Newest = "newest";
	/// <summary>Most votes (ups less downs) first.</summary>
	public const string Top = "top";
	/// <summary>Recent votes and uses first (the last week, newer counting more).</summary>
	public const string Trending = "trending";
	/// <summary>Most used first (Wear, Use, Keep a copy: the Steam Workshop's subscribers), then most votes.</summary>
	public const string Popular = "popular";
	/// <summary>Best rated first: review stars weighted by how many reviewed it, then most votes.</summary>
	public const string Rated = "rated";

	/// <summary>The most animations one author may have published (neither unpublished nor deleted).</summary>
	public const int MostAnimationsEach = 50;

	/// <summary>Picasso's creator (steamcommunity.com/id/chomnr): their name shows in gold with a badge, by Steam id only.</summary>
	public const string CreatorSteamId = "76561199542962865";

	// The saved library's format: 2 added skins, finishes, votes, reports and fingerprints (2026-11-24)
	const int CurrentFormat = 2;
	const int MostName = 32;
	const int MostDescription = 160;
	const int MostOutfit = 96 * 1024;
	const int MostSmall = 32 * 1024;
	const int MostViewModel = 16000;
	const int MostPose = 48 * 1024;
	const int MostSticker = 16 * 1024;
	const int MostAnimation = 48 * 1024;
	// Eyes with their drawing (gradient, pupil shape, up to 2 x 10 layers, an animation): about 12 KB at most
	const int MostEyes = 12 * 1024;
	// Rated: an average this many reviews pull towards PriorStars, so one 5-star review doesn't top a hundred 4.8s
	const float PriorReviews = 3f;
	const float PriorStars = 3f;
	const int MostRecordLength = 120 * 1024;
	const int VotesAtOnce = 10;
	const int AsksAtOnce = 30;
	const double LimitSeconds = 10.0;
	const int ChangesAtOnce = 6;
	const double ChangeSeconds = 30.0;
	const int ReportsAtOnce = 5;
	const double ReportSeconds = 600.0;
	const int ReportsADay = 20;
	const double DaySeconds = 86400.0;
	const long TicksPerSecond = 10000000L;
	const int MostWords = 240;

	/// <summary>What a report can say.</summary>
	public string[] ReportReasons = new string[] { "offensive", "broken", "stolen", "spam", "other" };

	/// <summary>A name lower case with no spaces: one author can't have two names that differ only in those.</summary>
	public string NameKey( string name )
	{
		var key = new System.Text.StringBuilder();
		foreach ( var c in name ?? "" )
			if ( !char.IsWhiteSpace( c ) ) key.Append( char.ToLowerInvariant( c ) );
		return key.ToString();
	}

	/// <summary>Whether <paramref name="kept"/> is <paramref name="author"/>'s with a near-identical name to <paramref name="share"/>, on the same kind and target.</summary>
	public bool IsSameName( PicassoShare kept, PicassoShare share, string author )
	{
		if ( kept.Author != author || kept.Kind != share.Kind || kept.Model != share.Model || kept.Target != share.Target ) return false;
		return NameKey( kept.Name ) == NameKey( share.Name );
	}

	/// <summary>The saved library's format now.</summary>
	public int Format => CurrentFormat;

	/// <summary>The most characters of a name and of a description.</summary>
	public int NameLength => MostName;
	public int DescriptionLength => MostDescription;

	/// <summary>The most characters of a share's search words.</summary>
	public int WordsLength => MostWords;

	/// <summary>The most characters a whole saved record (a share with its item, as JSON) may have.</summary>
	public int MostRecord => MostRecordLength;

	/// <summary>A limiter for one player's votes.</summary>
	public PicassoShareLimiter VoteLimiter() => new PicassoShareLimiter( VotesAtOnce, LimitSeconds );

	/// <summary>A limiter for one player's asks (the listing, items).</summary>
	public PicassoShareLimiter AskLimiter() => new PicassoShareLimiter( AsksAtOnce, LimitSeconds );

	/// <summary>A limiter for one player's changes (publish, edit, unpublish, publish again, delete).</summary>
	public PicassoShareLimiter ChangeLimiter() => new PicassoShareLimiter( ChangesAtOnce, ChangeSeconds );

	/// <summary>Limiters for one player's reports: in a short window, and in a day.</summary>
	public PicassoShareLimiter ReportLimiter() => new PicassoShareLimiter( ReportsAtOnce, ReportSeconds );
	public PicassoShareLimiter DailyReportLimiter() => new PicassoShareLimiter( ReportsADay, DaySeconds );

	/// <summary>
	/// The most characters a publish message (a share with its item) may have: the biggest item twice over (the item is
	/// JSON inside JSON, its quotes escaped) and room for the rest. Checked before the message is read at all.
	/// </summary>
	public int MostMessage => 2 * MostOutfit + 4 * 1024;

	/// <summary><paramref name="text"/> trimmed, control characters and runs of whitespace taken out, cut to <paramref name="most"/> characters.</summary>
	public string Tidy( string text, int most )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";

		var tidy = "";
		var space = false;
		for ( int i = 0; i < text.Length && tidy.Length < most; i++ )
		{
			var c = text[i];
			if ( char.IsControl( c ) || char.IsWhiteSpace( c ) )
			{
				space = tidy.Length > 0;
				continue;
			}
			if ( space ) tidy += " ";
			space = false;
			tidy += c;
		}
		return tidy.Length > most ? tidy.Substring( 0, most ) : tidy;
	}

	/// <summary>A name, tidied; "Untitled" when nothing is left.</summary>
	public string Name( string text )
	{
		var name = Tidy( text, MostName );
		return name == "" ? "Untitled" : name;
	}

	/// <summary>A description, tidied.</summary>
	public string Description( string text ) => Tidy( text, MostDescription );

	/// <summary>A model's, weapon's or cosmetic's name from its path: "models/citizen/citizen.vmdl" is "citizen".</summary>
	public string NameOfPath( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return "";
		var start = path.LastIndexOf( '/' ) + 1;
		var end = path.LastIndexOf( '.' );
		if ( end <= start ) end = path.Length;
		return path.Substring( start, end - start ).Replace( '_', ' ' );
	}

	/// <summary>A kind's name for people, one or many.</summary>
	public string KindName( string kind, bool many )
	{
		var name = kind == OutfitKind ? "outfit"
			: kind == EffectKind ? "effect"
			: kind == SkinKind ? "weapon skin"
			: kind == CosmeticSkinKind ? "cosmetic skin"
			: kind == WeaponEffectKind ? "weapon effect"
			: kind == FinishKind ? "finish"
			: kind == ViewModelKind ? "view model skin"
			: kind == ViewModelEffectKind ? "view model effect"
			: kind == PoseKind ? "pose"
			: kind == StickerKind ? "sticker"
			: kind == AnimationKind ? "animation"
			: kind == EyesKind ? "eyes"
			: "thing";
		if ( !many ) return name;
		return kind == FinishKind ? "finishes" : kind == EyesKind ? "eyes" : name + "s";
	}

	/// <summary>Whether <paramref name="kind"/> is something the workshop keeps.</summary>
	public bool IsKind( string kind ) => MostBytes( kind ) > 0;

	/// <summary>Whether shares of <paramref name="kind"/> are for something (<see cref="PicassoShare.Target"/>): skins, weapon effects.</summary>
	public bool HasTarget( string kind ) => IsSkin( kind ) || kind == WeaponEffectKind || IsViewModel( kind );

	/// <summary>Whether <paramref name="kind"/> is a view model share: appearance code as text, made for an arms model (<see cref="PicassoShare.Target"/>, "" for any).</summary>
	public bool IsViewModel( string kind ) => kind == ViewModelKind || kind == ViewModelEffectKind;

	/// <summary>Whether <paramref name="kind"/> is a skin, a weapon's or a cosmetic's (one skin API, keyed by what it is for).</summary>
	public bool IsSkin( string kind ) => kind == SkinKind || kind == CosmeticSkinKind;

	/// <summary>Whether shares of <paramref name="kind"/> hold an effect (its script runs in the effects library).</summary>
	public bool IsEffect( string kind ) => kind == EffectKind || kind == WeaponEffectKind;

	/// <summary>The most characters a share of <paramref name="kind"/> may hold; 0 for no such kind.</summary>
	public int MostBytes( string kind )
	{
		if ( kind == OutfitKind ) return MostOutfit;
		if ( IsViewModel( kind ) ) return MostViewModel;
		if ( IsSkin( kind ) ) return MostSmall;
		if ( kind == EffectKind || kind == WeaponEffectKind || kind == FinishKind ) return MostSmall;
		if ( kind == PoseKind ) return MostPose;
		if ( kind == StickerKind ) return MostSticker;
		if ( kind == AnimationKind ) return MostAnimation;
		if ( kind == EyesKind ) return MostEyes;
		return 0;
	}

	/// <summary>Why <paramref name="share"/> can't be published, or "" when it can.</summary>
	public string Refusal( PicassoShare share )
	{
		var most = MostBytes( share.Kind );
		if ( most == 0 ) return "That isn't something the workshop keeps.";
		if ( share.Item == "" ) return "There's nothing in it.";
		if ( share.Item.Length > most ) return "It's too big to publish (" + (share.Item.Length + 1023) / 1024 + " KB, at most " + most / 1024 + " KB).";
		if ( share.Kind == OutfitKind && share.Model == "" ) return "An outfit needs the character it was made on.";
		if ( share.Kind == SkinKind && share.Target == "" ) return "A weapon skin needs the weapon it was made on.";
		if ( share.Kind == CosmeticSkinKind && share.Target == "" ) return "A cosmetic skin needs the cosmetic it was made on.";
		if ( share.Kind == StickerKind && !share.Item.StartsWith( "Sticker" ) ) return "That isn't a sticker's code.";
		if ( share.Kind == EyesKind && !share.Item.TrimStart().StartsWith( "{" ) ) return "Those aren't eyes.";
		if ( share.Kind == StickerKind && (share.Item.IndexOf( "http", System.StringComparison.OrdinalIgnoreCase ) >= 0 || share.Item.Contains( "://" )) ) return "Links aren't allowed: remove it to post.";
		if ( share.Kind == AnimationKind && !IsAnimationCode( share.Item ) ) return "That isn't an animation's code.";
		return "";
	}

	/// <summary>Whether <paramref name="item"/> reads as an animation's code: it starts with the word "Animation".</summary>
	public bool IsAnimationCode( string item ) => item is not null && item.StartsWith( "Animation" ) && (item.Length == 9 || !char.IsLetterOrDigit( item[9] ) && item[9] != '_');

	/// <summary>
	/// Why <paramref name="author"/> can't publish another animation, given every share kept (<paramref name="shares"/>):
	/// they have <see cref="MostAnimationsEach"/> published already; "" when they can.
	/// </summary>
	public string AnimationCapRefusal( List<PicassoShare> shares, string author )
	{
		var published = 0;
		foreach ( var kept in shares )
			if ( kept.Kind == AnimationKind && kept.Author == author && !kept.Hidden ) published++;
		return published >= MostAnimationsEach ? "You have published " + MostAnimationsEach + " animations, the most allowed: unpublish or delete one first." : "";
	}

	/// <summary>
	/// Whether <paramref name="kept"/> is <paramref name="share"/> published again: the same fingerprint, among effects
	/// and weapon effects alike (one script), for a skin on the same weapon or cosmetic.
	/// </summary>
	public bool IsDuplicate( PicassoShare kept, PicassoShare share )
	{
		if ( share.Fingerprint == "" || kept.Fingerprint != share.Fingerprint ) return false;
		if ( IsEffect( share.Kind ) ) return IsEffect( kept.Kind );
		if ( kept.Kind != share.Kind ) return false;
		return !IsSkin( share.Kind ) || kept.Target == share.Target;
	}

	/// <summary>Whether <paramref name="share"/> shows for <paramref name="query"/>.</summary>
	public bool Shows( PicassoShare share, PicassoShareQuery query )
	{
		if ( query.Kind != "" && share.Kind != query.Kind ) return false;
		if ( query.KindFilter != "" && share.Kind != query.KindFilter ) return false;
		if ( !share.IsListed() && !query.WithUnlisted ) return false;
		if ( query.Author != "" && share.Author != query.Author ) return false;
		if ( query.AuthorName != "" && !Has( share.AuthorName, query.AuthorName ) ) return false;
		if ( query.Model != "" && !PicassoCharacterBinding.Same( share.Model, query.Model ) ) return false;
		// "For my model": made on this character, or for these arms; a share made for neither fits any
		if ( query.ForModel != "" && !PicassoCharacterBinding.Fits( share.Model, query.ForModel ) ) return false;
		if ( query.ForArms != "" && IsViewModel( share.Kind ) && !PicassoCharacterBinding.Fits( share.Target, query.ForArms ) ) return false;
		if ( query.Character != "" && !Has( share.Model, query.Character ) ) return false;
		if ( query.Target != "" && share.Target != query.Target ) return false;
		if ( query.Targets.Count > 0 && !query.Targets.Contains( share.Target ) && !HasAny( share.Items, query.Targets ) ) return false;
		if ( query.Weapon != "" && (share.Kind != SkinKind && share.Kind != WeaponEffectKind || !Has( share.Target, query.Weapon )) ) return false;
		if ( query.Cosmetic != "" && !(share.Kind == CosmeticSkinKind && Has( share.Target, query.Cosmetic )) && !Has( share.Items, query.Cosmetic ) ) return false;
		if ( query.Effect != "" && !Has( share.Effects, query.Effect ) ) return false;
		if ( query.Part != "" && share.Part != query.Part ) return false;
		if ( query.Finish != "" && !Has( share.Finishes, query.Finish ) ) return false;
		if ( query.HasCode && !share.HasCode ) return false;
		if ( query.NoCode && share.HasCode ) return false;
		if ( query.HasMinVotes && share.Score() < query.MinVotes ) return false;
		if ( query.Since > 0 && share.Created < query.Since ) return false;
		foreach ( var word in query.Words )
			if ( !Has( share.Name, word ) && !Has( share.Description, word ) && !Has( share.AuthorName, word ) && !Has( share.Words, word ) && !Has( share.Effects, word ) ) return false;
		return true;
	}

	// Whether '|'-separated <paramref name="items"/> holds any of <paramref name="wanted"/> (a whole path each)
	static bool HasAny( string items, List<string> wanted )
	{
		if ( string.IsNullOrEmpty( items ) ) return false;
		foreach ( var item in wanted )
		{
			var at = items.IndexOf( item, System.StringComparison.Ordinal );
			if ( at < 0 ) continue;
			var end = at + item.Length;
			if ( (at == 0 || items[at - 1] == '|') && (end == items.Length || items[end] == '|') ) return true;
		}
		return false;
	}

	/// <summary>Seconds in a time span a search can ask for (<c>within:</c> day, week, month); 0 for any time.</summary>
	public double SpanSeconds( string within )
	{
		if ( within == "day" ) return DaySeconds;
		if ( within == "week" ) return 7 * DaySeconds;
		if ( within == "month" ) return 30 * DaySeconds;
		return 0;
	}

	/// <summary>Ticks in <paramref name="seconds"/>.</summary>
	public long Ticks( double seconds ) => (long)(seconds * TicksPerSecond);

	static bool Has( string text, string search ) => text is not null && text.IndexOf( search, System.StringComparison.OrdinalIgnoreCase ) >= 0;

	/// <summary>
	/// Puts <paramref name="share"/> into <paramref name="list"/>, newest first, after every share made at the same time
	/// or later. Found by halving (the list is newest first), so a listing of n shares goes in with n log n steps.
	/// </summary>
	public void Insert( List<PicassoShare> list, PicassoShare share ) => list.Insert( Place( list, share.Created ), share );

	/// <summary>Where a share made at <paramref name="created"/> goes in <paramref name="list"/> (newest first): after every one made then or later.</summary>
	public int Place( List<PicassoShare> list, long created )
	{
		var low = 0;
		var high = list.Count;
		while ( low < high )
		{
			var mid = (low + high) / 2;
			if ( list[mid].Created >= created ) low = mid + 1;
			else high = mid;
		}
		return low;
	}

	/// <summary>Where <paramref name="share"/> (by id, made at its <see cref="PicassoShare.Created"/>) is in <paramref name="list"/> (newest first); -1 when it isn't.</summary>
	public int IndexOf( List<PicassoShare> list, PicassoShare share )
	{
		// Shares made at the same time sit just before its place
		for ( int i = Place( list, share.Created ) - 1; i >= 0 && list[i].Created == share.Created; i-- )
			if ( list[i].Id == share.Id ) return i;
		// Not where its time puts it (a list out of order): looked for one by one
		for ( int j = 0; j < list.Count; j++ )
			if ( list[j].Id == share.Id ) return j;
		return -1;
	}

	/// <summary>Orders <paramref name="list"/> (newest first already) by <paramref name="order"/>; newest first among equals.</summary>
	public void Sort( List<PicassoShare> list, string order )
	{
		if ( order == Top ) list.Sort( ( a, b ) => ByScore( a, b ) );
		if ( order == Trending ) list.Sort( ( a, b ) => ByTrend( a, b ) );
		if ( order == Popular ) list.Sort( ( a, b ) => ByUses( a, b ) );
		if ( order == Rated ) list.Sort( ( a, b ) => ByRating( a, b ) );
	}

	/// <summary>
	/// A share's rating for ordering by "Top rated": its review stars pulled towards 3 by three made-up reviews, so a
	/// share rated by many players outranks one with a single review; 0 with no reviews.
	/// </summary>
	public float RatedValue( PicassoShare share ) => share.Ratings <= 0 ? 0f : (share.Rating * share.Ratings + PriorStars * PriorReviews) / (share.Ratings + PriorReviews);

	int ByRating( PicassoShare a, PicassoShare b )
	{
		var ra = RatedValue( a );
		var rb = RatedValue( b );
		if ( ra != rb ) return ra > rb ? -1 : 1;
		return ByScore( a, b );
	}

	static int ByUses( PicassoShare a, PicassoShare b )
	{
		if ( a.Uses != b.Uses ) return b.Uses - a.Uses;
		return ByScore( a, b );
	}

	static int ByScore( PicassoShare a, PicassoShare b )
	{
		var score = b.Score() - a.Score();
		return score != 0 ? score : ByAge( a, b );
	}

	static int ByTrend( PicassoShare a, PicassoShare b )
	{
		if ( a.Trend != b.Trend ) return a.Trend > b.Trend ? -1 : 1;
		return ByAge( a, b );
	}

	static int ByAge( PicassoShare a, PicassoShare b )
	{
		if ( a.Created != b.Created ) return a.Created > b.Created ? -1 : 1;
		return string.CompareOrdinal( a.Id, b.Id );
	}

	/// <summary>Whether <paramref name="reason"/> is one a report can give.</summary>
	public bool IsReason( string reason )
	{
		foreach ( var known in ReportReasons )
			if ( known == reason ) return true;
		return false;
	}
}
