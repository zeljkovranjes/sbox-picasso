/// <summary>Your view model (placement, motion, arms, hand effects) as its code; yours alone, never sent.</summary>
public sealed class PicassoLoadoutViewModelPart : PicassoLoadoutPart
{
	public override string Key() => "viewmodel";
	public override string Title() => "View model";
	public override string Icon() => "/ui/badges/viewmodel.svg";
	public override int Order() => 60;

	public override string Export( Scene scene )
	{
		var viewModels = scene.GetSystem<PicassoViewModelSystem>();
		return viewModels is null ? "" : viewModels.CurrentCode();
	}

	public override string Apply( Scene scene, string text )
	{
		var viewModels = scene.GetSystem<PicassoViewModelSystem>();
		if ( viewModels is null || (text ?? "") == viewModels.CurrentCode() ) return "";
		var why = viewModels.SetCode( text ?? "" ) ?? "";
		return why == "" ? "" : "The view model was left as it was: " + why;
	}

	public override string Describe( string text ) => "View model";
}
