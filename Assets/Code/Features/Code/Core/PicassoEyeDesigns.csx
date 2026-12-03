/// <summary>
/// The built-in eye designs (<see cref="PicassoEyePresets"/>) read into eyes, and any <c>Look.Eye…</c> code read the
/// same way: what the Eyes panel's grid applies, what animations blend into, what Workshop shares carry. Engine-free.
/// </summary>
public static class PicassoEyeDesigns
{
	/// <summary>Every built-in design's name, in order.</summary>
	public static List<string> Names() => PicassoEyePresets.Names();

	/// <summary>Whether <paramref name="text"/> names a built-in design.</summary>
	public static bool Valid( string text ) => PicassoEyePresets.Has( text );

	/// <summary>The built-in design called <paramref name="name"/> as fresh eyes, or null when there is none (or its code doesn't read).</summary>
	public static PicassoEyes Read( string name )
	{
		var index = PicassoEyePresets.IndexOf( name );
		return index < 0 ? null : FromCode( PicassoEyePresets.CodeOf( index ) );
	}

	/// <summary>Eyes from appearance code of <c>Look.Eye…</c> lines, or null when it doesn't read (its first mistake: <see cref="Mistake"/>).</summary>
	public static PicassoEyes FromCode( string code )
	{
		var result = new PicassoAppearanceReader().Read( code ?? "", new PicassoAppearanceCatalog() );
		if ( !result.IsGood ) return null;
		var eyes = result.Appearance.Outfit.Look.Eyes;
		return eyes ?? new PicassoEyes();
	}

	/// <summary>The first mistake in <c>Look.Eye…</c> <paramref name="code"/>, "" when it reads.</summary>
	public static string Mistake( string code )
	{
		var result = new PicassoAppearanceReader().Read( code ?? "", new PicassoAppearanceCatalog() );
		return result.IsGood ? "" : result.FirstError().ToString();
	}

	/// <summary>Eyes as their <c>Look.Eye…</c> lines (what "save as a preset" keeps).</summary>
	public static string CodeOf( PicassoEyes eyes )
	{
		var look = new PicassoLook();
		look.Eyes = eyes;
		var appearance = new PicassoAppearance();
		appearance.Outfit.Look = look;
		var code = new PicassoAppearanceWriter().Write( appearance, new PicassoAppearanceCatalog() );
		var lines = new System.Text.StringBuilder();
		foreach ( var line in code.Split( '\n' ) )
		{
			var trimmed = line.Trim();
			if ( trimmed.StartsWith( "Look.Eye" ) ) lines.Append( trimmed ).Append( '\n' );
		}
		return lines.ToString();
	}
}
