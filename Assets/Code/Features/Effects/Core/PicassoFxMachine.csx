/// <summary>
/// Runs a compiled effect script (<see cref="PicassoFxProgram"/>) for one effect: its top once to build the effect
/// (<see cref="Build"/>), then its events and particle functions while it is worn (<see cref="Call"/>). Values live in
/// parallel register arrays (kind, four numbers, an object), so running allocates nothing but what the script makes
/// (lists, shapes, layers, joined texts). Every run has an instruction budget and calls go 32 deep at most: a run that
/// goes over stops where it is, and <see cref="Fault"/> says why and where. Members and library functions are
/// <see cref="PicassoFxMembers"/> and <see cref="PicassoFxNatives"/>.
/// </summary>
public sealed class PicassoFxMachine
{
	public const int Registers = 1024;
	public const int MaxDepth = 32;
	public const int MaxListValues = 4096;
	/// <summary>The longest text a script can join (<c>+</c>): a text doubling itself in a loop stops here, not at the memory's end.</summary>
	public const int MaxTextLength = 256;
	// Room left above a frame's locals for the values its expressions push (nesting is capped when compiling)
	const int StackRoom = 160;
	public const int MaxShapes = 32;

	public int[] K { get; set; } = new int[Registers];
	public double[] X { get; set; } = new double[Registers];
	public double[] Y { get; set; } = new double[Registers];
	public double[] Z { get; set; } = new double[Registers];
	public double[] W { get; set; } = new double[Registers];
	public object[] O { get; set; } = new object[Registers];

	int[] _returnTo = new int[MaxDepth];
	int[] _returnBase = new int[MaxDepth];
	int _depth;
	int _base;
	int _sp;
	int _budget;
	int _pc;

	public PicassoFxProgram Program { get; private set; }
	public PicassoFxLibrary Library { get; private set; }
	public PicassoFxEffect Effect { get; private set; }
	public PicassoFxMembers Members { get; private set; }
	public PicassoFxNatives Natives { get; private set; }
	/// <summary>The effect-code additions' functions, members and inputs (ids from <see cref="PicassoFxExtraNames.FirstId"/>).</summary>
	public PicassoFxExtras Extras { get; private set; }

	/// <summary>Why the last run stopped early (null when it finished), and the script line it stopped at.</summary>
	public string Fault { get; private set; }
	public int FaultLine { get; private set; }

	/// <summary>How many instructions the last run used.</summary>
	public int Used { get; private set; }

	/// <summary>What the script printed (<c>Print</c>), the last few lines.</summary>
	public List<string> Printed { get; set; } = new List<string>();

	/// <summary>How many list values the script has made; held to <see cref="MaxListValues"/>.</summary>
	public int ListValues { get; set; }

	/// <summary>How many shapes it has made, to give each its id.</summary>
	public int ShapesMade { get; set; }

	public PicassoFxMachine( PicassoFxLibrary library, PicassoFxProgram program, PicassoFxEffect effect )
	{
		Library = library;
		Program = program;
		Effect = effect;
		Members = new PicassoFxMembers( this );
		Natives = new PicassoFxNatives( this );
		Extras = new PicassoFxExtras( this );
	}

	/// <summary>Runs the script's top within <paramref name="budget"/> instructions, making the effect's layers. False on a fault.</summary>
	public bool Build( int budget )
	{
		if ( !Program.IsGood ) return Stop( "The script has errors", 0 );
		for ( int i = 0; i < Program.Globals.Count; i++ ) SetNil( i );
		return Call( 0, 0, budget );
	}

	/// <summary>The function global <paramref name="name"/> holds, or -1.</summary>
	public int FunctionOf( string name )
	{
		var slot = Program.GlobalOf( name );
		return slot >= 0 && K[slot] == PicassoFxOps.KindFunction ? (int)X[slot] : -1;
	}

	// ---- Calling in from outside

	/// <summary>Puts a number argument for the next <see cref="Call"/>.</summary>
	public void ArgumentNumber( int index, double value )
	{
		var at = Program.Globals.Count + 1 + index;
		K[at] = PicassoFxOps.KindNumber;
		X[at] = value;
		O[at] = null;
	}

	/// <summary>Puts an object argument (the particle) for the next <see cref="Call"/>.</summary>
	public void ArgumentObject( int index, object value )
	{
		var at = Program.Globals.Count + 1 + index;
		K[at] = PicassoFxOps.KindObject;
		O[at] = value;
	}

	/// <summary>Puts a text argument for the next <see cref="Call"/>.</summary>
	public void ArgumentText( int index, string value )
	{
		var at = Program.Globals.Count + 1 + index;
		K[at] = PicassoFxOps.KindText;
		O[at] = value ?? "";
	}

	/// <summary>Runs <paramref name="function"/> with the <paramref name="count"/> arguments put, within <paramref name="budget"/> instructions. False on a fault.</summary>
	public bool Call( int function, int count, int budget )
	{
		Fault = null;
		Used = 0;
		if ( function < 0 || function >= Program.FunctionStarts.Length ) return true;
		if ( Program.FunctionArguments[function] != count ) return Stop( $"{Program.FunctionNames[function]} takes {Program.FunctionArguments[function]} arguments, here it gets {count}", Program.FunctionStarts[function] );

		var callee = Program.Globals.Count;
		_depth = 0;
		_base = callee + 1;
		var locals = Program.FunctionLocals[function];
		for ( int i = count; i < locals; i++ ) SetNil( _base + i );
		_sp = _base + locals;
		_budget = budget;
		_returnTo[0] = -1;
		_returnBase[0] = _base;
		_depth = 1;
		var ok = Execute( Program.FunctionStarts[function] );
		Used = budget - _budget;
		return ok;
	}

	// ---- Registers

	public void SetNil( int at )
	{
		K[at] = PicassoFxOps.KindNil;
		O[at] = null;
	}

	public void SetNumber( int at, double value )
	{
		K[at] = PicassoFxOps.KindNumber;
		X[at] = value;
		O[at] = null;
	}

	public void SetBool( int at, bool value )
	{
		K[at] = PicassoFxOps.KindBool;
		X[at] = value ? 1 : 0;
		O[at] = null;
	}

	public void SetVector( int at, double x, double y, double z )
	{
		K[at] = PicassoFxOps.KindVector;
		X[at] = x;
		Y[at] = y;
		Z[at] = z;
		O[at] = null;
	}

	public void SetColour( int at, double r, double g, double b, double a )
	{
		K[at] = PicassoFxOps.KindColour;
		X[at] = r;
		Y[at] = g;
		Z[at] = b;
		W[at] = a;
		O[at] = null;
	}

	public void SetObject( int at, int kind, object value )
	{
		K[at] = kind;
		O[at] = value;
	}

	public void SetChoice( int at, int value, int choice )
	{
		K[at] = PicassoFxOps.KindChoice;
		X[at] = value;
		Y[at] = choice;
		O[at] = null;
	}

	void Copy( int from, int to )
	{
		K[to] = K[from];
		X[to] = X[from];
		Y[to] = Y[from];
		Z[to] = Z[from];
		W[to] = W[from];
		O[to] = O[from];
	}

	/// <summary>Stops the run with <paramref name="why"/>; returns false so callers can <c>return Fail( ... )</c>.</summary>
	public bool Fail( string why ) => Stop( why, _pc );

	bool Stop( string why, int pc )
	{
		Fault = why;
		FaultLine = pc >= 0 && pc < Program.Lines.Length ? Program.Lines[pc] : 0;
		return false;
	}

	public string KindName( int kind )
	{
		switch ( kind )
		{
			case PicassoFxOps.KindNumber: return "number";
			case PicassoFxOps.KindBool: return "bool";
			case PicassoFxOps.KindText: return "text";
			case PicassoFxOps.KindVector: return "Vector3";
			case PicassoFxOps.KindColour: return "Color";
			case PicassoFxOps.KindList: return "list";
			case PicassoFxOps.KindObject: return "object";
			case PicassoFxOps.KindFunction: return "function";
			case PicassoFxOps.KindChoice: return "choice";
		}

		return "nothing";
	}

	/// <summary>Fails unless the value at <paramref name="at"/> is a number.</summary>
	public bool IsNumber( int at, string what )
	{
		if ( K[at] == PicassoFxOps.KindNumber ) return true;
		return Fail( $"{what} must be a number, not a {KindName( K[at] )}" );
	}

	public bool IsKind( int at, int kind, string what )
	{
		if ( K[at] == kind ) return true;
		return Fail( $"{what} must be a {KindName( kind )}, not a {KindName( K[at] )}" );
	}

	// ---- The loop

	bool Execute( int start )
	{
		var ops = Program.Ops;
		var operandA = Program.A;
		var operandB = Program.B;
		var pc = start;
		while ( true )
		{
			_pc = pc;
			if ( --_budget < 0 ) return Fail( "Ran out of its instruction budget (an endless loop?)" );
			// The stack's room is checked once per call (see StackRoom), not per instruction
			var a = operandA[pc];
			switch ( ops[pc] )
			{
				case PicassoFxOps.Number: SetNumber( _sp++, Program.Numbers[a] ); break;
				case PicassoFxOps.Text: SetObject( _sp++, PicassoFxOps.KindText, Program.Texts[a] ); break;
				case PicassoFxOps.True: SetBool( _sp++, true ); break;
				case PicassoFxOps.False: SetBool( _sp++, false ); break;
				case PicassoFxOps.Nil: SetNil( _sp++ ); break;
				case PicassoFxOps.Vector: SetVector( _sp++, Program.Quads[a * 4], Program.Quads[a * 4 + 1], Program.Quads[a * 4 + 2] ); break;
				case PicassoFxOps.Colour: SetColour( _sp++, Program.Quads[a * 4], Program.Quads[a * 4 + 1], Program.Quads[a * 4 + 2], Program.Quads[a * 4 + 3] ); break;
				case PicassoFxOps.Choice: SetChoice( _sp++, a, operandB[pc] ); break;
				case PicassoFxOps.Function:
					K[_sp] = PicassoFxOps.KindFunction;
					X[_sp] = a;
					O[_sp++] = null;
					break;
				case PicassoFxOps.LoadLocal: Copy( _base + a, _sp++ ); break;
				case PicassoFxOps.StoreLocal: Copy( --_sp, _base + a ); break;
				case PicassoFxOps.LoadGlobal:
					if ( K[a] == PicassoFxOps.KindNil ) return Fail( $"'{Program.Globals[a]}' isn't set yet" );
					Copy( a, _sp++ );
					break;
				case PicassoFxOps.StoreGlobal: Copy( --_sp, a ); break;
				case PicassoFxOps.Pop: _sp--; break;
				case PicassoFxOps.Add:
				case PicassoFxOps.Subtract:
				case PicassoFxOps.Multiply:
				case PicassoFxOps.Divide:
				case PicassoFxOps.Modulo:
					if ( !Arithmetic( ops[pc] ) ) return false;
					break;
				case PicassoFxOps.Negate:
					if ( K[_sp - 1] == PicassoFxOps.KindNumber ) X[_sp - 1] = -X[_sp - 1];
					else if ( K[_sp - 1] == PicassoFxOps.KindVector ) SetVector( _sp - 1, -X[_sp - 1], -Y[_sp - 1], -Z[_sp - 1] );
					else return Fail( $"Can't negate a {KindName( K[_sp - 1] )}" );
					break;
				case PicassoFxOps.Not:
					if ( !IsKind( _sp - 1, PicassoFxOps.KindBool, "What ! turns over" ) ) return false;
					X[_sp - 1] = 1 - X[_sp - 1];
					break;
				case PicassoFxOps.Equal:
				case PicassoFxOps.NotEqual:
				{
					var same = Same( _sp - 2, _sp - 1 );
					if ( Fault is not null ) return false;
					_sp--;
					SetBool( _sp - 1, ops[pc] == PicassoFxOps.Equal ? same : !same );
					break;
				}
				case PicassoFxOps.Less:
				case PicassoFxOps.LessEqual:
				case PicassoFxOps.Greater:
				case PicassoFxOps.GreaterEqual:
				{
					if ( !IsNumber( _sp - 2, "A comparison's left side" ) || !IsNumber( _sp - 1, "A comparison's right side" ) ) return false;
					var l = X[_sp - 2];
					var r = X[_sp - 1];
					var op = ops[pc];
					_sp--;
					SetBool( _sp - 1, op == PicassoFxOps.Less ? l < r : op == PicassoFxOps.LessEqual ? l <= r : op == PicassoFxOps.Greater ? l > r : l >= r );
					break;
				}
				case PicassoFxOps.Jump: pc = a; continue;
				case PicassoFxOps.JumpIfFalse:
					if ( !IsKind( _sp - 1, PicassoFxOps.KindBool, "A condition" ) ) return false;
					if ( X[--_sp] == 0 )
					{
						pc = a;
						continue;
					}

					break;
				case PicassoFxOps.AndJump:
				case PicassoFxOps.OrJump:
				{
					if ( !IsKind( _sp - 1, PicassoFxOps.KindBool, "Each side of && and ||" ) ) return false;
					var decides = (X[_sp - 1] != 0) == (ops[pc] == PicassoFxOps.OrJump);
					if ( decides )
					{
						pc = a;
						continue;
					}

					_sp--;
					break;
				}
				case PicassoFxOps.Call:
				{
					var callee = _sp - a - 1;
					if ( !IsKind( callee, PicassoFxOps.KindFunction, "What is called" ) ) return false;
					var function = (int)X[callee];
					if ( Program.FunctionArguments[function] != a ) return Fail( $"{Program.FunctionNames[function]} takes {Program.FunctionArguments[function]} arguments, not {a}" );
					if ( _depth >= MaxDepth ) return Fail( $"Calls go at most {MaxDepth} deep" );
					if ( callee + 1 + Program.FunctionLocals[function] + StackRoom > Registers ) return Fail( "Too much on the stack" );
					_returnTo[_depth] = pc + 1;
					_returnBase[_depth] = _base;
					_depth++;
					_base = callee + 1;
					var locals = Program.FunctionLocals[function];
					for ( int i = a; i < locals; i++ ) SetNil( _base + i );
					_sp = _base + locals;
					pc = Program.FunctionStarts[function];
					continue;
				}
				case PicassoFxOps.Return:
				case PicassoFxOps.ReturnNothing:
				{
					if ( ops[pc] == PicassoFxOps.Return ) Copy( _sp - 1, _base - 1 );
					else SetNil( _base - 1 );
					_sp = _base;
					_depth--;
					var to = _returnTo[_depth];
					if ( to < 0 ) return true;
					_base = _returnBase[_depth];
					pc = to;
					continue;
				}
				case PicassoFxOps.Native:
				{
					var first = _sp - operandB[pc];
					if ( !Natives.Call( a, first, operandB[pc] ) ) return false;
					_sp = first + 1;
					break;
				}
				case PicassoFxOps.GetMember:
					if ( !Members.Get( _sp - 1, a ) ) return false;
					break;
				case PicassoFxOps.SetMember:
					if ( !Members.Set( _sp - 2, a, _sp - 1 ) ) return false;
					_sp -= 2;
					break;
				case PicassoFxOps.Method:
				{
					var self = _sp - operandB[pc] - 1;
					if ( !Members.Call( self, a, operandB[pc] ) ) return false;
					_sp = self + 1;
					break;
				}
				case PicassoFxOps.GetIndex:
				{
					var list = ListAt( _sp - 2, _sp - 1 );
					if ( list is null ) return false;
					var i = (int)X[_sp - 1];
					_sp--;
					K[_sp - 1] = list.K[i];
					X[_sp - 1] = list.X[i];
					Y[_sp - 1] = list.Y[i];
					Z[_sp - 1] = list.Z[i];
					W[_sp - 1] = list.W[i];
					O[_sp - 1] = list.O[i];
					break;
				}
				case PicassoFxOps.SetIndex:
				{
					var list = ListAt( _sp - 3, _sp - 2 );
					if ( list is null ) return false;
					var i = (int)X[_sp - 2];
					var v = _sp - 1;
					list.K[i] = K[v];
					list.X[i] = X[v];
					list.Y[i] = Y[v];
					list.Z[i] = Z[v];
					list.W[i] = W[v];
					list.O[i] = O[v];
					_sp -= 3;
					break;
				}
				case PicassoFxOps.MakeList:
				{
					if ( !CountListValues( a ) ) return false;
					var list = new PicassoFxList( a );
					var first = _sp - a;
					for ( int i = 0; i < a; i++ )
					{
						list.K[i] = K[first + i];
						list.X[i] = X[first + i];
						list.Y[i] = Y[first + i];
						list.Z[i] = Z[first + i];
						list.W[i] = W[first + i];
						list.O[i] = O[first + i];
					}

					SetObject( first, PicassoFxOps.KindList, list );
					_sp = first + 1;
					break;
				}
				case PicassoFxOps.Input: Input( _sp++, a ); break;
				case PicassoFxOps.Dup:
					Copy( _sp - 1, _sp );
					_sp++;
					break;
				case PicassoFxOps.Dup2:
					Copy( _sp - 2, _sp );
					Copy( _sp - 1, _sp + 1 );
					_sp += 2;
					break;
				case PicassoFxOps.JumpIfTrue:
					if ( !IsKind( _sp - 1, PicassoFxOps.KindBool, "A condition" ) ) return false;
					if ( X[--_sp] != 0 )
					{
						pc = a;
						continue;
					}

					break;
				case PicassoFxOps.IncrementLocal:
				{
					var at = _base + a;
					if ( K[at] != PicassoFxOps.KindNumber ) return Fail( $"++ and -- work on numbers, not a {KindName( K[at] )}" );
					X[at] += operandB[pc];
					break;
				}
				default:
					return Fail( "Broken program" );
			}

			pc++;
		}
	}

	/// <summary>Counts <paramref name="count"/> more list values; fails past <see cref="MaxListValues"/>.</summary>
	public bool CountListValues( int count )
	{
		ListValues += count;
		if ( ListValues <= MaxListValues ) return true;
		return Fail( $"Lists hold at most {MaxListValues} values together" );
	}

	PicassoFxList ListAt( int at, int index )
	{
		if ( !IsKind( at, PicassoFxOps.KindList, "What is indexed" ) || !IsNumber( index, "An index" ) ) return null;
		var list = (PicassoFxList)O[at];
		var i = (int)Math.Floor( X[index] );
		if ( i < 0 || i >= list.Count )
		{
			Fail( $"Index {i} is outside the list (0 to {list.Count - 1})" );
			return null;
		}

		X[index] = i;
		return list;
	}

	void Input( int at, int input )
	{
		var e = Effect;
		switch ( input )
		{
			case PicassoFxLibrary.InputT: SetNumber( at, e.T ); return;
			case PicassoFxLibrary.InputTime: SetNumber( at, e.T * 1000.0 ); return;
			case PicassoFxLibrary.InputDt: SetNumber( at, e.Dt ); return;
			case PicassoFxLibrary.InputSpeed: SetNumber( at, e.Speed ); return;
			case PicassoFxLibrary.InputVelocity: SetVector( at, e.Velocity.x, e.Velocity.y, e.Velocity.z ); return;
			case PicassoFxLibrary.InputGrounded: SetBool( at, e.Grounded ); return;
			case PicassoFxLibrary.InputCrouching: SetBool( at, e.Crouching ); return;
			case PicassoFxLibrary.InputMoving: SetBool( at, e.Moving ); return;
			case PicassoFxLibrary.InputHealth: SetNumber( at, e.Health ); return;
			case PicassoFxLibrary.InputAlive: SetBool( at, e.Alive ); return;
			case PicassoFxLibrary.InputSprinting: SetBool( at, e.Sprinting ); return;
			case PicassoFxLibrary.InputWeapon: SetObject( at, PicassoFxOps.KindObject, e.Weapon ); return;
			case PicassoFxLibrary.InputBody: SetObject( at, PicassoFxOps.KindObject, e.Overlay ); return;
		}

		if ( input >= PicassoFxExtraNames.FirstId )
		{
			Extras.Input( at, input );
			return;
		}

		SetObject( at, PicassoFxOps.KindObject, e );
	}

	bool Same( int a, int b )
	{
		var kind = K[a];
		if ( kind != K[b] ) return false;
		switch ( kind )
		{
			case PicassoFxOps.KindNil: return true;
			case PicassoFxOps.KindNumber:
			case PicassoFxOps.KindBool:
			case PicassoFxOps.KindFunction: return X[a] == X[b];
			case PicassoFxOps.KindText: return (string)O[a] == (string)O[b];
			case PicassoFxOps.KindVector: return X[a] == X[b] && Y[a] == Y[b] && Z[a] == Z[b];
			case PicassoFxOps.KindColour: return X[a] == X[b] && Y[a] == Y[b] && Z[a] == Z[b] && W[a] == W[b];
			case PicassoFxOps.KindChoice: return X[a] == X[b] && Y[a] == Y[b];
		}

		Fail( $"Can't compare a {KindName( kind )} with ==" );
		return false;
	}

	// + - * / % on the top two values, into the lower
	bool Arithmetic( int op )
	{
		var a = _sp - 2;
		var b = _sp - 1;
		var ka = K[a];
		var kb = K[b];
		_sp--;

		if ( ka == PicassoFxOps.KindNumber && kb == PicassoFxOps.KindNumber )
		{
			var l = X[a];
			var r = X[b];
			X[a] = op == PicassoFxOps.Add ? l + r : op == PicassoFxOps.Subtract ? l - r : op == PicassoFxOps.Multiply ? l * r
				: r == 0 ? 0 : op == PicassoFxOps.Divide ? l / r : l % r;
			if ( !double.IsFinite( X[a] ) ) X[a] = 0;
			return true;
		}

		if ( op == PicassoFxOps.Add && (ka == PicassoFxOps.KindText || kb == PicassoFxOps.KindText) )
		{
			var left = Show( a );
			var right = Show( b );
			if ( left.Length + right.Length > MaxTextLength ) return Fail( $"A text is at most {MaxTextLength} characters" );
			SetObject( a, PicassoFxOps.KindText, left + right );
			return true;
		}

		var vectorish = ka == PicassoFxOps.KindVector || ka == PicassoFxOps.KindColour;
		if ( vectorish && ka == kb && (op == PicassoFxOps.Add || op == PicassoFxOps.Subtract || op == PicassoFxOps.Multiply) )
		{
			var sign = op == PicassoFxOps.Subtract ? -1 : 1;
			if ( op == PicassoFxOps.Multiply )
			{
				X[a] *= X[b];
				Y[a] *= Y[b];
				Z[a] *= Z[b];
				W[a] *= W[b];
			}
			else
			{
				X[a] += sign * X[b];
				Y[a] += sign * Y[b];
				Z[a] += sign * Z[b];
				W[a] += sign * W[b];
			}

			Clean( a );
			return true;
		}

		// A vector or colour times or over a number (either side for times)
		if ( (op == PicassoFxOps.Multiply || op == PicassoFxOps.Divide) && vectorish && kb == PicassoFxOps.KindNumber )
		{
			var f = op == PicassoFxOps.Multiply ? X[b] : X[b] == 0 ? 0 : 1 / X[b];
			Scale( a, f, ka );
			return true;
		}

		if ( op == PicassoFxOps.Multiply && ka == PicassoFxOps.KindNumber && (kb == PicassoFxOps.KindVector || kb == PicassoFxOps.KindColour) )
		{
			var f = X[a];
			Copy( b, a );
			Scale( a, f, kb );
			return true;
		}

		return Fail( $"Can't {OpName( op )} a {KindName( ka )} and a {KindName( kb )}" );
	}

	void Scale( int at, double f, int kind )
	{
		X[at] *= f;
		Y[at] *= f;
		Z[at] *= f;
		if ( kind == PicassoFxOps.KindColour ) W[at] *= f;
		Clean( at );
	}

	// A vector's or colour's parts that went infinite or NaN read 0
	void Clean( int at )
	{
		if ( !double.IsFinite( X[at] ) ) X[at] = 0;
		if ( !double.IsFinite( Y[at] ) ) Y[at] = 0;
		if ( !double.IsFinite( Z[at] ) ) Z[at] = 0;
		if ( !double.IsFinite( W[at] ) ) W[at] = 0;
	}

	static string OpName( int op ) => op == PicassoFxOps.Add ? "add" : op == PicassoFxOps.Subtract ? "subtract" : op == PicassoFxOps.Multiply ? "multiply" : op == PicassoFxOps.Divide ? "divide" : "take the remainder of";

	/// <summary>The value at <paramref name="at"/> as text, for joining and printing.</summary>
	public string Show( int at )
	{
		switch ( K[at] )
		{
			case PicassoFxOps.KindNumber: return Number( X[at] );
			case PicassoFxOps.KindBool: return X[at] != 0 ? "true" : "false";
			case PicassoFxOps.KindText: return (string)O[at];
			case PicassoFxOps.KindVector: return $"Vector3( {Number( X[at] )}, {Number( Y[at] )}, {Number( Z[at] )} )";
			case PicassoFxOps.KindColour: return $"Color( {Number( X[at] )}, {Number( Y[at] )}, {Number( Z[at] )}, {Number( W[at] )} )";
			case PicassoFxOps.KindList: return $"list of {((PicassoFxList)O[at]).Count}";
			case PicassoFxOps.KindChoice: return Library.ChoiceName( (int)Y[at], (int)X[at] );
			case PicassoFxOps.KindFunction: return Program.FunctionNames[(int)X[at]];
			case PicassoFxOps.KindObject:
			{
				var o = O[at];
				return o is PicassoFxLayer layer ? layer.KindName : o is PicassoFxShape ? "Shape" : o is PicassoFxParticle ? "Particle"
					: o is PicassoFxShot ? "Shot" : o is PicassoFxWeapon ? "Weapon" : o is PicassoFxSkinPart ? "skin part"
					: o is PicassoFxHurt ? "Hurt" : o is PicassoFxStep ? "Step" : o is PicassoFxLand ? "Land" : o is PicassoFxOverlay ? "Body" : PicassoFxExtras.Show( o ) ?? "Effect";
			}
		}

		return "nothing";
	}

	// Culture-free, four decimals at most, no trailing zeros
	static string Number( double value )
	{
		var scaled = (long)Math.Round( value * 10000.0 );
		var negative = scaled < 0;
		if ( negative ) scaled = -scaled;
		var whole = scaled / 10000;
		var fraction = scaled % 10000;
		var text = whole.ToString();
		if ( fraction != 0 )
		{
			var digits = (fraction + 10000).ToString().Substring( 1 ).TrimEnd( '0' );
			text = text + "." + digits;
		}

		return negative ? "-" + text : text;
	}
}
