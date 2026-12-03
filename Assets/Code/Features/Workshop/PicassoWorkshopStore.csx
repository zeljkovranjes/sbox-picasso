/// <summary>
/// Where the workshop's shares are kept, as <see cref="PicassoWorkshopSystem"/> asks it: the port the two stores
/// override. <see cref="PicassoWorkshopServerStore"/> asks this server's host (the host-kept workshop);
/// <see cref="PicassoWorkshopCloud"/> asks a cloud workshop shared by every server. Either answers by calling the
/// system's <c>Heard…</c> methods, so the pages never know which is in use. This base keeps nothing and answers
/// nothing. Its members name no script types: a script class can only derive from a base that names none.
/// </summary>
public class PicassoWorkshopStore
{
	/// <summary>Whether it can be asked now.</summary>
	public virtual bool Reachable() => false;

	/// <summary>Each frame.</summary>
	public virtual void Tick( double now ) { }

	/// <summary>Asks for the listing, your unlisted shares and your votes.</summary>
	public virtual void AskList() { }

	/// <summary>Asks for the listing again when it may be out of date (a page opened).</summary>
	public virtual void Refresh() { }

	/// <summary>Asks for share <paramref name="id"/>'s item.</summary>
	public virtual void AskItem( string id ) { }

	/// <summary>Publishes <paramref name="json"/> (a <see cref="PicassoShare"/> with its item).</summary>
	public virtual void Publish( string json ) { }

	public virtual void Edit( string id, string name, string description ) { }
	public virtual void Unpublish( string id ) { }
	public virtual void Republish( string id ) { }
	public virtual void Delete( string id ) { }
	public virtual void Vote( string id, int vote ) { }
	public virtual void Report( string id, string reason, string note ) { }

	/// <summary>Counts you once among share <paramref name="id"/>'s users (Wear, Use, Keep a copy).</summary>
	public virtual void Use( string id ) { }

	/// <summary>Gives (or takes back) your heart on share <paramref name="id"/>, where hearts are counted.</summary>
	public virtual void Fav( string id, bool on ) { }

	/// <summary>Stops: nothing more is asked or heard (another store takes over).</summary>
	public virtual void Close() { }
}
