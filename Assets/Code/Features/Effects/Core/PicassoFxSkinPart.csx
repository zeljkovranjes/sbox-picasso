/// <summary>
/// One part an effect changes the look of (<c>Skin.Part( "head" )</c>, <c>Part( "Front" )</c>, <c>Skin</c> for the
/// whole held weapon): its colour (<c>.Color</c>) and finish (<c>.Finish</c>, a finish's name such as "Gold"; "" for the
/// part's own), and for items the rest of a skin's fields: the finish's metalness, roughness and glow, the pattern (its
/// second colour, scale and scroll), the motion (its speed, bands and palette) and whether the part is hidden. Each is
/// unset until an effect sets it (empty text, a Has flag, or -1 / 0 as the item paint keeps it). See <see cref="PicassoFxSkin"/>.
/// </summary>
public sealed class PicassoFxSkinPart
{
	public const int MaxFinishLength = 32;

	public string Name { get; set; } = "";
	public bool HasColour { get; set; }
	public Color Colour { get; set; } = new Color( 1f, 1f, 1f, 1f );
	public string Finish { get; set; } = "";
	/// <summary>The finish's values over its own, 0 to 1; -1 unset.</summary>
	public float Metalness { get; set; } = -1f;
	public float Roughness { get; set; } = -1f;
	public float Glow { get; set; } = -1f;
	/// <summary>The pattern's name; "" unset.</summary>
	public string Pattern { get; set; } = "";
	public bool HasPatternColour { get; set; }
	public Color PatternColour { get; set; } = new Color( 1f, 1f, 1f, 1f );
	/// <summary>The pattern's tiles scaled, 0.25 to 8; 0 unset.</summary>
	public float PatternScale { get; set; }
	public bool HasPatternScroll { get; set; }
	/// <summary>Tiles a second the pattern scrolls, -4 to 4.</summary>
	public float PatternScroll { get; set; }
	/// <summary>The motion's name; "" unset.</summary>
	public string Motion { get; set; } = "";
	/// <summary>The motion's speed, 0.01 to 10; 0 unset.</summary>
	public float Speed { get; set; }
	/// <summary>The motion's bands, 2 to 32; 0 unset.</summary>
	public int Bands { get; set; }
	/// <summary>The motion's colours, "#rrggbb" each with a space between, at most 8; "" unset.</summary>
	public string Palette { get; set; } = "";
	public bool HasHidden { get; set; }
	public bool Hidden { get; set; }
	public PicassoFxSkin Skin { get; set; }

	// A script sets these every frame (Skin.Color = … in OnUpdate): only a real change moves the skin's version, so the
	// item skins and the body are only dressed again when something changed
	public void SetColour( Color colour )
	{
		if ( HasColour && SameColour( colour, Colour ) ) return;
		Colour = colour;
		HasColour = true;
		Changed();
	}

	public void SetFinish( string finish )
	{
		var v = Clip( finish );
		if ( v == Finish ) return;
		Finish = v;
		Changed();
	}

	public void SetMetalness( float value )
	{
		var v = Math.Clamp( value, 0f, 1f );
		if ( v == Metalness ) return;
		Metalness = v;
		Changed();
	}

	public void SetRoughness( float value )
	{
		var v = Math.Clamp( value, 0f, 1f );
		if ( v == Roughness ) return;
		Roughness = v;
		Changed();
	}

	public void SetGlow( float value )
	{
		var v = Math.Clamp( value, 0f, 1f );
		if ( v == Glow ) return;
		Glow = v;
		Changed();
	}

	public void SetPattern( string pattern )
	{
		var v = Clip( pattern );
		if ( v == Pattern ) return;
		Pattern = v;
		Changed();
	}

	public void SetPatternColour( Color colour )
	{
		if ( HasPatternColour && SameColour( colour, PatternColour ) ) return;
		PatternColour = colour;
		HasPatternColour = true;
		Changed();
	}

	static bool SameColour( Color a, Color b ) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

	public void SetPatternScale( float value )
	{
		var v = Math.Clamp( value, 0.25f, 8f );
		if ( v == PatternScale ) return;
		PatternScale = v;
		Changed();
	}

	public void SetPatternScroll( float value )
	{
		var v = Math.Clamp( value, -4f, 4f );
		if ( HasPatternScroll && v == PatternScroll ) return;
		PatternScroll = v;
		HasPatternScroll = true;
		Changed();
	}

	public void SetMotion( string motion )
	{
		var v = Clip( motion );
		if ( v == Motion ) return;
		Motion = v;
		Changed();
	}

	public void SetSpeed( float value )
	{
		var v = Math.Clamp( value, 0.01f, 10f );
		if ( v == Speed ) return;
		Speed = v;
		Changed();
	}

	public void SetBands( float value )
	{
		var v = Math.Clamp( (int)MathF.Round( value ), 2, 32 );
		if ( v == Bands ) return;
		Bands = v;
		Changed();
	}

	/// <summary>Sets the palette from "#rrggbb" words (others dropped, at most 8 kept); "" unsets it.</summary>
	public void SetPalette( string palette )
	{
		var kept = new System.Text.StringBuilder();
		var count = 0;
		foreach ( var word in (palette ?? "").Split( ' ' ) )
		{
			var hex = Hex( word );
			if ( hex == "" || count >= MaxPalette ) continue;
			if ( count > 0 ) kept.Append( " " );
			kept.Append( hex );
			count++;
		}
		var v = kept.ToString();
		if ( v == Palette ) return;
		Palette = v;
		Changed();
	}

	public void SetHidden( bool hidden )
	{
		if ( HasHidden && Hidden == hidden ) return;
		Hidden = hidden;
		HasHidden = true;
		Changed();
	}

	/// <summary>The most colours a palette keeps.</summary>
	public const int MaxPalette = 8;

	public bool IsSet() => HasColour || Finish != "" || Metalness >= 0f || Roughness >= 0f || Glow >= 0f || Pattern != ""
		|| HasPatternColour || PatternScale != 0f || HasPatternScroll || Motion != "" || Speed != 0f || Bands != 0 || Palette != ""
		|| HasHidden;

	public void Clear()
	{
		HasColour = false;
		Finish = "";
		Metalness = -1f;
		Roughness = -1f;
		Glow = -1f;
		Pattern = "";
		HasPatternColour = false;
		PatternScale = 0f;
		HasPatternScroll = false;
		PatternScroll = 0f;
		Motion = "";
		Speed = 0f;
		Bands = 0;
		Palette = "";
		HasHidden = false;
		Hidden = false;
	}

	/// <summary>A colour as "#rrggbb".</summary>
	public static string HexOf( Color c ) => "#" + Byte( c.r ) + Byte( c.g ) + Byte( c.b );

	/// <summary>"#rrggbb" (lower case) from "#rgb" or "#rrggbb"; "" when it isn't one.</summary>
	public static string Hex( string text )
	{
		var t = (text ?? "").Trim().ToLowerInvariant();
		if ( t.StartsWith( "#" ) ) t = t.Substring( 1 );
		if ( t.Length == 3 ) t = "" + t[0] + t[0] + t[1] + t[1] + t[2] + t[2];
		if ( t.Length != 6 ) return "";
		for ( int i = 0; i < t.Length; i++ )
		{
			var c = t[i];
			if ( !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')) ) return "";
		}
		return "#" + t;
	}

	static string Byte( float channel )
	{
		var value = (int)MathF.Round( Math.Clamp( channel, 0f, 1f ) * 255f );
		var digits = "0123456789abcdef";
		return "" + digits[value / 16] + digits[value % 16];
	}

	static string Clip( string text )
	{
		var t = (text ?? "").Trim();
		return t.Length > MaxFinishLength ? t.Substring( 0, MaxFinishLength ) : t;
	}

	// The skin's version moves, so the engine puts the change on
	void Changed()
	{
		if ( Skin is not null ) Skin.Version++;
	}
}
