/// <summary>
/// How other features give the Workshop a real picture of their shares without the Workshop naming their types: each
/// registers, for its kind, which model the picture shows and how to dress a stand-in of it. The Workshop's still cache
/// (<see cref="PicassoWorkshopStills"/>) then renders it once, keeps it on disk and frees it when not shown.
/// - <see cref="Model"/>: the share (<see cref="PicassoWorkshopStillAsk"/>: kind, item, made-for model, the player's
///   own body) → the model path to render, ONLY from a list the feature knows (never a path read from the share), or ""
///   for no picture.
/// - <see cref="Dress"/>: called every frame on the stand-in until it returns true (the look is on), at most a few
///   seconds; the share being made is <see cref="Making"/>. <see cref="Undress"/> takes it off after.
/// Scripts' delegates take one argument (Func&lt;T, TResult&gt;), so the share travels in the ask and in Making.
/// </summary>
public sealed class PicassoWorkshopStillHooks
{
	/// <summary>The kind these hooks draw (PicassoShareRules: "outfit", "effect", "viewmodel", "animation" …).</summary>
	public string Kind { get; set; } = "";
	public System.Func<PicassoWorkshopStillAsk, string> Model { get; set; }
	public System.Func<SkinnedModelRenderer, bool> Dress { get; set; }
	public System.Action<SkinnedModelRenderer> Undress { get; set; }

	/// <summary>
	/// The render tag the still camera draws (set by the Workshop before Dress): put it on any object of your own the
	/// picture should show (e.g. an effect's separate roots); the stand-in carries it already.
	/// </summary>
	public string Tag { get; set; } = "";

	/// <summary>The share whose picture is being made (set by the Workshop before Dress is called).</summary>
	public PicassoWorkshopStillAsk Making { get; set; }
}
