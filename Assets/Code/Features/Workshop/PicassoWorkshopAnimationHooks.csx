/// <summary>
/// How the Workshop reaches the Animations feature without naming its types: <c>PicassoAnimationSystem</c> sets these
/// once it starts (<c>scene.GetSystem&lt;PicassoWorkshopSystem&gt;().AnimationHooks</c>); null means animations aren't
/// available here. Every string result is "" on success, else a reason a player reads (no full stop at the end).
/// An animation share's item is the animation's code as text (first line <c>Animation "Name"</c>).
/// </summary>
public sealed class PicassoWorkshopAnimationHooks
{
	/// <summary>Code → "" or why it can't play on your character now (optional).</summary>
	public System.Func<string, string> Why { get; set; }

	/// <summary>(code, name): plays it on your character in the menu; nothing is saved or sent.</summary>
	public System.Func<PicassoWorkshopAnimationAsk, string> Preview { get; set; }

	/// <summary>Stops what <see cref="Preview"/> plays.</summary>
	public System.Action StopPreview { get; set; }

	/// <summary>(code, name): keeps a copy in your animations and plays it, networked by Animations.</summary>
	public System.Func<PicassoWorkshopAnimationAsk, string> Use { get; set; }

	/// <summary>(code, name): keeps a copy in your animations only (it may open it in the animation editor).</summary>
	public System.Func<PicassoWorkshopAnimationAsk, string> Keep { get; set; }

	/// <summary>How many animations you saved (what can be published).</summary>
	public System.Func<int> Count { get; set; }

	/// <summary>Your saved animation at an index: its name, its code, and the character model it was made on ("" for any).</summary>
	public System.Func<int, string> NameAt { get; set; }
	public System.Func<int, string> CodeAt { get; set; }
	public System.Func<int, string> ModelAt { get; set; }

	/// <summary>Whether Animations set the hooks a share needs.</summary>
	public bool Ready => Preview is not null && Use is not null && Keep is not null;

	/// <summary>Why animations can't be used here: "" once Animations is ready.</summary>
	public string Missing => Ready ? "" : "Animations aren't available here";

	/// <summary>How many of your animations can be published (0 without Animations).</summary>
	public int Saved() => Count is null ? 0 : Count.Invoke();
}
