/// <summary>
/// The material one painted part (or a whole item) is drawn with when its paint has a finish, a pattern, a motion or its
/// own metalness, roughness or glow, shared by every item wearing the same paint on the same part (see
/// <see cref="PicassoItemSurfaces"/>):
/// - a finish: the Player Model Selector's recipe, a copy of the engine's shiny or plain material, coloured, as metal and
///   as rough as the finish says, keeping the part's own bumps; the paint's own metalness, roughness and glow (when set)
///   win over the finish's, and with no finish they go on a plain copy keeping the part's own colour texture;
/// - a pattern: drawn into the copy's colour texture in the paint's two colours, its repeats times the paint's
///   <see cref="PicassoItemPaint.PatternScale"/>, scrolling as the paint says;
/// - a motion: a copy of a self-lit material (the citizen's grey skin), keeping the part's own colour texture (its light
///   and dark show through), whose tint and glow <see cref="Animate"/> sets from <see cref="PicassoSkinAnimator"/>;
/// - a finish with effects (iridescence, holographic, a layer, a finish motion; not glass): a copy of the finish shader's
///   material (<see cref="PicassoFinishMaterial"/>), which takes every value above by the same names, plus the effects.
/// Made once; colours and numbers are set on it in place.
/// </summary>
public sealed class PicassoItemSurface
{
	const string ShinyMaterial = "materials/shine.vmat";
	const string PlainMaterial = "materials/default.vmat";
	const string GlowMaterial = "models/citizen/skin/citizen_skin_grey.vmat";
	// A lit translucent material (a hair cap's, as Paint found): its colour texture's alpha is the opacity
	const string GlassMaterial = "models/citizen_clothes/hair/hair_longbob/textures/hair_longbob_cap.vmat";
	const float GlassOpacity = 0.3f;
	const string GlowBasis = "Glow";
	// The roughness the two materials' own roughness textures hold, and the scale each is made with
	const float ShinyRoughness = 0.502f;
	const float PlainRoughness = 0.708f;
	const float ShinyRoughnessScale = 1.534f;
	const float PlainRoughnessScale = 1f;
	const string DarkPattern = "#1a1a1a";
	// How bright a glow of 1 lights the surface
	const float GlowBrightness = 1f;

	PicassoItemCode _code = new PicassoItemCode();
	PicassoSkinFrame _frame = new PicassoSkinFrame();
	Material _made;
	string _basis = "";
	Bitmap _bitmap;
	Texture _texture;
	Color[] _pixels;
	// What its texture holds now (the tile, the patterns' version it was drawn at, the two colours and alpha), so a paint
	// shown again with the same pattern isn't drawn again; and whether its material's texture repeats were a pattern's
	float[] _drawnTile;
	int _drawnVersion = -1;
	Color _drawnUnder;
	Color _drawnOver;
	float _drawnAlpha = -1f;
	bool _patterned;

	// The colour it shows still (the motion paints over it)
	float _ownR = 1f;
	float _ownG = 1f;
	float _ownB = 1f;
	string _motion = "";
	float _speed = 1f;
	// A finish's own steady glow (the motion's adds to it)
	float _glowR;
	float _glowG;
	float _glowB;

	public PicassoItemSurface( string key )
	{
		Key = key;
	}

	/// <summary>What it is shared by: the item, the part and the paint (see <see cref="PicassoItemSurfaces"/>).</summary>
	public string Key { get; private set; }

	/// <summary>Takes <paramref name="key"/> as its key (see <see cref="PicassoItemSurfaces.Rekey"/>); call <see cref="Show"/> with the new paint next.</summary>
	public void Rename( string key ) => Key = key;

	/// <summary>How many dressed items use it.</summary>
	public int Users { get; set; }

	/// <summary>The material made, or null.</summary>
	public Material Made => _made;

	/// <summary>Whether its colour moves.</summary>
	public bool Animated => _motion != "";

	/// <summary>Where it sits along the item (0 back to 1 front) and its band of how many: what its motion runs at (for checks).</summary>
	public double Along => _frame.Along;
	public int Band => _frame.Band;
	public int Bands => _frame.Bands;

	/// <summary>The colour tint it was last moved to (for checks: first and third person at the same clock).</summary>
	public Color Shown { get; private set; } = Color.White;

	/// <summary>The frame number it was last seen in (the animation runs only for what was seen).</summary>
	public int SeenFrame { get; set; } = -1;

	/// <summary>The nearest it was seen from this frame, in inches.</summary>
	public float Nearest { get; set; } = float.MaxValue;

	/// <summary>When its animation last ran (real seconds).</summary>
	public double LastRun { get; set; } = -1000.0;

	/// <summary>
	/// Makes it for <paramref name="paint"/> (an item's or part's paint, merged: see <see cref="PicassoItemPaint.Merge"/>)
	/// over <paramref name="original"/>, the material the part is drawn with as made; the motion runs for band
	/// <paramref name="band"/> of the paint's bands, <paramref name="along"/> the item (0 back to 1 front). Shown again
	/// with another paint, it keeps its material (a new one only when the base changes: glow, shiny, plain, glass) and
	/// its texture, drawing the pattern again only when it changed.
	/// </summary>
	public Material Show( PicassoItemPaint paint, PicassoItemFinishCatalog finishes, PicassoItemPatterns patterns, PicassoSkinAnimator animator, Material original, double along )
	{
		var finish = finishes.Find( paint.Finish );
		// The paint's own metalness, roughness and glow (set: 0 to 1) over the finish's; no finish: the part's own texture
		// with those values
		var glowAmount = paint.Glow >= 0f ? MathF.Min( paint.Glow, 1f ) : finish is not null ? finish.Glow : 0f;
		var glows = glowAmount > 0f;
		// A finish with effects (iridescence, holographic, a layer, a motion) draws with the finish shader, which also
		// takes the glow and the skin motions' tint and glow; glass keeps its own material
		var studio = finish is not null && finish.Base != PicassoItemFinish.Glass && finish.Extras.Active;
		var basis = studio ? PicassoFinishMaterial.Basis : paint.IsAnimated || glows ? GlowBasis : finish is null ? PicassoItemFinish.Plain : finish.Base;
		if ( _made is null || basis != _basis ) Make( basis, original );
		if ( _made is null ) return null;

		var colour = paint.Colour != "" ? paint.Colour : finish is not null ? finish.Colour : "#ffffff";
		var glow = glows ? glowAmount * GlowBrightness : 0f;
		_glowR = _code.Channel( colour, 0 ) * glow;
		_glowG = _code.Channel( colour, 1 ) * glow;
		_glowB = _code.Channel( colour, 2 ) * glow;
		if ( basis == GlowBasis || studio ) _made.Set( "g_vSelfIllumTint", new Color( _glowR, _glowG, _glowB ) );
		var shiny = basis == PicassoItemFinish.Shiny;
		var metalness = paint.Metalness >= 0f ? MathF.Min( paint.Metalness, 1f ) : finish is not null ? finish.Metalness : 0f;
		_made.Set( "g_flMetalness", metalness );
		var roughness = paint.Roughness >= 0f ? MathF.Min( paint.Roughness, 1f ) : finish is not null ? finish.Roughness : -1f;
		var scale = shiny ? ShinyRoughnessScale : PlainRoughnessScale;
		if ( roughness >= 0f ) scale = MathF.Max( roughness, 0.02f ) / (shiny ? ShinyRoughness : PlainRoughness);
		_made.Set( "g_flRoughnessScaleFactor", scale );
		if ( studio ) PicassoFinishMaterial.Apply( _made, finish, roughness );

		var tile = patterns.Tile( paint.Pattern );
		if ( tile is not null )
		{
			var patternColour = paint.PatternColour != "" ? paint.PatternColour : DarkPattern;
			Draw( tile, ColourOf( colour ), ColourOf( patternColour ), 1f, patterns.Version );
			// PatternScale multiplies the pattern's own repeats (0: not set, as made)
			var repeats = patterns.RepeatsOf( paint.Pattern ) * (paint.PatternScale > 0f ? paint.PatternScale : 1f);
			_made.Set( "g_tColor", _texture );
			_made.Set( "g_vTexCoordScale", new Vector2( repeats, repeats ) );
			_made.Set( "g_vTexCoordScrollSpeed", new Vector2( paint.PatternScroll, 0f ) );
			_patterned = true;
			colour = "#ffffff";
		}
		else if ( basis == PicassoItemFinish.Glass )
		{
			// See-through: the colour, mostly clear, in the translucent material's colour texture
			Draw( null, ColourOf( colour ), ColourOf( colour ), GlassOpacity, 0 );
			_made.Set( "g_tColor", _texture );
			colour = "#ffffff";
		}
		else
		{
			// A finish shows its own plain colour; without one the part keeps its own texture under the paint
			var own = finish is null && original is not null ? original.GetTexture( "g_tColor" ) : null;
			var plain = Material.Load( PlainMaterial )?.GetTexture( "g_tColor" );
			var texture = own is not null && own.IsValid ? own : plain;
			if ( texture is not null ) _made.Set( "g_tColor", texture );
		}
		// A surface that wore a pattern before (shown again in place) puts the repeats and scroll back
		if ( tile is null && _patterned )
		{
			_made.Set( "g_vTexCoordScale", new Vector2( 1f, 1f ) );
			_made.Set( "g_vTexCoordScrollSpeed", new Vector2( 0f, 0f ) );
			_patterned = false;
		}

		_ownR = _code.Channel( colour, 0 );
		_ownG = _code.Channel( colour, 1 );
		_ownB = _code.Channel( colour, 2 );
		_made.Set( "g_vColorTint", new Color( _ownR, _ownG, _ownB ) );

		_motion = animator.Has( paint.Motion ) ? paint.Motion : "";
		_speed = paint.Speed;
		_frame.Bands = paint.Bands > 0 ? paint.Bands : PicassoSkinAnimator.DefaultBands;
		_frame.Along = Math.Clamp( along, 0.0, 1.0 );
		_frame.Band = Math.Min( (int)(_frame.Along * _frame.Bands), _frame.Bands - 1 );
		if ( _motion != "" )
		{
			animator.SetPalette( _motion, paint.Palette, _frame );
			animator.Clock = PicassoSkinAnimator.SharedSeconds( DateTime.UtcNow.Ticks );
			Animate( RealTime.Now, animator );
		}
		return _made;
	}

	/// <summary>
	/// Moves its colour on (<paramref name="now"/> is real time, for how often it runs): the motion at the animator's
	/// shared clock (<see cref="PicassoSkinAnimator.Clock"/>, the same on every machine, so your first-person and world
	/// models and everyone's copies are in step), its paint over its own colour, times its shade, and its glow. Two
	/// material values set; no allocation.
	/// </summary>
	public void Animate( double now, PicassoSkinAnimator animator )
	{
		if ( _made is null || _motion == "" ) return;
		LastRun = now;
		var f = _frame;
		animator.Run( _motion, null, _speed, animator.Clock, f.Band, f.Bands, f.Along, f );
		var r = (_ownR + (f.ColourR - _ownR) * f.Cover) * f.ShadeR;
		var g = (_ownG + (f.ColourG - _ownG) * f.Cover) * f.ShadeG;
		var b = (_ownB + (f.ColourB - _ownB) * f.Cover) * f.ShadeB;
		Shown = new Color( r, g, b );
		_made.Set( "g_vColorTint", Shown );
		_made.Set( "g_vSelfIllumTint", new Color( _glowR + f.GlowR * GlowBrightness, _glowG + f.GlowG * GlowBrightness, _glowB + f.GlowB * GlowBrightness ) );
	}

	void Make( string basis, Material original )
	{
		_basis = basis;
		_patterned = false;
		_drawnAlpha = -1f;
		var source = basis == PicassoFinishMaterial.Basis ? PicassoFinishMaterial.MaterialPath : basis == GlowBasis ? GlowMaterial : basis == PicassoItemFinish.Glass ? GlassMaterial : basis == PicassoItemFinish.Shiny ? ShinyMaterial : PlainMaterial;
		_made = Material.Load( source )?.CreateCopy();
		if ( _made is null ) return;

		if ( basis == GlowBasis )
		{
			_made.Set( "g_flSelfIllumBrightness", 1f );
			_made.Set( "g_flSelfIllumAlbedoFactor", 0f );
			_made.Set( "g_vSelfIllumTint", Color.Black );
		}
		if ( original is null ) return;
		var normal = original.GetTexture( "g_tNormal" );
		if ( normal is not null && normal.IsValid ) _made.Set( "g_tNormal", normal );
	}

	// The pattern's tile in its two colours (no tile: the first colour all over), at alpha, into this surface's own
	// texture; nothing when the texture holds that already
	void Draw( float[] tile, Color under, Color over, float alpha, int version )
	{
		if ( _texture is not null && tile == _drawnTile && version == _drawnVersion && alpha == _drawnAlpha && Same( under, _drawnUnder ) && Same( over, _drawnOver ) )
		{
			return;
		}
		_drawnTile = tile;
		_drawnVersion = version;
		_drawnAlpha = alpha;
		_drawnUnder = under;
		_drawnOver = over;
		var size = PicassoItemPatterns.Size;
		if ( _bitmap is null )
		{
			_bitmap = new Bitmap( size, size );
			_pixels = new Color[size * size];
		}
		for ( int i = 0; i < _pixels.Length; i++ )
		{
			var t = tile is null ? 0f : tile[i];
			_pixels[i] = new Color( under.r + (over.r - under.r) * t, under.g + (over.g - under.g) * t, under.b + (over.b - under.b) * t, alpha );
		}
		_bitmap.SetPixels( _pixels );
		if ( _texture is null ) _texture = _bitmap.ToTexture( false );
		else _texture.Update( _bitmap );
	}

	Color ColourOf( string hex ) => new Color( _code.Channel( hex, 0 ), _code.Channel( hex, 1 ), _code.Channel( hex, 2 ) );

	static bool Same( Color a, Color b ) => a.r == b.r && a.g == b.g && a.b == b.b;
}
