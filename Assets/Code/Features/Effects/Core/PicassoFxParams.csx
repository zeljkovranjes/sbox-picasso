/// <summary>
/// An effect's wearer knobs (<c>Param( ... )</c>) and the wearer's overrides. The overrides are a short text that
/// travels with the effect (saved with it, in outfits, loadouts, shares and the network's effects section):
/// <c>name=value</c> pairs joined by <c>;</c>, only the knobs the wearer changed. Values: a number as written
/// (<c>2.5</c>), a colour <c>#rrggbb</c> or <c>#rrggbbaa</c>, a toggle <c>1</c> or <c>0</c>, a choice its word.
/// <see cref="Clean"/> holds any text to the caps (it is what the host and receivers apply), and every value is held
/// to its declared range when the script declares it (<see cref="PicassoFxParam.Take"/>), so an override can never
/// reach outside what the effect allows.
/// </summary>
public sealed class PicassoFxParams
{
	public const int MostParams = PicassoFxCaps.ParamsPerEffect;
	public const int MostName = PicassoFxCaps.ParamNameMostLength;
	public const int MostValue = PicassoFxCaps.ParamValueMostLength;
	public const int MostText = PicassoFxCaps.ParamsMostText;

	List<string> _names = new List<string>();
	List<string> _values = new List<string>();
	string _overrides = "";

	/// <summary>The knobs the script declared, in order.</summary>
	public List<PicassoFxParam> Declared { get; private set; } = new List<PicassoFxParam>();

	/// <summary>The wearer's overrides (cleaned on the way in); declared knobs take them as they are declared.</summary>
	public string Overrides
	{
		get => _overrides;
		set
		{
			_overrides = Clean( value );
			Split( _overrides, _names, _values );
			foreach ( var p in Declared ) p.Take( ValueOf( p.Name ) );
		}
	}

	/// <summary>The override for <paramref name="name"/>, "" for none.</summary>
	public string ValueOf( string name )
	{
		var at = _names.IndexOf( name );
		return at >= 0 ? _values[at] : "";
	}

	/// <summary>
	/// Declares <paramref name="wanted"/> (or finds it, declared the same way before) and gives the knob the script
	/// reads; null when the effect has <see cref="MostParams"/> already or the name is declared another way.
	/// </summary>
	public PicassoFxParam Declare( PicassoFxParam wanted )
	{
		foreach ( var p in Declared )
		{
			if ( p.Name != wanted.Name ) continue;
			return p.SameAs( wanted ) ? p : null;
		}
		if ( Declared.Count >= MostParams ) return null;
		wanted.Take( ValueOf( wanted.Name ) );
		Declared.Add( wanted );
		return wanted;
	}

	/// <summary>Forgets what was declared (the effect builds again); the overrides stay.</summary>
	public void ClearDeclared() => Declared.Clear();

	// ---- The overrides' text

	/// <summary>Whether <paramref name="name"/> can name a knob: 1 to <see cref="MostName"/> letters, digits and spaces, not starting with a space.</summary>
	public static bool NameFits( string name )
	{
		if ( string.IsNullOrEmpty( name ) || name.Length > MostName || name[0] == ' ' ) return false;
		foreach ( var c in name ) if ( !(char.IsLetterOrDigit( c ) || c == ' ') ) return false;
		return true;
	}

	/// <summary>Whether <paramref name="value"/> can be a value: 1 to <see cref="MostValue"/> characters, no <c>;</c>, <c>=</c> or line breaks.</summary>
	public static bool ValueFits( string value )
	{
		if ( string.IsNullOrEmpty( value ) || value.Length > MostValue ) return false;
		foreach ( var c in value ) if ( c == ';' || c == '=' || c == '\n' || c == '\r' ) return false;
		return true;
	}

	/// <summary>
	/// <paramref name="text"/> held to the caps: pairs that don't read are dropped, a name's second pair too, past
	/// <see cref="MostParams"/> pairs or <see cref="MostText"/> characters nothing more is kept. "" for null.
	/// </summary>
	public static string Clean( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		var names = new List<string>();
		var values = new List<string>();
		Split( text.Length > MostText * 2 ? text.Substring( 0, MostText * 2 ) : text, names, values );
		return Join( names, values );
	}

	/// <summary><paramref name="text"/> with <paramref name="name"/> set to <paramref name="value"/> ("" takes it out), cleaned.</summary>
	public static string With( string text, string name, string value )
	{
		var names = new List<string>();
		var values = new List<string>();
		Split( Clean( text ), names, values );
		var at = names.IndexOf( name );
		if ( at >= 0 )
		{
			names.RemoveAt( at );
			values.RemoveAt( at );
		}
		if ( value != "" && NameFits( name ) && ValueFits( value ) )
		{
			names.Add( name );
			values.Add( value );
		}
		return Join( names, values );
	}

	static void Split( string text, List<string> names, List<string> values )
	{
		names.Clear();
		values.Clear();
		if ( string.IsNullOrEmpty( text ) ) return;
		foreach ( var pair in text.Split( ';' ) )
		{
			if ( names.Count >= MostParams ) break;
			var at = pair.IndexOf( '=' );
			if ( at <= 0 ) continue;
			var name = pair.Substring( 0, at );
			var value = pair.Substring( at + 1 );
			if ( !NameFits( name ) || !ValueFits( value ) || names.Contains( name ) ) continue;
			names.Add( name );
			values.Add( value );
		}
	}

	static string Join( List<string> names, List<string> values )
	{
		var built = "";
		for ( int i = 0; i < names.Count; i++ )
		{
			var pair = names[i] + "=" + values[i];
			var next = built == "" ? pair : built + ";" + pair;
			if ( next.Length > MostText ) break;
			built = next;
		}
		return built;
	}

	// ---- Values

	/// <summary>A number written as <see cref="WriteNumber"/> writes it (a sign, digits, a point, digits); NaN when it isn't one.</summary>
	public static float ReadNumber( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > MostValue ) return float.NaN;
		var i = 0;
		var negative = text[0] == '-';
		if ( negative ) i = 1;
		double whole = 0;
		double part = 0;
		double scale = 1;
		var digits = 0;
		var point = false;
		for ( ; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c == '.' && !point )
			{
				point = true;
				continue;
			}
			if ( c < '0' || c > '9' ) return float.NaN;
			digits++;
			if ( point )
			{
				scale *= 10;
				part = part * 10 + (c - '0');
			}
			else whole = whole * 10 + (c - '0');
		}
		if ( digits == 0 ) return float.NaN;
		var n = (float)(whole + part / scale);
		return negative ? -n : n;
	}

	/// <summary><paramref name="n"/> to three decimals at most, without trailing zeros (<c>2.5</c>, <c>-0.125</c>, <c>4</c>).</summary>
	public static string WriteNumber( float n )
	{
		if ( !float.IsFinite( n ) ) return "0";
		var thousandths = (long)MathF.Round( MathF.Abs( n ) * 1000f );
		var whole = thousandths / 1000;
		var part = (int)(thousandths % 1000);
		var text = whole.ToString();
		if ( part > 0 )
		{
			var fraction = part.ToString().PadLeft( 3, '0' ).TrimEnd( '0' );
			text = text + "." + fraction;
		}
		return n < 0f && thousandths > 0 ? "-" + text : text;
	}

	/// <summary>Reads <c>#rrggbb</c> or <c>#rrggbbaa</c> into <paramref name="into"/>'s X Y Z W; false when it isn't one.</summary>
	public static bool ReadColour( string text, PicassoFxParam into )
	{
		if ( text is null || (text.Length != 7 && text.Length != 9) || text[0] != '#' ) return false;
		var r = Byte( text, 1 );
		var g = Byte( text, 3 );
		var b = Byte( text, 5 );
		var a = text.Length == 9 ? Byte( text, 7 ) : 255;
		if ( r < 0 || g < 0 || b < 0 || a < 0 ) return false;
		into.X = r / 255f;
		into.Y = g / 255f;
		into.Z = b / 255f;
		into.W = a / 255f;
		return true;
	}

	/// <summary>A colour (channels 0 to 1, held there) as <c>#rrggbb</c>, with <c>aa</c> when it isn't opaque.</summary>
	public static string WriteColour( float r, float g, float b, float a )
	{
		var text = "#" + Hex( r ) + Hex( g ) + Hex( b );
		return Channel( a ) == 255 ? text : text + Hex( a );
	}

	static int Channel( float v ) => (int)MathF.Round( Math.Clamp( float.IsFinite( v ) ? v : 0f, 0f, 1f ) * 255f );

	static string Hex( float v )
	{
		var n = Channel( v );
		return Digit( n / 16 ).ToString() + Digit( n % 16 ).ToString();
	}

	static char Digit( int d ) => d < 10 ? (char)('0' + d) : (char)('a' + d - 10);

	static int Byte( string text, int at )
	{
		var high = Nibble( text[at] );
		var low = Nibble( text[at + 1] );
		return high < 0 || low < 0 ? -1 : high * 16 + low;
	}

	static int Nibble( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}
}
