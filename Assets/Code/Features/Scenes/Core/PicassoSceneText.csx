/// <summary>
/// The scenes' one text format, engine-free and culture-free, for scene files and for what travels on the network:
/// a record is one line of <c>key=value;</c> fields, values escaped (% ; = and line breaks as %25 %3B %3D %0A %0D),
/// numbers as whole numbers (hundredths of an inch or a degree, thousandths of a size), so a comma decimal or a hostile
/// float never reaches a parser. A file is a header record and one record per item. Unknown keys are ignored (newer
/// files still read); a missing key keeps the default.
/// </summary>
public static class PicassoSceneText
{
	public const string Header = "picasso-scene";
	public const int Version = 1;
	// A World's map edit line starts with this (an item line never does)
	const string EditLine = "edit=1;";

	// ---- Escaping

	public static string Escape( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		if ( text.IndexOf( '%' ) < 0 && text.IndexOf( ';' ) < 0 && text.IndexOf( '=' ) < 0 && text.IndexOf( '\n' ) < 0 && text.IndexOf( '\r' ) < 0 ) return text;
		var b = new System.Text.StringBuilder( text.Length + 16 );
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c == '%' ) b.Append( "%25" );
			else if ( c == ';' ) b.Append( "%3B" );
			else if ( c == '=' ) b.Append( "%3D" );
			else if ( c == '\n' ) b.Append( "%0A" );
			else if ( c == '\r' ) b.Append( "%0D" );
			else b.Append( c );
		}
		return b.ToString();
	}

	public static string Unescape( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.IndexOf( '%' ) < 0 ) return text ?? "";
		var b = new System.Text.StringBuilder( text.Length );
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c == '%' && i + 2 < text.Length )
			{
				var code = text.Substring( i + 1, 2 ).ToUpperInvariant();
				var made = code == "25" ? "%" : code == "3B" ? ";" : code == "3D" ? "=" : code == "0A" ? "\n" : code == "0D" ? "\r" : "";
				if ( made != "" )
				{
					b.Append( made );
					i += 2;
					continue;
				}
			}
			b.Append( c );
		}
		return b.ToString();
	}

	/// <summary>A record's fields (keys as written, values unescaped); at most 64, the last of a repeated key wins.</summary>
	public static Dictionary<string, string> Fields( string line )
	{
		var fields = new Dictionary<string, string>();
		if ( string.IsNullOrEmpty( line ) ) return fields;
		var parts = line.Split( ';' );
		for ( int i = 0; i < parts.Length && fields.Count < 64; i++ )
		{
			var part = parts[i];
			var at = part.IndexOf( '=' );
			if ( at <= 0 || at > 24 ) continue;
			fields[part.Substring( 0, at )] = Unescape( part.Substring( at + 1 ) );
		}
		return fields;
	}

	public static string Get( Dictionary<string, string> fields, string key ) => fields.ContainsKey( key ) ? fields[key] : "";

	// ---- Numbers

	/// <summary>A whole number from text ("-1234"), or <paramref name="fallback"/> for anything else (no culture, no throw).</summary>
	public static long Whole( string text, long fallback )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > 20 ) return fallback;
		long value = 0;
		var start = text[0] == '-' ? 1 : 0;
		if ( start == text.Length ) return fallback;
		for ( int i = start; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c < '0' || c > '9' ) return fallback;
			if ( value > (long.MaxValue - 9) / 10 ) return fallback;
			value = value * 10 + (c - '0');
		}
		return start == 1 ? -value : value;
	}

	/// <summary><paramref name="value"/> × <paramref name="scale"/>, rounded, as text (0 for a value that isn't finite).</summary>
	public static string Number( float value, float scale )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) ) return "0";
		var scaled = Math.Clamp( (double)value * scale, -100000000000.0, 100000000000.0 );
		return ((long)Math.Round( scaled )).ToString();
	}

	/// <summary>A number written by <see cref="Number"/> back, or <paramref name="fallback"/>.</summary>
	public static float Read( string text, float scale, float fallback )
	{
		var whole = Whole( text, long.MinValue );
		return whole == long.MinValue ? fallback : (float)(whole / (double)scale);
	}

	/// <summary>Up to <paramref name="most"/> numbers of a comma list, each by <see cref="Read"/> (missing ones are <paramref name="fallback"/>).</summary>
	public static float[] Numbers( string text, float scale, int most, float fallback )
	{
		var values = new float[most];
		for ( int i = 0; i < most; i++ ) values[i] = fallback;
		if ( string.IsNullOrEmpty( text ) ) return values;
		var parts = text.Split( ',' );
		for ( int i = 0; i < parts.Length && i < most; i++ ) values[i] = Read( parts[i], scale, fallback );
		return values;
	}

	// ---- Items

	/// <summary>One item as a record; the heavy texts (look, animation, dabs, effects, skin, cosmetics) only with <paramref name="heavy"/>.</summary>
	public static string WriteItem( PicassoSceneItem item, bool heavy )
	{
		var b = new System.Text.StringBuilder( 160 );
		Add( b, "k", item.Kind );
		Add( b, "src", item.Source );
		Add( b, "n", item.Name );
		Add( b, "p", Number( item.X, 100f ) + "," + Number( item.Y, 100f ) + "," + Number( item.Z, 100f ) );
		if ( item.Pitch != 0f || item.Yaw != 0f || item.Roll != 0f )
			Add( b, "r", Number( item.Pitch, 100f ) + "," + Number( item.Yaw, 100f ) + "," + Number( item.Roll, 100f ) );
		if ( item.Scale != 1f ) Add( b, "s", Number( item.Scale, 1000f ) );
		Add( b, "f", (item.Frozen ? "F" : "") + (item.Pinned ? "P" : "") + (item.Gravity ? "G" : "") + (item.Solid ? "C" : "") + (item.Paused ? "Z" : "") + "." );
		Add( b, "tint", item.Tint );
		Add( b, "mat", item.Material );
		Add( b, "fin", item.Finish );
		Add( b, "ofx", item.OwnFx );
		Add( b, "wpn", item.Weapon );
		Add( b, "an", item.AnimationName );
		if ( item.Kind == PicassoSceneRules.Light )
		{
			Add( b, "lc", item.LightColour );
			Add( b, "lb", Number( item.Brightness, 100f ) );
			Add( b, "lr", Number( item.Radius, 10f ) );
		}
		if ( item.Kind == PicassoSceneRules.Paint || item.Kind == PicassoSceneRules.Sticker )
		{
			Add( b, "col", item.Colour );
			Add( b, "sz", Number( item.Size, 100f ) );
			Add( b, "dec", item.Decal );
		}
		if ( heavy )
		{
			Add( b, "look", item.Look );
			Add( b, "anim", item.Animation );
			Add( b, "dabs", item.Dabs );
			Add( b, "fx", item.Effects );
			Add( b, "skin", item.Skin );
			Add( b, "pc", item.PaintCode );
			Add( b, "cos", item.Cosmetics );
		}
		return b.ToString();
	}

	/// <summary>An item from a record (unchecked: pass it through <see cref="PicassoSceneRules.Clean"/>).</summary>
	public static PicassoSceneItem ReadItem( string line )
	{
		var f = Fields( line );
		var item = new PicassoSceneItem();
		item.Kind = Get( f, "k" );
		item.Source = Get( f, "src" );
		item.Name = Get( f, "n" );
		var p = Numbers( Get( f, "p" ), 100f, 3, 0f );
		item.X = p[0];
		item.Y = p[1];
		item.Z = p[2];
		var r = Numbers( Get( f, "r" ), 100f, 3, 0f );
		item.Pitch = r[0];
		item.Yaw = r[1];
		item.Roll = r[2];
		item.Scale = Read( Get( f, "s" ), 1000f, 1f );
		var flags = Get( f, "f" );
		if ( flags != "" )
		{
			item.Frozen = flags.Contains( "F" );
			item.Pinned = flags.Contains( "P" );
			item.Gravity = flags.Contains( "G" );
			item.Solid = flags.Contains( "C" );
			item.Paused = flags.Contains( "Z" );
		}
		item.Tint = Get( f, "tint" );
		item.Material = Get( f, "mat" );
		item.Finish = Get( f, "fin" );
		item.OwnFx = Get( f, "ofx" );
		item.Weapon = Get( f, "wpn" );
		item.Skin = Get( f, "skin" );
		item.AnimationName = Get( f, "an" );
		if ( f.ContainsKey( "lc" ) ) item.LightColour = Get( f, "lc" );
		item.Brightness = Read( Get( f, "lb" ), 100f, 1f );
		item.Radius = Read( Get( f, "lr" ), 10f, 400f );
		if ( f.ContainsKey( "col" ) ) item.Colour = Get( f, "col" );
		item.Size = Read( Get( f, "sz" ), 100f, 8f );
		item.Decal = Get( f, "dec" );
		item.Look = Get( f, "look" );
		item.Animation = Get( f, "anim" );
		item.Dabs = Get( f, "dabs" );
		item.Effects = Get( f, "fx" );
		item.Cosmetics = Get( f, "cos" );
		item.PaintCode = Get( f, "pc" );
		return item;
	}

	static void Add( System.Text.StringBuilder b, string key, string value )
	{
		if ( string.IsNullOrEmpty( value ) ) return;
		b.Append( key ).Append( '=' ).Append( Escape( value ) ).Append( ';' );
	}

	// ---- Files

	public static string WriteFile( PicassoSceneFile file )
	{
		var b = new System.Text.StringBuilder( 256 + file.Items.Count * 160 );
		b.Append( Header ).Append( '=' ).Append( Version ).Append( ';' );
		Add( b, "n", file.Name );
		Add( b, "map", file.Map );
		Add( b, "o", Number( file.X, 100f ) + "," + Number( file.Y, 100f ) + "," + Number( file.Z, 100f ) + "," + Number( file.Yaw, 100f ) );
		Add( b, "c", file.Created.ToString() );
		Add( b, "u", file.Updated.ToString() );
		if ( file.IsWorld ) Add( b, "w", "1" );
		for ( int i = 0; i < file.Edits.All.Count; i++ )
		{
			b.Append( '\n' );
			b.Append( EditLine ).Append( file.Edits.All[i].Write() );
		}
		for ( int i = 0; i < file.Items.Count; i++ )
		{
			b.Append( '\n' );
			b.Append( WriteItem( file.Items[i], true ) );
		}
		return b.ToString();
	}

	/// <summary>
	/// A file from its text, every item through <see cref="PicassoSceneRules.Clean"/> (items that fail are dropped and
	/// counted); null when it isn't a scene file or is over <see cref="PicassoSceneRules.MostFileCharacters"/>.
	/// </summary>
	public static PicassoSceneRead ReadFile( string text )
	{
		var read = new PicassoSceneRead();
		if ( string.IsNullOrEmpty( text ) || text.Length > PicassoSceneRules.MostFileCharacters )
		{
			read.Problem = "This file is empty or too large to be a scene.";
			return read;
		}
		var lines = text.Split( '\n' );
		var head = Fields( lines[0].Trim() );
		if ( !head.ContainsKey( Header ) )
		{
			read.Problem = "This file isn't a Picasso scene.";
			return read;
		}
		var file = new PicassoSceneFile();
		file.Version = (int)Math.Clamp( Whole( Get( head, Header ), 1 ), 1, 1000 );
		file.Name = PicassoSceneRules.CleanName( Get( head, "n" ) );
		file.Map = PicassoSceneRules.CleanName( Get( head, "map" ) );
		var o = Numbers( Get( head, "o" ), 100f, 4, 0f );
		file.X = PicassoSceneRules.Place( o[0] );
		file.Y = PicassoSceneRules.Place( o[1] );
		file.Z = PicassoSceneRules.Place( o[2] );
		file.Yaw = PicassoSceneRules.Angle( o[3] );
		file.Created = Math.Max( 0, Whole( Get( head, "c" ), 0 ) );
		file.Updated = Math.Max( 0, Whole( Get( head, "u" ), 0 ) );
		file.IsWorld = Get( head, "w" ) == "1";
		for ( int i = 1; i < lines.Length; i++ )
		{
			var line = lines[i].Trim();
			if ( line == "" ) continue;
			if ( line.StartsWith( EditLine ) )
			{
				var edit = file.IsWorld ? PicassoSceneMapEdit.Read( line.Substring( EditLine.Length ) ) : null;
				if ( edit is null || edit.IsEmpty || !file.Edits.Set( edit ) ) read.Dropped++;
				continue;
			}
			if ( file.Items.Count >= PicassoSceneRules.MostItems )
			{
				read.Dropped++;
				continue;
			}
			var item = ReadItem( line );
			if ( PicassoSceneRules.Clean( item ) != "" )
			{
				read.Dropped++;
				continue;
			}
			file.Items.Add( item );
		}
		read.File = file;
		return read;
	}
}
