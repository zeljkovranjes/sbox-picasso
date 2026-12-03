/// <summary>
/// Who may change the scene you work in (a popover under its icon; the scene's owner and the host only): its name,
/// then one choice in plain words (invited players, everyone, or nobody else), and the players here to invite. Each
/// change goes to the host at once. The World is the host's: only the host invites players to change the map.
/// </summary>
public sealed class PicassoScenesPeople : Sandbox.UI.Panel
{
	PicassoScenesSystem _system;
	PicassoSceneShare _share;

	public static void Open( Sandbox.UI.Panel anchor, PicassoScenesSystem system )
	{
		var share = system.Shares.Find( system.Working );
		if ( share is null ) return;
		var popover = PicassoPopover.Below( anchor );
		popover.AddChild( new PicassoScenesPeople( system, share ) );
	}

	public PicassoScenesPeople( PicassoScenesSystem system, PicassoSceneShare share )
	{
		_system = system;
		_share = PicassoSceneShare.Read( share.Write() );
		StyleSheet.Load( "/Code/Features/Scenes/PicassoScenes.scss" );
		AddClass( "scenes-people" );
		var world = share.Id == PicassoScenesHost.WorldId;
		AddChild( new Sandbox.UI.Label( world ? "World" : "Scene" ) ).AddClass( "scenes-title" );
		if ( !world )
		{
			var name = AddChild( new PicassoTextField() );
			name.AddClass( "picasso-field" );
			name.Text = _share.Name;
			name.MaxLength = PicassoSceneRules.MostName;
			System.Action rename = () =>
			{
				var text = PicassoSceneRules.CleanName( name.Text );
				if ( text == "" || text == _share.Name ) return;
				_share.Name = text;
				Send();
			};
			name.AddEventListener( "onsubmit", rename );
			name.AddEventListener( "onblur", rename );
		}

		AddChild( new Sandbox.UI.Label( "Who may change it" ) ).AddClass( "scenes-label" );
		var who = AddChild( new PicassoSegmented() );
		who.Add( "invited", "Invited", "", "You and the players you invite" );
		if ( !world ) who.Add( "everyone", "Everyone", "", "Everyone on this server" );
		who.Add( "me", "Only me", "", "Nobody else, even if invited" );
		who.Set( _share.Closed ? "me" : _share.Open ? "everyone" : "invited", false );
		System.Action<string> pick = value =>
		{
			_share.Open = value == "everyone";
			_share.Closed = value == "me";
			Send();
		};
		who.Changed = pick;

		AddChild( new Sandbox.UI.Label( "Invite" ) ).AddClass( "scenes-label" );
		var list = AddChild<Sandbox.UI.Panel>( "scenes-people-list picasso-scroll" );
		var any = false;
		foreach ( var c in Connection.All )
		{
			var steam = c.SteamId.ToString();
			if ( steam == _share.Owner ) continue;
			any = true;
			var row = list.AddChild<Sandbox.UI.Panel>( "scenes-person" );
			var label = row.AddChild( new Sandbox.UI.Label( c.DisplayName ?? steam ) );
			label.AddClass( "scenes-row-name" );
			PicassoText.Clip( label );
			var toggle = row.AddChild( new PicassoToggle() );
			toggle.Set( _share.Members.Contains( steam ), false );
			string id = steam;
			string shown = c.DisplayName ?? "";
			System.Action<bool> invite = on => { Invite( id, shown, on ); };
			toggle.Changed = invite;
		}
		if ( !any ) list.AddChild( new Sandbox.UI.Label( "Nobody else is here yet." ) ).AddClass( "scenes-help" );
	}

	void Invite( string steam, string name, bool on )
	{
		var at = _share.Members.IndexOf( steam );
		if ( on && at < 0 && _share.Members.Count < PicassoSceneShare.MostMembers )
		{
			_share.Members.Add( steam );
			_share.Names.Add( PicassoSceneRules.CleanName( name ) );
		}
		if ( !on && at >= 0 )
		{
			_share.Members.RemoveAt( at );
			if ( at < _share.Names.Count ) _share.Names.RemoveAt( at );
		}
		Send();
	}

	void Send()
	{
		System.Action<string> told = answer =>
		{
			var f = PicassoSceneText.Fields( answer );
			if ( PicassoSceneText.Get( f, "r" ) != "ok" ) PicassoToasts.Show( this, PicassoSceneText.Get( f, "t" ), "error", "", null );
		};
		_system.Send( "op=scene.set;id=" + PicassoSceneText.Escape( _share.Id ) + ";share=" + PicassoSceneText.Escape( _share.Write() ) + ";", told );
	}
}
