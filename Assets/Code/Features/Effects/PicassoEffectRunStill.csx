/// <summary>
/// The Workshop's real picture of a shared effect (kind "effect", <see cref="PicassoWorkshopStillHooks"/>): the player's
/// own character (a known body; the citizen without one) wearing the effect, drawn once it has played
/// <see cref="StillSeconds"/> and something of it is drawn: an effect with nothing to show at rest gets, after
/// <see cref="FirstLook"/>, a wearer that runs (moving and sprinting) and its events one after another (sprint, shoot,
/// jump, kill …, as a try-on's preview buttons play them) until it shows, at most <see cref="MostSeconds"/> (then the
/// body as it is). The picture is made with no click, so the effect gets exactly what a try-on gets and no
/// more (<see cref="PicassoEffectsSystem.LimitAsTryOn"/>: the server's script rules, your effects budget, a preview's
/// instruction budget; a script too long or not compiling draws the body alone), and nothing is saved, worn, sent,
/// added to the library or put on your skin. Its objects carry the still's tag (the still camera draws only that);
/// Undress stops it. One picture at a time (the Workshop makes one at a time).
/// </summary>
public sealed class PicassoEffectRunStill
{
	/// <summary>How long the effect plays before its picture is taken, seconds (a burst has risen, a ring has filled).</summary>
	public const float StillSeconds = 1.2f;
	/// <summary>How long it may show nothing before its wearer runs and its events are played, the time between two events, how long it shows before the picture, and the most it plays (the Workshop draws anyway at 3 s).</summary>
	public const float FirstLook = 0.6f;
	public const float EventEvery = 0.3f;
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
	// The events played on an effect that shows nothing at rest, in order, and where the playing is
	List<string> _events = new List<string> { "sprint", "shoot", "jump", "kill", "hit", "reload", "land", "crouch" };
	int _eventAt;
	float _nextEvent;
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

	// The player's own character, else the citizen: never a path read from the share
	string Model( PicassoWorkshopStillAsk ask ) => ask is not null && !string.IsNullOrEmpty( ask.MyModel ) ? ask.MyModel : Citizen;

	// Every frame on the stand-in until true: the effect started (compiled and built the first frame), then moved on
	// until it has played StillSeconds; one that can't run (bad item, too long, a mistake in its script) is drawn as the
	// body alone
	bool Dress( SkinnedModelRenderer stand )
	{
		var making = _hooks.Making;
		var item = making is null ? "" : making.Item ?? "";
		if ( stand is null || !stand.IsValid() || item == "" ) return true;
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
			// Afterimages are left behind a moving body: the stand-in runs from the start, so they trail behind it
			for ( int i = 0; i < _run.Effect.Layers.Count; i++ )
				if ( _run.Effect.Layers[i].Kind == PicassoFxLayer.KindGhost )
				{
					_run.PretendMoving = true;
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
		if ( t >= MostSeconds ) return true;
		// Nothing yet: its wearer runs, and its events are played one after another
		if ( _visibleAt < 0f && t >= FirstLook )
		{
			_run.PretendMoving = true;
			if ( t >= _nextEvent )
			{
				_run.Fire( _events[_eventAt % _events.Count] );
				_eventAt++;
				_nextEvent = t + EventEvery;
			}
		}
		return false;
	}

	void Undress( SkinnedModelRenderer stand ) => Stop();

	void Stop()
	{
		if ( _run is not null ) _run.Stop();
		_run = null;
		_runItem = null;
		_eventAt = 0;
		_nextEvent = 0f;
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
