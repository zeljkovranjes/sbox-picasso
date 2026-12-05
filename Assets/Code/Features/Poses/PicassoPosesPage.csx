/// <summary>
/// The Poses window (a <see cref="PicassoWindow"/> in the menu's window host; the page itself is a full-screen,
/// mouse-transparent host). Browse: a search field and the tabs Emotes (moves that play), Poses (held still), Mine
/// (poses you made for this character) and Animations (your custom animations), over a grid of cards with pictures
/// (made one at a time) and a footer: the count, the pager, Stop, and the primary New pose (New animation on its tab).
/// A click plays or holds a card; right-click or More: Play, Hold a frame, Favourite, Put on the wheel, Edit a copy,
/// and for yours Rename, Publish, Delete (with Undo). The title bar: photo mode, In play (hide the weapon, the wheel's
/// key, photo mode's key), Undo, Redo, close. Edit pose goes one level deeper in the same window: the editor's panel
/// (<see cref="PicassoPoseEditorPanel"/>) with Use pose and Save pose at the bottom right, while you bend your
/// character in the 3D view beside the window (<see cref="PicassoPoseEditor"/>).
/// </summary>
public sealed class PicassoPosesPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Poses/PicassoPoses.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string WindowPath = "picasso/poses-window.json";
	const string TabMemory = "poses/tab";
	const string PageMemory = "poses/page";
	// The narrowest a card may be, the grid's gap and its padding top and bottom (PicassoPoses.scss), px at 1080p
	const float CardLeast = 124f;
	const float CardGap = 8f;
	const float GridPadding = 32f;
	// A card's height until one is laid out and measured, and a picture's least height (the stylesheet's; FitPage makes
	// pictures taller to fill the grid); at most this many rows a page
	const float CardHeight = 162f;
	const float PictureHeight = 112f;
	const int MostRows = 5;

	Scene _scene;
	PicassoPoseSystem _poses;
	PicassoWindow _window;
	Sandbox.UI.Panel _searchField;
	Sandbox.UI.Panel _editTools;
	Sandbox.UI.Panel _browseFoot;
	PicassoTextField _search;
	PicassoSegmented _tabs;
	Sandbox.UI.Panel _grid;
	Sandbox.UI.Label _count;
	PicassoPager _pager;
	PicassoButton _stop;
	PicassoButton _primary;
	Sandbox.UI.Panel _editBody;
	Sandbox.UI.Panel _editFoot;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	PicassoIconButton _settings;
	PicassoGridFit _fit = new PicassoGridFit( CardLeast, CardGap );
	// The cards a page now (as many whole rows as the grid holds, as many a row as the grid fit makes), the first card
	// shown and its picture (measured for the rows that fit), its height with the picture at the stylesheet's, and the
	// pictures' height that makes the rows reach the grid's bottom (0 until laid out)
	int _perPage = 12;
	Sandbox.UI.Panel _firstCard;
	Sandbox.UI.Panel _firstPicture;
	float _cardHeight;
	float _pictureHeight;
	PicassoPoseThumbs _thumbs = new PicassoPoseThumbs();
	PicassoPoseEditor _editor;
	PicassoPoseEditorPanel _editorPanel;
	bool _closeEditorWanted;
	List<Sandbox.UI.Panel> _waiting = new List<Sandbox.UI.Panel>();
	List<string> _waitingKeys = new List<string>();
	List<PicassoEmote> _waitingEmotes = new List<PicassoEmote>();
	List<PicassoPoseFile> _waitingPoses = new List<PicassoPoseFile>();
	// Animation cards whose picture is still being made, and their animations
	List<Sandbox.UI.Panel> _waitingAnimations = new List<Sandbox.UI.Panel>();
	List<string> _waitingAnimationIds = new List<string>();
	string _tab = "emotes";
	string _query = "";
	string _searchShown = "";
	int _page;
	int _shownChanges = -1;
	int _shownAnimations = -1;
	bool _rebuildWanted;

	public PicassoPosesPage( Scene scene )
	{
		_scene = scene;
		_poses = scene.GetSystem<PicassoPoseSystem>();
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-poses-host" );
		_editor = new PicassoPoseEditor( scene, _poses );

		_window = AddChild( new PicassoWindow( "Poses", WindowPath, 600f, 440f, 680f, 680f, true ) );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_window.AddClose( fold );
		System.Action photo = () => PicassoPhotoMode.Open( _scene );
		_window.Tools.AddChild( new PicassoIconButton( "camera", "Photo mode", PicassoMenuKeyName.Label( _poses.Prefs.PhotoKey ), photo ) );
		System.Action settings = OpenSettings;
		_settings = _window.Tools.AddChild( new PicassoIconButton( "settings", "In play: weapon and keys", "", settings ) );
		System.Action undo = Undo;
		_undo = _window.Tools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = Redo;
		_redo = _window.Tools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );

		// The strip: the editor's tools while editing, else the tabs and the search (last: pushed right)
		_editTools = _window.Strip.AddChild<Sandbox.UI.Panel>( "pose-tools hidden" );
		_tabs = _window.Strip.AddChild( new PicassoSegmented() );
		_tabs.AddClass( "poses-tabs" );
		_tabs.Add( "emotes", "Emotes", "", "Moves that play" );
		_tabs.Add( "poses", "Poses", "", "Held still" );
		_tabs.Add( "mine", "Mine", "", "Poses you made for this character" );
		_tabs.Add( "animations", "Animations", "", "Your custom animations" );
		_tab = PicassoUiMemory.Get( TabMemory, "emotes" );
		if ( _tab != "poses" && _tab != "mine" && _tab != "animations" ) _tab = "emotes";
		_tabs.Set( _tab, false );
		System.Action<string> picked = value =>
		{
			_tab = value;
			_page = 0;
			PicassoUiMemory.Set( TabMemory, value );
			PicassoUiMemory.SetNumber( PageMemory, 0 );
			_rebuildWanted = true;
		};
		_tabs.Changed = picked;
		_searchField = _window.Strip.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( _searchField, "search" );
		_search = _searchField.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search";

		// The body, edge to edge: the grid, or the editor's panel (each scrolls with 16 inside)
		var root = _window.Body;
		root.AddClass( "picasso-poses" );
		root.AddClass( "flush" );
		_grid = root.AddChild<Sandbox.UI.Panel>( "pose-grid picasso-scroll" );
		_editBody = root.AddChild<Sandbox.UI.Panel>( "poses-edit-body picasso-scroll hidden" );

		// The footer: the count and pager at the left, Stop and the primary at the right; the editor's own while editing
		_browseFoot = _window.Footer.AddChild<Sandbox.UI.Panel>( "poses-foot" );
		_count = _browseFoot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "poses-count" );
		_pager = _browseFoot.AddChild( new PicassoPager() );
		System.Action<int> turned = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( PageMemory, page );
			_rebuildWanted = true;
		};
		_pager.Changed = turned;
		_browseFoot.AddChild<Sandbox.UI.Panel>( "pose-foot-spacer" );
		System.Action stop = StopAll;
		_stop = _browseFoot.AddChild( new PicassoButton( "Stop", "secondary", stop ) );
		System.Action create = Create;
		_primary = _browseFoot.AddChild( new PicassoButton( "New pose", "primary", create ) );
		_editFoot = _window.Footer.AddChild<Sandbox.UI.Panel>( "poses-foot hidden" );

		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;
		System.Action<string> pressed = button =>
		{
			if ( !_editor.IsOpen ) return;
			var props = Props;
			if ( props is null || !props.Pressed( button ) ) _editor.Pressed( button );
		};
		World.Pressed = pressed;
		System.Action<string> released = button =>
		{
			if ( !_editor.IsOpen ) return;
			var props = Props;
			if ( props is null || !props.Released( button ) ) _editor.Released( button );
		};
		World.Released = released;
		System.Func<bool> busy = () => _editor.Busy || (Props is not null && Props.Busy);
		World.Busy = busy;

		_page = PicassoUiMemory.GetNumber( PageMemory, 0 );
		Rebuild();
	}

	/// <summary>The window (the menu frames your character beside it).</summary>
	public PicassoWindow Window => _window;

	/// <summary>How far (pixels) the camera moves your character to stand beside the window.</summary>
	public float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Set by the menu: opens the workshop's publish wizard for saved pose <c>index</c>.</summary>
	public System.Action<int> Publish { get; set; }

	/// <summary>Clicks over your character (the editor's) and keys.</summary>
	public PicassoWorldInput World { get; private set; }

	// The editor's props, while editing
	PicassoPoseScene Props => _editorPanel is not null && _editorPanel.IsValid() ? _editorPanel.Props : null;

	PicassoAnimationSystem Animations => _scene.GetSystem<PicassoAnimationSystem>();

	/// <summary>Opens the editor on <paramref name="start"/> (null: what your character shows now).</summary>
	public void EditPose( PicassoPoseFile start, int savedIndex )
	{
		if ( _poses is null ) return;
		var why = _editor.WhyNot;
		if ( why != "" )
		{
			PicassoToasts.Show( this, why, "error", "", null );
			return;
		}
		_editor.Open( start );
		_window.Title = start is not null && savedIndex >= 0 ? "Edit " + start.Name : "New pose";
		ShowEditing( true );
		_editBody.DeleteChildren( true );
		System.Action done = () => _closeEditorWanted = true;
		_editorPanel = _editBody.AddChild( new PicassoPoseEditorPanel( _scene, _poses, _editor, _thumbs, _editTools, _editFoot, start, savedIndex, done ) );
	}

	// Editing or browsing: what the strip, body and footer show
	void ShowEditing( bool editing )
	{
		_editTools.SetClass( "hidden", !editing );
		_tabs.SetClass( "hidden", editing );
		_searchField.SetClass( "hidden", editing );
		_grid.SetClass( "hidden", editing );
		_editBody.SetClass( "hidden", !editing );
		_browseFoot.SetClass( "hidden", editing );
		_editFoot.SetClass( "hidden", !editing );
	}

	/// <summary>Escape: the editor first (its drag or joint, then the editor itself).</summary>
	public bool Back()
	{
		if ( !_editor.IsOpen ) return false;
		if ( _editor.Picked >= 0 || _editor.Busy ) return _editor.Key( EscapeKey() );
		CloseEditor();
		return true;
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_editor.Destroy();
		_thumbs.Destroy();
		// The animation cards' pictures made here go with the page (kept on disk: read back next time)
		if ( _scene is not null && _scene.IsValid() ) Animations?.ReleasePictures();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _poses is null ) return;
		var body = _poses.Body;
		_thumbs.Step( _poses, body );
		ShowUndo();
		if ( _editor.IsOpen )
		{
			_editor.Tick();
			if ( _closeEditorWanted || !_editor.IsOpen ) CloseEditor();
			return;
		}
		_fit.Fit( _grid, "pose-card" );
		FitPage();
		FillWaiting();
		var text = _search.Text ?? "";
		if ( text != _searchShown )
		{
			_searchShown = text;
			_query = text.Trim().ToLowerInvariant();
			_page = 0;
			_rebuildWanted = true;
		}
		var animations = Animations;
		var animationChanges = animations is not null ? animations.Changes : 0;
		if ( _rebuildWanted || _poses.Changes != _shownChanges || animationChanges != _shownAnimations ) Rebuild();
	}

	// Undo and Redo: the editor's while it is open, what you play and save otherwise
	void ShowUndo()
	{
		var canUndo = _editor.IsOpen ? _editor.History.CanUndo : _poses.CanUndo;
		var canRedo = _editor.IsOpen ? _editor.History.CanRedo : _poses.CanRedo;
		if ( _undo.HasClass( "disabled" ) == canUndo ) _undo.SetEnabled( canUndo, "Nothing to undo" );
		if ( _redo.HasClass( "disabled" ) == canRedo ) _redo.SetEnabled( canRedo, "Nothing to redo" );
	}

	void CloseEditor()
	{
		_closeEditorWanted = false;
		var props = Props;
		if ( props is not null ) props.Clear();
		_editor.Close();
		_editorPanel = null;
		_editBody.DeleteChildren( true );
		_editFoot.DeleteChildren( true );
		_editTools.DeleteChildren( true );
		_window.Title = "Poses";
		ShowEditing( false );
		_rebuildWanted = true;
	}

	void Undo()
	{
		if ( _editor.IsOpen ) _editor.Undo();
		else if ( _poses.Undo() ) _rebuildWanted = true;
	}

	void Redo()
	{
		if ( _editor.IsOpen ) _editor.Redo();
		else if ( _poses.Redo() ) _rebuildWanted = true;
	}

	void StopAll()
	{
		_poses.Stop();
		var animations = Animations;
		if ( animations is not null ) animations.Stop();
	}

	// The footer's primary: a new pose, or a new animation on its tab
	void Create()
	{
		if ( _tab != "animations" )
		{
			EditPose( null, -1 );
			return;
		}
		var animations = Animations;
		if ( animations is not null ) animations.OpenEditor( "" );
	}

	void OnKey( PicassoKey key )
	{
		if ( _editor.IsOpen )
		{
			if ( key.Ctrl && key.Button == "z" )
			{
				Undo();
				key.Used = true;
				return;
			}
			if ( key.Ctrl && key.Button == "y" )
			{
				Redo();
				key.Used = true;
				return;
			}
			var props = Props;
			if ( (props is not null && props.Key( key )) || _editor.Key( key ) ) key.Used = true;
			return;
		}
		if ( key.Ctrl && key.Button == "z" )
		{
			Undo();
			key.Used = true;
			return;
		}
		if ( key.Ctrl && key.Button == "y" )
		{
			Redo();
			key.Used = true;
			return;
		}
		if ( _pager.Key( key.Button ) ) key.Used = true;
	}

	static PicassoKey EscapeKey()
	{
		var key = new PicassoKey();
		key.Button = "escape";
		return key;
	}

	// ------------------------------------------------------------------ building

	// The grid and the footer for the tab, page and search (the bar stays: the search keeps the keyboard)
	void Rebuild()
	{
		_rebuildWanted = false;
		if ( _editor.IsOpen || _poses is null ) return;
		// Animation pictures nothing asks for again by the end of the build are freed
		var animations = Animations;
		animations?.HoldPictures();
		_grid.DeleteChildren( true );
		_firstCard = null;
		_firstPicture = null;
		_grid.SetClass( "empty", false );
		_waiting.Clear();
		_waitingKeys.Clear();
		_waitingEmotes.Clear();
		_waitingPoses.Clear();
		_waitingAnimations.Clear();
		_waitingAnimationIds.Clear();
		_shownChanges = _poses.Changes;
		_shownAnimations = animations is not null ? animations.Changes : 0;

		var count = 0;
		var noun = "emotes";
		if ( _tab == "mine" )
		{
			count = MineCards();
			noun = "poses";
		}
		else if ( _tab == "animations" )
		{
			count = AnimationCards( animations );
			noun = "animations";
		}
		else
		{
			count = CatalogCards( _tab == "poses" );
			noun = _tab == "poses" ? "poses" : "emotes";
		}
		_count.Text = count == 1 ? "1 " + noun.Substring( 0, noun.Length - 1 ) : count + " " + noun;
		var pages = Math.Max( 1, (count + _perPage - 1) / _perPage );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
		animations?.SweepPictures();

		var playing = _poses.State.IsActive || (animations is not null && animations.Playing != "");
		_stop.SetEnabled( playing, "Nothing plays" );
		if ( _tab == "animations" )
		{
			_primary.Text = "New animation";
			_primary.SetEnabled( animations is not null, "Custom animations aren't loaded" );
		}
		else
		{
			_primary.Text = "New pose";
			var why = _editor.WhyNot;
			_primary.SetEnabled( why == "", why );
		}
	}

	// As many whole rows as the grid's height holds (at least one, at most MostRows) of as many cards as its width takes,
	// so a page fills the grid and nothing scrolls: the height the rows leave over goes to the pictures, so no empty band
	// stays under the last row (a window at the most rows keeps its pictures no taller than wide). Sizing the window shows
	// more or fewer cards a page, the first card shown staying on the page shown.
	void FitPage()
	{
		if ( _fit.Columns <= 0 ) return;
		var scale = MathF.Max( _grid.ScaleToScreen, 0.01f );
		var height = _grid.Box.Rect.Height / scale;
		if ( height <= 0f ) return;
		// The card's height once measured, as it is with its picture at the stylesheet's height (a card made this frame
		// isn't laid out yet)
		var measured = _firstCard is not null && _firstCard.IsValid() ? _firstCard.Box.Rect.Height / scale : 0f;
		var measuredPicture = _firstPicture is not null && _firstPicture.IsValid() ? _firstPicture.Box.Rect.Height / scale : 0f;
		if ( measured > 0f && measuredPicture > 0f ) _cardHeight = measured - measuredPicture + PictureHeight;
		var card = _cardHeight > 0f ? _cardHeight : CardHeight;
		var rows = Math.Clamp( (int)((height - GridPadding + CardGap) / (card + CardGap)), 1, MostRows );
		// Less 2 screen pixels (at least 2 units) and a unit a row for the rounding to whole screen pixels (at 1760x990 the
		// rows came out a unit too tall without the last, and the grid scrolled)
		var left = height - GridPadding - rows * card - (rows - 1) * CardGap - MathF.Max( 2f, 2f / scale ) - rows;
		var picture = PictureHeight + MathF.Max( 0f, MathF.Floor( left / rows ) );
		if ( rows == MostRows ) picture = MathF.Min( picture, MathF.Max( PictureHeight, _fit.CardWidth ) );
		if ( MathF.Abs( picture - _pictureHeight ) >= 1f )
		{
			_pictureHeight = picture;
			foreach ( var child in _grid.Children )
				foreach ( var part in child.Children )
					if ( part.HasClass( "pose-picture" ) ) part.Style.Height = Sandbox.UI.Length.Pixels( picture );
		}
		var perPage = rows * _fit.Columns;
		if ( perPage == _perPage ) return;
		var first = _page * _perPage;
		_perPage = perPage;
		_page = first / perPage;
		PicassoUiMemory.SetNumber( PageMemory, _page );
		_rebuildWanted = true;
	}

	// The page that holds the last of `count` (kept in range)
	void ClampPage( int count )
	{
		_page = Math.Clamp( _page, 0, Math.Max( 0, (count - 1) / _perPage ) );
	}

	int CatalogCards( bool poses )
	{
		var all = _poses.Catalog.Matching( poses, _query );
		// Favourites first, the catalog's order otherwise
		var shown = new List<PicassoEmote>();
		foreach ( var emote in all )
			if ( _poses.Prefs.IsFavourite( emote.Id ) ) shown.Add( emote );
		foreach ( var emote in all )
			if ( !_poses.Prefs.IsFavourite( emote.Id ) ) shown.Add( emote );
		ClampPage( shown.Count );
		for ( int i = _page * _perPage; i < Math.Min( shown.Count, (_page + 1) * _perPage ); i++ ) EmoteCard( shown[i] );
		if ( shown.Count == 0 ) NothingMatches();
		return shown.Count;
	}

	int MineCards()
	{
		var library = _poses.Library;
		var shown = new List<int>();
		for ( int i = 0; i < library.Poses.Count; i++ )
			if ( _query == "" || library.Poses[i].Name.ToLowerInvariant().Contains( _query ) ) shown.Add( i );
		ClampPage( shown.Count );
		for ( int i = _page * _perPage; i < Math.Min( shown.Count, (_page + 1) * _perPage ); i++ ) SavedCard( shown[i] );
		if ( library.Poses.Count == 0 )
		{
			System.Action create = () => EditPose( null, -1 );
			Empty( "No poses yet", "Make one on your character, joint by joint.", "New pose", create );
		}
		else if ( shown.Count == 0 ) NothingMatches();
		return shown.Count;
	}

	int AnimationCards( PicassoAnimationSystem animations )
	{
		if ( animations is null )
		{
			Empty( "Animations aren't loaded", "Custom animations come with Picasso's animations feature.", "", null );
			return 0;
		}
		var saved = animations.Saved;
		var shown = new List<PicassoAnimationEntry>();
		foreach ( var entry in saved )
			if ( _query == "" || entry.Name.ToLowerInvariant().Contains( _query ) ) shown.Add( entry );
		ClampPage( shown.Count );
		for ( int i = _page * _perPage; i < Math.Min( shown.Count, (_page + 1) * _perPage ); i++ ) AnimationCard( animations, shown[i] );
		if ( saved.Count == 0 )
		{
			System.Action create = () => animations.OpenEditor( "" );
			Empty( "No animations yet", "Write one as code, then play it here.", "New animation", create );
		}
		else if ( shown.Count == 0 ) NothingMatches();
		return shown.Count;
	}

	void NothingMatches()
	{
		System.Action clear = () => _search.Text = "";
		Empty( "Nothing matches", "No name has \"" + _query + "\" in it.", "Clear search", clear );
	}

	// An empty state: what it is, why, and one way out
	void Empty( string heading, string why, string action, System.Action act )
	{
		var empty = _grid.AddChild<Sandbox.UI.Panel>( "poses-empty" );
		_grid.SetClass( "empty", true );
		empty.AddChild( new Sandbox.UI.Label( heading ) ).AddClass( "poses-empty-title" );
		empty.AddChild( new Sandbox.UI.Label( why ) ).AddClass( "picasso-hint" );
		if ( action != "" && act is not null ) empty.AddChild( new PicassoButton( action, "secondary", act ) );
	}

	void EmoteCard( PicassoEmote emote )
	{
		var id = emote.Id;
		var why = _poses.WhyNot( emote );
		var card = Card( "e:" + id, emote, null, emote.Name, emote.IsPose ? "" : emote.Kind == PicassoEmoteKind.Loop ? "Loops" : "Once" );
		card.SetClass( "playing", _poses.State.Emote == id );
		card.SetClass( "unavailable", why != "" );
		if ( why != "" ) card.Tooltip = why;
		if ( _poses.Prefs.IsFavourite( id ) ) PicassoIcons.Add( card, "star-filled" ).AddClass( "pose-favourite" );
		System.Action play = () =>
		{
			if ( why != "" ) PicassoToasts.Show( this, why, "error", "", null );
			else _poses.Play( id );
		};
		card.AddEventListener( "onclick", play );
		System.Action<Sandbox.UI.PanelEvent> right = e => EmoteMenu( emote );
		card.AddEventListener( "onrightclick", right );
		System.Action more = () => EmoteMenu( emote );
		card.AddChild( new PicassoIconButton( "more", "More", "Right-click", more ) ).AddClass( "pose-more" );
	}

	void SavedCard( int index )
	{
		var pose = _poses.Library.Poses[index];
		var card = Card( "m:" + index + ":" + PicassoPoseStore.Print( pose ), null, pose, pose.Name, pose.Props.Count > 0 ? pose.Props.Count + " props" : "" );
		card.SetClass( "playing", _poses.State.Pose is not null && _poses.State.Pose.Name == pose.Name );
		var missing = _poses.MissingMounts( Json.Serialize( pose ) );
		var why = missing.Count > 0 ? "You need these games mounted to use this pose: " + MountTitles( missing ) : "";
		if ( why != "" )
		{
			card.AddClass( "unavailable" );
			card.Tooltip = why;
		}
		System.Action use = () =>
		{
			if ( why != "" ) PicassoToasts.Show( this, why, "error", "", null );
			else _poses.UsePose( pose );
		};
		card.AddEventListener( "onclick", use );
		System.Action edit = () => EditPose( pose, index );
		card.AddEventListener( "ondoubleclick", edit );
		System.Action<Sandbox.UI.PanelEvent> right = e => SavedMenu( index );
		card.AddEventListener( "onrightclick", right );
		System.Action more = () => SavedMenu( index );
		card.AddChild( new PicassoIconButton( "more", "More", "Right-click", more ) ).AddClass( "pose-more" );
	}

	void AnimationCard( PicassoAnimationSystem animations, PicassoAnimationEntry entry )
	{
		var id = entry.Id;
		var card = _grid.AddChild<Sandbox.UI.Panel>( "pose-card" );
		// Your character posed at its most telling moment (made one at a time: filled in by FillWaiting), the length as
		// a small caption over it; the length alone when no picture can be made
		var picture = card.AddChild<Sandbox.UI.Panel>( "pose-picture animation" );
		SizePicture( card, picture );
		var length = picture.AddChild( new Sandbox.UI.Label( Length( entry.Seconds ) ) );
		length.AddClass( "pose-length" );
		var texture = animations.Picture( id );
		if ( texture is not null ) ShowAnimationPicture( picture, texture );
		else if ( !animations.PictureFailed( id ) )
		{
			picture.AddClass( "waiting" );
			_waitingAnimations.Add( picture );
			_waitingAnimationIds.Add( id );
		}
		var label = card.AddChild( new Sandbox.UI.Label( entry.Name ) );
		label.AddClass( "pose-name" );
		PicassoText.Clip( label );
		card.AddChild( new Sandbox.UI.Label( entry.Loop ? "Loops" : "Once" ) ).AddClass( "pose-kind" );
		var why = animations.WhyNot( id );
		card.SetClass( "playing", animations.Playing == id );
		card.SetClass( "unavailable", why != "" );
		if ( why != "" ) card.Tooltip = why;
		System.Action play = () =>
		{
			var refused = animations.Play( id );
			if ( refused != "" ) PicassoToasts.Show( this, refused, "error", "", null );
		};
		card.AddEventListener( "onclick", play );
		System.Action<Sandbox.UI.PanelEvent> right = e => AnimationMenu( animations, entry );
		card.AddEventListener( "onrightclick", right );
		System.Action more = () => AnimationMenu( animations, entry );
		card.AddChild( new PicassoIconButton( "more", "More", "Right-click", more ) ).AddClass( "pose-more" );
	}

	// A picture on an animation card: the length becomes its caption
	static void ShowAnimationPicture( Sandbox.UI.Panel picture, Texture texture )
	{
		picture.Style.SetBackgroundImage( texture );
		picture.RemoveClass( "waiting" );
		picture.AddClass( "pictured" );
	}

	// "4.2 s", "1 min 5 s"
	static string Length( float seconds )
	{
		if ( seconds < 60f ) return seconds.ToString( "0.0" ) + " s";
		var whole = (int)MathF.Round( seconds );
		return whole / 60 + " min " + whole % 60 + " s";
	}

	string MountTitles( List<string> mounts )
	{
		var titles = new List<string>();
		foreach ( var mount in mounts ) titles.Add( _poses.MountTitle( mount ) );
		return string.Join( ", ", titles );
	}

	Sandbox.UI.Panel Card( string key, PicassoEmote emote, PicassoPoseFile pose, string name, string kind )
	{
		var card = _grid.AddChild<Sandbox.UI.Panel>( "pose-card" );
		var picture = card.AddChild<Sandbox.UI.Panel>( "pose-picture" );
		SizePicture( card, picture );
		var texture = _thumbs.Get( key, emote, pose );
		if ( texture is not null ) picture.Style.SetBackgroundImage( texture );
		else
		{
			// Made later, one at a time: filled in by FillWaiting
			picture.AddClass( "waiting" );
			_waiting.Add( picture );
			_waitingKeys.Add( key );
			_waitingEmotes.Add( emote );
			_waitingPoses.Add( pose );
		}
		var label = card.AddChild( new Sandbox.UI.Label( name ) );
		label.AddClass( "pose-name" );
		PicassoText.Clip( label );
		// Every card has the kind line, empty or not, so all are as tall and FitPage's rows fit whatever a page holds
		card.AddChild( new Sandbox.UI.Label( kind ) ).AddClass( "pose-kind" );
		return card;
	}

	// A new card's picture at the height that fills the grid; the first card is the one measured
	void SizePicture( Sandbox.UI.Panel card, Sandbox.UI.Panel picture )
	{
		if ( _firstCard is null )
		{
			_firstCard = card;
			_firstPicture = picture;
		}
		if ( _pictureHeight > 0f ) picture.Style.Height = Sandbox.UI.Length.Pixels( _pictureHeight );
	}

	// Pictures made since the cards were built
	void FillWaiting()
	{
		for ( int i = _waiting.Count - 1; i >= 0; i-- )
		{
			if ( !_waiting[i].IsValid() )
			{
				Forget( i );
				continue;
			}
			var texture = _thumbs.Get( _waitingKeys[i], _waitingEmotes[i], _waitingPoses[i] );
			if ( texture is null ) continue;
			_waiting[i].Style.SetBackgroundImage( texture );
			_waiting[i].RemoveClass( "waiting" );
			Forget( i );
		}
		var animations = _waitingAnimations.Count > 0 ? Animations : null;
		for ( int i = _waitingAnimations.Count - 1; i >= 0 && animations is not null; i-- )
		{
			var id = _waitingAnimationIds[i];
			var texture = _waitingAnimations[i].IsValid() ? animations.Picture( id ) : null;
			var gone = !_waitingAnimations[i].IsValid() || animations.PictureFailed( id );
			if ( texture is not null ) ShowAnimationPicture( _waitingAnimations[i], texture );
			else if ( !gone ) continue;
			if ( gone && _waitingAnimations[i].IsValid() ) _waitingAnimations[i].RemoveClass( "waiting" );
			_waitingAnimations.RemoveAt( i );
			_waitingAnimationIds.RemoveAt( i );
		}
	}

	void Forget( int i )
	{
		_waiting.RemoveAt( i );
		_waitingKeys.RemoveAt( i );
		_waitingEmotes.RemoveAt( i );
		_waitingPoses.RemoveAt( i );
	}

	// ------------------------------------------------------------------ menus

	void EmoteMenu( PicassoEmote emote )
	{
		var id = emote.Id;
		var why = _poses.WhyNot( emote );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action play = () => _poses.Play( id );
		menu.Add( "play", emote.IsPose ? "Hold" : "Play", "Click", why == "", why, play );
		if ( !emote.IsPose )
		{
			System.Action<PicassoContextMenu> frames = sub =>
			{
				for ( int f = 1; f <= 4; f++ )
				{
					var at = f / 5f;
					System.Action hold = () => _poses.Hold( id, at );
					sub.Add( "pause", "Hold at " + (f * 20) + "%", "", why == "", why, hold );
				}
			};
			menu.AddSubmenu( "pause", "Hold a frame", frames );
		}
		var favourite = _poses.Prefs.IsFavourite( id );
		System.Action star = () => _poses.ToggleFavourite( id );
		menu.Add( favourite ? "star-filled" : "star-outline", favourite ? "Unfavourite" : "Favourite", "", true, "", star );
		System.Action<PicassoContextMenu> slots = sub => FillWheel( sub, id );
		menu.AddSubmenu( "loadout-wheel", "Put on the wheel", slots );
		System.Action edit = () =>
		{
			_poses.Play( id );
			EditPose( null, -1 );
		};
		menu.Add( "edit", "Edit a copy", "", why == "", why, edit );
	}

	void SavedMenu( int index )
	{
		var library = _poses.Library;
		if ( index < 0 || index >= library.Poses.Count ) return;
		var pose = library.Poses[index];
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action use = () => _poses.UsePose( pose );
		var missing = _poses.MissingMounts( Json.Serialize( pose ) );
		menu.Add( "play", "Use", "Click", missing.Count == 0, "You need these games mounted to use this pose", use );
		System.Action edit = () => EditPose( pose, index );
		menu.Add( "edit", "Edit", "Double-click", true, "", edit );
		var id = PicassoPosePrefs.SavedId( pose.Name );
		System.Action<PicassoContextMenu> slots = sub => FillWheel( sub, id );
		menu.AddSubmenu( "loadout-wheel", "Put on the wheel", slots );
		System.Action share = () =>
		{
			var publish = Publish;
			if ( publish is not null ) publish( index );
		};
		var offline = PicassoWorkshopSystem.OfflineWhy();
		menu.Add( "upload", "Publish to the workshop", "", offline == "", offline, share );
		System.Action delete = () =>
		{
			_poses.Delete( index );
			System.Action undo = () => _poses.Undo();
			PicassoToasts.Show( this, "Deleted " + pose.Name, "ok", "Undo", undo );
		};
		menu.Add( "delete", "Delete", "", true, "", delete );
	}

	void AnimationMenu( PicassoAnimationSystem animations, PicassoAnimationEntry entry )
	{
		var id = entry.Id;
		var why = animations.WhyNot( id );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action play = () =>
		{
			var refused = animations.Play( id );
			if ( refused != "" ) PicassoToasts.Show( this, refused, "error", "", null );
		};
		menu.Add( "play", "Play", "Click", why == "", why, play );
		System.Action edit = () => animations.OpenEditor( id );
		menu.Add( "code", "Edit as code", "", true, "", edit );
	}

	void FillWheel( PicassoContextMenu sub, string id )
	{
		for ( int slot = 0; slot < PicassoPosePrefs.WheelSlots; slot++ )
		{
			var at = slot;
			var now = _poses.Prefs.Wheel[slot];
			var emote = _poses.Catalog.Find( now );
			var said = now == "" ? "empty" : emote is not null ? emote.Name : PicassoPosePrefs.SavedName( now );
			System.Action put = () => _poses.SetWheel( at, id );
			sub.Add( "loadout-wheel", "Slot " + (slot + 1) + ": " + said, "", now != id, "It is there", put );
		}
	}

	// In play (the title bar's settings icon): hide the weapon, the wheel's key, photo mode's key
	void OpenSettings()
	{
		var popover = PicassoPopover.Below( _settings );
		popover.StyleSheet.Load( StyleSheetPath );
		popover.AddClass( "pose-settings" );
		popover.AddChild( new Sandbox.UI.Label( "In play" ) ).AddClass( "popover-title" );
		var hide = popover.AddChild( new PicassoPropertyRow( "Hide weapon", "toggle" ) );
		hide.SetTip( "While you emote or pose, your weapon is put away (others see it too)" );
		var toggle = hide.AddToggle();
		toggle.Default = true;
		toggle.Set( _poses.Prefs.HideWeapon, false );
		System.Action<bool> hidden = on => _poses.SetHideWeapon( on );
		toggle.Changed = hidden;

		var wheel = popover.AddChild( new PicassoPropertyRow( "Emote wheel key", "key" ) );
		wheel.SetTip( "Hold it in play for the wheel; let go over an emote to play it" );
		System.Func<string> wheelNow = () => _poses.Prefs.WheelKey;
		System.Action<string> wheelKey = value => _poses.SetWheelKey( value );
		wheel.AddControl( new PicassoPoseKeyField( wheelNow, wheelKey ) );

		var photo = popover.AddChild( new PicassoPropertyRow( "Photo mode key", "key" ) );
		photo.SetTip( "Opens and closes photo mode in play" );
		System.Func<string> photoNow = () => _poses.Prefs.PhotoKey;
		System.Action<string> photoKey = value => _poses.SetPhotoKey( value );
		photo.AddControl( new PicassoPoseKeyField( photoNow, photoKey ) );
	}
}
