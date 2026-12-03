/// <summary>
/// What an animation (or a script) puts on a body's eyes this frame (<see cref="PicassoLookSystem.DriveEyes"/>): built-in
/// designs blended in, in order (<see cref="Designs"/> with <see cref="DesignAmounts"/>, 0 to 1), then fields laid over
/// (<see cref="Fields"/>: <see cref="PicassoEyeFields"/> indices; <see cref="Values"/>: each field's values packed in
/// order, 3 for a colour). Fill one per player and reuse it: nothing here allocates once sized. Engine-free.
/// </summary>
public sealed class PicassoEyeDrive
{
	public List<int> Fields { get; set; } = new List<int>();
	public float[] Values { get; set; } = new float[0];
	public List<string> Designs { get; set; } = new List<string>();
	public float[] DesignAmounts { get; set; } = new float[0];

	/// <summary>Empties it (keeps its arrays).</summary>
	public void Clear()
	{
		Fields.Clear();
		Designs.Clear();
	}

	/// <summary>
	/// Adds (or replaces) field <paramref name="name"/>'s value: <paramref name="a"/>, and for a colour
	/// <paramref name="b"/>, <paramref name="c"/> as green and blue. Unknown names are ignored. Returns whether it took.
	/// </summary>
	public bool Set( string name, float a, float b, float c )
	{
		var field = PicassoEyeFields.IndexOf( name );
		if ( field < 0 || PicassoEyeFields.IsDesign( field ) ) return false;
		var at = 0;
		for ( int i = 0; i < Fields.Count; i++ )
		{
			if ( Fields[i] == field )
			{
				Put( at, field, a, b, c );
				return true;
			}
			at += PicassoEyeFields.Arity( Fields[i] );
		}
		var arity = PicassoEyeFields.Arity( field );
		if ( Values.Length < at + arity )
		{
			var grown = new float[Math.Max( 16, (at + arity) * 2 )];
			PicassoEyeFrame.Copy( Values, 0, grown, 0, Values.Length );
			Values = grown;
		}
		Fields.Add( field );
		Put( at, field, a, b, c );
		return true;
	}

	/// <summary>Adds a design to blend in by <paramref name="amount"/> (0 to 1). Unknown names are ignored.</summary>
	public bool Blend( string design, float amount )
	{
		if ( !PicassoEyePresets.Has( design ) ) return false;
		var index = Designs.Count;
		if ( DesignAmounts.Length <= index )
		{
			var grown = new float[Math.Max( 4, (index + 1) * 2 )];
			PicassoEyeFrame.Copy( DesignAmounts, 0, grown, 0, DesignAmounts.Length );
			DesignAmounts = grown;
		}
		Designs.Add( design );
		DesignAmounts[index] = amount;
		return true;
	}

	void Put( int at, int field, float a, float b, float c )
	{
		Values[at] = a;
		if ( PicassoEyeFields.Arity( field ) < 3 ) return;
		Values[at + 1] = b;
		Values[at + 2] = c;
	}

	/// <summary>Lays its fields over <paramref name="frame"/> (designs are the system's: it holds their frames).</summary>
	public void ApplyFields( PicassoEyeFrame frame )
	{
		var at = 0;
		for ( int i = 0; i < Fields.Count; i++ )
		{
			var field = Fields[i];
			var arity = PicassoEyeFields.Arity( field );
			if ( at + arity > Values.Length ) return;
			PicassoEyeFields.Apply( frame, field, Values[at], arity == 3 ? Values[at + 1] : 0f, arity == 3 ? Values[at + 2] : 0f );
			at += arity;
		}
	}
}
