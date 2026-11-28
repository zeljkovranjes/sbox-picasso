/// <summary>
/// One knob an effect declares with <c>Param( ... )</c>: a number with its range, a colour, a toggle, or a choice of
/// words. <see cref="Value"/> is what the script reads: the wearer's override held to the declared range, else the
/// default.
/// </summary>
public sealed class PicassoFxParam
{
	public const int KindNumber = 0;
	public const int KindColour = 1;
	public const int KindBool = 2;
	public const int KindChoice = 3;

	public string Name { get; set; } = "";
	public int Kind { get; set; }

	/// <summary>The default: a number in X, a colour in X Y Z W (0 to 1), a toggle in X (0 or 1), a choice's index in X.</summary>
	public float DefaultX { get; set; }
	public float DefaultY { get; set; }
	public float DefaultZ { get; set; }
	public float DefaultW { get; set; } = 1f;

	/// <summary>A number's range.</summary>
	public float Least { get; set; }
	public float Most { get; set; } = 1f;

	/// <summary>A choice's words.</summary>
	public List<string> Choices { get; set; } = new List<string>();

	/// <summary>What the script reads now, in the same places as the default.</summary>
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float W { get; set; } = 1f;

	/// <summary>Whether <see cref="X"/>.. came from the wearer's override (not the default).</summary>
	public bool Overridden { get; set; }

	/// <summary>Back to the default.</summary>
	public void Reset()
	{
		X = DefaultX;
		Y = DefaultY;
		Z = DefaultZ;
		W = DefaultW;
		Overridden = false;
	}

	/// <summary>
	/// Takes the wearer's <paramref name="text"/> (<see cref="PicassoFxParams"/>' value form), held to what was
	/// declared: a number clamped to its range, a colour's channels to 0..1, a toggle 0 or 1, a choice one of its words.
	/// False (the default kept) when it doesn't read as this kind.
	/// </summary>
	public bool Take( string text )
	{
		Reset();
		if ( string.IsNullOrEmpty( text ) ) return false;
		if ( Kind == KindNumber )
		{
			var n = PicassoFxParams.ReadNumber( text );
			if ( !float.IsFinite( n ) ) return false;
			X = Math.Clamp( n, Least, Most );
		}
		else if ( Kind == KindBool )
		{
			if ( text != "1" && text != "0" ) return false;
			X = text == "1" ? 1f : 0f;
		}
		else if ( Kind == KindChoice )
		{
			var at = Choices.IndexOf( text );
			if ( at < 0 ) return false;
			X = at;
		}
		else
		{
			if ( !PicassoFxParams.ReadColour( text, this ) ) return false;
		}
		Overridden = true;
		return true;
	}

	/// <summary>The value now in <see cref="PicassoFxParams"/>' value form (what an override of it holds).</summary>
	public string Text()
	{
		if ( Kind == KindNumber ) return PicassoFxParams.WriteNumber( X );
		if ( Kind == KindBool ) return X >= 0.5f ? "1" : "0";
		if ( Kind == KindChoice )
		{
			var at = (int)X;
			return at >= 0 && at < Choices.Count ? Choices[at] : "";
		}
		return PicassoFxParams.WriteColour( X, Y, Z, W );
	}

	/// <summary>Whether it is declared the same way as <paramref name="other"/> (a script declaring it again each frame keeps its value).</summary>
	public bool SameAs( PicassoFxParam other )
	{
		if ( other.Kind != Kind || other.Least != Least || other.Most != Most || other.Choices.Count != Choices.Count ) return false;
		if ( other.DefaultX != DefaultX || other.DefaultY != DefaultY || other.DefaultZ != DefaultZ || other.DefaultW != DefaultW ) return false;
		for ( int i = 0; i < Choices.Count; i++ ) if ( Choices[i] != other.Choices[i] ) return false;
		return true;
	}
}
