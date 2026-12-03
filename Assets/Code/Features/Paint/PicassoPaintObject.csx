/// <summary>
/// A prop (or any object drawn by a <c>ModelRenderer</c> with a texture layout) handed to Paint to be painted, as
/// <see cref="PicassoBodyPaintSystem.PaintObject"/> registers it: its key (unique to whoever registered it), its name,
/// its renderer, its paint code as kept now (the strokes items keep, <see cref="PicassoItemLook"/>), and who is told
/// the new code after each stroke, undo or clear (the owner saves and networks it).
/// </summary>
public sealed class PicassoPaintObject
{
	public string Key { get; set; } = "";
	public string Title { get; set; } = "Prop";
	public ModelRenderer Renderer { get; set; }
	public string Code { get; set; } = "";
	public System.Action<string> Changed { get; set; }
}
