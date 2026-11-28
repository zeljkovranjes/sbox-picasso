/// <summary>
/// A share's reviews as far as they have been fetched: the rating (average and count of every approved review, kept
/// by the server), the count per star (<see cref="Histogram"/>: [0] one star … [4] five), the reviews newest first,
/// whether more wait (<see cref="Next"/> is the server's cursor), and whether a page is on its way. Plain data.
/// </summary>
public sealed class PicassoShareReviews
{
	public float Average { get; set; }
	public int Count { get; set; }
	public List<int> Histogram { get; set; } = new List<int> { 0, 0, 0, 0, 0 };
	public List<PicassoShareReview> Reviews { get; set; } = new List<PicassoShareReview>();
	public bool More { get; set; }
	public string Next { get; set; } = "";
	public bool Loading { get; set; }
}
