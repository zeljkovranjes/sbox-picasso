/// <summary>
/// The workshop's search entry: a text entry that offers each typed key to its owner first (↑ ↓ Enter Tab Escape for
/// the suggestions), and types it only when the owner didn't use it.
/// </summary>
public sealed class PicassoWorkshopSearchBox : Sandbox.UI.TextEntry
{
	/// <summary>Offered every key typed; set <see cref="PicassoKey.Used"/> to keep it from the text.</summary>
	public System.Action<PicassoKey> KeyTyped { get; set; }

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		var offer = KeyTyped;
		if ( offer is not null )
		{
			var key = new PicassoKey();
			key.Button = e.Button.ToLowerInvariant();
			key.Shift = e.HasShift;
			key.Ctrl = e.HasCtrl;
			key.Alt = e.HasAlt;
			offer.Invoke( key );
			if ( key.Used ) return;
		}
		base.OnButtonTyped( e );
	}
}
