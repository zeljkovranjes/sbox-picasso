/// <summary>
/// The menu's sections as seen from a page: <see cref="Fold"/> is what a page's or window's close icon does, the
/// picked section folded away (as Escape does once nothing is open inside it).
/// </summary>
public static class PicassoMenuSection
{
	/// <summary>Folds the picked section of the menu <paramref name="anyPanel"/> is in.</summary>
	public static void Fold( Sandbox.UI.Panel anyPanel )
	{
		var root = anyPanel.FindRootPanel();
		if ( root is null ) return;
		foreach ( var child in root.Descendants )
		{
			if ( child is PicassoMenuToolbar toolbar )
			{
				toolbar.Unpick();
				return;
			}
		}
	}
}
