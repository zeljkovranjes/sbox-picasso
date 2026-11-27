/// <summary>
/// Trying a share on your own character in the world, without keeping anything: shown until <see cref="End"/> (the
/// item page closes, or another item is picked), never saved, never sent to other players.
/// - Effects and weapon effects run as the effects system's preview (<c>PicassoEffectsSystem.ShowPreview</c>).
/// - Outfits show whole: their effects in place of yours (<c>TryOnOutfit</c>), their cosmetics (<c>TryOnAll</c>), and, on
///   the character they were made on, their look and paint (<c>TryOn</c> in Customize and Paint).
/// - Skins and finishes go through <see cref="PicassoWorkshopApply.TryOn"/>.
/// </summary>
public sealed class PicassoWorkshopTryOn
{
	PicassoEffectsSystem _effects;
	PicassoWorkshopApply _apply;
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	PicassoShareRules _rules = new PicassoShareRules();
	bool _effect;
	bool _outfit;
	bool _skin;

	public PicassoWorkshopTryOn( PicassoEffectsSystem effects, PicassoWorkshopApply apply )
	{
		_effects = effects;
		_apply = apply;
	}

	/// <summary>The id of the share being tried on; "" for none.</summary>
	public string Showing { get; private set; } = "";

	/// <summary>Tries <paramref name="share"/> (its <paramref name="item"/>) on, in place of what was tried before; returns what to tell the player.</summary>
	public string Start( PicassoShare share, string item )
	{
		End();
		Showing = share.Id;

		if ( _rules.IsEffect( share.Kind ) )
		{
			var source = _contents.Source( item );
			if ( source == "" ) return "“" + share.Name + "” has no script to show.";
			_effects.ShowPreview( source );
			_effect = true;
			return "Trying on “" + share.Name + "”.";
		}
		if ( share.Kind == PicassoShareRules.OutfitKind ) return StartOutfit( share, item );

		_skin = true;
		var answer = _apply.TryOn( share.Kind, item );
		return answer == "" ? "Trying on “" + share.Name + "”." : answer;
	}

	string StartOutfit( PicassoShare share, string item )
	{
		PicassoOutfit outfit = null;
		try
		{
			outfit = Json.Deserialize<PicassoOutfit>( item );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso workshop: couldn't read an outfit to try on ({item.Length} characters): {e.Message}" );
		}
		if ( outfit is null ) return "“" + share.Name + "” couldn't be read.";

		var scene = Game.ActiveScene;
		_outfit = true;
		_effects.TryOnOutfit( outfit.Effects ?? "" );
		scene.GetSystem<PicassoDresserSystem>().TryOnAll( outfit.Cosmetics ?? new List<PicassoCosmetic>() );
		var outfits = scene.GetSystem<PicassoOutfitSystem>();
		if ( outfit.Model != outfits.Character ) return "Trying on “" + share.Name + "”: its cosmetics and effects (its look and paint are for another character).";
		scene.GetSystem<PicassoLookSystem>().TryOn( outfit.Look ?? new PicassoLook() );
		scene.GetSystem<PicassoBodyPaintSystem>().TryOn( outfit.Paint ?? "" );
		return "Trying on “" + share.Name + "”.";
	}

	/// <summary>Takes off what was tried on.</summary>
	public void End()
	{
		if ( _effect ) _effects.StopPreview();
		if ( _skin ) _apply.EndTryOn();
		if ( _outfit )
		{
			var scene = Game.ActiveScene;
			_effects.StopTryOnOutfit();
			scene.GetSystem<PicassoDresserSystem>()?.StopTryOn();
			scene.GetSystem<PicassoLookSystem>()?.StopTryOn();
			scene.GetSystem<PicassoBodyPaintSystem>()?.StopTryOn();
		}
		_effect = false;
		_outfit = false;
		_skin = false;
		Showing = "";
	}
}
