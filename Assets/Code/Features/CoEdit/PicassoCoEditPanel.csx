/// <summary>
/// Editing together, in a popover under <see cref="PicassoCoEditButton"/>. As a guest: whose character you edit and
/// Leave. As the owner: your guests (their colour, name and a remove icon), open invites (with the seconds left and a
/// cancel icon), then the players near you, nearest first, each with Invite, and End when anyone is with you. Rebuilt
/// when the sessions change and once a second (nearby players and seconds left).
/// </summary>
public sealed class PicassoCoEditPanel : Sandbox.UI.Panel
{
	PicassoCoEditSystem _system;
	string _feature;
	string _shown = null;
	float _checkedAt = -10f;

	public PicassoCoEditPanel( PicassoCoEditSystem system, string feature )
	{
		_system = system;
		_feature = feature;
		StyleSheet.Load( "/Code/Features/CoEdit/PicassoCoEdit.scss" );
		AddClass( "coedit-panel" );
	}

	public override void Tick()
	{
		base.Tick();
		// Rebuilt only when what it shows changed: the sessions, who is near, or an invite's seconds left
		if ( _shown is not null && RealTime.Now - _checkedAt < 0.5f ) return;
		_checkedAt = RealTime.Now;
		var mine = _system.Mine;
		var key = _system.Changes + ":" + (mine is not null && mine.Invited.Count > 0 ? _system.Clock.ToString() : "");
		var nearby = _system.Nearby();
		for ( int i = 0; i < nearby.Count; i++ ) key += "," + nearby[i].SteamId;
		if ( key == _shown ) return;
		_shown = key;
		Build();
	}

	void Build()
	{
		DeleteChildren( true );
		AddChild( new Sandbox.UI.Label( "Edit together" ) ).AddClass( "coedit-title" );
		var joined = _system.Joined;
		if ( joined is not null )
		{
			Help( "You're editing " + (joined.OwnerName == "" ? "a player" : joined.OwnerName) + "'s character. What you change is theirs, they can undo it." );
			var foot = AddChild<Sandbox.UI.Panel>( "coedit-foot" );
			System.Action leave = () => _system.Leave();
			foot.AddChild( new PicassoButton( "Leave", "secondary", leave ) );
			return;
		}

		var mine = _system.Mine;
		var clock = _system.Clock;
		if ( mine is null || mine.IsEmpty ) Help( "Invite a player near you to edit your character with you. You can remove them any time, and you keep what was made." );
		if ( mine is not null && mine.Feature != _feature && mine.Guests.Count > 0 ) Help( "You're editing together in " + mine.Feature + "." );

		if ( mine is not null && mine.Guests.Count > 0 )
		{
			Label( "With you" );
			for ( int i = 0; i < mine.Guests.Count; i++ )
			{
				var steam = mine.Guests[i];
				var row = Row( mine.NameOf( steam ), _system.Presence.ColourOf( steam ) );
				var holds = Holds( mine, steam, clock );
				if ( holds != "" ) row.AddChild( new Sandbox.UI.Label( holds ) ).AddClass( "coedit-row-note" );
				System.Action remove = () => _system.Remove( steam );
				row.AddChild( new PicassoIconButton( "remove", "Remove " + mine.NameOf( steam ), "", remove ) ).AddClass( "coedit-edge" );
			}
		}
		if ( mine is not null && mine.Invited.Count > 0 )
		{
			Label( "Invited" );
			for ( int i = 0; i < mine.Invited.Count; i++ )
			{
				var steam = mine.Invited[i];
				var left = Math.Max( 0L, mine.InviteEnds[i] - clock );
				var row = Row( mine.NameOf( steam ), Color.Transparent );
				row.AddChild( new Sandbox.UI.Label( left + " s" ) ).AddClass( "coedit-row-note" );
				System.Action cancel = () => _system.Remove( steam );
				row.AddChild( new PicassoIconButton( "close", "Cancel the invite", "", cancel ) ).AddClass( "coedit-edge" );
			}
		}

		Label( "Players near you" );
		var nearby = _system.Nearby();
		var shown = 0;
		for ( int i = 0; i < nearby.Count; i++ )
		{
			var c = nearby[i];
			var steam = c.SteamId.ToString();
			if ( mine is not null && mine.Invited.Contains( steam ) ) continue;
			shown++;
			var row = Row( c.DisplayName ?? "", Color.Transparent );
			System.Action invite = () => Invite( steam );
			row.AddChild( new PicassoButton( "Invite", "ghost", invite ) ).AddClass( "coedit-edge-button" );
		}
		if ( shown == 0 ) Help( "Nobody is near you. Players within a few steps can be invited." );

		if ( mine is not null && !mine.IsEmpty )
		{
			var foot = AddChild<Sandbox.UI.Panel>( "coedit-foot" );
			System.Action end = () => _system.End();
			foot.AddChild( new PicassoButton( "End", "secondary", end ) ).Tooltip = "Everyone else leaves; your character keeps what was made";
		}
	}

	void Invite( string steam )
	{
		_system.Invite( steam, _feature, why =>
		{
			if ( why != "" ) PicassoToasts.Show( this, why, "error", "", null );
		} );
	}

	static string Holds( PicassoCoEditSession s, string steam, long clock )
	{
		for ( int i = 0; i < s.LockParts.Count; i++ )
			if ( s.LockHolders[i] == steam && s.LockEnds[i] >= clock ) return s.LockParts[i];
		return "";
	}

	void Help( string words ) => AddChild( new Sandbox.UI.Label( words ) ).AddClass( "coedit-help" );

	void Label( string words ) => AddChild( new Sandbox.UI.Label( words ) ).AddClass( "coedit-label" );

	Sandbox.UI.Panel Row( string name, Color colour )
	{
		var row = AddChild<Sandbox.UI.Panel>( "coedit-row" );
		var mark = row.AddChild<Sandbox.UI.Panel>( "coedit-mark" );
		if ( colour.a > 0f ) mark.Style.BackgroundColor = colour;
		else mark.AddClass( "empty" );
		var label = row.AddChild( new Sandbox.UI.Label( name ) );
		label.AddClass( "coedit-row-name" );
		PicassoText.Clip( label );
		return row;
	}
}
