/// <summary>
/// What <see cref="PicassoAppearanceReader"/> made of a piece of appearance code: the appearance, and every mistake
/// found (line, column, a plain message). Use the appearance only when <see cref="IsGood"/>.
/// </summary>
public sealed class PicassoAppearanceResult
{
	public PicassoAppearance Appearance { get; set; } = new PicassoAppearance();
	public List<PicassoFxError> Errors { get; set; } = new List<PicassoFxError>();

	public bool IsGood => Errors.Count == 0;

	/// <summary>The first mistake, or null.</summary>
	public PicassoFxError FirstError() => Errors.Count > 0 ? Errors[0] : null;
}
