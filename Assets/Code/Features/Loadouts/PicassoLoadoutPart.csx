/// <summary>
/// One section of a loadout (look, cosmetics, a player model, emote favourites …): how a feature keeps what you wear
/// now as text and puts it back on. Each feature subclasses it and registers an instance once with
/// <c>Scene.GetSystem&lt;PicassoLoadoutSystem&gt;()?.Register( part )</c>. A loadout keeps one text per <see cref="Key"/>,
/// so a section the game doesn't know (a newer version, a feature not installed) is kept as it is and skipped on apply.
/// Members name engine types only: a script base class naming script types can't be subclassed.
/// </summary>
public class PicassoLoadoutPart
{
	/// <summary>The section's key in the loadout file ("look", "model"); never changes once shipped.</summary>
	public virtual string Key() => "";

	/// <summary>The section's name for people ("Player model").</summary>
	public virtual string Title() => "";

	/// <summary>Its icon, a white line SVG under <c>/ui/</c> ("/ui/badges/dresser.svg").</summary>
	public virtual string Icon() => "";

	/// <summary>
	/// When it goes on: lower first. The player model is 0 (everything after it waits while <see cref="Busy"/>), the
	/// body's own sections 10 to 40, weapons and the view model 50 and 60, anything not about the body 70 or more.
	/// </summary>
	public virtual int Order() => 70;

	/// <summary>Whether it is made for the body's model (look, paint): skipped with a note on another character.</summary>
	public virtual bool ForCharacter() => false;

	/// <summary>The server capability it needs (<see cref="PicassoAdminCapability"/>), "" for none.</summary>
	public virtual string Capability() => "";

	/// <summary>What you wear now as compact text (JSON or code); "" when there is nothing (it still goes in: "" puts it all off).</summary>
	public virtual string Export( Scene scene ) => "";

	/// <summary>
	/// Puts <paramref name="text"/> (from <see cref="Export"/>, maybe from another PC) on, through the feature's own
	/// saving API, so it is kept and sent to other players. Returns what was left out in plain words ("Skipped: the
	/// Kleiner model (Half-Life 2 isn't mounted)."), "" when everything went on. Never throws.
	/// </summary>
	public virtual string Apply( Scene scene, string text ) => "";

	/// <summary>True while what <see cref="Apply"/> started still loads (a model): later sections wait for it, 20 s at most.</summary>
	public virtual bool Busy( Scene scene ) => false;

	/// <summary>A few words of what <paramref name="text"/> holds, for the loadout's card ("3 cosmetics"); "" for none.</summary>
	public virtual string Describe( string text ) => "";
}
