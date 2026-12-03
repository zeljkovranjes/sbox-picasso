/// <summary>
/// Engine-free checks of the orbit clip's GIF: the file's header, palette and loop; frames that read back exactly
/// through a GIF decoder written here (tiny, flat, noisy enough to fill and clear the LZW table, odd sizes, packed in
/// small steps); the dither keeping greys grey and black and white pure; and the photo set's limits, tidying and clip
/// numbers. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoGifTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// Header, screen, palette, loop
		var empty = new PicassoGifWriter( 3, 2, 8 ).Finish();
		if ( Text( empty, 0, 6 ) != "GIF89a" ) failures.Add( "The header isn't GIF89a" );
		if ( empty[6] != 3 || empty[7] != 0 || empty[8] != 2 || empty[9] != 0 ) failures.Add( "The screen size is wrong" );
		if ( empty[10] != 0xF7 ) failures.Add( "There is no 256-colour global table" );
		if ( Text( empty, 13 + 768 + 3, 11 ) != "NETSCAPE2.0" ) failures.Add( "The clip doesn't loop" );
		if ( empty[empty.Length - 1] != 0x3B ) failures.Add( "The file doesn't end with its trailer" );
		var palette = PicassoGifWriter.Palette();
		if ( palette[0] != 0 || palette[1] != 0 || palette[2] != 0 ) failures.Add( "Palette entry 0 isn't black" );
		var white = ((PicassoGifWriter.Reds - 1) * PicassoGifWriter.Greens + PicassoGifWriter.Greens - 1) * PicassoGifWriter.Blues + PicassoGifWriter.Blues - 1;
		if ( palette[white * 3] != 255 || palette[white * 3 + 1] != 255 || palette[white * 3 + 2] != 255 ) failures.Add( "The last palette colour isn't white" );

		// Frames read back exactly: a pixel, a flat frame, a gradient, and noise big enough to fill the table twice
		var random = new System.Random( 7 );
		var frames = new List<byte[]>();
		var sizes = new List<int[]>();
		frames.Add( new byte[] { (byte)5 } );
		sizes.Add( new int[] { 1, 1 } );
		var flat = new byte[61 * 37];
		for ( int i = 0; i < flat.Length; i++ ) flat[i] = 200;
		frames.Add( flat );
		sizes.Add( new int[] { 61, 37 } );
		var ramp = new byte[64 * 48];
		for ( int i = 0; i < ramp.Length; i++ ) ramp[i] = (byte)((i % 64) * 3 + i / 640);
		frames.Add( ramp );
		sizes.Add( new int[] { 64, 48 } );
		var noise = new byte[201 * 157];
		for ( int i = 0; i < noise.Length; i++ ) noise[i] = (byte)random.Next( 0, 252 );
		frames.Add( noise );
		sizes.Add( new int[] { 201, 157 } );
		for ( int f = 0; f < frames.Count; f++ )
		{
			var w = sizes[f][0];
			var h = sizes[f][1];
			var writer = new PicassoGifWriter( w, h, 8 );
			writer.AddFrame( frames[f] );
			writer.AddFrame( frames[f] );
			// Small steps, as photo mode packs a few thousand pixels a frame
			var steps = 0;
			while ( writer.Step( 997 ) && steps < 100000 ) steps++;
			var file = writer.Finish();
			var read = Decode( file );
			if ( read is null || read.Count != 2 ) failures.Add( "A " + w + "x" + h + " clip didn't read back as two frames" );
			else
				for ( int r = 0; r < read.Count; r++ )
					if ( !Same( read[r], frames[f] ) ) failures.Add( "Frame " + r + " of a " + w + "x" + h + " clip read back different" );
		}

		// Dither: black stays black, white stays white, a mid grey averages to about its value
		var pixels = new Color32[16 * 16];
		for ( int i = 0; i < pixels.Length; i++ ) pixels[i] = new Color32( (byte)0, (byte)0, (byte)0, (byte)255 );
		foreach ( var index in PicassoGifWriter.Quantize( pixels, 16, 16 ) )
			if ( index != 0 ) failures.Add( "Black dithered into another colour" );
		for ( int i = 0; i < pixels.Length; i++ ) pixels[i] = new Color32( (byte)255, (byte)255, (byte)255, (byte)255 );
		foreach ( var index in PicassoGifWriter.Quantize( pixels, 16, 16 ) )
			if ( index != white ) failures.Add( "White dithered into another colour" );
		for ( int i = 0; i < pixels.Length; i++ ) pixels[i] = new Color32( (byte)128, (byte)128, (byte)128, (byte)255 );
		var sum = 0f;
		foreach ( var index in PicassoGifWriter.Quantize( pixels, 16, 16 ) ) sum += palette[index * 3];
		var mean = sum / pixels.Length;
		if ( MathF.Abs( mean - 128f ) > 16f ) failures.Add( "Mid grey dithered to " + mean + " on average" );

		// The photo set: limits, tidying
		var set = new PicassoPhotoSet();
		var bodies = new string[] { "models/citizen/citizen.vmdl" };
		for ( int i = 0; i < 9; i++ )
		{
			var thing = new PicassoPhotoThing();
			thing.Kind = PicassoPhotoThing.StandIn;
			thing.Body = i == 0 ? PicassoPhotoThing.You : i == 1 ? "models/evil.vmdl" : bodies[0];
			thing.Scale = 50f;
			thing.Place( new Vector3( 9000f, 0f, 0f ), new Angles( 0f, 540f, 0f ) );
			set.Things.Add( thing );
		}
		var lamp = new PicassoPhotoThing();
		lamp.Kind = PicassoPhotoThing.Light;
		lamp.Colour = "red";
		lamp.Brightness = 999f;
		lamp.Reach = 1f;
		lamp.Shape = "laser";
		set.Things.Add( lamp );
		var stranger = new PicassoPhotoThing();
		stranger.Kind = "rocket";
		set.Things.Add( stranger );
		set.Tidy( bodies );
		if ( set.Count( PicassoPhotoThing.StandIn ) != PicassoPhotoSet.MostStandIns ) failures.Add( "Stand-ins weren't cut to the most (" + set.Count( PicassoPhotoThing.StandIn ) + ")" );
		foreach ( var thing in set.Things )
		{
			if ( thing.Kind == PicassoPhotoThing.StandIn && thing.Body == "models/evil.vmdl" ) failures.Add( "An unknown body stayed" );
			if ( thing.At().Length > PicassoPhotoSet.MostReach + 0.1f ) failures.Add( "A thing stayed out of reach" );
			if ( thing.Kind == PicassoPhotoThing.StandIn && thing.Scale > PicassoPhotoSet.MostStandInScale ) failures.Add( "A stand-in stayed too big" );
			if ( MathF.Abs( thing.Turn().yaw ) > 180.01f ) failures.Add( "A turn wasn't wrapped" );
			if ( thing.Kind == "rocket" ) failures.Add( "An unknown kind stayed" );
			if ( thing.Kind == PicassoPhotoThing.Light && (thing.Colour != "#FFFFFF" || thing.Brightness > PicassoPhotoSet.MostBrightness || thing.Reach < PicassoPhotoSet.LeastLightReach || thing.Shape != "point") ) failures.Add( "A light wasn't put right" );
		}
		if ( set.WhyNotAdd( PicassoPhotoThing.StandIn ) == "" ) failures.Add( "A seventh stand-in was allowed" );
		if ( set.WhyNotAdd( PicassoPhotoThing.Light ) != "" ) failures.Add( "A second light was refused" );
		if ( !PicassoPhotoSet.ValidColour( "#a1B2c3" ) || PicassoPhotoSet.ValidColour( "#12345G" ) || PicassoPhotoSet.ValidColour( "123456" ) ) failures.Add( "Colours were judged wrong" );
		for ( int i = 0; i < PicassoPhotoSet.ColourCount; i++ )
			if ( !PicassoPhotoSet.ValidColour( PicassoPhotoSet.ColourAt( i ) ) || PicassoPhotoSet.ColourNameAt( i ) == "" ) failures.Add( "Light colour " + i + " is broken" );

		// Clip numbers
		if ( PicassoPhotoSet.ClipFrames( 4f ) != 50 ) failures.Add( "A 4 second clip isn't 50 frames" );
		if ( PicassoPhotoSet.ClipFrames( 100f ) != PicassoPhotoSet.ClipFrames( PicassoPhotoSet.MostClipSeconds ) ) failures.Add( "A clip wasn't held to the longest" );
		if ( MathF.Abs( PicassoPhotoSet.ClipYaw( 25, 50 ) - 180f ) > 0.01f || PicassoPhotoSet.ClipYaw( 50, 50 ) != 360f ) failures.Add( "The orbit's turn per frame is wrong" );
		var size = PicassoPhotoSet.ClipSize( 1920, 1080, 360 );
		if ( size[0] != 360 || size[1] != 202 ) failures.Add( "A 16:9 clip at 360 was " + size[0] + "x" + size[1] );
		var tall = PicassoPhotoSet.ClipSize( 587, 734, 480 );
		if ( tall[1] != 480 || tall[0] % 2 != 0 ) failures.Add( "A 4:5 clip at 480 was " + tall[0] + "x" + tall[1] );
		var small = PicassoPhotoSet.ClipSize( 100, 50, 480 );
		if ( small[0] != 100 || small[1] != 50 ) failures.Add( "A clip was made bigger than its frame" );
		var odd = PicassoPhotoSet.ClipSize( 587, 733, 2000 );
		if ( odd[0] > 587 || odd[1] > 733 || odd[0] % 2 != 0 || odd[1] % 2 != 0 ) failures.Add( "An odd frame's clip was " + odd[0] + "x" + odd[1] );
		if ( PicassoPhotoSet.ClipName( 2026, 12, 3, 9, 5, 7, 0 ) != "orbit-20261203-090507.gif" || PicassoPhotoSet.ClipName( 2026, 12, 3, 9, 5, 7, 2 ) != "orbit-20261203-090507-2.gif" ) failures.Add( "Clip names are wrong" );
		// Pieces of rows make the same indices as the whole frame
		var mixed = new Color32[9 * 7];
		for ( int i = 0; i < mixed.Length; i++ ) mixed[i] = new Color32( (byte)(i * 37 % 256), (byte)(i * 91 % 256), (byte)(i * 13 % 256), (byte)255 );
		var whole = PicassoGifWriter.Quantize( mixed, 9, 7 );
		var pieces = new byte[9 * 7];
		for ( int row = 0; row < 7; row += 3 ) PicassoGifWriter.QuantizeRows( mixed, 9, row, 3, pieces );
		if ( !Same( whole, pieces ) ) failures.Add( "Quantizing in pieces differs from the whole frame" );

		return failures;
	}

	static string Text( byte[] bytes, int at, int length )
	{
		var text = "";
		for ( int i = at; i < at + length && i < bytes.Length; i++ ) text += (char)bytes[i];
		return text;
	}

	static bool Same( byte[] a, byte[] b )
	{
		if ( a.Length != b.Length ) return false;
		for ( int i = 0; i < a.Length; i++ )
			if ( a[i] != b[i] ) return false;
		return true;
	}

	// A plain GIF decoder: each frame's indices, null when the file doesn't read
	static List<byte[]> Decode( byte[] file )
	{
		var frames = new List<byte[]>();
		if ( Text( file, 0, 6 ) != "GIF89a" ) return null;
		var width = file[6] | (file[7] << 8);
		var height = file[8] | (file[9] << 8);
		var at = 13;
		if ( (file[10] & 0x80) != 0 ) at += 3 * (1 << ((file[10] & 7) + 1));
		while ( at < file.Length )
		{
			var kind = file[at++];
			if ( kind == 0x3B ) return frames;
			if ( kind == 0x21 )
			{
				at++;
				while ( file[at] != 0 ) at += file[at] + 1;
				at++;
				continue;
			}
			if ( kind != 0x2C ) return null;
			var w = file[at + 4] | (file[at + 5] << 8);
			var h = file[at + 6] | (file[at + 7] << 8);
			if ( w != width || h != height ) return null;
			at += 9;
			var min = file[at++];
			var data = new List<byte>();
			while ( file[at] != 0 )
			{
				var length = file[at++];
				for ( int i = 0; i < length; i++ ) data.Add( file[at + i] );
				at += length;
			}
			at++;
			var frame = Lzw( data, min, w * h );
			if ( frame is null ) return null;
			frames.Add( frame );
		}
		return null;
	}

	static byte[] Lzw( List<byte> data, int min, int count )
	{
		var output = new List<byte>();
		var clear = 1 << min;
		var end = clear + 1;
		var size = min + 1;
		var table = new List<byte[]>();
		var bit = 0;
		var total = data.Count * 8;
		byte[] previous = null;
		while ( bit + size <= total )
		{
			var code = 0;
			for ( int i = 0; i < size; i++ )
			{
				if ( (data[bit >> 3] & (1 << (bit & 7))) != 0 ) code |= 1 << i;
				bit++;
			}
			if ( code == clear )
			{
				table.Clear();
				for ( int i = 0; i < clear; i++ ) table.Add( new byte[] { (byte)i } );
				table.Add( null );
				table.Add( null );
				size = min + 1;
				previous = null;
				continue;
			}
			if ( code == end ) break;
			byte[] entry;
			if ( code < table.Count && table[code] is not null ) entry = table[code];
			else if ( code == table.Count && previous is not null )
			{
				entry = new byte[previous.Length + 1];
				for ( int i = 0; i < previous.Length; i++ ) entry[i] = previous[i];
				entry[previous.Length] = previous[0];
			}
			else return null;
			foreach ( var b in entry ) output.Add( b );
			if ( previous is not null && table.Count < 4096 )
			{
				var added = new byte[previous.Length + 1];
				for ( int i = 0; i < previous.Length; i++ ) added[i] = previous[i];
				added[previous.Length] = entry[0];
				table.Add( added );
				if ( table.Count == (1 << size) && size < 12 ) size++;
			}
			previous = entry;
		}
		return output.Count == count ? output.ToArray() : null;
	}
}
