/// <summary>
/// The code being written by <see cref="PicassoFxCompiler"/>: instructions and constants, the functions, and the names in
/// scope (locals of the function being compiled, the script's globals, and global names used before they are declared,
/// filled in at the end). Turns into a <see cref="PicassoFxProgram"/>.
/// </summary>
public sealed class PicassoFxCode
{
	public const int MaxFunctions = 64;
	public const int MaxGlobals = 128;
	public const int MaxLocals = 64;
	public const int MaxInstructions = 20000;

	List<int> _ops = new List<int>();
	List<int> _a = new List<int>();
	List<int> _b = new List<int>();
	List<int> _lines = new List<int>();
	List<double> _numbers = new List<double>();
	List<string> _texts = new List<string>();
	List<double> _quads = new List<double>();
	Dictionary<string, int> _textIndex = new Dictionary<string, int>();

	List<string> _functionNames = new List<string>();
	List<int> _starts = new List<int>();
	List<int> _arguments = new List<int>();
	List<int> _frames = new List<int>();

	List<string> _globals = new List<string>();
	List<string> _locals = new List<string>();
	int _mostLocals;

	List<int> _pendingAt = new List<int>();
	List<PicassoFxToken> _pendingName = new List<PicassoFxToken>();

	/// <summary>The function being compiled (0: the script's top).</summary>
	public int Function { get; private set; }

	/// <summary>Where the next instruction goes.</summary>
	public int Here => _ops.Count;

	public PicassoFxCode()
	{
		_functionNames.Add( "(top)" );
		_starts.Add( 0 );
		_arguments.Add( 0 );
		_frames.Add( 0 );
	}

	/// <summary>Adds an instruction from <paramref name="line"/>; returns where it is, or -1 past the most.</summary>
	public int Emit( int op, int a, int b, int line )
	{
		if ( _ops.Count >= MaxInstructions ) return -1;
		_ops.Add( op );
		_a.Add( a );
		_b.Add( b );
		_lines.Add( line );
		return _ops.Count - 1;
	}

	public bool IsFull => _ops.Count >= MaxInstructions;

	/// <summary>Sets the first operand of the instruction at <paramref name="at"/> (a jump's target).</summary>
	public void PatchA( int at, int a )
	{
		if ( at >= 0 ) _a[at] = a;
	}

	public void PatchB( int at, int b )
	{
		if ( at >= 0 ) _b[at] = b;
	}

	public int Number( double value )
	{
		for ( int i = 0; i < _numbers.Count; i++ )
		{
			if ( _numbers[i] == value ) return i;
		}

		_numbers.Add( value );
		return _numbers.Count - 1;
	}

	public int Text( string value )
	{
		if ( _textIndex.ContainsKey( value ) ) return _textIndex[value];
		_texts.Add( value );
		_textIndex[value] = _texts.Count - 1;
		return _texts.Count - 1;
	}

	public int Quad( double x, double y, double z, double w )
	{
		_quads.Add( x );
		_quads.Add( y );
		_quads.Add( z );
		_quads.Add( w );
		return _quads.Count / 4 - 1;
	}

	// ---- Functions

	/// <summary>Starts compiling a new function named <paramref name="name"/>; its arguments are its first locals. Returns its id, or -1 past the most.</summary>
	public int BeginFunction( string name, List<string> arguments )
	{
		if ( _functionNames.Count >= MaxFunctions ) return -1;
		_functionNames.Add( name );
		_starts.Add( Here );
		_arguments.Add( arguments.Count );
		_frames.Add( 0 );
		Function = _functionNames.Count - 1;
		_locals = new List<string>( arguments );
		_mostLocals = _locals.Count;
		return Function;
	}

	/// <summary>Ends the function begun last and goes back to the top, with <paramref name="topLocals"/> in scope there again.</summary>
	public void EndFunction( List<string> topLocals, int topMost )
	{
		_frames[Function] = _mostLocals;
		Function = 0;
		_locals = topLocals;
		_mostLocals = topMost;
	}

	/// <summary>The top's locals and how many it has had at most, to give back to <see cref="EndFunction"/>.</summary>
	public List<string> Locals => _locals;
	public int MostLocals => _mostLocals;

	// ---- Locals

	/// <summary>A new local in the function being compiled; returns its slot, or -1 past the most.</summary>
	public int DeclareLocal( string name )
	{
		if ( _locals.Count >= MaxLocals ) return -1;
		_locals.Add( name );
		if ( _locals.Count > _mostLocals ) _mostLocals = _locals.Count;
		return _locals.Count - 1;
	}

	/// <summary>The slot of local <paramref name="name"/> in the function being compiled (the innermost), or -1.</summary>
	public int FindLocal( string name )
	{
		for ( int i = _locals.Count - 1; i >= 0; i-- )
		{
			if ( _locals[i] == name ) return i;
		}

		return -1;
	}

	/// <summary>How many locals are in scope: a block gives this to <see cref="EndBlock"/> to drop its own.</summary>
	public int BlockMark => _locals.Count;

	public void EndBlock( int mark )
	{
		while ( _locals.Count > mark ) _locals.RemoveAt( _locals.Count - 1 );
	}

	// ---- Globals

	/// <summary>Global <paramref name="name"/>'s slot, declaring it if it's new; -1 past the most.</summary>
	public int DeclareGlobal( string name )
	{
		var slot = FindGlobal( name );
		if ( slot >= 0 ) return slot;
		if ( _globals.Count >= MaxGlobals ) return -1;
		_globals.Add( name );
		return _globals.Count - 1;
	}

	public int FindGlobal( string name ) => _globals.IndexOf( name );

	/// <summary>Uses global <paramref name="name"/> at the instruction at <paramref name="at"/> before it is declared: filled in by <see cref="ResolvePending"/>.</summary>
	public void Pending( int at, PicassoFxToken name )
	{
		_pendingAt.Add( at );
		_pendingName.Add( name );
	}

	/// <summary>Fills in the globals used before they were declared; returns the first that never was, or null.</summary>
	public PicassoFxToken ResolvePending()
	{
		for ( int i = 0; i < _pendingAt.Count; i++ )
		{
			var slot = FindGlobal( _pendingName[i].Value );
			if ( slot < 0 ) return _pendingName[i];
			PatchA( _pendingAt[i], slot );
		}

		return null;
	}

	/// <summary>Every name in scope now (locals and globals), for suggestions.</summary>
	public List<string> NamesInScope()
	{
		var names = new List<string>( _locals );
		names.AddRange( _globals );
		return names;
	}

	/// <summary>The finished program.</summary>
	public PicassoFxProgram Finish()
	{
		var program = new PicassoFxProgram();
		program.Ops = _ops.ToArray();
		program.A = _a.ToArray();
		program.B = _b.ToArray();
		program.Lines = _lines.ToArray();
		program.Numbers = _numbers.ToArray();
		program.Texts = _texts.ToArray();
		program.Quads = _quads.ToArray();
		program.FunctionNames = _functionNames;
		program.FunctionStarts = _starts.ToArray();
		program.FunctionArguments = _arguments.ToArray();
		_frames[0] = Function == 0 ? _mostLocals : _frames[0];
		program.FunctionLocals = _frames.ToArray();
		program.Globals = _globals;
		return program;
	}
}
