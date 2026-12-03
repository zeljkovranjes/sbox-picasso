/// <summary>
/// The Workshop's real picture of a shared effect (kind "effect", <see cref="PicassoWorkshopStillHooks"/>): the effect
/// alone, every part of it at once. It runs on the player's own character (a known body; the citizen without one) as
/// a preview of the whole effect (<see cref="PicassoEffectRun.PreviewAll"/>: every layer on as if its trigger were,
/// moments bursting again and again, scripts hearing a round of events, trails drawing ribbons, afterimages left
/// behind), with that body hidden (its renderers leave the game's view; it still moves its bones, so the effect keeps
/// its shape and afterimages copy its pose). The picture is drawn once it has played <see cref="StillSeconds"/> and
/// something of it shows (and some afterimages, when it has them), at most <see cref="MostSeconds"/>. The picture is
/// made with no click, so the effect gets exactly what a try-on gets and no more
/// (<see cref="PicassoEffectsSystem.LimitAsTryOn"/>: the server's script rules, your effects budget, a preview's
/// instruction budget; a script too long or not compiling draws nothing), and nothing is saved, worn, sent, added to
/// the library or put on your skin. Its objects carry the still's tag (the still camera draws only that); Undress
/// stops it and shows the body again. One picture at a time (the Workshop makes one at a time).
/// </summary>
public sealed class PicassoEffectRunStill
{
	/// <summary>How long the effect plays before its picture is taken, seconds (a burst has risen, a ring has filled).</summary>
	public const float StillSeconds = 1.2f;
	/// <summary>How long it shows before the picture, and the most it plays (the Workshop draws anyway at 3 s).</summary>
	public const float Settle = 0.4f;
	public const float MostSeconds = 2.6f;
	const string Citizen = "models/citizen/citizen.vmdl";
	const string StillId = "workshop-still";

	Scene _scene;
	PicassoEffectsSystem _effects;
	PicassoWorkshopStillHooks _hooks;
	PicassoEffectRun _run;
	string _runItem;
	PicassoFxBody _body = new PicassoFxBody();
	PicassoFxActor _actor = new PicassoFxActor( StillId, false, new PicassoFxHitParts() );
	PicassoFxAllowance _allowance = new PicassoFxAllowance();
	// The stand-in's renderers taken out of the game's view (put back by Undress)
	List<ModelRenderer> _hidden = new List<ModelRenderer>();
	// When (the effect's t) it first drew something, -1 not yet
	float _visibleAt = -1f;
	// Whether the effect has afterimages, and how many must show before its picture
	bool _hasGhosts;
	int _ghostsWanted;

	public PicassoEffectRunStill( Scene scene, PicassoEffectsSystem effects )
	{
		_scene = scene;
		_effects = effects;
		_hooks = new PicassoWorkshopStillHooks();
		_hooks.Kind = PicassoShareRules.EffectKind;
		System.Func<PicassoWorkshopStillAsk, string> model = Model;
		_hooks.Model = model;
		System.Func<SkinnedModelRenderer, bool> dress = Dress;
		_hooks.Dress = dress;
		System.Action<SkinnedModelRenderer> undress = Undress;
		_hooks.Undress = undress;
	}

	/// <summary>The hooks to register with the Workshop.</summary>
	public PicassoWorkshopStillHooks Hooks => _hooks;

	/// <summary>The run making the picture now, null for none (for checks).</summary>
	public PicassoEffectRun Running => _run;

	/// <summary>How many of the stand-in's renderers are out of the game's view now (for checks).</summary>
	public int HiddenRenderers => _hidden.Count;

	// The player's own character, else the citizen: never a path read from the share
	string Model( PicassoWorkshopStillAsk ask ) => ask is not null && !string.IsNullOrEmpty( ask.MyModel ) ? ask.MyModel : Citizen;

	// Every frame on the stand-in until true: the body hidden, the effect started (compiled and built the first frame)
	// as a preview of all of it, then moved on until it has played StillSeconds; one that can't run (bad item, too
	// long, a mistake in its script) draws nothing
	bool Dress( SkinnedModelRenderer stand )
	{
		var making = _hooks.Making;
		var item = making is null ? "" : making.Item ?? "";
		if ( stand is null || !stand.IsValid() || item == "" ) return true;
		HideBody( stand );
		if ( _run is null || _runItem != item )
		{
			Stop();
			_runItem = item;
			var share = Parse( item );
			var source = share is null ? "" : share.Source ?? "";
			if ( source.Trim() == "" || source.Length > PicassoFxCompiler.MaxSourceLength ) return true;
			var program = _effects.Compile( source );
			if ( !program.IsGood ) return true;
			_run = new PicassoEffectRun( StillId, source, program );
			_run.ParamOverrides = PicassoEffectsNetLimits.ParamsFit( share.Params ) ? PicassoFxParams.Clean( share.Params ) : "";
			_effects.LimitAsTryOn( _run, _allowance );
			if ( !_run.Build( _effects.Names, _scene ) ) return true;
			// The still camera draws only what carries its tag: the run's objects carry it
			_run.Tag( _hooks.Tag );
			_run.PreviewAll = true;
			// Afterimages are what such an effect looks like: its picture waits for a couple of them
			for ( int i = 0; i < _run.Effect.Layers.Count; i++ )
				if ( _run.Effect.Layers[i].Kind == PicassoFxLayer.KindGhost )
				{
					_hasGhosts = true;
					_ghostsWanted = Math.Max( _ghostsWanted, Math.Min( 2, Math.Max( 1, _run.Effect.Layers[i].Copies ) ) );
				}
			return false;
		}
		if ( _run.Error is not null ) return true;
		if ( !_body.Use( stand ) ) return true;
		_body.UseWeapon( false, Vector3.Zero, Vector3.Zero );
		_effects.LimitAsTryOn( _run, _allowance );
		try
		{
			_run.Tick( _body, _actor, _scene.Camera, Time.Delta, PicassoEffectsSystem.FrameBudget, _allowance );
		}
		catch ( Exception )
		{
			// A run that throws is drawn as the body alone
			Stop();
			return true;
		}
		_actor.Clear();

		var t = _run.Effect.T;
		// An effect with afterimages is drawn only once some of them show (they are what it looks like)
		var shows = _run.ShowsAnything && (!_hasGhosts || _run.GhostsShown >= _ghostsWanted);
		if ( shows && _visibleAt < 0f ) _visibleAt = t;
		if ( _visibleAt >= 0f && shows && t >= MathF.Max( StillSeconds, _visibleAt + Settle ) ) return true;
		return t >= MostSeconds;
	}

	// Takes every renderer of the stand-in (its body, clothes, the picked model) out of the game's view; asked each
	// frame, since clothes and the picked model may come after the first. Bones and animation carry on.
	void HideBody( SkinnedModelRenderer stand )
	{
		var root = stand.GameObject.Root;
		foreach ( var renderer in root.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( !renderer.RenderOptions.Game ) continue;
			renderer.RenderOptions.Game = false;
			_hidden.Add( renderer );
		}
	}

	void ShowBody()
	{
		foreach ( var renderer in _hidden )
		{
			if ( renderer.IsValid() ) renderer.RenderOptions.Game = true;
		}
		_hidden.Clear();
	}

	void Undress( SkinnedModelRenderer stand )
	{
		Stop();
		ShowBody();
	}

	void Stop()
	{
		if ( _run is not null ) _run.Stop();
		_run = null;
		_runItem = null;
		_visibleAt = -1f;
		_hasGhosts = false;
		_ghostsWanted = 0;
	}

	static PicassoEffectShare Parse( string item )
	{
		try
		{
			return Json.Deserialize<PicassoEffectShare>( item );
		}
		catch ( Exception )
		{
			return null;
		}
	}
}
