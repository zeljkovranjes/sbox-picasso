/// <summary>
/// The instructions an effect script compiles to (see <see cref="PicassoFxCompiler"/>, run by
/// <see cref="PicassoFxMachine"/>), and the kinds a value can be. Each instruction has an op and up to two operands.
/// </summary>
public static class PicassoFxOps
{
	// Push a constant: number (A = constant), text (A = text), true, false, nothing, vector (A), colour (A),
	// a named choice (A = value, B = which choice), a function (A = function)
	public const int Number = 1;
	public const int Text = 2;
	public const int True = 3;
	public const int False = 4;
	public const int Nil = 5;
	public const int Vector = 6;
	public const int Colour = 7;
	public const int Choice = 8;
	public const int Function = 9;

	// Locals (A = slot in the running function's frame) and globals (A = global)
	public const int LoadLocal = 10;
	public const int StoreLocal = 11;
	public const int LoadGlobal = 12;
	public const int StoreGlobal = 13;
	public const int Pop = 14;

	public const int Add = 15;
	public const int Subtract = 16;
	public const int Multiply = 17;
	public const int Divide = 18;
	public const int Modulo = 19;
	public const int Negate = 20;
	public const int Not = 21;
	public const int Equal = 22;
	public const int NotEqual = 23;
	public const int Less = 24;
	public const int LessEqual = 25;
	public const int Greater = 26;
	public const int GreaterEqual = 27;

	// Jumps (A = where): always; when the popped bool is false; for `and` / `or`, keeping the value when it decides
	public const int Jump = 28;
	public const int JumpIfFalse = 29;
	public const int AndJump = 30;
	public const int OrJump = 31;

	// Calls: a script function below its A arguments; a library function A with B arguments; returns
	public const int Call = 32;
	public const int Native = 33;
	public const int Return = 34;
	public const int ReturnNothing = 35;

	// Members (A = member): read, write (object then value), call (object then B arguments)
	public const int GetMember = 36;
	public const int SetMember = 37;
	public const int Method = 38;

	// Lists: read (list, index), write (list, index, value), make one from the A values on the stack
	public const int GetIndex = 39;
	public const int SetIndex = 40;
	public const int MakeList = 41;

	// An input (A): t, speed, grounded, ...
	public const int Input = 42;

	// Copy the top value, or the top two (compound assignment to a member or a list item: x.Size += 1)
	public const int Dup = 43;
	public const int Dup2 = 44;
	// Jump to A when the popped bool is true (the bottom of a for / while / foreach)
	public const int JumpIfTrue = 45;
	// Add B (1 or -1) to the number in local slot A: i++ / i--
	public const int IncrementLocal = 46;

	// What a value is
	public const int KindNil = 0;
	public const int KindNumber = 1;
	public const int KindBool = 2;
	public const int KindText = 3;
	public const int KindVector = 4;
	public const int KindColour = 5;
	public const int KindList = 6;
	public const int KindObject = 7;
	public const int KindFunction = 8;
	public const int KindChoice = 9;
}
