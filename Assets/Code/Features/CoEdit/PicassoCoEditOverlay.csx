/// <summary>
/// Co-editing over the game and the menu (its own <c>ScreenPanel</c>, above the menu): invites to answer (top centre,
/// "Ann invites you to paint their character with them." with Accept, Decline and a block icon), short news lines
/// ("You're no longer editing with Ann."), and the other members' names, in their colour, beside their cursor rings
/// with the part they hold under the name. Made on the first invite or news, kept after.
/// </summary>
public sealed class PicassoCoEditOverlay : PanelComponent
{
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string StyleSheetPath = "/Code/Features/CoEdit/PicassoCoEdit.scss";
	const float SaySeconds = 5f;

	PicassoCoEditSystem _system;
	Sandbox.UI.Panel _invites;
	Sandbox.UI.Label _news;
	Sandbox.UI.Panel _tags;
	// Made in OnTreeFirstBuilt: a field initialiser can't name Sandbox.UI.Panel here (Panel is this component's member)
	List<Sandbox.UI.Panel> _tagPanels;
	List<Sandbox.UI.Label> _tagNames;
	List<Sandbox.UI.Label> _tagParts;
	int _shownChanges = -1;
	float _saidAt = -100f;
	bool _newsShown;

	/// <summary>The overlay, made when missing (null in the editor's own scene).</summary>
	public static PicassoCoEditOverlay Ensure( Scene scene )
	{
		if ( scene is null || scene.IsEditor ) return null;
		var found = scene.GetAllComponents<PicassoCoEditOverlay>().FirstOrDefault();
		if ( found is not null ) return found;
		var screen = new GameObject( true, "Picasso co-edit" );
		screen.Flags = screen.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		screen.NetworkMode = NetworkMode.Never;
		var panel = screen.AddComponent<ScreenPanel>();
		panel.ZIndex = 400;
		return screen.AddComponent<PicassoCoEditOverlay>();
	}

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		Panel.AddClass( "picasso-coedit-screen" );
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );
		_tagPanels = new List<Sandbox.UI.Panel>();
		_tagNames = new List<Sandbox.UI.Label>();
		_tagParts = new List<Sandbox.UI.Label>();
		_tags = Panel.AddChild<Sandbox.UI.Panel>( "coedit-tags" );
		var top = Panel.AddChild<Sandbox.UI.Panel>( "coedit-top" );
		_news = top.AddChild( new Sandbox.UI.Label( "" ) );
		_news.AddClass( "coedit-news" );
		_invites = top.AddChild<Sandbox.UI.Panel>( "coedit-invites" );
	}

	/// <summary>Shows a short line at the top for a few seconds.</summary>
	public void Say( string words )
	{
		if ( _news is null ) return;
		_news.Text = words ?? "";
		_saidAt = RealTime.Now;
		_newsShown = true;
		_news.SetClass( "shown", true );
	}

	/// <summary>A toast with an action (the owner's Undo of a guest's change); nothing before the overlay is built.</summary>
	public void Toast( string words, string actionLabel, System.Action action )
	{
		if ( _news is null ) return;
		PicassoToasts.Show( _news, words, "info", actionLabel, action );
	}

	protected override void OnUpdate()
	{
		if ( _invites is null ) return;
		_system ??= Scene.GetSystem<PicassoCoEditSystem>();
		if ( _system is null ) return;
		if ( _newsShown && RealTime.Now - _saidAt > SaySeconds )
		{
			_newsShown = false;
			_news.SetClass( "shown", false );
		}
		if ( _shownChanges != _system.Changes )
		{
			_shownChanges = _system.Changes;
			BuildInvites();
		}
		PlaceTags();
	}

	void BuildInvites()
	{
		_invites.DeleteChildren( true );
		var list = _system.Invites;
		for ( int i = 0; i < list.Count; i++ )
		{
			var invite = list[i];
			var owner = invite.Owner;
			var card = _invites.AddChild<Sandbox.UI.Panel>( "coedit-invite" );
			var words = card.AddChild( new Sandbox.UI.Label( invite.Words ) );
			words.AddClass( "coedit-invite-words" );
			var row = card.AddChild<Sandbox.UI.Panel>( "coedit-invite-row" );
			System.Action block = () => _system.Block( owner );
			row.AddChild( new PicassoIconButton( "ban", "Don't show their invites again", "", block ) );
			row.AddChild<Sandbox.UI.Panel>( "coedit-grow" );
			System.Action decline = () => _system.Decline( owner );
			row.AddChild( new PicassoButton( "Decline", "ghost", decline ) );
			System.Action accept = () => AcceptFrom( owner );
			row.AddChild( new PicassoButton( "Accept", "primary", accept ) );
		}
	}

	void AcceptFrom( string owner )
	{
		System.Action<string> answered = why =>
		{
			if ( why != "" ) Say( why );
		};
		_system.Accept( owner, answered );
	}

	// Names beside the other members' rings, where the camera sees them (labels kept and moved, not made per frame)
	void PlaceTags()
	{
		var presence = _system.Presence;
		var camera = Scene.Camera;
		var count = presence.Visible && camera is not null && camera.IsValid() ? presence.Peers.Count : 0;
		while ( _tagPanels.Count < count )
		{
			var tag = _tags.AddChild<Sandbox.UI.Panel>( "coedit-tag" );
			var name = tag.AddChild( new Sandbox.UI.Label( "" ) );
			name.AddClass( "coedit-tag-name" );
			var part = tag.AddChild( new Sandbox.UI.Label( "" ) );
			part.AddClass( "coedit-tag-part" );
			_tagPanels.Add( tag );
			_tagNames.Add( name );
			_tagParts.Add( part );
		}
		var scale = Panel.ScaleFromScreen;
		for ( int i = 0; i < _tagPanels.Count; i++ )
		{
			var tag = _tagPanels[i];
			if ( i >= count )
			{
				tag.SetClass( "shown", false );
				continue;
			}
			var peer = presence.Peers[i];
			var screen = camera.PointToScreenPixels( peer.At );
			var ahead = Vector3.Dot( peer.At - camera.WorldPosition, camera.WorldRotation.Forward ) > 0f;
			tag.SetClass( "shown", ahead );
			if ( !ahead ) continue;
			if ( _tagNames[i].Text != peer.Name ) _tagNames[i].Text = peer.Name;
			var part = peer.Part;
			if ( _tagParts[i].Text != part ) _tagParts[i].Text = part;
			_tagParts[i].SetClass( "empty", part == "" );
			_tagNames[i].Style.FontColor = peer.Colour;
			tag.Style.Left = Sandbox.UI.Length.Pixels( MathF.Round( screen.x * scale + 12f ) );
			tag.Style.Top = Sandbox.UI.Length.Pixels( MathF.Round( screen.y * scale - 10f ) );
		}
	}
}
