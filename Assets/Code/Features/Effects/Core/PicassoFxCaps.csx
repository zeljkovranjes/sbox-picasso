/// <summary>
/// The hard caps every machine holds effects to, in one place for review (FxGuard, 2026-11-28). An effect travels as
/// its script, so a cap kept here is kept on every machine that runs it, the host's client included; a player over a
/// cap degrades (scripts pause, sprites freeze, layers wait), nothing throws. The constants are the caps at the host's
/// Normal level. An instance holds the host's level as one <see cref="Factor"/> (<see cref="Use"/>: the Server page's
/// effects budget, ×0.5 Low, ×1 Normal, ×2 High, Custom by its sprites, never past <see cref="MostFactor"/>), gives
/// every count cap scaled by it (<see cref="Scaled"/>: use it, not the raw constants), and is what is left this frame of
/// the totals shared by every other player's effects (<see cref="Reset"/> once a frame), plus the heat shader's
/// framebuffer copies, shared by everyone's. Never scaled: the photosensitivity caps, reach, the body's scale, heat
/// layers and the safety checks (finite values, allow-lists).
/// </summary>
public sealed class PicassoFxCaps
{
	// ---- Scripts, sprites, layers (FxGuard section 2)

	/// <summary>Script instructions a frame: one run, one player's runs together, every other player's together.</summary>
	public const int RunFrame = 1000;
	public const int PlayerFrame = 4000;
	public const int RemoteFrame = 24000;

	/// <summary>Sprites simulated a frame (a sprite layer steps all of its up to 64 or none): one player, every other player.</summary>
	public const int PlayerSimulated = 1024;
	public const int RemoteSimulated = 6000;

	/// <summary>What every other player's effects may show together a frame: sprites, layers, drawn (line) layers, lights.</summary>
	public const int RemoteSprites = 4000;
	public const int RemoteLayers = 192;
	public const int RemoteDrawLayers = 48;
	public const int RemoteLights = 16;

	/// <summary>Heat (framebuffer copy) layers drawn at once, everyone's effects together.</summary>
	public const int HeatLayers = 2;

	/// <summary>The body's size against the citizen's, held to this (a giant model mustn't scale every effect with it).</summary>
	public const float LeastScale = 0.25f;
	public const float MostScale = 2.5f;

	/// <summary>
	/// How far a burst (<c>EmitAt</c>) or a tracer's end may be from where it could start (inches), and how far that
	/// start may be from the body (or, for a tracer, the muzzle): a place is refused past MostFromBody + MostReach of the
	/// body, so a shot's whole reach (8,192 from the gun) still shows.
	/// </summary>
	public const float MostReach = 8192f;
	public const float MostFromBody = 256f;

	/// <summary>Times an effect may show or hide in a second (<c>Show</c>, <c>Hide</c>, <c>Toggle</c>, <c>PlayOnce</c>): no strobing.</summary>
	public const int VisibilityChangesPerSecond = 3;

	/// <summary>How fast a light's brightness follows what the script sets (time constant, seconds): no flashing.</summary>
	public const float LightEaseSeconds = 0.15f;

	// ---- FxPlus's additions (collision, mesh particles, decals, sub-emitters)

	/// <summary>World traces one colliding layer may make in a frame (its sprites take turns), one player's effects together, and all effects in the scene together; and the longest a trace reaches (inches).</summary>
	public const int TracesPerLayer = 4;
	public const int TracesPerPlayer = 16;
	public const int TracesPerFrame = 48;
	public const float TraceMostLength = 512f;

	/// <summary>Mesh particles: models a layer shows, and every effect in the scene together.</summary>
	public const int ModelsPerLayer = 32;
	public const int ModelsPerPlayer = 32;
	public const int ModelsInWorld = 160;

	/// <summary>Decals: alive at once per player and in the world (the oldest go first), the longest a decal lives, the biggest (inches), and how many a player may make (a bucket: this many a second, this many at once).</summary>
	public const int DecalsPerPlayer = 12;
	public const int DecalsInWorld = 64;
	public const float DecalMostSeconds = 10f;
	public const float DecalSeconds = 5f;
	public const float DecalMostSize = 32f;
	/// <summary>How far from the wearer's body a decal may be put (inches).</summary>
	public const float DecalMostReach = 1024f;
	public const float DecalsPerSecond = 4f;
	public const float DecalBurst = 8f;

	/// <summary>Sub-emitters: generations of children below a layer's own sprites, children made a frame per effect, sub-emits a layer, and sprite moments (die, hit, spawn) kept a layer a frame for its functions.</summary>
	public const int SubEmitDepth = 2;
	public const int ChildrenPerFrame = 64;
	public const int SubEmitsPerLayer = 4;
	public const int MomentsPerLayer = 16;

	/// <summary>Per-sprite trails (<c>layer.Trail</c>): points a sprite keeps, sprites trailed a layer, trail points drawn a frame per player and in the world, the longest a trail lasts (seconds).</summary>
	public const int TrailPoints = 8;
	public const int TrailedPerLayer = 16;
	public const int TrailPointsPerPlayer = 512;
	public const int TrailPointsInWorld = 2048;
	public const float TrailMostSeconds = 2f;

	/// <summary>Connecting lines (<c>layer.Connect</c>): sprites considered a layer, lines a layer, per player and in the world a frame, the longest line (inches, scaled with the body).</summary>
	public const int ConnectConsidered = 32;
	public const int ConnectLinesPerLayer = 48;
	public const int ConnectLinesPerPlayer = 96;
	public const int ConnectLinesInWorld = 384;
	public const float ConnectMostDistance = 96f;

	/// <summary>Spring chains (<c>Chain( joint, segments, length )</c>): chains an effect, segments a chain, segments drawn a frame per player and in the world, the longest segment (inches).</summary>
	public const int ChainsPerEffect = 4;
	public const int ChainMostSegments = 16;
	public const int ChainSegmentsPerPlayer = 64;
	public const int ChainSegmentsInWorld = 256;
	public const float ChainMostSegmentLength = 24f;

	/// <summary>Paths (<c>layer.Path</c>): points kept, and how far from the joint a path may reach (inches).</summary>
	public const int PathMostPoints = 64;
	public const float PathMostReach = 256f;

	/// <summary>Timers (<c>After</c>, <c>Every</c>, <c>Sequence</c>): pending at once a run, the shortest repeat, the longest wait (seconds). A timer fires at most once a frame, never catching up.</summary>
	public const int TimersPerRun = 16;
	public const float TimerLeastInterval = 0.05f;
	public const float TimerMostDelay = 3600f;
	/// <summary>Steps a sequence holds.</summary>
	public const int SequenceMostSteps = 16;

	/// <summary>Nearby players (<c>Players.Near</c>): the widest radius (inches) and how often the players' places are read (seconds). Counts and distances only, never who.</summary>
	public const float NearMostRadius = 1024f;
	public const float NearSeconds = 0.1f;
	/// <summary>Players whose places are read at once.</summary>
	public const int NearMostPlayers = 64;

	/// <summary>
	/// 3D text (<c>Text( "…", place )</c>, <c>layer.Text</c>): the longest text (characters), texts alive a player and in
	/// the world, the longest a popped text lives (seconds), its biggest size (inches); the local word and link check's
	/// cache (distinct texts, least recently used go first) and how many new texts a player may have checked a second.
	/// Never any network call: the server or review checks a script only when it is published.
	/// </summary>
	public const int TextMostLength = 10;
	public const int TextMostAlive = 10;
	public const int TextsInWorld = 64;
	public const float TextMostSeconds = 5f;
	public const float TextMostSize = 24f;
	public const int TextChecksCached = 128;
	public const float TextNewPerSecond = 8f;

	/// <summary>Emitting from the wearer's surfaces (<c>ComesFrom.Body</c>, <c>Cosmetics</c>, <c>Weapon</c>): points sampled a surface (once a model, kept), and how often another player's are looked at again (seconds; a heavy step).</summary>
	public const int SurfaceSamples = 256;
	public const float SurfaceRefreshSeconds = 1f;
	/// <summary>How often <c>Player.Surface</c> looks at the ground again (seconds; one trace from the trace budgets).</summary>
	public const float SurfaceProbeSeconds = 0.25f;

	// ---- Batch 3 (beat, pixels, copies, blending, emotes, aim, morphing, sprite lights, dissolving)

	/// <summary>The beat's tempo, beats a minute (the shared clock's; 120 unless set).</summary>
	public const float LeastTempo = 30f;
	public const float MostTempo = 300f;
	/// <summary>Pixel pictures: the most pixels a side, how many different pictures an effect makes, how many the scene keeps made (shared by what they show), new ones a frame for the scene and a second for a player.</summary>
	public const int PixelsMostSide = 32;
	public const int PixelsPerEffect = 4;
	public const int PixelsKept = 64;
	public const int PixelsMadePerFrame = 1;
	public const float PixelsMadePerSecond = 2f;
	/// <summary>Mirror and radial copies of a layer's sprites, all together (one level; every copy counts as a sprite).</summary>
	public const int MostCopies = 8;
	/// <summary>Lights riding a sprite layer's sprites (each takes a light from the player's and everyone's lights), their widest reach at the citizen's size (inches) and brightest.</summary>
	public const int SpriteLightsPerLayer = 4;
	public const float SpriteLightMostRadius = 200f;
	public const float SpriteLightMostBrightness = 4f;
	/// <summary>Emote names a script reads or compares are at most this long.</summary>
	public const int EmoteMostLength = 32;
	/// <summary>Player.AimPoint: the farthest it looks (inches), how often another player's is looked again (seconds), and how many of other players' are looked at a frame together; yours is looked at most once a frame.</summary>
	public const float AimMostReach = 8192f;
	public const float AimRemoteSeconds = 0.1f;
	public const int AimRemotePerFrame = 16;
	/// <summary>Shape.Morph: points each shape is resampled to (rebuilt at most once a frame a shape).</summary>
	public const int MorphPoints = 128;
	/// <summary>Body.Dissolve and Body.Materialise: the longest and shortest (seconds).</summary>
	public const float FadeMostSeconds = 3f;
	public const float FadeLeastSeconds = 0.1f;

	// ---- Batch 4 (inherited velocity, signals, wearer params, outfit palette, fades, light level, occlusion, the authoring overlay)

	/// <summary>New sprites inherit at most this speed from their anchor (inches a second); a faster jump (a teleport) gives none.</summary>
	public const float AnchorMostSpeed = 2000f;
	public const float AnchorTeleportSpeed = 6000f;
	/// <summary>Signals: sent a frame by one wearer's effects together, how deep a signal sent from OnSignal may go, the longest name.</summary>
	public const int SignalsPerFrame = 8;
	public const int SignalMostDepth = 1;
	public const int SignalNameMostLength = 32;
	/// <summary>Wearer params: knobs an effect declares, a name's and a value's longest, a choice's most words, the overrides' whole text at most (what travels).</summary>
	public const int ParamsPerEffect = 8;
	public const int ParamNameMostLength = 16;
	public const int ParamValueMostLength = 24;
	public const int ParamChoicesMost = 8;
	public const int ParamsMostText = 336;
	/// <summary>Look.Palette: colours kept, and how often the wearer's are gathered again (seconds).</summary>
	public const int PaletteMost = 8;
	public const float PaletteSeconds = 1f;
	/// <summary>FadeNear and FadeFar: the farthest either reaches (inches).</summary>
	public const float FadeMostDistance = 8192f;
	/// <summary>World.Light: how often it is measured for a wearer (seconds), and how many of the scene's lights count.</summary>
	public const float LightLevelSeconds = 0.25f;
	public const int LightLevelLights = 32;
	/// <summary>Occlude: one look from the camera an effect every this many seconds (from the wearer's trace budget), eased over the other.</summary>
	public const float OccludeSeconds = 0.1f;
	public const float OccludeEaseSeconds = 0.2f;
	/// <summary>The authoring overlay: its text panel is written again at most this often (seconds).</summary>
	public const float DebugTextSeconds = 0.25f;

	// ---- Batch 5 (weapon-part and cosmetic anchors, what a shot hit, blending two saved effects)

	/// <summary>Gear anchors: weapon parts an effect names (<c>Weapon.Part</c>), worn cosmetics it names (<c>Wear.Anchor</c>), the longest name compared, how often the names are matched again to what is held and worn (seconds), and how many worn items are looked through.</summary>
	public const int GearPartsPerEffect = 8;
	public const int GearWornPerEffect = 8;
	public const int GearNameMostLength = 32;
	public const float GearLookSeconds = 1f;
	public const int GearWornMost = 32;
	/// <summary>Effect.Blend: pairs an effect blends, and the instructions the two blended scripts may take to build, together (one effect's build).</summary>
	public const int BlendsPerEffect = 1;
	public const int BlendBuildInstructions = 30000;
	// ---- Batch 6 (lightning, physgun and toolgun state, recorded trails, dates, team colour, seats)

	/// <summary>
	/// Lightning (<c>Lightning( from, to, branches )</c>): arcs an effect, segments of an arc's bolt, branches an arc,
	/// segments a branch; segments drawn a frame per player and in the world (the bolt's bright core counts too); the
	/// farthest its far end is from its near end (inches; its near end stays within <see cref="MostFromBody"/> of the
	/// body); its widest and how far it wanders from the straight line (inches); the shortest and longest it keeps one
	/// shape (seconds). Its brightness never changes with a new shape: no flashing.
	/// </summary>
	public const int ArcsPerEffect = 4;
	public const int ArcMostSegments = 24;
	public const int ArcMostBranches = 4;
	public const int ArcBranchMostSegments = 8;
	public const int ArcSegmentsPerPlayer = 192;
	public const int ArcSegmentsInWorld = 768;
	public const float ArcMostLength = 2048f;
	public const float ArcMostWidth = 8f;
	public const float ArcMostJitter = 48f;
	public const float ArcLeastSeconds = 0.05f;
	public const float ArcMostSeconds = 1f;
	/// <summary>Recorded trails (<c>Trail.Record( seconds )</c>): recordings an effect, points one keeps, the longest and shortest it remembers (seconds), and a jump between two points that starts it again (inches: a teleport).</summary>
	public const int RecordingsPerEffect = 4;
	public const int RecordingMostPoints = 64;
	public const float RecordingMostSeconds = 4f;
	public const float RecordingLeastSeconds = 0.1f;
	public const float RecordingTeleport = 512f;
	/// <summary>Physgun and toolgun state: the biggest grabbed size read (a bounds radius, inches), the longest tool name, and how often the toolgun's tool is looked at again (seconds).</summary>
	public const float GrabbedMostSize = 1024f;
	public const int ToolNameMostLength = 24;
	public const float ToolModeSeconds = 0.25f;

	// ---- FxParity's additions (beams, afterimages, rhythms, triggers, face, body overlays)

	/// <summary>Beams: an effect's, one player's, every other player's together; the farthest a beam's end is from its start (inches), its widest, its most segments.</summary>
	public const int BeamsPerEffect = 4;
	public const int BeamsPerPlayer = 8;
	public const int RemoteBeams = 48;
	public const float BeamMostLength = 2048f;
	public const float BeamMostWidth = 8f;
	public const int BeamMostSegments = 32;

	/// <summary>Afterimages (ghost layers): layers an effect has, copies out at once for an effect, for one player, for every other player; the longest a copy lives (seconds), copies made a second per player.</summary>
	public const int GhostLayersPerEffect = 1;
	public const int GhostCopiesPerEffect = 4;
	public const int GhostsPerPlayer = 6;
	public const int RemoteGhosts = 24;
	public const float GhostMostSeconds = 2f;
	public const float GhostsMadePerSecond = 10f;

	/// <summary>Rhythms: beats a second (30 to 300 a minute); brightness may swing (a pulse, a flicker, a whole layer's colour steps) at most this often a second. Never scaled.</summary>
	public const float LeastRhythmSpeed = 0.5f;
	public const float MostRhythmSpeed = 5f;
	public const float MostFlashesPerSecond = 3f;
	/// <summary>Colour modes and overlays: how bright a glow may be.</summary>
	public const float MostGlow = 4f;

	/// <summary>Triggers: damage, a landing's speed, idle seconds held to these; footsteps a second per player.</summary>
	public const float MostDamage = 10000f;
	public const float MostLandSpeed = 5000f;
	public const float MostIdleSeconds = 3600f;
	public const float FootstepsPerSecond = 8f;

	/// <summary>Body overlays: one a player (the first effect to ask); cosmetics it covers; every other player's drawn together; how far outside the body (inches).</summary>
	public const int OverlaysPerPlayer = 1;
	public const int OverlayCosmetics = 8;
	public const int RemoteOverlays = 16;
	public const float OverlayMostInflate = 0.5f;

	// ---- Batch 7 (pixel flipbooks, projected light patterns, the weapon skin palette)

	/// <summary>Pixels.Frames: the most frames a flipbook has (the same picture may come again); the different frames together hold at most a picture's most pixels (<see cref="PixelsMostSide"/> squared), each frame is one of the effect's <see cref="PixelsPerEffect"/> pictures and one of the scene's <see cref="PixelsKept"/> textures.</summary>
	public const int FramesMost = 8;
	public const int FramesMostPixels = PixelsMostSide * PixelsMostSide;
	/// <summary>layer.Fps: frames a second (8 unless set), held to these.</summary>
	public const float FramesDefaultFps = 8f;
	public const float FramesLeastFps = 0.5f;
	public const float FramesMostFps = 12f;
	/// <summary>light.Pattern: the textures the scene keeps made (one per different pattern, the least used let go), new ones a frame for the scene and a second for a player, and the texture's side (pixels).</summary>
	public const int PatternsKept = 32;
	public const int PatternsMadePerFrame = 1;
	public const float PatternsMadePerSecond = 2f;
	public const int PatternSide = 64;
	/// <summary>light.PatternAngle: the cone's half angle (degrees; 30 unless set); light.PatternSpin: degrees a second at most either way.</summary>
	public const float PatternLeastAngle = 5f;
	public const float PatternMostAngle = 80f;
	public const float PatternDefaultAngle = 30f;
	public const float PatternMostSpin = 360f;
	/// <summary>Weapon.SkinPalette: colours kept, and how often a wearer's are gathered again (seconds).</summary>
	public const int SkinPaletteMost = PaletteMost;
	public const float SkinPaletteSeconds = 1f;

	// ---- The host's level

	/// <summary>The least and most the host's level scales the count caps by: no server setting passes the most.</summary>
	public const float LeastFactor = 0.25f;
	public const float MostFactor = 2f;

	/// <summary>How much the host's level scales every count cap (1 at Normal).</summary>
	public float Factor { get; private set; } = 1f;

	/// <summary>Takes the host's level as <paramref name="factor"/> (held to <see cref="LeastFactor"/>..<see cref="MostFactor"/>; 1 when not a number).</summary>
	public void Use( float factor ) => Factor = float.IsFinite( factor ) ? Math.Clamp( factor, LeastFactor, MostFactor ) : 1f;

	/// <summary>Count cap <paramref name="cap"/> (one of the constants here) at the host's level: at least 1, never more than <see cref="MostFactor"/> times it.</summary>
	public int Scaled( int cap ) => Math.Max( 1, (int)MathF.Round( cap * Factor ) );

	/// <summary>One player's instructions a frame, and sprites simulated, at the host's level.</summary>
	public int PlayerShare => Scaled( PlayerFrame );
	public int PlayerSimulatedShare => Scaled( PlayerSimulated );

	// ---- What is left this frame

	/// <summary>Script instructions left this frame for every other player's runs.</summary>
	public int Instructions { get; private set; } = RemoteFrame;
	public int Simulated { get; private set; } = RemoteSimulated;
	public int Sprites { get; private set; } = RemoteSprites;
	public int Layers { get; private set; } = RemoteLayers;
	public int DrawLayers { get; private set; } = RemoteDrawLayers;
	public int Lights { get; private set; } = RemoteLights;
	public int Heat { get; private set; } = HeatLayers;
	public int Beams { get; private set; } = RemoteBeams;
	public int Ghosts { get; private set; } = RemoteGhosts;
	public int Overlays { get; private set; } = RemoteOverlays;

	/// <summary>Starts a frame: every total full again, at the host's level.</summary>
	public void Reset()
	{
		Instructions = Scaled( RemoteFrame );
		Simulated = Scaled( RemoteSimulated );
		Sprites = Scaled( RemoteSprites );
		Layers = Scaled( RemoteLayers );
		DrawLayers = Scaled( RemoteDrawLayers );
		Lights = Scaled( RemoteLights );
		Heat = HeatLayers;
		Beams = Scaled( RemoteBeams );
		Ghosts = Scaled( RemoteGhosts );
		Overlays = Scaled( RemoteOverlays );
	}

	/// <summary>Takes one body overlay to draw this frame; false when the remote total already draw.</summary>
	public bool TakeOverlay()
	{
		if ( Overlays <= 0 ) return false;
		Overlays--;
		return true;
	}

	/// <summary>The instructions one run may use now: its own cap, what its player has left, what everyone has left.</summary>
	public int Give( int playerLeft ) => Math.Max( 0, Math.Min( Scaled( RunFrame ), Math.Min( playerLeft, Instructions ) ) );

	/// <summary>Takes what a run used from the total.</summary>
	public void Used( int count ) => Instructions = Math.Max( 0, Instructions - Math.Max( 0, count ) );

	/// <summary>Takes <paramref name="count"/> sprites to simulate; false (nothing taken) when the total hasn't that many left.</summary>
	public bool TakeSimulated( int count )
	{
		if ( count > Simulated ) return false;
		Simulated -= Math.Max( 0, count );
		return true;
	}

	/// <summary>Takes up to <paramref name="count"/> sprites to show; how many may.</summary>
	public int TakeSprites( int count )
	{
		var given = Math.Clamp( count, 0, Sprites );
		Sprites -= given;
		return given;
	}

	/// <summary>Takes one layer of <paramref name="kind"/> (drawn shapes and lights from their own totals too); false when none are left.</summary>
	public bool TakeLayer( int kind )
	{
		if ( Layers <= 0 ) return false;
		if ( kind == PicassoFxLayer.KindLight )
		{
			if ( Lights <= 0 ) return false;
			Lights--;
		}
		else if ( kind == PicassoFxLayer.KindDraw )
		{
			if ( DrawLayers <= 0 ) return false;
			DrawLayers--;
		}

		Layers--;
		return true;
	}

	/// <summary>Takes one beam to draw this frame; false when the remote total already draw.</summary>
	public bool TakeBeam()
	{
		if ( Beams <= 0 ) return false;
		Beams--;
		return true;
	}

	/// <summary>Takes up to <paramref name="count"/> afterimage copies to show; how many may.</summary>
	public int TakeGhosts( int count )
	{
		var given = Math.Clamp( count, 0, Ghosts );
		Ghosts -= given;
		return given;
	}

	/// <summary>Takes one heat layer's framebuffer copy for this frame; false when <see cref="HeatLayers"/> already draw.</summary>
	public bool TakeHeat()
	{
		if ( Heat <= 0 ) return false;
		Heat--;
		return true;
	}

	/// <summary>A body's size against the citizen's, held to <see cref="LeastScale"/>..<see cref="MostScale"/>; 1 when it isn't a number.</summary>
	public static float CleanScale( float scale ) => float.IsFinite( scale ) ? Math.Clamp( scale, LeastScale, MostScale ) : 1f;

	/// <summary><paramref name="value"/>, or 0 when it isn't a finite number.</summary>
	public static float Clean( float value ) => float.IsFinite( value ) ? value : 0f;

	/// <summary>Whether every part of <paramref name="v"/> is a finite number.</summary>
	public static bool Finite( Vector3 v ) => float.IsFinite( v.x ) && float.IsFinite( v.y ) && float.IsFinite( v.z );

	/// <summary>Whether <paramref name="point"/> is within <paramref name="most"/> inches of <paramref name="from"/>.</summary>
	public static bool Within( Vector3 point, Vector3 from, float most )
	{
		var dx = point.x - from.x;
		var dy = point.y - from.y;
		var dz = point.z - from.z;
		return dx * dx + dy * dy + dz * dz <= most * most;
	}
}
