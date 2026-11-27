/// <summary>
/// What shows on your items besides the skin in use: skin code tried on without saving (the held weapon's, from the
/// preset gallery; any item's, from the workshop) and the skin statements your effects lay over items
/// (<see cref="PicassoItemSkinOverlay"/>).
/// </summary>
public sealed class PicassoWeaponTryOns
{
	string _held = "";
	Dictionary<string, string> _items = new Dictionary<string, string>();
	PicassoItemSkinOverlay _overlay = new PicassoItemSkinOverlay();

	/// <summary>The skin code tried on the held weapon, "" for none.</summary>
	public string Held => _held;

	public void TryOnHeld( string source ) => _held = source ?? "";

	public void TryOn( string key, string source )
	{
		if ( string.IsNullOrEmpty( key ) ) return;
		_items[key] = source ?? "";
	}

	public void Stop()
	{
		_held = "";
		_items.Clear();
	}

	/// <summary>The code shown on <paramref name="key"/>: a try-on's, else <paramref name="active"/>, with the effects' overlay after it.</summary>
	public string Shown( string key, string heldKey, string active )
	{
		var own = !string.IsNullOrEmpty( key ) && _items.ContainsKey( key ) ? _items[key] : active;
		return _overlay.Apply( key, heldKey, own );
	}

	/// <summary>Your effects' statements over your items; true when they changed.</summary>
	public bool Overlay( List<string> lines ) => _overlay.Set( lines );
}
