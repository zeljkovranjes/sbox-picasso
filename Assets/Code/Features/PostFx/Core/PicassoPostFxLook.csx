/// <summary>
/// A player's look for their own camera (<see cref="PicassoPostFxSystem"/>): a colour grade, lens and film values
/// (each 0 leaves the picture as it was) and an optional picture style (<see cref="PicassoPostFxStyles"/>) mixed over
/// it. Values are read by name for sliders built from <see cref="Sliders"/> (<see cref="Get"/>, <see cref="Set"/>,
/// both clamped to the slider's range). Saved as JSON. Engine-free.
/// </summary>
public sealed class PicassoPostFxLook
{
	/// <summary>Stops brighter (+) or darker (-), -2..2.</summary>
	public float Exposure { get; set; }

	/// <summary>-1 flat .. 1 punchy.</summary>
	public float Contrast { get; set; }

	/// <summary>-1 grey .. 1 twice as colourful, every colour alike.</summary>
	public float Saturation { get; set; }

	/// <summary>-1 .. 1; like saturation, but dull colours change most and vivid ones (skin, signs) barely.</summary>
	public float Vibrance { get; set; }

	/// <summary>-1 cool (blue) .. 1 warm (orange), brightness kept.</summary>
	public float Warmth { get; set; }

	/// <summary>-1 green .. 1 magenta, brightness kept.</summary>
	public float Tint { get; set; }

	/// <summary>0..1: shadows towards teal and highlights towards orange, the film-poster look.</summary>
	public float SplitTone { get; set; }

	/// <summary>0..1: blacks lifted to a matte grey and whites eased, like faded film.</summary>
	public float Fade { get; set; }

	/// <summary>0..1: how dark the corners get.</summary>
	public float Vignette { get; set; }

	/// <summary>0..1: animated film grain, strongest in the mid tones.</summary>
	public float Grain { get; set; }

	/// <summary>0..1: contrast-adaptive sharpening (AMD FidelityFX CAS): crisper detail without halos.</summary>
	public float Sharpen { get; set; }

	/// <summary>0..1: red and blue pulled apart towards the frame's edges, like a cheap lens.</summary>
	public float Fringe { get; set; }

	/// <summary>The picture style (<see cref="PicassoPostFxStyles"/> id; 0 none).</summary>
	public int Style { get; set; }

	/// <summary>0..1: how much of the style shows over the picture.</summary>
	public float StyleAmount { get; set; } = 1f;

	/// <summary>0..1: the style's one size knob (<see cref="PicassoPostFxStyles.SizeLabel"/>).</summary>
	public float StyleSize { get; set; } = 0.5f;

	/// <summary>The grade's sliders, the first six for everyone, the rest under "Advanced", in the order to show them.</summary>
	public static List<PicassoPostFxSlider> Sliders()
	{
		return new List<PicassoPostFxSlider>
		{
			new PicassoPostFxSlider( "Exposure", "Exposure", -2f, 2f, 0f, 1f, false, "Brighter or darker, in stops." ),
			new PicassoPostFxSlider( "Contrast", "Contrast", -1f, 1f, 0f, 100f, false, "Deeper shadows and brighter highlights, or a flatter picture." ),
			new PicassoPostFxSlider( "Vibrance", "Vibrance", -1f, 1f, 0f, 100f, false, "Richer colour where it is dull; skin and bright colours barely change." ),
			new PicassoPostFxSlider( "Warmth", "Warmth", -1f, 1f, 0f, 100f, false, "Cooler blue or warmer orange light." ),
			new PicassoPostFxSlider( "Vignette", "Vignette", 0f, 1f, 0f, 100f, false, "Darker corners that draw the eye to the middle." ),
			new PicassoPostFxSlider( "Grain", "Film grain", 0f, 1f, 0f, 100f, false, "Moving film grain, strongest in the mid tones." ),
			new PicassoPostFxSlider( "Saturation", "Saturation", -1f, 1f, 0f, 100f, true, "More or less colour everywhere, down to black and white." ),
			new PicassoPostFxSlider( "Tint", "Tint", -1f, 1f, 0f, 100f, true, "Greener or more magenta light." ),
			new PicassoPostFxSlider( "SplitTone", "Teal and orange", 0f, 1f, 0f, 100f, true, "Teal shadows and orange highlights, the film poster look." ),
			new PicassoPostFxSlider( "Fade", "Faded blacks", 0f, 1f, 0f, 100f, true, "Blacks lifted to a soft grey, like old film." ),
			new PicassoPostFxSlider( "Sharpen", "Sharpen", 0f, 1f, 0f, 100f, true, "Crisper detail without bright halos." ),
			new PicassoPostFxSlider( "Fringe", "Colour fringe", 0f, 1f, 0f, 100f, true, "Red and blue edges towards the corners, like a cheap lens." )
		};
	}

	/// <summary>The style's two sliders: how much of it shows, and its size knob, labelled for <paramref name="style"/>.</summary>
	public static List<PicassoPostFxSlider> StyleSliders( int style )
	{
		return new List<PicassoPostFxSlider>
		{
			new PicassoPostFxSlider( "StyleAmount", "Style amount", 0f, 1f, 1f, 100f, false, "How much of the style shows over the picture." ),
			new PicassoPostFxSlider( "StyleSize", PicassoPostFxStyles.SizeLabel( style ), 0f, 1f, 0.5f, 100f, false, PicassoPostFxStyles.Summary( style ) )
		};
	}

	/// <summary>A value by its slider's key ("Vibrance"); 0 for an unknown key.</summary>
	public float Get( string key )
	{
		switch ( key )
		{
			case "Exposure": return Exposure;
			case "Contrast": return Contrast;
			case "Saturation": return Saturation;
			case "Vibrance": return Vibrance;
			case "Warmth": return Warmth;
			case "Tint": return Tint;
			case "SplitTone": return SplitTone;
			case "Fade": return Fade;
			case "Vignette": return Vignette;
			case "Grain": return Grain;
			case "Sharpen": return Sharpen;
			case "Fringe": return Fringe;
			case "StyleAmount": return StyleAmount;
			case "StyleSize": return StyleSize;
		}
		return 0f;
	}

	/// <summary>Sets a value by its slider's key, clamped to the slider's range; an unknown key does nothing.</summary>
	public void Set( string key, float value )
	{
		if ( float.IsNaN( value ) ) return;
		switch ( key )
		{
			case "Exposure": Exposure = Math.Clamp( value, -2f, 2f ); break;
			case "Contrast": Contrast = Math.Clamp( value, -1f, 1f ); break;
			case "Saturation": Saturation = Math.Clamp( value, -1f, 1f ); break;
			case "Vibrance": Vibrance = Math.Clamp( value, -1f, 1f ); break;
			case "Warmth": Warmth = Math.Clamp( value, -1f, 1f ); break;
			case "Tint": Tint = Math.Clamp( value, -1f, 1f ); break;
			case "SplitTone": SplitTone = Math.Clamp( value, 0f, 1f ); break;
			case "Fade": Fade = Math.Clamp( value, 0f, 1f ); break;
			case "Vignette": Vignette = Math.Clamp( value, 0f, 1f ); break;
			case "Grain": Grain = Math.Clamp( value, 0f, 1f ); break;
			case "Sharpen": Sharpen = Math.Clamp( value, 0f, 1f ); break;
			case "Fringe": Fringe = Math.Clamp( value, 0f, 1f ); break;
			case "StyleAmount": StyleAmount = Math.Clamp( value, 0f, 1f ); break;
			case "StyleSize": StyleSize = Math.Clamp( value, 0f, 1f ); break;
		}
	}

	/// <summary>Brings every value into its range (a hand-edited or older save), and an unknown style to none.</summary>
	public void Clamp()
	{
		foreach ( var slider in Sliders() ) Set( slider.Key, Get( slider.Key ) );
		Set( "StyleAmount", StyleAmount );
		Set( "StyleSize", StyleSize );
		if ( Style < 0 || Style >= PicassoPostFxStyles.Count ) Style = PicassoPostFxStyles.None;
	}

	/// <summary>Whether the grade pass changes nothing (every grade value at rest).</summary>
	public bool GradeIsNeutral
	{
		get
		{
			foreach ( var slider in Sliders() )
			{
				if ( Math.Abs( Get( slider.Key ) ) > 0.001f ) return false;
			}
			return true;
		}
	}

	/// <summary>Whether a style pass draws anything (a style picked and some of it shown).</summary>
	public bool HasStyle => Style > PicassoPostFxStyles.None && Style < PicassoPostFxStyles.Count && StyleAmount > 0.001f;

	/// <summary>Whether the look leaves the picture exactly as it was.</summary>
	public bool IsNeutral => GradeIsNeutral && !HasStyle;

	/// <summary>Takes every value of <paramref name="other"/>.</summary>
	public void CopyFrom( PicassoPostFxLook other )
	{
		if ( other is null ) return;
		foreach ( var slider in Sliders() ) Set( slider.Key, other.Get( slider.Key ) );
		Style = other.Style;
		StyleAmount = other.StyleAmount;
		StyleSize = other.StyleSize;
	}

	/// <summary>A copy to edit without touching this one.</summary>
	public PicassoPostFxLook Copy()
	{
		var copy = new PicassoPostFxLook();
		copy.CopyFrom( this );
		return copy;
	}

	/// <summary>Whether every value matches <paramref name="other"/>'s (within a slider's smallest step).</summary>
	public bool SameAs( PicassoPostFxLook other )
	{
		if ( other is null || Style != other.Style ) return false;
		foreach ( var slider in Sliders() )
		{
			if ( Math.Abs( Get( slider.Key ) - other.Get( slider.Key ) ) > 0.005f ) return false;
		}
		// The style's own values only count while a style is picked
		if ( Style == PicassoPostFxStyles.None ) return true;
		return Math.Abs( StyleAmount - other.StyleAmount ) <= 0.005f && Math.Abs( StyleSize - other.StyleSize ) <= 0.005f;
	}

	/// <summary>The letters and digits of a name, lower case: how names are compared ("Oil paint" → "oilpaint").</summary>
	public static string Key( string text )
	{
		if ( text is null ) return "";
		var lower = text.ToLowerInvariant();
		var kept = new System.Text.StringBuilder();
		for ( int i = 0; i < lower.Length; i++ )
		{
			var c = lower[i];
			if ( char.IsLetterOrDigit( c ) ) kept.Append( c );
		}
		return kept.ToString();
	}
}
