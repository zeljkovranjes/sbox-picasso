/// <summary>The admin asking the model selector for a model: the picker's title, and who to tell the pick (scripts can only hand one argument through a callback).</summary>
public sealed class PicassoAdminModelAsk
{
	public string Title { get; set; } = "";
	public System.Action<PicassoAdminModelPick> Picked { get; set; }
}
