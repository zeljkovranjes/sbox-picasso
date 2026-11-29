/// <summary>
/// The character-switch transition on one body (yours, or another player's on this machine): the glitch swap
/// (<see cref="PicassoGlitchSwap"/>, timing in <see cref="PicassoGlitchTimeline"/>) drawn over the body and everything
/// drawn on it (clothes, cosmetics) by glitch copies of them. The bodies keep their own materials the whole time.
/// - <see cref="Wait"/>: the new model is still on its way: a brief, faint glitch passes over the body now and then,
///   the body whole; <see cref="Fail"/> fades it out (the body stays as it was), also when the system gives the load up
///   (its download and load time-outs).
/// - A frame the game stalls in (a cold model's first load: its materials and textures, measured at 1 to 2.8 s in the
///   editor on 2026-11-28) moves the glitch on by at most <see cref="MostStep"/>, so a pass is never skipped: the
///   screen holds the last glitched frame and the pass goes on from there.
/// - <see cref="Play"/>: the glitch builds over the old body until the copies' blocks cover its whole silhouette; the
///   old body is replaced by the new one (the given action) under them, the new body gets its copies in the same
///   frame, and the blocks clear off it with a short chromatic settle. The frame (the old body's height, centred over
///   the player's feet) is kept for the new body, so neither the model change nor a change of size shows. Paint, item
///   paint, stickers and body effects (translucent, drawn over the copies) are held back while the whole body is covered.
/// - The menu's reduce-motion (and level of detail 2): a short veil (the body's picture softened and back), nothing
///   else; no waiting glitch.
/// - The new body and everything drawn with it (the citizen and its clothes, a stand-in, the held weapon) are not drawn
///   (nor their shadows) for the first <see cref="PoseFrames"/> frame after the swap, while the new body's pose (retargeted
///   or animated from the citizen's) runs and its glitch copies come in: it never shows its bind pose, nor itself bare.
///   Only scene objects stop drawing (<c>SceneObject.RenderingEnabled</c>), so the watch and the selector still see
///   it worn. The citizen kept animating under the old body, so the new body takes up the old one's pose.
/// - <see cref="Late"/> (<see cref="PicassoModelsTransitionLate"/>, at the very end of every frame's update) looks
///   again after the features have dressed the bodies: the citizen's cosmetics, paint and held items come back in the
///   swap's frame, after the swap itself, and would draw whole for a frame or more without it. Whatever appeared under
///   the citizen gets its copy (or is held back, or stays undrawn with the new body) before the frame is drawn.
/// Cost: copies exist only while something shows; a dozen attributes a copy a frame; a walk over the citizen's objects
/// twice a frame while it plays; nothing is allocated per frame while nothing appears.
/// </summary>
public sealed class PicassoModelsTransition
{
	// Translucent overlays drawn over the skin and the items (paint layers, item paint, stickers, body effects): held
	// back while the copies cover the whole body, since they draw after the copies and would show whole over them
	const string PaintPrefix = "Picasso paint";
	const string ItemPaintName = "Picasso item paint";
	const string StickersName = "Picasso stickers";
	const string BodyOverlayName = "Picasso body overlay";

	PicassoGlitchTimeline _timeline = new PicassoGlitchTimeline();
	PicassoGlitchSwap _glitch = new PicassoGlitchSwap();

	SkinnedModelRenderer _body;
	// The body whose copies are made (null: none yet)
	SkinnedModelRenderer _wornOn;
	// The objects under the citizen when the copies were made (not counting the copies): a change (clothes, cosmetics,
	// paint put on again, anywhere under it) makes copies of what is new
	int _wornObjects;
	// What changes at the swap, applied by its system then (an object: a kept delegate can't survive a script reload)
	PicassoModelsSwap _swapping;
	bool _waiting;
	bool _playing;
	bool _swapped;
	bool _calm;
	bool _slow;
	// Seconds into the wait or the pass, moved on by each frame's length but never by more than MostStep: a frame the
	// game stalls in (a model's first load, its materials) holds the glitch where it was instead of skipping it
	float _clock;
	float _lastTick;
	const float MostStep = 0.1f;
	float _fadingAt = -1f;
	Color _colour = new Color( 1f, 0.9f, 0.78f );
	// Frames a new stand-in stays undrawn after the swap, until it has been posed
	const int PoseFrames = 1;
	List<ModelRenderer> _unposed = new List<ModelRenderer>();
	int _unposedFrames;
	// The new body's citizen, while its renderers stay undrawn (null: none)
	GameObject _unposedOn;
	// The scene's late look this transition follows while it waits or plays (null: none)
	PicassoModelsTransitionLate _late;
	// The frame's centre from the body's object (the player's feet, the same for the old and the new body)
	Vector3 _offset;

	/// <summary>Whether it is waiting, playing, or idle.</summary>
	public bool Waiting => _waiting;
	public bool Playing => _playing;

	/// <summary>The timeline's values now (for checks).</summary>
	public PicassoGlitchTimeline Timeline => _timeline;

	/// <summary>The new model is on its way: the waiting glitch plays over <paramref name="body"/>.</summary>
	public void Wait( SkinnedModelRenderer body )
	{
		if ( body is null || !body.IsValid() || _playing ) return;
		Settings( body.Scene );
		Unwear();
		_body = body;
		_waiting = true;
		_fadingAt = -1f;
		Restart();
		Measure( body );
		Join( body.Scene );
	}

	/// <summary>The new model couldn't be had: the waiting glitch fades out and the body stays.</summary>
	public void Fail()
	{
		if ( _waiting && _fadingAt < 0f ) _fadingAt = RealTime.Now;
	}

	/// <summary>
	/// Plays the switch over <paramref name="old"/>: <paramref name="swap"/> (applied by its system) replaces it with
	/// the new body at the swap; the new body is found again then (the watch's shown body for the same player).
	/// </summary>
	public void Play( SkinnedModelRenderer old, PicassoModelsSwap swap, Scene scene )
	{
		if ( _playing ) Finish();
		Settings( scene );
		Unwear();
		_swapping = swap;
		_waiting = false;
		_playing = true;
		_swapped = false;
		Restart();
		_body = old;
		if ( old is null || !old.IsValid() )
		{
			Swap();
			Finish();
			return;
		}
		Measure( old );
		Join( scene );
	}

	/// <summary>Stops at once (the body went): the effect comes off, the swap happens if it hadn't.</summary>
	public void Stop()
	{
		if ( _playing && !_swapped ) Swap();
		Finish();
	}

	/// <summary>Moves it on; called every frame by the system.</summary>
	public void Tick( float now )
	{
		if ( !_waiting && !_playing ) return;
		var step = Math.Clamp( now - _lastTick, 0f, MostStep );
		_lastTick = now;
		_clock += step;
		var t = _clock;
		if ( _waiting )
		{
			if ( _body is null || !_body.IsValid() )
			{
				Finish();
				return;
			}
			_timeline.Waiting( t, _fadingAt < 0f ? -1f : now - _fadingAt, _calm );
			if ( _timeline.Done )
			{
				Finish();
				return;
			}
			Show();
			return;
		}

		_timeline.Playing( _slow ? t * 0.1f : t, _calm );
		if ( _timeline.Swapped && !_swapped ) Swap();
		else if ( _unposed.Count > 0 && ++_unposedFrames >= PoseFrames ) Reveal();
		else if ( _unposed.Count > 0 ) Unposed();
		if ( _timeline.Done )
		{
			Finish();
			return;
		}
		Show();
	}

	// The clock from 0, this frame
	void Restart()
	{
		_clock = 0f;
		_lastTick = RealTime.Now;
	}

	/// <summary>
	/// The end of the frame's update, after every feature has dressed the bodies (called by
	/// <see cref="PicassoModelsTransitionLate"/>): what was put on under the citizen this frame gets its copy, is held
	/// back, or stays undrawn with the new body, before the frame is drawn.
	/// </summary>
	public void Late()
	{
		if ( !_waiting && !_playing ) return;
		Show();
		if ( _unposed.Count > 0 ) Unposed();
	}

	// Follows the scene's late look while waiting or playing
	void Join( Scene scene )
	{
		var late = scene is null ? null : scene.GetSystem<PicassoModelsTransitionLate>();
		if ( late == _late ) return;
		if ( _late is not null ) _late.Unfollow( this );
		_late = late;
		if ( _late is not null ) _late.Follow( this );
	}

	// The mood's colour, the menu's reduce-motion (its preference, or its root's class) and "motion-slow" (frame
	// captures: ten times slower), read once a switch
	void Settings( Scene scene )
	{
		_calm = PicassoMenuPreferences.Load().ReduceMotion;
		_slow = false;
		if ( scene is null ) return;
		var mood = scene.GetSystem<PicassoMoodSystem>();
		if ( mood is not null ) _colour = mood.Light;
		foreach ( var menu in scene.GetAllComponents<PicassoMenu>() )
		{
			var root = menu.Panel;
			if ( root is null ) continue;
			if ( root.HasClass( "reduce-motion" ) ) _calm = true;
			if ( root.HasClass( "motion-slow" ) ) _slow = true;
		}
	}

	// The frame: the body's height from its bounds now, kept for the new body, on the line up from the player's feet. A
	// model's bounds can lie well off to one side (the hazmat stand-in's centre was 38" beside the player on
	// 2026-11-28): a centre taken from them put half the body outside the copies' mask and moved whole bands of it
	// off itself, so those parts showed whole through the cover
	void Measure( SkinnedModelRenderer body )
	{
		var box = body.Bounds;
		var feet = body.WorldPosition;
		_offset = new Vector3( 0f, 0f, box.Center.z - feet.z );
		_glitch.Frame( box.Mins.z, MathF.Max( box.Size.z, 8f ), feet + _offset );
	}

	// The new body comes under the copies' cover (they cover the whole silhouette now): it gets its copies at once, in
	// the same frame; the old body's copies stay while the old body is drawn and go with it
	void Swap()
	{
		_swapped = true;
		var swap = _swapping;
		_swapping = null;
		// The citizen's object, found before the swap: a stand-in taken off by it is destroyed with its object
		var player = _body is not null && _body.IsValid() ? CitizenOf( _body.GameObject ) : null;
		if ( swap is not null && swap.Models is not null ) swap.Models.Apply( swap );
		// The new body: the one now drawn for the same player (in the old body's frame)
		var body = NewBody( player );
		if ( body is null || !body.IsValid() ) return;
		_body = body;
		_unposedFrames = 0;
		_unposedOn = CitizenOf( body.GameObject );
		Unposed();
	}

	// The new body's citizen and everything under it, its glitch copies too (bone-merged onto a body not posed yet,
	// they lay crumpled on the floor for that frame): not drawn until posed. Looked at again at the end of the frame,
	// after the copies are made, for what the features put on it after the swap and for a renderer told to draw again
	// since (a property set on it does)
	void Unposed()
	{
		if ( _unposedOn is not null && _unposedOn.IsValid() )
		{
			foreach ( var renderer in _unposedOn.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
				if ( renderer.RenderOptions.Game && !_unposed.Contains( renderer ) ) _unposed.Add( renderer );
		}
		for ( int i = 0; i < _unposed.Count; i++ )
		{
			var renderer = _unposed[i];
			if ( renderer is not null && renderer.IsValid() && renderer.SceneObject is not null ) renderer.SceneObject.RenderingEnabled = false;
		}
	}

	// Posed: drawn again
	void Reveal()
	{
		for ( int i = 0; i < _unposed.Count; i++ )
		{
			var renderer = _unposed[i];
			if ( renderer is not null && renderer.IsValid() && renderer.SceneObject is not null ) renderer.SceneObject.RenderingEnabled = true;
		}
		_unposed.Clear();
		_unposedOn = null;
	}

	// The body drawn now where the old one was: the stand-in under the citizen, or the citizen itself
	static SkinnedModelRenderer NewBody( GameObject player )
	{
		if ( player is null || !player.IsValid() ) return null;
		var citizen = player.Components.Get<SkinnedModelRenderer>();
		return PicassoCharacterWatch.ShownBodyOf( citizen );
	}

	// The citizen's object for a body's: a stand-in ("Player Model") sits under the citizen
	static GameObject CitizenOf( GameObject body )
	{
		return body.Name == PicassoModelsBody.ObjectName && body.Parent is not null ? body.Parent : body;
	}

	// How many objects are under (and with) <paramref name="root"/>, not counting the glitch copies
	static int Objects( GameObject root )
	{
		var count = 1;
		var children = root.Children;
		for ( int i = 0; i < children.Count; i++ )
		{
			var child = children[i];
			if ( child is not null && child.IsValid() && child.Name != PicassoGlitchSwap.CopyName ) count += Objects( child );
		}
		return count;
	}

	void Finish()
	{
		Reveal();
		Unwear();
		_waiting = false;
		_playing = false;
		_fadingAt = -1f;
		_swapping = null;
		// The body is let go too: a renderer taken off keeps its model, which would stay loaded with it
		_body = null;
		if ( _late is not null ) _late.Unfollow( this );
		_late = null;
	}

	// The overlay is drawn only while something shows (a waiting body between passes has no copies)
	void Show()
	{
		if ( _body is null || !_body.IsValid() ) return;
		if ( !_timeline.Active )
		{
			Unwear();
			return;
		}
		if ( _wornOn != _body || Objects( CitizenOf( _body.GameObject ) ) != _wornObjects ) Wear( _body );
		// The body moves (it walks on): the frame goes with the player
		var centre = _body.WorldPosition + _offset;
		_glitch.Follow( centre );
		_glitch.Show( _timeline, _colour );
		var lod = _body.Scene.GetSystem<PicassoShaderLodSystem>();
		_glitch.SetLevel( lod is null ? 0 : lod.LevelFor( centre ) );
	}

	// Copies of the body and everything drawn with it: its clothes and cosmetics, and what hangs on the citizen (the
	// held weapon on its hand bone), so all of it glitches in step; the hidden citizen and another stand-in aren't
	// drawn. The translucent overlays are held back while the copies cover the whole body.
	void Wear( SkinnedModelRenderer body )
	{
		_wornOn = body;
		_glitch.Wear( body );
		foreach ( var renderer in CitizenOf( body.GameObject ).Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( renderer == body || !renderer.RenderOptions.Game ) continue;
			var go = renderer.GameObject;
			if ( go.Name == PicassoModelsBody.ObjectName && go != body.GameObject ) continue;
			if ( go.Name == PicassoGlitchSwap.CopyName ) continue;
			if ( Overlay( go.Name ) ) _glitch.Hold( renderer );
			else _glitch.Wear( renderer );
		}
		_wornObjects = Objects( CitizenOf( body.GameObject ) );
	}

	static bool Overlay( string name )
	{
		return name.StartsWith( PaintPrefix ) || name.StartsWith( ItemPaintName ) || name.StartsWith( StickersName ) || name.StartsWith( BodyOverlayName );
	}

	void Unwear()
	{
		_glitch.Unwear();
		_wornOn = null;
	}
}
