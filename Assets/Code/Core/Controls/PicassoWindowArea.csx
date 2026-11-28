/// <summary>
/// Where floating windows (<see cref="PicassoWindow"/>) may stand inside a host: the host gives a function for the
/// screen-pixel x its windows must stay right of (the menu: its back arrow, wordmark and section rail, plus a gap), and
/// forgets it when it goes. A window asks once, from the nearest registered ancestor, and keeps clear of it on every
/// fit (first place, remembered place, drags, sizes, maximised).
/// </summary>
public sealed class PicassoWindowArea
{
	// The registry lives on PicassoMenuSystem (script classes keep no mutable statics); null with no scene
	static Dictionary<Sandbox.UI.Panel, System.Func<float>> Hosts()
	{
		var system = PicassoMenuSystem.Current();
		return system is null ? null : system.WindowHosts;
	}

	/// <summary>Windows inside <paramref name="host"/> stay right of what <paramref name="clearRight"/> gives (screen pixels).</summary>
	public static void Set( Sandbox.UI.Panel host, System.Func<float> clearRight )
	{
		var hosts = Hosts();
		if ( hosts is not null ) hosts[host] = clearRight;
	}

	/// <summary>Forgets <paramref name="host"/> (call it when the host is deleted).</summary>
	public static void Clear( Sandbox.UI.Panel host )
	{
		var hosts = Hosts();
		if ( hosts is not null ) hosts.Remove( host );
	}

	/// <summary>What the nearest host holding <paramref name="anyPanel"/> keeps clear; null when none does.</summary>
	public static System.Func<float> For( Sandbox.UI.Panel anyPanel )
	{
		var hosts = Hosts();
		if ( hosts is null ) return null;
		for ( var at = anyPanel; at is not null; at = at.Parent )
			if ( hosts.ContainsKey( at ) ) return hosts[at];
		return null;
	}
}
