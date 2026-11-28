/// <summary>
/// The loadouts' "emotes" section: your favourite emotes and poses, the emote wheel's slots and the saved pose last
/// used, as <c>{Favourites, Wheel, Selected}</c>. Applied through <see cref="PicassoPoseSystem"/>'s settings (saved, and
/// the selected pose held when this character has it).
/// </summary>
public sealed class PicassoPosesLoadoutPart : PicassoLoadoutPart
{
	public override string Key() => "emotes";
	public override string Title() => "Emotes and poses";
	public override string Icon() => "/ui/badges/poses.svg";
	public override int Order() => 80;

	public override string Export( Scene scene )
	{
		var poses = scene.GetSystem<PicassoPoseSystem>();
		if ( poses is null ) return "";
		var kept = new PicassoPosePrefs();
		kept.Favourites = poses.Prefs.Favourites;
		kept.Wheel = poses.Prefs.Wheel;
		kept.Selected = poses.Prefs.Selected;
		return Json.Serialize( kept );
	}

	public override string Apply( Scene scene, string text )
	{
		var poses = scene.GetSystem<PicassoPoseSystem>();
		if ( poses is null ) return "Emotes aren't available here.";
		if ( string.IsNullOrEmpty( text ) ) return "";
		PicassoPosePrefs kept = null;
		try
		{
			if ( text.Length <= 64 * 1024 ) kept = Json.Deserialize<PicassoPosePrefs>( text );
		}
		catch ( Exception e )
		{
			kept = null;
		}
		if ( kept is null ) return "Skipped: the emote favourites couldn't be read.";
		kept.Tidy();
		return poses.ApplyKept( kept.Favourites, kept.Wheel, kept.Selected );
	}

	public override string Describe( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		try
		{
			var kept = text.Length <= 64 * 1024 ? Json.Deserialize<PicassoPosePrefs>( text ) : null;
			if ( kept is null || kept.Favourites is null ) return "";
			return kept.Favourites.Count == 1 ? "1 favourite emote" : kept.Favourites.Count + " favourite emotes";
		}
		catch ( Exception e )
		{
			return "";
		}
	}
}
