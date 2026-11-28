/// <summary>Registers posing's loadout section (<see cref="PicassoPosesLoadoutPart"/>) with the loadouts.</summary>
public static class PicassoPosesLoadout
{
	public static void Register( Scene scene )
	{
		var loadouts = scene.GetSystem<PicassoLoadoutSystem>();
		if ( loadouts is not null ) loadouts.Register( new PicassoPosesLoadoutPart() );
	}
}
