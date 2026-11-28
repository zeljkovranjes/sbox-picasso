/// <summary>
/// A compiled effect script (see <see cref="PicassoFxCompiler"/>): its instructions (op, two operands and the line each
/// came from), its constants, its functions and its globals. Function 0 is the script's top, which builds the effect.
/// A program with <see cref="Errors"/> never runs.
/// </summary>
public sealed class PicassoFxProgram
{
	public int[] Ops { get; set; } = new int[0];
	public int[] A { get; set; } = new int[0];
	public int[] B { get; set; } = new int[0];
	public int[] Lines { get; set; } = new int[0];

	public double[] Numbers { get; set; } = new double[0];
	public string[] Texts { get; set; } = new string[0];
	// Vector and colour constants, four numbers each (x, y, z, 0 or r, g, b, a)
	public double[] Quads { get; set; } = new double[0];

	/// <summary>Each function's name, first instruction, how many arguments it takes and how many locals its frame has.</summary>
	public List<string> FunctionNames { get; set; } = new List<string>();
	public int[] FunctionStarts { get; set; } = new int[0];
	public int[] FunctionArguments { get; set; } = new int[0];
	public int[] FunctionLocals { get; set; } = new int[0];

	/// <summary>The script's globals (its top-level locals and functions), by slot.</summary>
	public List<string> Globals { get; set; } = new List<string>();

	public List<PicassoFxError> Errors { get; set; } = new List<PicassoFxError>();

	/// <summary>The event functions declared to take their event as an object (<c>OnLand( Land l )</c>, <c>OnHurt( Hurt h )</c>, <c>OnFootstep( Step s )</c>).</summary>
	public List<string> ObjectEvents { get; set; } = new List<string>();

	public bool IsGood => Errors.Count == 0;

	/// <summary>The slot of global <paramref name="name"/>, or -1.</summary>
	public int GlobalOf( string name )
	{
		for ( int i = 0; i < Globals.Count; i++ )
		{
			if ( Globals[i] == name ) return i;
		}

		return -1;
	}
}
