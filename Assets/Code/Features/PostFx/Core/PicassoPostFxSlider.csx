/// <summary>
/// One slider of a look (<see cref="PicassoPostFxLook.Sliders"/>): the value it edits (<see cref="Key"/>, for
/// <see cref="PicassoPostFxLook.Get"/> / <see cref="PicassoPostFxLook.Set"/>), its label, range and default (where a
/// double-click resets it), its unit as shown after the number, whether it belongs under "Advanced", and one line of
/// help. Engine-free.
/// </summary>
public sealed class PicassoPostFxSlider
{
	public PicassoPostFxSlider( string key, string label, float min, float max, float defaultValue, float unit, bool advanced, string hint )
	{
		Key = key;
		Label = label;
		Min = min;
		Max = max;
		DefaultValue = defaultValue;
		Unit = unit;
		Advanced = advanced;
		Hint = hint;
	}

	/// <summary>The value's name ("Vibrance"), as <see cref="PicassoPostFxLook.Get"/> takes it.</summary>
	public string Key { get; private set; }

	/// <summary>What the player reads ("Film grain").</summary>
	public string Label { get; private set; }

	public float Min { get; private set; }
	public float Max { get; private set; }

	/// <summary>Where a double-click (and Reset) puts it; the grade's sliders rest at 0, the picture as it was.</summary>
	public float DefaultValue { get; private set; }

	/// <summary>
	/// How a value shows: 100 means a percentage of the range's end (-100% to 100%), 1 means the plain number
	/// (exposure in stops, shown with a sign and one decimal).
	/// </summary>
	public float Unit { get; private set; }

	/// <summary>Whether it sits under the folded "Advanced" section.</summary>
	public bool Advanced { get; private set; }

	/// <summary>One line on what it does.</summary>
	public string Hint { get; private set; }
}
