/// <summary>
/// One of your body paint's layers as players see them in the Layers list (not a skin material's canvas, which code
/// calls <see cref="PicassoPaintLayer"/>): its id (strokes name it in <see cref="PicassoItemPaintStroke.Layer"/>), name,
/// whether it shows, whether it is locked against painting and editing, and how opaque it lays (0 to 1). Plain data,
/// saved with the paint (<see cref="PicassoPaintSave.Sheets"/>).
/// </summary>
public sealed class PicassoPaintSheet
{
	public int Id { get; set; }
	public string Name { get; set; } = "";
	public bool Visible { get; set; } = true;
	public bool Locked { get; set; }
	public float Opacity { get; set; } = 1f;

	/// <summary>A copy.</summary>
	public PicassoPaintSheet Copy()
	{
		var copy = new PicassoPaintSheet();
		copy.Id = Id;
		copy.Name = Name;
		copy.Visible = Visible;
		copy.Locked = Locked;
		copy.Opacity = Opacity;
		return copy;
	}
}
