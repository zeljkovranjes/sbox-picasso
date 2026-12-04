/// <summary>
/// What shows on your items besides the skin in use: skin code tried on without saving (the held weapon's, from the
/// preset gallery; any item's, from the workshop or the skin's code window), the sticker designs a tried-on share
/// carries (<see cref="PicassoWeaponSystem.TryOnShare"/>), and the skin statements your effects lay over items
/// (<see cref="PicassoItemSkinOverlay"/>).
/// </summary>
public sealed class PicassoWeaponTryOns
{
	string _held = "";
	Dictionary<string, string> _items = new Dictionary<string, string>();
	Dictionary<string, string> _designs = new Dictionary<string, string>();
	PicassoItemSkinOverlay _overlay = new PicassoItemSkinOverlay();

	/// <summary>The skin code tried on the held weapon, "" for none.</summary>
	public string Held => _held;

	public void TryOnHeld( string source ) => _held = source ?? "";

	public void TryOn( string key, string source )
	{
		if ( string.IsNullOrEmpty( key ) ) return;
		_items[key] = source ?? "";
	}

	/// <summary>Keeps a tried-on share's sticker design (name and sticker code) until <see cref="Stop"/>.</summary>
	public void TryOnDesign( string name, string code )
	{
		if ( string.IsNullOrEmpty( name ) || string.IsNullOrEmpty( code ) ) return;
		_designs[name] = code;
	}

	/// <summary>The code of a tried-on share's sticker design called <paramref name="name"/>, "" for none.</summary>
	public string DesignCode( string name ) => !string.IsNullOrEmpty( name ) && _designs.ContainsKey( name ) ? _designs[name] : "";

	public void Stop()
	{
		_held = "";
		_items.Clear();
		_designs.Clear();
	}

	/// <summary>
	/// The code of <paramref name="key"/>'s own, without the effects' overlay: the held weapon's try-on
	/// (<see cref="Held"/>) when <paramref name="key"/> is <paramref name="heldKey"/> (what is held now), else the item's
	/// try-on, else <paramref name="active"/>.
	/// </summary>
	public string Own( string key, string heldKey, string active )
	{
		if ( string.IsNullOrEmpty( key ) ) return active ?? "";
		if ( _held != "" && key == heldKey ) return _held;
		return _items.ContainsKey( key ) ? _items[key] : active ?? "";
	}

	/// <summary>
	/// <paramref name="own"/> (<paramref name="key"/>'s own code, see <see cref="Own"/>) with the effects' overlay after
	/// it: what a skin's script changes live (<c>Part( "x" ).Color = …</c> in <c>OnUpdate</c>) shows over every try-on.
	/// </summary>
	public string Overlaid( string key, string heldKey, string own ) => _overlay.Apply( key, heldKey, own );

	/// <summary>The code shown on <paramref name="key"/>: its own (<see cref="Own"/>) with the effects' overlay after it.</summary>
	public string Shown( string key, string heldKey, string active ) => Overlaid( key, heldKey, Own( key, heldKey, active ) );

	/// <summary>Your effects' statements over your items; true when they changed.</summary>
	public bool Overlay( List<string> lines ) => _overlay.Set( lines );
}
