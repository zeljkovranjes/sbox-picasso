/// <summary>View model code read: the look, and every mistake with its line and column.</summary>
public sealed class PicassoViewModelResult
{
	public PicassoViewModelLook Look { get; set; } = new PicassoViewModelLook();
	public List<PicassoFxError> Errors { get; set; } = new List<PicassoFxError>();

	public bool IsGood => Errors.Count == 0;

	public PicassoFxError FirstError() => Errors.Count > 0 ? Errors[0] : null;
}
