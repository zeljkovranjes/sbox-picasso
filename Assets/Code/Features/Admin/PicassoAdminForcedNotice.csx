/// <summary>
/// What a player whose character the host set sees in the Picasso menu: every section disabled (the menu adds
/// <c>forced-off</c> to them), and in the middle a large DISABLED with the host's words ("The server owner set your
/// character: &lt;reason&gt;"), what was set, and who set it and when. Escape and Go back still close the menu. The
/// menu asks <see cref="Follow"/> once a frame (an int compare while nothing changes).
/// </summary>
public sealed class PicassoAdminForcedNotice : Sandbox.UI.Panel
{
	Scene _scene;
	int _version = -1;
	bool _forced;
	Sandbox.UI.Label _words;
	Sandbox.UI.Label _what;
	Sandbox.UI.Label _who;

	public PicassoAdminForcedNotice( Scene scene )
	{
		_scene = scene;
		AddClass( "picasso-forced-notice" );
		AddClass( "hidden" );
		var card = AddChild<Sandbox.UI.Panel>( "forced-card" );
		card.AddChild( new Sandbox.UI.Label( "Disabled" ) ).AddClass( "forced-title" );
		card.AddChild<Sandbox.UI.Panel>( "forced-line" );
		_words = card.AddChild( new Sandbox.UI.Label( "" ) );
		_words.AddClass( "forced-words" );
		_what = card.AddChild( new Sandbox.UI.Label( "" ) );
		_what.AddClass( "forced-what" );
		_who = card.AddChild( new Sandbox.UI.Label( "" ) );
		_who.AddClass( "forced-who" );
	}

	/// <summary>Whether your character is set by the host now (the menu disables its sections while it is).</summary>
	public bool Forced => _forced;

	/// <summary>Shows or hides the notice as the host's rules say; true while your character is set.</summary>
	public bool Follow()
	{
		var rules = _scene.GetSystem<PicassoServerRulesSystem>();
		var version = rules is null ? 0 : rules.Version;
		if ( version == _version ) return _forced;
		_version = version;

		var force = rules is null ? null : rules.ForceOn( Connection.Local );
		_forced = force is not null;
		SetClass( "hidden", !_forced );
		if ( !_forced ) return false;

		_words.Text = force.Words;
		_what.Text = "Set: " + force.Summary();
		var when = new DateTime( force.Since, DateTimeKind.Utc );
		var by = (force.By ?? "") != "" ? force.By : "The server owner";
		_who.Text = "By " + by + " at " + Two( when.Hour ) + ":" + Two( when.Minute ) + " UTC, until you leave or it is given back";
		return true;
	}

	static string Two( int n ) => n < 10 ? "0" + n : n.ToString();
}
