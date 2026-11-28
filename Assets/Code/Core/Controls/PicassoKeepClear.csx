/// <summary>
/// What a page needs to stay visible while a popover is open over it (the part being coloured, the picked cosmetic,
/// your character while you paint): a page sets a function giving that rectangle (screen pixels; an empty one when
/// nothing is) and clears it when it goes. A popover opened below a control inside the page asks <see cref="For"/>
/// and is placed clear of it (<see cref="PicassoClearPlace"/>).
/// </summary>
public sealed class PicassoKeepClear
{
	// The registry lives on PicassoMenuSystem (script classes keep no mutable statics); null with no scene
	static Dictionary<Sandbox.UI.Panel, System.Func<Rect>> Owners()
	{
		var system = PicassoMenuSystem.Current();
		return system is null ? null : system.KeepClearOwners;
	}

	/// <summary>Popovers opened inside <paramref name="owner"/> keep clear of what <paramref name="rect"/> gives.</summary>
	public static void Set( Sandbox.UI.Panel owner, System.Func<Rect> rect )
	{
		var owners = Owners();
		if ( owners is not null ) owners[owner] = rect;
	}

	/// <summary>Forgets <paramref name="owner"/> (call it when the page is deleted).</summary>
	public static void Clear( Sandbox.UI.Panel owner )
	{
		var owners = Owners();
		if ( owners is not null ) owners.Remove( owner );
	}

	/// <summary>What the nearest page holding <paramref name="anyPanel"/> keeps clear; null when none does.</summary>
	public static System.Func<Rect> For( Sandbox.UI.Panel anyPanel )
	{
		var owners = Owners();
		if ( owners is null ) return null;
		for ( var at = anyPanel; at is not null; at = at.Parent )
			if ( owners.ContainsKey( at ) ) return owners[at];
		return null;
	}
}
