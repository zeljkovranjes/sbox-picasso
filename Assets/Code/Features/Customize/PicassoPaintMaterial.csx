/// <summary>
/// The material a piece's paint is drawn with: a copy of the piece's own material, tinted, or a finish made the Player
/// Model Selector's way (the engine material, copied, made metal or not) keeping the piece's own bumps. Made again only
/// when the material under it or the finish changes, recoloured only when the colour does, or a few dozen times a second
/// while a motion moves it (the weapon skins' motions, worked out by <see cref="PicassoSkinAnimator"/> on each client from
/// the paint itself: nothing more is sent); whoever wears it puts it on.
/// </summary>
public sealed class PicassoPaintMaterial
{
	const string TintAttribute = "g_vColorTint";
	// How often a moving colour is set (a second's worth), and the glow's share of brightening (no self-lit skin)
	const float MotionRate = 30f;
	const float GlowLift = 0.6f;

	// One animator for every paint (PicassoMenuSystem's): it keeps no state of its own between calls; taken on Make
	PicassoSkinAnimator _animator;

	Material _made;
	// What it was made for: the head choice (-1 for none), the skin, and the finish
	int _choice = -2;
	string _group = "";
	string _finish = "";
	float _hueShown = -1f;
	float _tintShown = -1f;
	// A moving colour: its frame (made on first use), the motion and palette its palette was set for, when it last moved
	PicassoSkinFrame _frame;
	string _motionSet = "";
	string _paletteSet = "";
	float _movedAt = -1f;

	/// <summary>The material made, or null.</summary>
	public Material Made => _made;

	/// <summary>How many times it has been made: goes up whenever <see cref="Made"/> is a new material.</summary>
	public int Version { get; private set; }

	/// <summary>Made for a whole model (one with no skin material): a finish keeps no bumps of one of its materials.</summary>
	public bool Whole { get; set; }

	/// <summary>Whether the paint has a finish (else it is the piece's own material, tinted).</summary>
	public bool HasFinish { get; private set; }

	/// <summary>The colour set last (white before any): what a whole model with no finish is tinted.</summary>
	public Color Tint { get; private set; } = Color.White;

	/// <summary>Whether it must be made again: nothing made yet, or the head choice, skin or finish changed since.</summary>
	public bool Stale( PicassoPaint paint, int choice, string group )
	{
		return _made is null || choice != _choice || group != _group || paint.Finish != _finish;
	}

	/// <summary>Makes it over <paramref name="worn"/>, the piece's own material now.</summary>
	public void Make( PicassoPaint paint, int choice, string group, Material worn, PicassoFinishes finishes )
	{
		_choice = choice;
		_group = group;
		_finish = paint.Finish;
		_hueShown = -1f;
		if ( _animator is null )
		{
			var system = PicassoMenuSystem.Current();
			if ( system is not null ) _animator = system.PaintAnimator;
		}

		var finish = finishes.Find( paint.Finish );
		HasFinish = finish is not null;
		_made = worn is null ? null : finish is null ? worn.CreateCopy() : Finished( finish, worn, Whole );
		Version++;
	}

	/// <summary>Sets its colour when the paint's colour changed, or as its motion moves it.</summary>
	public void Colour( PicassoPaint paint, PicassoFinishes finishes, PicassoFaceColours colours )
	{
		if ( _made is null ) return;
		if ( paint.Motion != "" && _animator is not null && _animator.Has( paint.Motion ) )
		{
			Move( paint, finishes, colours );
			return;
		}
		if ( paint.Hue == _hueShown && paint.Tint == _tintShown ) return;

		_hueShown = paint.Hue;
		_tintShown = paint.Tint;
		Tint = colours.Of( finishes.Find( paint.Finish ), paint.Hue, paint.Tint );
		_made.Set( TintAttribute, Tint );
	}

	// The motion's colour now, over the paint's own colour
	void Move( PicassoPaint paint, PicassoFinishes finishes, PicassoFaceColours colours )
	{
		var now = RealTime.Now;
		if ( _movedAt >= 0f && now - _movedAt < 1f / MotionRate ) return;
		_movedAt = now;
		// A still colour set later must be set again
		_hueShown = -1f;

		if ( _frame is null ) _frame = new PicassoSkinFrame();
		if ( paint.Motion != _motionSet || paint.Palette != _paletteSet )
		{
			_motionSet = paint.Motion;
			_paletteSet = paint.Palette;
			_animator.SetPalette( paint.Motion, paint.Palette ?? "", _frame );
		}

		var own = colours.Of( finishes.Find( paint.Finish ), paint.Hue, paint.Tint );
		var speed = Math.Clamp( paint.Speed, 0f, PicassoSkinAnimator.MaxSpeed );
		// The clock every machine shares, so other players see the same colour at the same time
		_animator.ColourAt( paint.Motion, speed, PicassoSkinAnimator.SharedSeconds( DateTime.UtcNow.Ticks ), 0, 1, 0.5, own.r, own.g, own.b, _frame );
		var f = _frame;
		Tint = new Color( f.ColourR + f.GlowR * GlowLift, f.ColourG + f.GlowG * GlowLift, f.ColourB + f.GlowB * GlowLift, 1f );
		_made.Set( TintAttribute, Tint );
	}

	/// <summary>Lets it go: the next paint is made fresh.</summary>
	public void Forget()
	{
		_made = null;
		_choice = -2;
	}

	// The engine material, copied, made metal or not, keeping the piece's own bumps (none over a whole model: a model's
	// bumps belong to one of its materials each)
	static Material Finished( PicassoFinish finish, Material worn, bool whole )
	{
		var made = Material.Load( finish.Material )?.CreateCopy();
		if ( made is null ) return null;

		made.Set( "g_flMetalness", finish.Metalness );
		if ( whole ) return made;
		var normal = worn.GetTexture( "g_tNormal" );
		if ( normal is not null && normal.IsValid ) made.Set( "g_tNormal", normal );
		return made;
	}
}
