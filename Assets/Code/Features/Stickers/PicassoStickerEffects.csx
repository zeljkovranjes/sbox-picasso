/// <summary>
/// Effects (scripts from the effects library, or carried with another player's stickers) running on stickers: worn by a
/// design at a point on it or round its border (the effect follows a point that laps the border's outline, so sparks run
/// round the edge), or played once by a reaction. Each run's body is pinned to its sticker every frame
/// (<see cref="PicassoFxBody.Pin"/>: every joint at that point, facing out of the sticker, sized by it), so any effect
/// works there. Budgeted like other effects: <see cref="FrameBudget"/> instructions a run a frame, the server's layer
/// budget for its player, at most <see cref="MostRuns"/> a player, one built (compiled) a frame; scripts held to the
/// server's rules. On your weapon in first person they follow the view model's copy of the sticker.
/// </summary>
public sealed class PicassoStickerEffects
{
	public const int MostRuns = 8;
	public const int FrameBudget = 1500;
	/// <summary>How long a border effect takes to go round once, seconds.</summary>
	public const float LapSeconds = 1.4f;
	/// <summary>How far off the surface a sticker's effect sits, inches.</summary>
	const float Lift = 0.05f;

	List<PicassoStickerEffectRun> _runs = new List<PicassoStickerEffectRun>();
	Dictionary<string, PicassoFxActor> _actors = new Dictionary<string, PicassoFxActor>();
	Dictionary<string, PicassoFxAllowance> _allowances = new Dictionary<string, PicassoFxAllowance>();
	Dictionary<string, PicassoStickerWearer> _wearers = new Dictionary<string, PicassoStickerWearer>();
	Dictionary<string, PicassoStickerSet> _sets = new Dictionary<string, PicassoStickerSet>();
	PicassoFxHitParts _parts = new PicassoFxHitParts();

	/// <summary>How many run now (checks).</summary>
	public int Count => _runs.Count;

	/// <summary>The runs (checks).</summary>
	public List<PicassoStickerEffectRun> Runs => _runs;

	/// <summary>Keeps the effects a player's stickers wear running (on wearer changes: new slots, another set).</summary>
	public void Wear( string id, PicassoStickerWearer wearer, PicassoStickerSet set, PicassoStickerDesigns designs )
	{
		_wearers[id] = wearer;
		_sets[id] = set;
		foreach ( var run in _runs )
		{
			if ( run.Player == id && run.Worn ) run.Wanted = false;
		}

		for ( var i = 0; i < wearer.Slots.Count; i++ )
		{
			var slot = wearer.Slots[i];
			if ( slot is null || i >= set.Placements.Count ) continue;
			var design = designs.Of( set.Placements[i] );
			if ( design is null ) continue;
			foreach ( var attach in design.Effects )
			{
				var run = Find( id, i, attach.Effect, attach.Border, attach.X, attach.Y );
				if ( run is null )
				{
					if ( CountOf( id ) >= MostRuns ) continue;
					run = Make( id, i, attach.Effect, attach.Border, attach.X, attach.Y );
					if ( run is null ) continue;
					run.Worn = true;
				}

				run.Wanted = true;
				run.Slot = slot;
			}
		}

		for ( var r = _runs.Count - 1; r >= 0; r-- )
		{
			var run = _runs[r];
			if ( run.Player == id && run.Worn && !run.Wanted ) Stop( r );
		}
	}

	/// <summary>Plays an effect once on a sticker for <paramref name="seconds"/> (a reaction); a playing one restarts.</summary>
	public void Play( string id, int index, string effect, bool border, float seconds, PicassoStickerSlot slot )
	{
		if ( slot is null || ( effect ?? "" ) == "" ) return;
		var run = Find( id, index, effect, border, 0f, 0f );
		if ( run is null )
		{
			if ( CountOf( id ) >= MostRuns ) return;
			run = Make( id, index, effect, border, 0f, 0f );
			if ( run is null ) return;
		}

		run.Slot = slot;
		if ( !run.Worn ) run.Until = Time.Now + Math.Clamp( seconds, 0.05f, PicassoStickerReaction.MostSeconds );
	}

	/// <summary>
	/// A player's events this frame (made on first ask): their weapon events, keys, moves and hurts go in, reactions read
	/// them, then the runs on their stickers hear them; <see cref="Tick"/> empties it.
	/// </summary>
	public PicassoFxActor ActorOf( string id )
	{
		if ( !_actors.ContainsKey( id ) ) _actors[id] = new PicassoFxActor( id, id == "", _parts );
		return _actors[id];
	}

	/// <summary>An event for a player (a key, a hurt …), by kind and text.</summary>
	public void Hear( string id, int kind, string text )
	{
		var e = ActorOf( id ).Add( kind );
		if ( e is not null ) e.Text = text ?? "";
	}

	/// <summary>Moves every run on: builds at most one, pins each to its sticker, ticks it within its budget.</summary>
	public void Tick( Scene scene, float dt, bool firstPerson )
	{
		var effects = scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		var camera = scene.Camera;
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		foreach ( var id in _allowances.Keys ) _allowances[id].Reset( BudgetOf( rules, id ) );
		var built = false;
		for ( var r = _runs.Count - 1; r >= 0; r-- )
		{
			var run = _runs[r];
			if ( !run.Worn && run.Until >= 0f && Time.Now > run.Until )
			{
				Stop( r );
				continue;
			}

			if ( !run.Run.IsBuilt )
			{
				if ( built ) continue;
				built = true;
				run.Run.ScriptsRun = ScriptsRun( rules, run.Player, run.Source );
				run.Run.Build( effects.Names, scene );
				continue;
			}

			var slot = Choose( run, firstPerson );
			if ( slot is null || slot.Renderer is null || !slot.Renderer.IsValid() || slot.Placement is null )
			{
				run.Run.Show( false );
				continue;
			}

			run.Run.Show( true );
			Pin( run, slot, dt );
			run.Run.Tick( run.Body, run.Actor, camera, dt, FrameBudget, _allowances[run.Player] );
		}

		foreach ( var actor in _actors.Values ) actor.Clear();
	}

	/// <summary>Stops every run of a player and lets them go.</summary>
	public void Forget( string id )
	{
		for ( var r = _runs.Count - 1; r >= 0; r-- )
		{
			if ( _runs[r].Player == id ) Stop( r );
		}

		_actors.Remove( id );
		_allowances.Remove( id );
		_wearers.Remove( id );
		_sets.Remove( id );
	}

	// The slot a run follows: on your weapon in first person, the view model's copy of its sticker
	PicassoStickerSlot Choose( PicassoStickerEffectRun run, bool firstPerson )
	{
		if ( run.Player == "" && firstPerson && _wearers.ContainsKey( "" ) )
		{
			foreach ( var slot in _wearers[""].AllSlots )
			{
				if ( slot.Index == run.Index && slot.MapFrom is not null && slot.Renderer is not null && slot.Renderer.IsValid() ) return slot;
			}
		}

		return run.Slot;
	}

	void Pin( PicassoStickerEffectRun run, PicassoStickerSlot slot, float dt )
	{
		var p = slot.Placement;
		var x = run.X;
		var y = run.Y;
		var path = slot.Pictures is not null ? slot.Pictures.BorderPath : null;
		if ( run.Border && path is not null && path.Count >= 4 )
		{
			run.Around = ( run.Around + dt / LapSeconds ) % 1f;
			var points = path.Count / 2;
			var at = run.Around * points;
			var a = (int)Math.Floor( at ) % points;
			var b = ( a + 1 ) % points;
			var f = at - (float)Math.Floor( at );
			x = path[a * 2] + ( path[b * 2] - path[a * 2] ) * f;
			y = path[a * 2 + 1] + ( path[b * 2 + 1] - path[a * 2 + 1] ) * f;
		}

		var point = PicassoStickerFrame.PointOf( p, x, y );
		var normal = new Vector3( p.Nx, p.Ny, p.Nz );
		var rows = PicassoStickerFrame.Rows( p );
		var up = new Vector3( rows[8], rows[9], rows[10] ).Normal;
		var model = new Vector3( point[0], point[1], point[2] ) + normal * Lift;
		if ( slot.MapFrom is not null ) model = Mapped( model, slot.MapFrom, slot.MapTo );
		var renderer = slot.Renderer;
		var world = PicassoStickerPlacer.ToWorld( renderer, model );
		var normalWorld = PicassoStickerPlacer.NormalToWorld( renderer, model, normal );
		var upWorld = PicassoStickerPlacer.NormalToWorld( renderer, model, up );
		var facing = Rotation.LookAt( normalWorld, upWorld );
		run.Body.Pin( world, facing, Math.Max( p.Size, 0.5f ) / 6f );
	}

	// A point of the model a placement was made on, at its place on another model (the same share along each axis)
	static Vector3 Mapped( Vector3 v, float[] from, float[] to )
	{
		return new Vector3( Along( v.x, from[0], from[3], to[0], to[3] ), Along( v.y, from[1], from[4], to[1], to[4] ), Along( v.z, from[2], from[5], to[2], to[5] ) );
	}

	static float Along( float v, float fromMin, float fromMax, float toMin, float toMax )
	{
		var span = fromMax - fromMin;
		return Math.Abs( span ) < 0.0001f ? v : toMin + ( v - fromMin ) / span * ( toMax - toMin );
	}

	PicassoStickerEffectRun Find( string id, int index, string effect, bool border, float x, float y )
	{
		foreach ( var run in _runs )
		{
			if ( run.Player == id && run.Index == index && run.Effect == effect && run.Border == border && run.X == x && run.Y == y ) return run;
		}

		return null;
	}

	int CountOf( string id )
	{
		var count = 0;
		foreach ( var run in _runs )
		{
			if ( run.Player == id ) count++;
		}

		return count;
	}

	PicassoStickerEffectRun Make( string id, int index, string effect, bool border, float x, float y )
	{
		var source = SourceOf( id, effect );
		if ( source == "" ) return null;
		var system = Game.ActiveScene is null ? null : Game.ActiveScene.GetSystem<PicassoEffectsSystem>();
		if ( system is null ) return null;
		var program = system.Compile( source );
		if ( program is null ) return null;
		var run = new PicassoStickerEffectRun();
		run.Player = id;
		run.Index = index;
		run.Effect = effect;
		run.Source = source;
		run.Border = border;
		run.X = x;
		run.Y = y;
		run.Run = new PicassoEffectRun( id, source, program );
		run.Run.Role = 3;
		if ( !_allowances.ContainsKey( id ) ) _allowances[id] = new PicassoFxAllowance();
		run.Actor = ActorOf( id );
		_runs.Add( run );
		return run;
	}

	// Yours from your effects library, another player's from the scripts their stickers carry
	string SourceOf( string id, string effect )
	{
		if ( id != "" ) return _sets.ContainsKey( id ) ? _sets[id].ScriptOf( effect ) : "";
		var system = Game.ActiveScene is null ? null : Game.ActiveScene.GetSystem<PicassoEffectsSystem>();
		if ( system is null ) return "";
		var names = system.EffectNames();
		var at = names.IndexOf( effect );
		return at < 0 ? "" : system.EffectSource( at );
	}

	void Stop( int r )
	{
		var run = _runs[r];
		if ( run.Run is not null ) run.Run.Stop();
		run.Body.Unpin();
		_runs.RemoveAt( r );
	}

	static PicassoAdminBudget BudgetOf( PicassoServerRulesSystem rules, string id )
	{
		if ( rules is null ) return null;
		if ( id == "" ) return Connection.Local is null ? null : rules.BudgetFor( Connection.Local );
		var who = rules.Find( id );
		return who is null ? null : rules.BudgetFor( who );
	}

	static bool ScriptsRun( PicassoServerRulesSystem rules, string id, string source )
	{
		if ( rules is null ) return true;
		if ( id == "" ) return Connection.Local is null || rules.ScriptRuns( Connection.Local, source.Length );
		var who = rules.Find( id );
		return who is null || rules.ScriptRuns( who, source.Length );
	}
}
