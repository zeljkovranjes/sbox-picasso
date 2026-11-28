/// <summary>
/// A live preview: the actual 3D item, slowly turning, for cards (Workshop, Dresser, Weapons). It is a
/// <see cref="Sandbox.UI.ScenePanel"/> with a tiny scene of its own (the item, a key light) drawn by the panel's own
/// camera (ambient light on it), which frames the item's bounds from a little above for the card's shape: the turning
/// width (its footprint's diagonal) across, its height (seen from the camera's pitch) up and down, with a margin. It
/// covers its parent (absolute, 100%): give the parent `position: relative` (or absolute), else it covers the nearest
/// positioned ancestor instead.
/// - Cost: at most <see cref="PicassoTurntableRegistry.LiveCap"/> turn at once (the ones most recently shown or
///   hovered), each drawn at most 30 times a second; the others keep their last picture and cost nothing; one off
///   screen (outside any ancestor, e.g. a scrolled list) stops. Nothing is allocated per frame.
/// - <see cref="ShowModel"/> changes the item: on a shown preview that already has one, the glitch swap plays over it
///   (<see cref="PicassoGlitchSwap"/>: a glitch copy of the item over it, the item keeping its own look, in the plain
///   variant: no frame buffer copy for a card's own scene; drawn every frame while it plays, the item changing under
///   the copy's cover and the framing easing to it after the swap;
///   level of detail 1 on cards under <see cref="FullDetailHeight"/> pixels, else 0); at most
///   <see cref="PicassoTurntableRegistry.GlitchCap"/> previews glitch at once, the rest change at once.
///   <see cref="Renderer"/> lets the owner dress it (tint, material, body groups), then <see cref="Redraw"/>.
/// - With the menu's "reduce-motion" nothing turns; every preview is a still picture, and a change of item is the
///   glitch swap's short veil; "motion-slow" (captures) plays the glitch ten times slower.
/// </summary>
public sealed class PicassoTurntable : Sandbox.UI.ScenePanel
{
	const float DegreesPerSecond = 24f;
	const float DrawSeconds = 1f / 30f;
	const float StartYaw = 35f;
	const float Pitch = 12f;
	const float FieldOfView = 30f;
	// Room round the item, as a share of its size
	const float Margin = 1.08f;
	/// <summary>Cards at least this tall (pixels) glitch at full detail.</summary>
	public const float FullDetailHeight = 300f;

	GameObject _pivot;
	GameObject _holder;
	// Half the item's turning width (its footprint's diagonal) and half its height, and the holder's place; while a
	// glitch eases the framing to a new item, where it started from and where it goes
	float _across = 8f;
	float _up = 8f;
	Vector3 _place;
	float _acrossFrom;
	float _upFrom;
	Vector3 _placeFrom;
	float _acrossTo;
	float _upTo;
	Vector3 _placeTo;
	PicassoTurntableRegistry _registry;
	int _id;
	int _session;
	bool _shown;
	bool _hovered;
	bool _live;
	bool _wantDraw = true;
	float _yaw = StartYaw;
	float _drawnAt = -1f;
	float _width = -1f;
	float _height = -1f;
	// The glitch swap to the next item (counted in the registry while it plays)
	PicassoGlitchSwap _glitch = new PicassoGlitchSwap();
	PicassoGlitchTimeline _timeline = new PicassoGlitchTimeline();
	PicassoTurntableRegistry _glitchCountedIn;
	Model _next;
	bool _glitching;
	bool _changed;
	float _glitchAt;

	/// <summary>The item's renderer, to dress it; call <see cref="Redraw"/> after.</summary>
	public ModelRenderer Renderer { get; private set; }

	/// <summary>Whether it turns now (for probes).</summary>
	public bool Live => _live;

	/// <summary>Whether the glitch swap plays on it now (for probes).</summary>
	public bool Glitching => _glitching;

	/// <summary>Whether the item's model loaded.</summary>
	public bool HasModel => Renderer.Model is not null && !Renderer.Model.IsError;

	/// <param name="model">The item's model path ("models/…vmdl"); "" for none yet.</param>
	public PicassoTurntable( string model )
	{
		AddClass( "picasso-turntable" );
		// It fills its card whatever the card's stylesheet says
		Style.Set( "position", "absolute" );
		Style.Set( "left", "0px" );
		Style.Set( "top", "0px" );
		Style.Set( "width", "100%" );
		Style.Set( "height", "100%" );
		Style.Set( "pointer-events", "none" );
		RenderOnce = true;
		_glitch.Plain = true;

		// The panel's own camera draws the scene's world (no camera component: its framing is ours alone)
		var scene = RenderScene;
		Camera.World = scene.SceneWorld;
		Camera.BackgroundColor = Color.Transparent;
		Camera.FieldOfView = FieldOfView;
		Camera.AmbientLightColor = new Color( 0.42f, 0.44f, 0.48f );
		Camera.EnablePostProcessing = false;
		Camera.AntiAliasing = true;
		using ( scene.Push() )
		{
			var key = scene.CreateObject( true );
			key.WorldRotation = Rotation.From( new Angles( 50f, 140f, 0f ) );
			var light = key.AddComponent<DirectionalLight>();
			light.LightColor = new Color( 1f, 0.96f, 0.9f ) * 2.2f;
			light.Shadows = false;

			_pivot = scene.CreateObject( true );
			_holder = scene.CreateObject( true );
			_holder.SetParent( _pivot, false );
			Renderer = _holder.AddComponent<ModelRenderer>();
		}
		ShowModel( model );
	}

	/// <summary>Shows another model, framed by its bounds (through the glitch swap when it replaces a shown one).</summary>
	public void ShowModel( string model )
	{
		var next = model == "" ? null : Model.Load( model );
		if ( _glitching ) EndGlitch();
		if ( next is not null && !next.IsError && HasModel && next != Renderer.Model && _shown && BeginGlitch( next ) ) return;
		Put( next );
		Frame();
		Settle();
		Redraw();
	}

	/// <summary>Draws it again next frame (after dressing <see cref="Renderer"/>).</summary>
	public void Redraw()
	{
		_wantDraw = true;
	}

	void Put( Model model )
	{
		Renderer.Model = model;
	}

	// The item turns round its own centre: its bounds give how wide it can get as it turns and how tall it is (the
	// targets: Settle puts the framing there at once, a glitch eases it there)
	void Frame()
	{
		var model = Renderer.Model;
		var bounds = model is null || model.IsError ? new BBox( new Vector3( -8f, -8f, -8f ), new Vector3( 8f, 8f, 8f ) ) : model.Bounds;
		_placeTo = -bounds.Center;
		var size = bounds.Size;
		_acrossTo = MathF.Max( MathF.Sqrt( size.x * size.x + size.y * size.y ) * 0.5f, 1f );
		_upTo = MathF.Max( size.z * 0.5f, 1f );
	}

	void Settle()
	{
		Ease( 1f );
	}

	// The framing a share `k` of the way from where the glitch started to the targets
	void Ease( float k )
	{
		_across = k >= 1f ? _acrossTo : _acrossFrom + (_acrossTo - _acrossFrom) * k;
		_up = k >= 1f ? _upTo : _upFrom + (_upTo - _upFrom) * k;
		_place = k >= 1f ? _placeTo : _placeFrom + (_placeTo - _placeFrom) * k;
		_holder.LocalPosition = _place;
		_pivot.WorldRotation = Rotation.FromYaw( _yaw );
		Aim();
	}

	// The camera stands back just far enough for the card's shape: the turning width (a circle as it turns) inside the
	// horizontal field of view, the height (tilted by the pitch, with the footprint's near half) inside the vertical one
	void Aim()
	{
		var aspect = _width > 0f && _height > 0f ? _width / _height : 1f;
		var halfAcross = FieldOfView * 0.5f * MathF.PI / 180f;
		var halfUp = MathF.Atan( MathF.Tan( halfAcross ) / aspect );
		var pitch = Pitch * MathF.PI / 180f;
		var tall = _up * MathF.Cos( pitch ) + _across * MathF.Sin( pitch );
		var distance = MathF.Max( _across * Margin / MathF.Sin( halfAcross ), tall * Margin / MathF.Sin( halfUp ) );
		var view = Rotation.From( new Angles( Pitch, 180f, 0f ) );
		Camera.Rotation = view;
		Camera.Position = -view.Forward * distance;
		Camera.ZNear = MathF.Max( distance - _across - _up, 1f );
		Camera.ZFar = distance + _across + _up;
	}

	// Starts the glitch swap to `next` when a slot is free (false: change at once)
	bool BeginGlitch( Model next )
	{
		var registry = Slots() is null ? null : _registry;
		if ( registry is null || registry.Glitching >= PicassoTurntableRegistry.GlitchCap ) return false;
		registry.Glitching++;
		_glitchCountedIn = registry;
		_next = next;
		_glitching = true;
		_changed = false;
		_glitchAt = RealTime.Now;
		var box = Renderer.Bounds;
		_glitch.Frame( box.Mins.z, box.Size.z, box.Center );
		_glitch.Wear( Renderer );
		return true;
	}

	// The glitch ends (done, cut short, or the preview went): the item is the next one, framed
	void EndGlitch()
	{
		_glitch.Unwear();
		if ( !_changed && _next is not null )
		{
			Put( _next );
			Frame();
		}
		Settle();
		_next = null;
		_glitching = false;
		if ( _glitchCountedIn is not null && _glitchCountedIn.IsValid() ) _glitchCountedIn.Glitching--;
		_glitchCountedIn = null;
		Redraw();
	}

	void TickGlitch( float now )
	{
		var t = (now - _glitchAt) * (PicassoMotion.Slowed( this ) ? 0.1f : 1f);
		_timeline.Playing( t, PicassoMotion.Calm( this ) );
		if ( _timeline.Swapped && !_changed )
		{
			// At the peak, under the copy's cover: the new item in the old one's frame (the copy takes its model in
			// Show), the framing easing to it from here
			_changed = true;
			_acrossFrom = _across;
			_upFrom = _up;
			_placeFrom = _place;
			Put( _next );
			Frame();
		}
		if ( _timeline.Done )
		{
			EndGlitch();
			return;
		}
		if ( _changed )
		{
			var swap = _timeline.Calm ? PicassoGlitchTimeline.CalmSwapAt : PicassoGlitchTimeline.SwapAt;
			var total = _timeline.Calm ? PicassoGlitchTimeline.CalmTotal : PicassoGlitchTimeline.Total;
			Ease( PicassoGlitchTimeline.Ease( (t - swap) / (total - swap) ) );
		}
		_glitch.Show( _timeline, new Color( 1f, 0.9f, 0.78f ) );
		_glitch.SetLevel( _height >= FullDetailHeight ? 0 : 1 );
		_wantDraw = true;
	}

	public override void Tick()
	{
		var shown = OnScreen();
		// Its card is under the mouse (the preview itself lets the mouse through)
		var mouse = Mouse.Position;
		var rect = Box.Rect;
		var hovered = shown && mouse.x >= rect.Left && mouse.x < rect.Right && mouse.y >= rect.Top && mouse.y < rect.Bottom;
		var slots = Slots();
		var calm = PicassoMotion.Calm( this );

		if ( !shown || calm || slots is null )
		{
			if ( _live && slots is not null ) slots.Leave( _id );
			_live = false;
		}
		else
		{
			// Just shown or hovered: it turns, the least recently used one stops
			if ( !_shown || (hovered && !_hovered) ) slots.Touch( _id );
			_live = slots.Want( _id );
		}
		_shown = shown;
		_hovered = hovered;

		var now = RealTime.Now;
		if ( _live )
		{
			_yaw += RealTime.Delta * DegreesPerSecond;
			if ( _yaw > 360f ) _yaw -= 360f;
			if ( now - _drawnAt >= DrawSeconds ) _wantDraw = true;
		}

		// A new size makes a new texture, which has to be drawn, framed for its shape
		var size = Box.RectInner.Size;
		if ( size.x != _width || size.y != _height )
		{
			_width = size.x;
			_height = size.y;
			Aim();
			if ( shown ) _wantDraw = true;
		}

		// A glitch plays only on screen: off it, the change completes at once
		if ( _glitching )
		{
			if ( shown ) TickGlitch( now );
			else EndGlitch();
		}

		// The scene is ticked and drawn only when a picture is wanted: a still one costs nothing
		if ( !_wantDraw || !shown ) return;
		_wantDraw = false;
		_drawnAt = now;
		_pivot.WorldRotation = Rotation.FromYaw( _yaw );
		RenderNextFrame();
		base.Tick();
	}

	public override void OnDeleted()
	{
		if ( _glitching ) EndGlitch();
		if ( _registry is not null && _registry.IsValid() && _registry.Slots.Session == _session ) _registry.Slots.Leave( _id );
		base.OnDeleted();
	}

	// The shared slots, with an id from them (a new one after a reload); null off the screen's UI
	PicassoTurntableSlots Slots()
	{
		if ( _registry is null || !_registry.IsValid() ) _registry = PicassoTurntableRegistry.Of( this );
		if ( _registry is null ) return null;
		var slots = _registry.Slots;
		if ( slots.Session != _session )
		{
			_session = slots.Session;
			_id = slots.NewId();
			_live = false;
			_shown = false;
		}
		return slots;
	}

	// Laid out, and inside every ancestor (a scrolled list's view, the screen)
	bool OnScreen()
	{
		if ( !IsVisible ) return false;
		var rect = Box.Rect;
		if ( rect.Width <= 0f || rect.Height <= 0f ) return false;
		for ( var parent = Parent; parent is not null; parent = parent.Parent )
		{
			var outer = parent.Box.Rect;
			if ( rect.Right <= outer.Left || rect.Left >= outer.Right || rect.Bottom <= outer.Top || rect.Top >= outer.Bottom ) return false;
		}
		return true;
	}
}
