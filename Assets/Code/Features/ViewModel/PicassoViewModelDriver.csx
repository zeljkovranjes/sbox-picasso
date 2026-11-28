/// <summary>
/// The view model system's hook after the camera stage: places your view model (<see cref="PicassoViewModelSystem.Place"/>)
/// once the game has placed it, before it renders. On a hidden, unsaved, unnetworked object of its own.
/// </summary>
public sealed class PicassoViewModelDriver : Component
{
	protected override void OnPreRender()
	{
		var system = Scene.GetSystem<PicassoViewModelSystem>();
		if ( system is not null ) system.Place();
	}
}
