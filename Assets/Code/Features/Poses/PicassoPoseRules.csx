/// <summary>
/// The server's rules for emotes and posing props: what the host takes from a player and what each machine shows of
/// another. A state is refused or cut down, never trusted: shared props only within the shared limits, and the host's
/// switches ("emotes", "poseprops"; AdminModels' PicassoAdminCapability) and blocks ("prop" by model path, "mount" by
/// game; PicassoAdminItemKind). String keys until AdminModels' consts land.
/// </summary>
public static class PicassoPoseRules
{
	/// <summary>On the host: whether <paramref name="caller"/> may show <paramref name="state"/> (already well formed).</summary>
	public static bool Allows( Scene scene, Connection caller, PicassoPoseState state )
	{
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		if ( state.IsActive && rules is not null && !rules.Allows( "emotes", caller ) ) return false;
		if ( state.Pose is null ) return true;
		if ( state.Pose.Props.Count > PicassoPoseLimits.MostSharedProps ) return false;
		if ( state.Pose.Props.Count > 0 && rules is not null && !rules.Allows( "poseprops", caller ) ) return false;
		return true;
	}

	/// <summary>On every machine: whether another player's <paramref name="state"/> is shown here.</summary>
	public static bool Shows( Scene scene, string owner, PicassoPoseState state )
	{
		return state.Pose is null || state.Pose.Props.Count <= PicassoPoseLimits.MostSharedProps;
	}

	/// <summary>Whether <paramref name="prop"/> of <paramref name="wearer"/> shows here (the host's prop and game blocks).</summary>
	public static bool ShowsProp( Scene scene, Connection wearer, PicassoPoseProp prop )
	{
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return true;
		if ( !rules.ShowsItem( "prop", (prop.Model ?? "").ToLowerInvariant(), wearer ) ) return false;
		return prop.Mount == "" || rules.ShowsItem( "mount", prop.Mount, wearer );
	}
}
