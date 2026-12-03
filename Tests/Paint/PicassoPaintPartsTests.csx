/// <summary>
/// Engine-free checks of the body parts strokes are kept to: the eyes are a part of their own, kept whatever bone or
/// group their meshes follow; eye materials are told from the shadow over the eyes, brows, lashes and lids; a stroke on
/// the eyes stays on the eyes' texels of a canvas whose mask holds them. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPaintPartsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var parts = new PicassoPaintParts();
		if ( parts.Name( PicassoPaintParts.Eyes ) != "eyes" ) failures.Add( "The eyes part isn't named eyes: '" + parts.Name( PicassoPaintParts.Eyes ) + "'" );
		if ( PicassoPaintParts.Eyes >= PicassoPaintParts.Count ) failures.Add( "The eyes part is past the parts' count" );
		if ( parts.Of( PicassoPaintParts.Eyes, PicassoPaintParts.Face ) != PicassoPaintParts.Eyes ) failures.Add( "An eye mesh following the head became the face" );

		foreach ( var eye in new string[] { "citizen_eyes_advanced", "citizen_eyes", "eye_l", "picasso_eye" } )
			if ( !PicassoPaintParts.IsEyeMaterial( eye ) ) failures.Add( eye + " isn't taken for an eye" );
		foreach ( var other in new string[] { "citizen_eyeao", "citizen_eyebrows", "eyelashes", "citizen_upper_eyelid", "eyeshadow", "citizen_skin01", "" } )
			if ( PicassoPaintParts.IsEyeMaterial( other ) ) failures.Add( other + " is taken for an eye" );

		// A stroke on the eyes lands only on the eyes' texels
		var size = 32;
		var raster = new PicassoPaintRaster( size );
		var mask = new Color32[size * size];
		var eyes = new Color32( (byte)PicassoPaintParts.Eyes, (byte)0, (byte)0, (byte)255 );
		for ( int i = 0; i < mask.Length; i++ ) mask[i] = (i % size) < size / 2 ? eyes : new Color32( (byte)0, (byte)0, (byte)0, (byte)0 );
		raster.Mask = mask;
		raster.BeginStroke( 1, 1f, "" );
		raster.Fill( PicassoPaintParts.Eyes, new Color( 0f, 0.5f, 1f, 1f ) );
		if ( raster.Pixels[3].a <= 0f || raster.Pixels[size - 1].a != 0f ) failures.Add( "A fill of the eyes painted outside them or missed them" );
		return failures;
	}
}
