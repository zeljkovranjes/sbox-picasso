/// <summary>
/// Trying a share on your own character in the world, without keeping anything: shown until <see cref="End"/> (the
/// item page closes, or another item is picked), never saved, never sent to other players.
/// - Effects and weapon effects run as the effects system's preview (<c>PicassoEffectsSystem.ShowPreview</c>).
/// - Outfits show whole: their effects in place of yours (<c>TryOnOutfit</c>), their cosmetics (<c>TryOnAll</c>), and, on
///   the character they were made on, their look and paint (<c>TryOn</c> in Customize and Paint).
/// - Skins and finishes go through <see cref="PicassoWorkshopApply.TryOn"/>.
/// - View model skins and effects show on your view model, which stands on the menu's stage in your place
///   (<c>PicassoViewModelSystem.TryOnCode</c>, while <c>StageWanted</c>).
/// - Animations play on your character through Animations' hooks (<see cref="PicassoWorkshopAnimationHooks.Preview"/>).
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
	bool _viewModel;
	bool _pose;
	bool _animation;
	bool _eyes;
	// The watch's model switches when an outfit was tried on: another model ends it (it was made for the last one)
	int _switches;

	public PicassoWorkshopTryOn( PicassoEffectsSystem effects, PicassoWorkshopApply apply )
	{
		_effects = effects;
		_apply = apply;
	}

	/// <summary>The id of the share being tried on; "" for none.</summary>
	public string Showing { get; private set; } = "";

	/// <summary>
	/// Ends an outfit tried on once your character switched model (it was made for the one before). Cheap: the page
	/// calls it every frame.
	/// </summary>
	public void Follow()
	{
		if ( !_outfit ) return;
		var watch = Game.ActiveScene.GetSystem<PicassoCharacterWatch>();
		if ( watch.Switches != _switches ) End();
	}

	/// <summary>Tries <paramref name="share"/> (its <paramref name="item"/>) on, in place of what was tried before; returns what to tell the player.</summary>
	public string Start( PicassoShare share, string item )
	{
		End();
		// A sticker is placed from Stickers: Keep puts it in your designs
		if ( share.Kind == PicassoShareRules.StickerKind ) return "Stickers aren't tried on here: keep “" + share.Name + "” and place it from Stickers.";
		Showing = share.Id;

		if ( _rules.IsEffect( share.Kind ) )
		{
			var source = _contents.Source( item );
			if ( source == "" ) return "“" + share.Name + "” has no script to show.";
			// A script with a mistake shows nothing: say so instead of an empty preview
			var program = _effects.Compile( source );
			if ( program is null || !program.IsGood ) return "“" + share.Name + "” has a mistake in its script and can't be shown.";
			// With the knobs it was published with
			_effects.ShowPreviewWith( source, _contents.Params( item ) );
			_effect = true;
			return "Trying on “" + share.Name + "”.";
		}
		if ( share.Kind == PicassoShareRules.OutfitKind ) return StartOutfit( share, item );
		if ( _rules.IsViewModel( share.Kind ) ) return StartViewModel( share, item );
		if ( share.Kind == PicassoShareRules.PoseKind ) return StartPose( share, item );
		if ( share.Kind == PicassoShareRules.AnimationKind ) return StartAnimation( share, item );
		if ( share.Kind == PicassoShareRules.EyesKind )
		{
			var look = Game.ActiveScene.GetSystem<PicassoLookSystem>();
			var eyes = PicassoLookSystem.ReadEyes( item );
			if ( look is null || eyes is null ) return "“" + share.Name + "” couldn't be read.";
			look.TryOnEyes( eyes );
			_eyes = true;
			return "Trying on “" + share.Name + "”.";
		}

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
		var outfits = scene.GetSystem<PicassoOutfitSystem>();
		// Made for another character: nothing of it is tried on (ModelSwitch, 2026-11-27)
		var why = PicassoCharacterBinding.Why( share.Model, outfits.Character );
		if ( why != "" )
		{
			Showing = "";
			return why;
		}
		_outfit = true;
		_switches = scene.GetSystem<PicassoCharacterWatch>().Switches;
		_effects.TryOnOutfit( outfit.Effects ?? "" );
		scene.GetSystem<PicassoDresserSystem>().TryOnAll( outfit.Cosmetics ?? new List<PicassoCosmetic>() );
		scene.GetSystem<PicassoLookSystem>().TryOn( outfit.Look ?? new PicassoLook() );
		scene.GetSystem<PicassoBodyPaintSystem>().TryOn( outfit.Paint ?? "" );
		return "Trying on “" + share.Name + "”.";
	}

	string StartViewModel( PicassoShare share, string item )
	{
		var viewModels = Game.ActiveScene.GetSystem<PicassoViewModelSystem>();
		var why = viewModels is null ? "View models aren't available here" : viewModels.TryOnCode( item );
		if ( why != "" )
		{
			Showing = "";
			return "“" + share.Name + "” can't be shown: " + why + ".";
		}
		_viewModel = true;
		viewModels.StageWanted = true;
		return "Trying on “" + share.Name + "” on your view model.";
	}

	// A pose: held on your character until Stop (what you showed comes back); refused when its games aren't mounted
	string StartPose( PicassoShare share, string item )
	{
		var poses = Game.ActiveScene.GetSystem<PicassoPoseSystem>();
		var why = poses.Why( item );
		if ( why != "" || !poses.TryOn( item ) )
		{
			Showing = "";
			return why != "" ? why : "“" + share.Name + "” can't be shown on your character.";
		}
		_pose = true;
		return "Trying on “" + share.Name + "”.";
	}

	// An animation: played on your character until End; nothing is kept
	string StartAnimation( PicassoShare share, string item )
	{
		var hooks = Game.ActiveScene.GetSystem<PicassoWorkshopSystem>().AnimationHooks;
		var why = hooks.Missing;
		if ( why == "" && hooks.Why is not null ) why = hooks.Why.Invoke( item );
		if ( why == "" ) why = hooks.Preview.Invoke( PicassoWorkshopAnimationAsk.Of( item, share.Name ) );
		if ( why != "" )
		{
			Showing = "";
			return "“" + share.Name + "” can't play: " + why + ".";
		}
		_animation = true;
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
		if ( _viewModel )
		{
			var viewModels = Game.ActiveScene.GetSystem<PicassoViewModelSystem>();
			if ( viewModels is not null )
			{
				viewModels.StopTryOn();
				viewModels.StageWanted = false;
			}
		}
		_viewModel = false;
		if ( _pose ) Game.ActiveScene.GetSystem<PicassoPoseSystem>().StopTryOn();
		_pose = false;
		if ( _animation ) Game.ActiveScene.GetSystem<PicassoWorkshopSystem>().AnimationHooks.StopPreview?.Invoke();
		_animation = false;
		if ( _eyes ) Game.ActiveScene.GetSystem<PicassoLookSystem>()?.TryOnEyes( null );
		_eyes = false;
		Showing = "";
	}
}
