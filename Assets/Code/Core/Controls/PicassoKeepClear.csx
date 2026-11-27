/// <summary>
/// What a page needs to stay visible while a popover is open over it (the part being coloured, the picked cosmetic,
/// your character while you paint): a page sets a function giving that rectangle (screen pixels; an empty one when
/// nothing is) and clears it when it goes. A popover opened below a control inside the page asks <see cref="For"/>
/// and is placed clear of it (<see cref="PicassoClearPlace"/>).
/// </summary>
public sealed class PicassoKeepClear
{
	static readonly Dictionary<Sandbox.UI.Panel, System.Func<Rect>> Owners = new Dictionary<Sandbox.UI.Panel, System.Func<Rect>>();

	/// <summary>Popovers opened inside <paramref name="owner"/> keep clear of what <paramref name="rect"/> gives.</summary>
	public static void Set( Sandbox.UI.Panel owner, System.Func<Rect> rect )
	{
		Owners[owner] = rect;
	}

	/// <summary>Forgets <paramref name="owner"/> (call it when the page is deleted).</summary>
	public static void Clear( Sandbox.UI.Panel owner )
	{
		Owners.Remove( owner );
	}

	/// <summary>What the nearest page holding <paramref name="anyPanel"/> keeps clear; null when none does.</summary>
	public static System.Func<Rect> For( Sandbox.UI.Panel anyPanel )
	{
		for ( var at = anyPanel; at is not null; at = at.Parent )
			if ( Owners.ContainsKey( at ) ) return Owners[at];
		return null;
	}
}
