/// <summary>
/// Picasso's animation code: plain text a player writes or pastes, read into a <see cref="PicassoAnimationClip"/>
/// (every mistake with its line, said plainly) and written back from one. The shape:
/// <code>
/// Animation "Wave"
/// length 2         // seconds (at most 30); else up to the last key
/// loop yes         // or no: once, then back to what you were doing
/// speed 1          // 0.1 to 4
/// smooth yes       // keys ease into each other; no: even blends (mocap)
/// travel no        // yes: the pelvis's move carries the body; no: it plays on the spot
///
/// arm_upper_R      // a bone (citizen names), then its keys:
///     0    0 0 0    // time, then pitch yaw roll in degrees: its turn from where it rests on its parent
///     0.5  0 0 70
/// hand_R 1 0 20 0  // a key on one line: bone, time, pitch, yaw, roll
/// move             // the pelvis's travel: time, then forward, left, up in inches
///     0    0 0 0
/// face blink       // a face shape (PicassoAnimationFaces), then its keys: time, then how far, 0 to 1
///     0    0
///     0.1  1
/// </code>
/// Comments start with //. Caps (<see cref="PicassoAnimationLimits"/>): the length, keys at least 1/30 s apart on a
/// bone, the size, finite turns and moves within reach. Engine-free.
/// </summary>
public static class PicassoAnimationCode
{
	/// <summary>The word the code starts with (the workshop checks it too).</summary>
	public const string Head = "Animation";

	// Most mistakes listed for one text
	const int MostErrors = 20;

	/// <summary>Reads <paramref name="text"/>; the clip's <see cref="PicassoAnimationClip.Errors"/> says what is wrong, if anything.</summary>
	public static PicassoAnimationClip Read( string text )
	{
		var clip = new PicassoAnimationClip();
		if ( string.IsNullOrWhiteSpace( text ) )
		{
			Fail( clip, 1, "There is nothing here yet: start with Animation \"Name\", or paste a BVH or glTF" );
			return clip;
		}
		if ( text.Length > PicassoAnimationLimits.MostCode )
		{
			Fail( clip, 1, "It is " + Thousands( text.Length ) + " characters; the most is " + Thousands( PicassoAnimationLimits.MostCode ) + ". Take out keys (every other key of a busy bone halves it) or make it shorter" );
			return clip;
		}

		var lines = text.Split( '\n' );
		var words = new List<string>();
		var header = false;
		var length = -1f;
		var lengthLine = 0;
		PicassoAnimationTrack track = null;
		var latest = 0f;
		var latestLine = 0;
		// Numbers by the engine's parse while it reads a point as a decimal point (see PicassoAnimationNumbers.Quick)
		var quick = PicassoAnimationNumbers.QuickWorks();
		for ( int n = 0; n < lines.Length && clip.Errors.Count < MostErrors; n++ )
		{
			var line = n + 1;
			var raw = lines[n];
			var comment = raw.IndexOf( "//" );
			// A comment, unless the // sits inside the name's quotes
			if ( comment >= 0 && !(raw.IndexOf( '"' ) >= 0 && raw.IndexOf( '"' ) < comment && raw.IndexOf( '"', raw.IndexOf( '"' ) + 1 ) > comment) ) raw = raw.Substring( 0, comment );
			var body = raw.Trim();
			if ( body == "" ) continue;

			if ( !header )
			{
				if ( !body.StartsWith( Head, System.StringComparison.OrdinalIgnoreCase ) )
				{
					Fail( clip, line, "Start with Animation \"Name\" on the first line" );
					return clip;
				}
				header = true;
				clip.Name = NameIn( body.Substring( Head.Length ) );
				if ( clip.Name.Length > PicassoAnimationLimits.MostName ) Fail( clip, line, "The name is longer than " + PicassoAnimationLimits.MostName + " characters" );
				continue;
			}

			Split( body, words );
			var word = words[0];
			var lead = word[0];
			if ( (lead >= '0' && lead <= '9') || lead == '-' || lead == '+' || lead == '.' )
			{
				if ( track is null )
				{
					Fail( clip, line, "A key needs its bone first: put the bone's name (like arm_upper_R) on a line above it" );
					continue;
				}
				Key( clip, track, words, 0, line, quick );
				if ( track.Count > 0 && track.Times[track.Count - 1] > latest )
				{
					latest = track.Times[track.Count - 1];
					latestLine = line;
				}
				continue;
			}

			var lower = word.ToLowerInvariant();
			if ( lower == "length" )
			{
				length = Setting( clip, words, line, 0f, PicassoAnimationLimits.MostSeconds, "The length is in seconds, from 0 to " + PicassoAnimationLimits.MostSeconds );
				lengthLine = line;
				continue;
			}
			if ( lower == "speed" )
			{
				var speed = Setting( clip, words, line, PicassoAnimationLimits.LeastSpeed, PicassoAnimationLimits.MostSpeed, "The speed is from 0.1 (ten times slower) to 4 (four times faster)" );
				if ( speed >= 0f ) clip.Speed = speed;
				continue;
			}
			if ( lower == "loop" || lower == "smooth" || lower == "travel" )
			{
				var on = YesNo( words.Count > 1 ? words[1] : "yes" );
				if ( on < 0 || words.Count > 2 )
				{
					Fail( clip, line, lower + " is yes or no" );
					continue;
				}
				if ( lower == "loop" ) clip.Loop = on == 1;
				else if ( lower == "smooth" ) clip.Smooth = on == 1;
				else clip.Travel = on == 1;
				continue;
			}
			var keyFrom = 1;
			if ( lower == "move" )
			{
				if ( clip.Move is null )
				{
					clip.Move = new PicassoAnimationTrack();
					clip.Move.Line = line;
				}
				track = clip.Move;
			}
			else if ( lower == "face" )
			{
				var face = words.Count > 1 ? PicassoAnimationFaces.IndexOf( words[1] ) : -1;
				if ( face < 0 )
				{
					Fail( clip, line, (words.Count > 1 ? "\"" + Cut( words[1] ) + "\" isn't a face shape." : "face needs a shape after it.") + " Shapes: " + PicassoAnimationFaces.List() );
					track = null;
					continue;
				}
				if ( clip.Faces[face] is null )
				{
					var made = new PicassoAnimationTrack();
					made.Face = face;
					made.Line = line;
					clip.Faces[face] = made;
				}
				track = clip.Faces[face];
				keyFrom = 2;
			}
			else
			{
				var bone = PicassoAnimationBones.IndexOf( word );
				if ( bone < 0 )
				{
					Fail( clip, line, "\"" + Cut( word ) + "\" isn't a bone or a setting." + Suggest( lower ) );
					continue;
				}
				if ( clip.Bones[bone] is null )
				{
					var made = new PicassoAnimationTrack();
					made.Bone = bone;
					made.Line = line;
					clip.Bones[bone] = made;
				}
				track = clip.Bones[bone];
			}
			// A key on the same line as its bone
			if ( words.Count > keyFrom )
			{
				Key( clip, track, words, keyFrom, line, quick );
				if ( track.Count > 0 && track.Times[track.Count - 1] > latest )
				{
					latest = track.Times[track.Count - 1];
					latestLine = line;
				}
			}
		}

		if ( !header )
		{
			Fail( clip, 1, "Start with Animation \"Name\" on the first line" );
			return clip;
		}
		if ( clip.KeyCount == 0 )
		{
			Fail( clip, lines.Length, "There are no keys yet: put a bone's name (like arm_upper_R) on a line, then its keys under it (F1 shows how)" );
			return clip;
		}
		if ( length >= 0f )
		{
			if ( latest > length + 0.0001f ) Fail( clip, latestLine, "This key at " + PicassoAnimationNumbers.Write( latest, 2 ) + " s is after the length (" + PicassoAnimationNumbers.Write( length, 2 ) + " s on line " + lengthLine + ")" );
			clip.Seconds = length;
		}
		else clip.Seconds = latest;
		return clip;
	}

	/// <summary>Why <paramref name="text"/> can't play, as one line ("Line 4: …"), or "".</summary>
	public static string Why( PicassoAnimationClip clip )
	{
		var error = clip.FirstError();
		if ( error is null ) return "";
		var more = clip.Errors.Count - 1;
		return "Line " + error.Line + ": " + error.Message + (more > 0 ? " (and " + more + " more)" : "");
	}

	/// <summary>
	/// <paramref name="clip"/> as code: the header (and <paramref name="comment"/> lines under it, "" for none), then
	/// each moving bone's keys and the move's. Turns are written with <paramref name="decimals"/> decimals (0 or 1),
	/// times with two, moves with one.
	/// </summary>
	public static string Write( PicassoAnimationClip clip, string comment, int decimals )
	{
		var text = new System.Text.StringBuilder();
		text.Append( Head ).Append( " \"" ).Append( Tidy( clip.Name ) ).Append( "\"\n" );
		if ( !string.IsNullOrEmpty( comment ) )
			foreach ( var line in comment.Split( '\n' ) ) text.Append( "// " ).Append( line ).Append( '\n' );
		text.Append( "length " ).Append( PicassoAnimationNumbers.Write( clip.Seconds, 2 ) ).Append( '\n' );
		text.Append( "loop " ).Append( clip.Loop ? "yes" : "no" ).Append( '\n' );
		text.Append( "speed " ).Append( PicassoAnimationNumbers.Write( clip.Speed, 2 ) ).Append( '\n' );
		text.Append( "smooth " ).Append( clip.Smooth ? "yes" : "no" ).Append( '\n' );
		text.Append( "travel " ).Append( clip.Travel ? "yes" : "no" ).Append( '\n' );
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var track = clip.Bones[b];
			if ( track is null || track.Count == 0 ) continue;
			text.Append( '\n' ).Append( PicassoAnimationBones.NameOf( b ) ).Append( '\n' );
			for ( int k = 0; k < track.Count; k++ )
			{
				var angles = track.Turns[k].Angles();
				text.Append( '\t' ).Append( PicassoAnimationNumbers.Write( track.Times[k], 2 ) );
				text.Append( ' ' ).Append( PicassoAnimationNumbers.Write( Wrap( angles.pitch ), decimals ) );
				text.Append( ' ' ).Append( PicassoAnimationNumbers.Write( Wrap( angles.yaw ), decimals ) );
				text.Append( ' ' ).Append( PicassoAnimationNumbers.Write( Wrap( angles.roll ), decimals ) );
				text.Append( '\n' );
			}
		}
		WriteMove( clip, text );
		for ( int f = 0; f < PicassoAnimationFaces.Count; f++ )
		{
			var track = clip.Faces[f];
			if ( track is null || track.Count == 0 ) continue;
			text.Append( "\nface " ).Append( PicassoAnimationFaces.NameOf( f ) ).Append( '\n' );
			for ( int k = 0; k < track.Count; k++ )
				text.Append( '\t' ).Append( PicassoAnimationNumbers.Write( track.Times[k], 2 ) ).Append( ' ' ).Append( PicassoAnimationNumbers.Write( track.Amounts[k], 2 ) ).Append( '\n' );
		}
		return text.ToString();
	}

	static void WriteMove( PicassoAnimationClip clip, System.Text.StringBuilder text )
	{
		if ( clip.Move is not null && clip.Move.Count > 0 )
		{
			text.Append( "\nmove\n" );
			for ( int k = 0; k < clip.Move.Count; k++ )
			{
				var move = clip.Move.Moves[k];
				text.Append( '\t' ).Append( PicassoAnimationNumbers.Write( clip.Move.Times[k], 2 ) );
				text.Append( ' ' ).Append( PicassoAnimationNumbers.Write( move.x, 1 ) );
				text.Append( ' ' ).Append( PicassoAnimationNumbers.Write( move.y, 1 ) );
				text.Append( ' ' ).Append( PicassoAnimationNumbers.Write( move.z, 1 ) );
				text.Append( '\n' );
			}
		}
	}

	/// <summary>The name in an <c>Animation "Name"</c> line's rest ("Untitled" when none).</summary>
	public static string NameOf( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "Untitled";
		var start = 0;
		while ( start < text.Length && char.IsWhiteSpace( text[start] ) ) start++;
		if ( !text.Substring( start ).StartsWith( Head, System.StringComparison.OrdinalIgnoreCase ) ) return "Untitled";
		var end = text.IndexOf( '\n', start );
		var line = end < 0 ? text.Substring( start ) : text.Substring( start, end - start );
		return NameIn( line.Substring( Head.Length ) );
	}

	/// <summary><paramref name="text"/> with its first line's name replaced by <paramref name="name"/>.</summary>
	public static string Rename( string text, string name )
	{
		var head = Head + " \"" + Tidy( name ) + "\"";
		if ( string.IsNullOrEmpty( text ) ) return head + "\n";
		var start = 0;
		while ( start < text.Length && char.IsWhiteSpace( text[start] ) ) start++;
		if ( !text.Substring( start ).StartsWith( Head, System.StringComparison.OrdinalIgnoreCase ) ) return head + "\n" + text;
		var end = text.IndexOf( '\n', start );
		return end < 0 ? head : head + text.Substring( end );
	}

	// A name as written: no quotes or line breaks, at most the name's length
	static string Tidy( string name )
	{
		var tidy = (name ?? "").Replace( "\"", "" ).Replace( "\n", " " ).Replace( "\r", "" ).Trim();
		if ( tidy == "" ) tidy = "Untitled";
		return tidy.Length > PicassoAnimationLimits.MostName ? tidy.Substring( 0, PicassoAnimationLimits.MostName ) : tidy;
	}

	// The name after "Animation": in quotes, else the rest of the line
	static string NameIn( string rest )
	{
		var text = (rest ?? "").Trim();
		if ( text.StartsWith( "\"" ) )
		{
			var close = text.IndexOf( '"', 1 );
			text = close > 0 ? text.Substring( 1, close - 1 ) : text.Substring( 1 );
		}
		text = text.Trim();
		return text == "" ? "Untitled" : text;
	}

	// One key from words[from]: a time and three numbers (a face's: a time and an amount)
	static void Key( PicassoAnimationClip clip, PicassoAnimationTrack track, List<string> words, int from, int line, bool quick )
	{
		if ( track.IsFace && words.Count - from != 2 )
		{
			Fail( clip, line, "A face key is a time and an amount from 0 to 1: this line has " + (words.Count - from) + " numbers" );
			return;
		}
		if ( !track.IsFace && words.Count - from != 4 )
		{
			Fail( clip, line, "A key is a time and three numbers (" + What( track ) + "): this line has " + (words.Count - from) );
			return;
		}
		var time = Number( words[from], quick );
		var a = Number( words[from + 1], quick );
		var b = track.IsFace ? 0f : Number( words[from + 2], quick );
		var c = track.IsFace ? 0f : Number( words[from + 3], quick );
		if ( float.IsNaN( time ) || float.IsNaN( a ) || float.IsNaN( b ) || float.IsNaN( c ) )
		{
			Fail( clip, line, (track.IsFace ? "A face key is two numbers: a time, then " : "A key is four numbers: a time, then ") + What( track ) );
			return;
		}
		if ( time < 0f || time > PicassoAnimationLimits.MostSeconds )
		{
			Fail( clip, line, "Times run from 0 to " + PicassoAnimationLimits.MostSeconds + " seconds" );
			return;
		}
		if ( track.Count > 0 )
		{
			var before = track.Times[track.Count - 1];
			if ( time <= before )
			{
				Fail( clip, line, "Times go up: " + PicassoAnimationNumbers.Write( time, 3 ) + " isn't after the key before it (" + PicassoAnimationNumbers.Write( before, 3 ) + ")" );
				return;
			}
			if ( time - before < PicassoAnimationLimits.LeastGap - 0.0001f )
			{
				Fail( clip, line, "Keys of one bone are at least " + PicassoAnimationNumbers.Write( PicassoAnimationLimits.LeastGap, 2 ) + " s apart (at most " + PicassoAnimationLimits.MostKeysPerSecond + " a second)" );
				return;
			}
		}
		if ( track.IsFace )
		{
			if ( a < 0f || a > 1f )
			{
				Fail( clip, line, "A face's amount is from 0 (none) to 1 (all the way)" );
				return;
			}
			track.Times.Add( time );
			track.Amounts.Add( a );
			return;
		}
		if ( track.IsMove )
		{
			var most = PicassoAnimationLimits.MostMove;
			if ( MathF.Abs( a ) > most || MathF.Abs( b ) > most || MathF.Abs( c ) > most )
			{
				Fail( clip, line, "A move goes at most " + Thousands( (int)most ) + " inches each way" );
				return;
			}
			track.Times.Add( time );
			track.Moves.Add( new Vector3( a, b, c ) );
			return;
		}
		var turn = PicassoAnimationLimits.MostAngle;
		if ( MathF.Abs( a ) > turn || MathF.Abs( b ) > turn || MathF.Abs( c ) > turn )
		{
			Fail( clip, line, "A turn is at most " + Thousands( (int)turn ) + " degrees each way" );
			return;
		}
		track.Times.Add( time );
		track.Turns.Add( Rotation.From( a, b, c ) );
	}

	static string What( PicassoAnimationTrack track ) => track.IsFace ? "an amount from 0 to 1" : track.IsMove ? "forward, left and up in inches" : "pitch, yaw and roll in degrees";

	static float Number( string word, bool quick ) => quick ? PicassoAnimationNumbers.Quick( word ) : PicassoAnimationNumbers.Parse( word, 0, word.Length );

	// A setting's number within [least, most]; -1 (and a mistake) when it isn't one
	static float Setting( PicassoAnimationClip clip, List<string> words, int line, float least, float most, string help )
	{
		var value = words.Count == 2 ? PicassoAnimationNumbers.ParseAll( words[1] ) : float.NaN;
		if ( float.IsNaN( value ) || value < least || value > most )
		{
			Fail( clip, line, help );
			return -1f;
		}
		return value;
	}

	// 1 yes, 0 no, -1 neither
	static int YesNo( string word )
	{
		switch ( word.ToLowerInvariant() )
		{
			case "yes":
			case "true":
			case "on":
				return 1;
			case "no":
			case "false":
			case "off":
				return 0;
		}
		return -1;
	}

	// The line's words, split at spaces, tabs and commas (the engine splits: a character loop here cost most of a read)
	static void Split( string line, List<string> into )
	{
		into.Clear();
		var parts = line.Split( ' ', '\t', ',', '\r' );
		for ( int i = 0; i < parts.Length; i++ )
			if ( parts[i].Length > 0 ) into.Add( parts[i] );
	}

	// The nearest bone names for a mistyped one
	static string Suggest( string word )
	{
		var picks = "";
		var found = 0;
		var bare = word.Replace( "_", "" ).Replace( "left", "l" ).Replace( "right", "r" );
		for ( int i = 0; i < PicassoAnimationBones.Count && found < 3; i++ )
		{
			var name = PicassoAnimationBones.NameOf( i ).ToLowerInvariant();
			var key = name.Replace( "_", "" );
			if ( bare.Length < 3 || !(key.Contains( bare ) || bare.Contains( key.Substring( 0, Math.Min( 4, key.Length ) ) )) ) continue;
			picks += (found == 0 ? "" : ", ") + PicassoAnimationBones.NameOf( i );
			found++;
		}
		return found > 0 ? " Did you mean " + picks + "?" : " Bones are named like pelvis, spine_0, head, arm_upper_R, hand_L, leg_lower_R (F1 lists them all).";
	}

	static string Cut( string word ) => word.Length > 24 ? word.Substring( 0, 24 ) : word;

	static float Wrap( float degrees )
	{
		var d = degrees % 360f;
		if ( d > 180f ) d -= 360f;
		if ( d <= -180f ) d += 360f;
		return d;
	}

	/// <summary>A count with a comma every three digits: "48,000".</summary>
	public static string Thousands( int value )
	{
		var text = Math.Abs( value ).ToString();
		var grouped = "";
		for ( int i = 0; i < text.Length; i++ )
		{
			if ( i > 0 && (text.Length - i) % 3 == 0 ) grouped += ",";
			grouped += text[i];
		}
		return value < 0 ? "-" + grouped : grouped;
	}

	static void Fail( PicassoAnimationClip clip, int line, string message )
	{
		var error = new PicassoFxError();
		error.Line = line;
		error.Column = 1;
		error.Message = message;
		clip.Errors.Add( error );
	}
}
