/// <summary>The effects you wear (names and scripts); one the server blocks is left out and named.</summary>
public sealed class PicassoLoadoutEffectsPart : PicassoLoadoutPart
{
	public override string Key() => "effects";
	public override string Title() => "Effects";
	public override string Icon() => "/ui/badges/effects.svg";
	public override int Order() => 40;
	public override string Capability() => PicassoAdminCapability.Effects;

	public override string Export( Scene scene )
	{
		var effects = scene.GetSystem<PicassoEffectsSystem>();
		return effects is null ? "" : effects.Export();
	}

	public override string Apply( Scene scene, string text )
	{
		var effects = scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return "";
		var outfit = Read( text );
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		var left = new List<string>();
		var why = "";
		for ( int i = outfit.Effects.Count - 1; i >= 0; i-- )
		{
			var share = outfit.Effects[i];
			var refusal = rules is null || share is null ? "" : rules.ItemRefusal( PicassoAdminItemKind.Effect, PicassoFingerprint.Of( share.Source ?? "" ), Connection.Local ) ?? "";
			if ( share is not null && refusal == "" ) continue;
			if ( share is not null ) left.Insert( 0, share.Name ?? "" );
			why = refusal;
			outfit.Effects.RemoveAt( i );
		}
		effects.Import( Json.Serialize( outfit ) );
		return left.Count == 0 ? "" : $"Effects left out: {string.Join( ", ", left )} ({why}).";
	}

	public override string Describe( string text )
	{
		var count = Read( text ).Effects.Count;
		return count == 0 ? "No effects" : count == 1 ? "1 effect" : $"{count} effects";
	}

	static PicassoEffectsOutfit Read( string text )
	{
		PicassoEffectsOutfit outfit = null;
		if ( !string.IsNullOrWhiteSpace( text ) )
		{
			try
			{
				outfit = Json.Deserialize<PicassoEffectsOutfit>( text );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso loadouts: couldn't read effects: {e.Message}" );
			}
		}
		if ( outfit is null ) outfit = new PicassoEffectsOutfit();
		if ( outfit.Effects is null ) outfit.Effects = new List<PicassoEffectShare>();
		return outfit;
	}
}
