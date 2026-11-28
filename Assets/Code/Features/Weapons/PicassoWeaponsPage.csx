/// <summary>
/// The Weapons page in the menu's page frame (<see cref="PicassoPageFrame"/>: title, search, scrolling body, footer
/// with the primary action bottom right). Its first view, short and in reading order:
/// - the item (the weapon in your hands first, then your others and any you have skins for; a cosmetic opened from
///   elsewhere);
/// - Presets: a strip of preset cards first (hover tries one on, click uses it with Undo, right-click for more), and
///   "All presets" for the gallery;
/// - Skins: "As made" and yours (click to use; double-click to rename; ⋯ or right-click for Rename, Duplicate, Share
///   and code, Delete with Undo), a pager past 8; "New skin" is the footer's primary action;
/// - Whole weapon: colour and finish, pattern and motion folded away;
/// - Parts: each by name (click to paint it on its own, right-click for Copy, Paste, Reset);
/// - Effects (folded): your effects library to attach, at most four a skin;
/// - Finishes (folded): your own finishes, a new one, each opening its editor (and sharing as text).
/// The search filters every list and property. In 3D with the menu open: the part under the mouse is outlined; a click
/// opens it; the 3D right-click menu gets its actions. Every change shows at once and is kept as the skin's code; the
/// code icon opens the appearance code on the weapons.
/// </summary>
public sealed class PicassoWeaponsPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Weapons/PicassoWeaponsPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const float HoverSeconds = 0.06f;
	const int SkinsPerPage = 8;
	const int PresetStrip = 6;

	Scene _scene;
	PicassoWeaponSystem _system;
	string _key = "";
	bool _followHeld = true;
	string _view = "main";
	string _part = "";
	int _finishPick = -1;
	int _renaming = -1;
	int _skinPage;
	string _query = "";
	PicassoItemLook _look;
	PicassoItemPaint _copied;
	int _partsShown = -1;
	int _changesShown;
	float _hoveredAt;
	string _hovered = "";
	string _previewing = "";

	PicassoPageFrame _frame;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _skinsBox;
	Sandbox.UI.Panel _partsBox;
	Sandbox.UI.Panel _stripBox;
	PicassoPropertySection _skinsSection;
	PicassoPropertySection _partsSection;
	PicassoPropertySection _effectsSection;
	PicassoPropertySection _finishesSection;
	PicassoPager _skinPager;
	PicassoWeaponPaintEditor _editor;
	PicassoWeaponPresetGallery _gallery;
	PicassoWeaponCodeView _codeView;
	PicassoDropdown _openDropdown;
	PicassoButton _galleryUse;
	PicassoButton _galleryFork;
	List<Sandbox.UI.Panel> _skinRows = new List<Sandbox.UI.Panel>();
	List<string> _skinNames = new List<string>();
	List<Sandbox.UI.Panel> _listRows = new List<Sandbox.UI.Panel>();
	List<string> _listNames = new List<string>();

	public PicassoWeaponsPage( Scene scene )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoWeaponSystem>();
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-weapons" );

		_frame = AddChild( new PicassoPageFrame( "Weapons", "Search skins, parts and presets" ) );
		_body = _frame.Body;
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_frame.AddClose( fold );
		System.Action openCode = OpenCode;
		_frame.Tools.AddChild( new PicassoIconButton( "code", "Edit as code", "", openCode ) );
		System.Action<string> searched = query =>
		{
			_query = query;
			Filter();
		};
		_frame.SearchChanged = searched;

		World = new PicassoWorldInput();
		System.Action<string> pressed = Pressed;
		World.Pressed = pressed;
		System.Action<PicassoKey> key = Key;
		World.Key = key;
		System.Action<PicassoContextMenu> menu = WorldMenu;
		World.Menu = menu;

		_key = _system.Held;
		// The view you left (a part or a finish opens from the first view again) and the item's skin page
		var keptView = PicassoUiMemory.Get( "weapons/view", "main" );
		_view = keptView == "presets" || keptView == "code" ? keptView : "main";
		_skinPage = KeptSkinPage();
		Rebuild();
	}

	/// <summary>The page takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => this;

	/// <summary>Clicks, keys and the 3D context menu over the world (see the class notes).</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>Go back: an open view (a part, the gallery, a finish, the code) to the first view; false when it shows already.</summary>
	public bool Back()
	{
		if ( _renaming >= 0 )
		{
			_renaming = -1;
			Rebuild();
			return true;
		}
		if ( _view == "main" ) return false;
		Open( "main" );
		return true;
	}

	/// <summary>Shows the skins of item <paramref name="key"/> (a weapon's world model, or a cosmetic's clothing path).</summary>
	public void OpenSkins( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return;
		_key = key;
		_followHeld = key == _system.Held;
		_skinPage = KeptSkinPage();
		Open( "main" );
	}

	/// <summary>Opens the finish editor on your finish called <paramref name="name"/> (the finishes when it isn't one of yours).</summary>
	public void OpenFinish( string name )
	{
		var index = -1;
		for ( int i = 0; i < _system.FinishCount; i++ )
			if ( _system.FinishName( i ) == name ) index = i;
		if ( index >= 0 )
		{
			_finishPick = index;
			Open( "finish" );
			return;
		}
		Open( "main" );
		_finishesSection?.SetOpen( true );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_system.StopTryOn();
		_system.OutlineHeld( "" );
	}

	void Open( string view )
	{
		if ( _view == "presets" && view != "presets" ) _system.StopTryOn();
		_view = view;
		PicassoUiMemory.Set( "weapons/view", view == "presets" || view == "code" ? view : "main" );
		Rebuild();
	}

	void OpenPart( string part )
	{
		_part = part;
		Open( "part" );
	}

	// The page of this item's skins you were on last
	int KeptSkinPage() => PicassoUiMemory.GetNumber( "weapons/skins/" + _key, 0 );

	void OpenCode()
	{
		var code = _scene.GetSystem<PicassoAppearanceCodeSystem>();
		if ( code is not null ) code.Open( "weapons" );
	}

	// ---- Building

	void Rebuild()
	{
		_openDropdown = null;
		_editor = null;
		_gallery = null;
		_codeView = null;
		_skinsBox = null;
		_partsBox = null;
		_stripBox = null;
		_skinsSection = null;
		_partsSection = null;
		_effectsSection = null;
		_finishesSection = null;
		_skinRows.Clear();
		_skinNames.Clear();
		_listRows.Clear();
		_listNames.Clear();
		_body.DeleteChildren( true );
		_frame.Footer.DeleteChildren( true );
		_look = _system.SkinLook( _key, _system.ActiveSkin( _key ) );
		_changesShown = _system.Changes;

		if ( _key == "" )
		{
			_frame.Title = "Weapons";
			ItemRow();
			Empty( "weapon", "Nothing in your hands", "Hold a weapon to skin it, or pick one above." );
			return;
		}

		if ( _view == "part" ) BuildPart();
		else if ( _view == "presets" ) BuildPresets();
		else if ( _view == "finish" ) BuildFinish();
		else if ( _view == "code" ) BuildCode();
		else BuildMain();
		Filter();
	}

	void BuildMain()
	{
		_frame.Title = _system.WeaponName( _key );
		ItemRow();
		var refusal = _system.Refusal( _key );
		if ( refusal != "" ) Hint( _body, "Others here don't see it: " + refusal ).AddClass( "warning" );

		var presets = Section( "Presets", true );
		_stripBox = presets.Content.AddChild<Sandbox.UI.Panel>( "preset-strip" );
		ShowStrip();
		System.Action all = () => Open( "presets" );
		presets.Content.AddChild( new PicassoButton( "All presets", "ghost", all ) );

		_skinsSection = Section( "Skins", true );
		_skinsBox = _skinsSection.Content.AddChild<Sandbox.UI.Panel>( "skin-rows" );
		_skinPager = _skinsSection.Content.AddChild( new PicassoPager() );
		System.Action<int> turned = page =>
		{
			_skinPage = page;
			ShowSkins();
		};
		_skinPager.Changed = turned;
		ShowSkins();

		var whole = Section( Cosmetic ? "Whole item" : "Whole weapon", true );
		_editor = whole.Content.AddChild( new PicassoWeaponPaintEditor( _look.Whole, _system.FinishNames(), _system.PatternNames(), _system.MotionNames() ) );
		Hook( _editor, "" );

		_partsSection = Section( "Parts", true );
		_partsBox = _partsSection.Content.AddChild<Sandbox.UI.Panel>( "part-rows" );
		ShowParts();

		_effectsSection = Section( "Effects", false );
		ShowEffects();

		_finishesSection = Section( "Your finishes", false );
		ShowFinishes();

		System.Action make = NewSkin;
		_frame.Footer.AddChild( new PicassoButton( "New skin", "primary", make ) );
	}

	bool Cosmetic => _key.EndsWith( ".clothing" ) || _key.Contains( "clothes" );

	void ItemRow()
	{
		var row = _body.AddChild( new PicassoPropertyRow( Cosmetic ? "Item" : "Weapon", "weapon" ) );
		var weapons = row.AddDropdown();
		var known = _system.KnownWeapons();
		if ( _key != "" && !known.Contains( _key ) ) known.Insert( 0, _key );
		foreach ( var key in known )
			weapons.Add( key, _system.WeaponName( key ) + (key == _system.Held ? " (in hand)" : "") );
		weapons.Set( _key, false );
		weapons.Default = _system.Held;
		System.Action<string> pick = key =>
		{
			_key = key;
			_followHeld = key == _system.Held;
			_skinPage = KeptSkinPage();
			Open( "main" );
		};
		weapons.Changed = pick;
		weapons.Opened = Opened;
	}

	// ---- Presets strip

	void ShowStrip()
	{
		if ( _stripBox is null || !_stripBox.IsValid() ) return;
		_stripBox.DeleteChildren( true );
		var shown = 0;
		foreach ( var preset in _system.Presets.Matching( "", _query ) )
		{
			if ( shown >= PresetStrip ) break;
			StripCard( preset );
			shown++;
		}
		if ( shown == 0 ) Hint( _stripBox, "No presets match \u201c" + _query + "\u201d." );
	}

	void StripCard( PicassoItemPreset preset )
	{
		var name = preset.Name;
		var card = _stripBox.AddChild<Sandbox.UI.Panel>( "strip-card" );
		card.Tooltip = name + "\n" + preset.About + "\nClick to use, right-click for more";
		card.TooltipClass = "picasso-tooltip";
		var swatch = card.AddChild<Sandbox.UI.Panel>( "strip-swatch" );
		var look = _system.LookFor( _system.PresetSkinSource( name ) );
		swatch.Style.BackgroundColor = ColourOf( MainColour( look ) );
		if ( preset.Animated ) swatch.AddClass( "moving" );
		card.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "strip-name" );

		System.Action enter = () =>
		{
			_previewing = name;
			_system.TryOn( _key, _system.PresetSkinSource( name ) );
		};
		System.Action leave = () =>
		{
			if ( _previewing != name ) return;
			_previewing = "";
			_system.StopTryOn();
		};
		card.AddEventListener( "onmouseover", enter );
		card.AddEventListener( "onmouseout", leave );
		System.Action use = () => UsePreset( name );
		card.AddEventListener( "onclick", use );
		System.Action menu = () => PresetMenu( name );
		card.AddEventListener( "onrightclick", menu );
	}

	void PresetMenu( string name )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action use = () => UsePreset( name );
		System.Action fork = () =>
		{
			var preset = _system.Presets.Find( name );
			_system.StopTryOn();
			var index = _system.ForkPreset( _key, name );
			if ( index < 0 || preset is null ) return;
			if ( preset.Kind == PicassoItemPreset.FinishKind ) OpenFinishIndex( index );
			else
			{
				_system.UseSkin( _key, index );
				Open( "code" );
			}
		};
		System.Action gallery = () => Open( "presets" );
		menu.Add( "check", "Use", "Click", true, "", use );
		menu.Add( "code", "Edit code", "", true, "", fork );
		menu.Add( "preview", "All presets", "", true, "", gallery );
	}

	// Puts a preset on the item, with an Undo that puts back what was in use
	void UsePreset( string name )
	{
		_previewing = "";
		_system.StopTryOn();
		var active = _system.ActiveSkin( _key );
		var activeSource = _system.SkinSource( _key, active );
		var count = _system.SkinCount( _key );
		var used = _system.UsePreset( _key, name );
		if ( used < 0 )
		{
			PicassoToasts.Show( this, "No room for another skin on this item (32 at most)", "error", "", null );
			return;
		}
		var added = _system.SkinCount( _key ) > count;
		var key = _key;
		System.Action undo = () =>
		{
			if ( added ) _system.DeleteSkin( key, used );
			else if ( active >= 0 ) _system.SetSkinSource( key, active, activeSource );
			_system.UseSkin( key, active );
			Rebuild();
		};
		PicassoToasts.Show( this, name + " is on the " + _system.WeaponName( _key ), "ok", "Undo", undo );
		Rebuild();
	}

	// ---- Skins

	void ShowSkins()
	{
		if ( _skinsBox is null || !_skinsBox.IsValid() ) return;
		_skinsBox.DeleteChildren( true );
		_skinRows.Clear();
		_skinNames.Clear();
		var active = _system.ActiveSkin( _key );
		var matching = new List<int>();
		for ( int i = 0; i < _system.SkinCount( _key ); i++ )
			if ( _query == "" || _system.SkinName( _key, i ).ToLowerInvariant().Contains( _query ) ) matching.Add( i );

		var pages = (matching.Count + SkinsPerPage - 1) / SkinsPerPage;
		_skinPage = Math.Clamp( _skinPage, 0, Math.Max( 0, pages - 1 ) );
		if ( _query == "" ) PicassoUiMemory.SetNumber( "weapons/skins/" + _key, _skinPage );
		_skinPager.Set( _skinPage, pages );

		if ( _query == "" || "original".Contains( _query ) || "as made".Contains( _query ) ) SkinRow( -1, "Original", active == -1 );
		var end = Math.Min( matching.Count, (_skinPage + 1) * SkinsPerPage );
		for ( int at = _skinPage * SkinsPerPage; at < end; at++ ) SkinRow( matching[at], _system.SkinName( _key, matching[at] ), active == matching[at] );
		if ( _system.SkinCount( _key ) == 0 && _query == "" ) Hint( _skinsBox, "No skins yet: pick a preset, change a colour below, or make a new one." );
		else if ( matching.Count == 0 && _query != "" ) Hint( _skinsBox, "No skins match \u201c" + _query + "\u201d." );
		_skinsSection?.SetClass( "has-match", matching.Count > 0 );
	}

	void SkinRow( int index, string name, bool on )
	{
		var row = _skinsBox.AddChild<Sandbox.UI.Panel>( "list-row" );
		row.SetClass( "selected", on );
		var check = row.AddChild<Sandbox.UI.Panel>( "row-mark" );
		if ( on ) PicassoIcons.Add( check, "check" );
		// The original: the plain model's own picture, always first; its menu has only Use original
		if ( index < 0 )
		{
			row.AddClass( "original" );
			row.AddChild<Sandbox.UI.Panel>( "original-picture" ).Style.SetBackgroundImage( PicassoWeaponOriginal.Picture( _key ) );
			row.Tooltip = "The " + (Cosmetic ? "cosmetic" : "weapon") + " as made: no skin, effects or paint. Your skins are kept.";
			row.TooltipClass = "picasso-tooltip";
			System.Action originalMenu = () => OriginalMenu();
			row.AddEventListener( "onrightclick", originalMenu );
		}

		if ( index >= 0 && index == _renaming )
		{
			var entry = row.AddChild( new Sandbox.UI.TextEntry() );
			entry.AddClass( "picasso-field" );
			entry.Text = name;
			System.Action<Sandbox.UI.PanelEvent> done = e =>
			{
				if ( _renaming != index ) return;
				_renaming = -1;
				_system.RenameSkin( _key, index, entry.Text );
				ShowSkins();
			};
			entry.AddEventListener( "onsubmit", done );
			entry.AddEventListener( "onblur", done );
			entry.Focus();
			return;
		}

		row.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "row-text" );
		if ( on ) row.AddChild( new Sandbox.UI.Label( "In use" ) ).AddClass( "row-value" );
		System.Action use = () =>
		{
			_system.UseSkin( _key, index );
			Rebuild();
		};
		row.AddEventListener( "onclick", use );
		if ( index < 0 ) return;

		System.Action rename = () =>
		{
			_renaming = index;
			ShowSkins();
		};
		row.AddEventListener( "ondoubleclick", rename );
		System.Action menu = () => SkinMenu( index );
		row.AddEventListener( "onrightclick", menu );
		var more = row.AddChild( new PicassoIconButton( "more", "More for " + name, "Right-click", menu ) );
		more.AddClass( "row-more" );
		_skinRows.Add( row );
		_skinNames.Add( name );
	}

	void NewSkin()
	{
		var index = _system.CreateSkin( _key, "Skin " + (_system.SkinCount( _key ) + 1) );
		if ( index < 0 )
		{
			PicassoToasts.Show( this, "No room for another skin on this item (32 at most)", "error", "", null );
			return;
		}
		_system.UseSkin( _key, index );
		_skinPage = index / SkinsPerPage;
		_renaming = index;
		Rebuild();
	}

	void SkinMenu( int index )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var key = _key;
		menu.AddHeading( _system.SkinName( key, index ) );
		System.Action use = () =>
		{
			_system.UseSkin( key, index );
			Rebuild();
		};
		System.Action rename = () =>
		{
			_renaming = index;
			ShowSkins();
		};
		System.Action duplicate = () =>
		{
			var copy = _system.DuplicateSkin( key, index );
			if ( copy < 0 ) PicassoToasts.Show( this, "No room for another skin on this item (32 at most)", "error", "", null );
			Rebuild();
		};
		System.Action code = () =>
		{
			_system.UseSkin( key, index );
			Open( "code" );
		};
		System.Action copyPaint = () => _copied = Copy( _system.SkinLook( key, index ).Whole );
		System.Action pastePaint = () =>
		{
			var look = _system.SkinLook( key, index );
			look.Whole.CopyLook( _copied );
			_system.SetSkinLook( key, index, look );
			Rebuild();
		};
		System.Action remove = () => DeleteSkin( index );
		System.Action original = () =>
		{
			PicassoWeaponOriginal.Use( _system, key, this );
			Rebuild();
		};
		menu.Add( "check", "Use", "Click", true, "", use );
		menu.Add( "restore", "Use original", "", _system.ActiveSkin( key ) >= 0, "The original is in use", original );
		menu.Add( "edit", "Rename", "Double-click", true, "", rename );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.Add( "copy", "Copy paint", "", true, "", copyPaint );
		menu.Add( "paste", "Paste paint", "", _copied is not null, "Copy a paint first", pastePaint );
		menu.Add( "code", "Code and sharing", "", true, "", code );
		var choice = key + "|" + index;
		var kind = Cosmetic ? "cosmetic-skin" : "skin";
		System.Action publish = () => Publish( kind, choice );
		var offline = PicassoWorkshopSystem.OfflineWhy();
		menu.Add( "upload", "Publish to the workshop", "", offline == "", offline, publish );
		menu.AddSeparator();
		menu.Add( "delete", "Delete", "Del", true, "", remove );
	}

	// Right-click on the original's card
	void OriginalMenu()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var key = _key;
		menu.AddHeading( "Original" );
		System.Action original = () =>
		{
			PicassoWeaponOriginal.Use( _system, key, this );
			Rebuild();
		};
		menu.Add( "restore", "Use original", "Click", _system.ActiveSkin( key ) >= 0, "The original is in use", original );
	}

	// Deletes a skin at once, with an Undo that puts it back where it was
	void DeleteSkin( int index )
	{
		var key = _key;
		var name = _system.SkinName( key, index );
		var source = _system.SkinSource( key, index );
		var wasActive = _system.ActiveSkin( key ) == index;
		_system.DeleteSkin( key, index );
		System.Action undo = () =>
		{
			_system.RestoreSkin( key, index, name, source, wasActive );
			Rebuild();
		};
		PicassoToasts.Show( this, "Deleted " + name, "info", "Undo", undo );
		Rebuild();
	}

	// ---- Parts

	void ShowParts()
	{
		if ( _partsBox is null || !_partsBox.IsValid() ) return;
		_partsBox.DeleteChildren( true );
		var names = _system.PartNames( _key );
		_partsShown = names.Count;
		if ( names.Count == 0 )
		{
			Hint( _partsBox, _system.PartsReady( _key ) ? "This one is painted whole." : "Finding its parts\u2026" );
			return;
		}

		foreach ( var name in names )
		{
			var part = name;
			var row = _partsBox.AddChild<Sandbox.UI.Panel>( "list-row" );
			var own = _look.Find( part );
			var painted = own is not null && !own.IsEmpty;
			var dot = row.AddChild<Sandbox.UI.Panel>( "row-mark" );
			if ( painted && own.Colour != "" ) dot.AddChild<Sandbox.UI.Panel>( "row-dot" ).Style.BackgroundColor = ColourOf( own.Colour );
			else if ( painted ) dot.AddChild<Sandbox.UI.Panel>( "row-dot" );
			row.AddChild( new Sandbox.UI.Label( part ) ).AddClass( "row-text" );
			row.AddChild( new Sandbox.UI.Label( painted ? Describe( own ) : "Follows the whole" ) ).AddClass( "row-value" );
			PicassoIcons.Add( row, "chevron-right" ).AddClass( "row-chevron" );
			System.Action open = () => OpenPart( part );
			row.AddEventListener( "onclick", open );
			System.Action menu = () => PartMenu( part );
			row.AddEventListener( "onrightclick", menu );
			System.Action hover = () => { if ( _key == _system.Held ) _system.OutlineHeld( part ); };
			row.AddEventListener( "onmouseover", hover );
			_listRows.Add( row );
			_listNames.Add( part );
		}
	}

	static string Describe( PicassoItemPaint paint )
	{
		var words = new List<string>();
		if ( paint.Finish != "" ) words.Add( paint.Finish );
		if ( paint.Pattern != "" ) words.Add( paint.Pattern );
		if ( paint.Motion != "" ) words.Add( paint.Motion );
		if ( words.Count == 0 && paint.Colour != "" ) words.Add( paint.Colour.ToUpperInvariant() );
		return string.Join( ", ", words );
	}

	void BuildPart()
	{
		_frame.Title = _part;
		Hint( _body, "Painted over the whole " + (Cosmetic ? "item" : "weapon") + ": what you leave unset follows it." );
		var paint = _look.Part( _part );
		if ( paint is null )
		{
			Hint( _body, "This skin paints " + PicassoItemLook.MaxParts + " parts already." );
			return;
		}
		_editor = _body.AddChild( new PicassoWeaponPaintEditor( paint, _system.FinishNames(), _system.PatternNames(), _system.MotionNames() ) );
		Hook( _editor, _part );
		System.Action reset = () =>
		{
			var before = Copy( paint );
			paint.Reset();
			Commit();
			_editor.Show();
			System.Action undo = () =>
			{
				paint.CopyLook( before );
				Commit();
				_editor?.Show();
			};
			PicassoToasts.Show( this, _part + " follows the whole again", "info", "Undo", undo );
		};
		_frame.Footer.AddChild( new PicassoButton( "Reset part", "secondary", reset ) );
		System.Action done = () => Open( "main" );
		_frame.Footer.AddChild( new PicassoButton( "Done", "primary", done ) );
	}

	void PartMenu( string part )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		FillPartMenu( menu, part );
	}

	void FillPartMenu( PicassoContextMenu menu, string part )
	{
		menu.AddHeading( part );
		System.Action open = () => OpenPart( part );
		System.Action copy = () =>
		{
			var own = _look.Find( part );
			_copied = own is null ? new PicassoItemPaint() : Copy( own );
		};
		System.Action paste = () =>
		{
			var paint = _look.Part( part );
			if ( paint is null ) return;
			paint.CopyLook( _copied );
			Commit();
			Rebuild();
		};
		System.Action reset = () =>
		{
			var paint = _look.Find( part );
			if ( paint is null ) return;
			paint.Reset();
			Commit();
			Rebuild();
		};
		menu.Add( "colour", "Paint this part", "Click", true, "", open );
		menu.Add( "copy", "Copy paint", "", true, "", copy );
		menu.Add( "paste", "Paste paint", "", _copied is not null, "Copy a paint first", paste );
		menu.Add( "reset", "Reset part", "", _look.Find( part ) is not null, "It follows the whole already", reset );
	}

	// ---- Effects

	void ShowEffects()
	{
		var section = _effectsSection;
		var skin = _system.ActiveSkin( _key );
		var library = _system.LibraryEffects();
		if ( library.Count == 0 )
		{
			Hint( section.Content, "Your effects library is empty: make one in Effects, then attach it here." );
			return;
		}
		Hint( section.Content, "They run on the weapon while the skin is in use: at most " + PicassoItemLook.MaxEffects + " a skin." );
		var attached = skin >= 0 ? _system.SkinEffects( _key, skin ) : new List<string>();
		foreach ( var name in library )
		{
			var effect = name;
			var row = section.Add( new PicassoPropertyRow( effect, "effect" ) );
			var toggle = row.AddToggle();
			toggle.Set( attached.Contains( effect ), false );
			System.Action<bool> changed = on => ToggleEffect( effect, on, toggle );
			toggle.Changed = changed;
		}
	}

	void ToggleEffect( string effect, bool on, PicassoToggle toggle )
	{
		var skin = EnsureSkin();
		if ( skin < 0 ) return;
		if ( !on )
		{
			_system.DetachEffect( _key, skin, effect );
			return;
		}
		if ( _system.AttachEffect( _key, skin, effect ) ) return;
		toggle.Set( false, false );
		PicassoToasts.Show( this, "A skin runs at most " + PicassoItemLook.MaxEffects + " effects: turn one off first", "error", "", null );
	}

	// ---- Finishes

	void ShowFinishes()
	{
		var section = _finishesSection;
		if ( _system.FinishCount == 0 ) Hint( section.Content, "None yet: make a finish of your own (like gold), use it on any part, publish it." );
		for ( int i = 0; i < _system.FinishCount; i++ )
		{
			var index = i;
			var finish = _system.Finish( i );
			var row = section.Content.AddChild<Sandbox.UI.Panel>( "list-row" );
			var mark = row.AddChild<Sandbox.UI.Panel>( "row-mark" );
			mark.AddChild<Sandbox.UI.Panel>( "row-dot" ).Style.BackgroundColor = ColourOf( finish.Colour );
			row.AddChild( new Sandbox.UI.Label( finish.Name ) ).AddClass( "row-text" );
			row.AddChild( new Sandbox.UI.Label( finish.Base ) ).AddClass( "row-value" );
			PicassoIcons.Add( row, "chevron-right" ).AddClass( "row-chevron" );
			System.Action open = () => OpenFinishIndex( index );
			row.AddEventListener( "onclick", open );
			System.Action menu = () => FinishMenu( index );
			row.AddEventListener( "onrightclick", menu );
			_listRows.Add( row );
			_listNames.Add( finish.Name );
		}
		System.Action make = () =>
		{
			var index = _system.CreateFinish( "My finish" );
			if ( index < 0 )
			{
				PicassoToasts.Show( this, "You have the most finishes already (" + PicassoItemSkinLibrary.MaxFinishes + ")", "error", "", null );
				return;
			}
			OpenFinishIndex( index );
		};
		section.Content.AddChild( new PicassoButton( "New finish", "ghost", make ) );
	}

	void OpenFinishIndex( int index )
	{
		_finishPick = index;
		Open( "finish" );
	}

	void FinishMenu( int index )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( _system.FinishName( index ) );
		System.Action open = () => OpenFinishIndex( index );
		System.Action duplicate = () =>
		{
			var copy = _system.DuplicateFinish( index );
			if ( copy >= 0 ) OpenFinishIndex( copy );
		};
		System.Action remove = () => DeleteFinish( index );
		menu.Add( "edit", "Edit", "Click", true, "", open );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		var finishChoice = index.ToString();
		System.Action publishFinish = () => Publish( "finish", finishChoice );
		var finishOffline = PicassoWorkshopSystem.OfflineWhy();
		menu.Add( "upload", "Publish to the workshop", "", finishOffline == "", finishOffline, publishFinish );
		menu.AddSeparator();
		menu.Add( "delete", "Delete", "Del", true, "", remove );
	}

	void DeleteFinish( int index )
	{
		var finish = _system.Finish( index );
		if ( finish is null ) return;
		_system.DeleteFinish( index );
		System.Action undo = () =>
		{
			_system.RestoreFinish( index, finish );
			Rebuild();
		};
		PicassoToasts.Show( this, "Deleted " + finish.Name, "info", "Undo", undo );
		Open( "main" );
	}

	void BuildFinish()
	{
		var finish = _system.Finish( _finishPick );
		if ( finish is null )
		{
			Open( "main" );
			return;
		}
		_frame.Title = finish.Name;
		Hint( _body, "Your finish: every skin naming it, on any item, shows each change at once." );
		var editor = _body.AddChild( new PicassoWeaponFinishEditor( _system, _finishPick ) );
		System.Action renamed = () => _frame.Title = _system.FinishName( _finishPick );
		editor.Renamed = renamed;

		var share = _body.AddChild( new PicassoPropertySection( "Share", false ) );
		Hint( share.Content, "Select it all and copy it: the finish as text to give anyone." );
		var export = share.Content.AddChild( new Sandbox.UI.TextEntry() );
		export.AddClass( "picasso-field" );
		export.AddClass( "share-text" );
		export.Multiline = true;
		export.Text = _system.ExportFinish( _finishPick );
		var importRow = share.Content.AddChild<Sandbox.UI.Panel>( "share-import" );
		var import = importRow.AddChild( new Sandbox.UI.TextEntry() );
		import.AddClass( "picasso-field" );
		import.Placeholder = "Paste a finish to add it";
		var answer = Hint( share.Content, "" );
		System.Action take = () =>
		{
			var before = _system.FinishCount;
			var taken = _system.ImportFinish( import.Text ?? "" );
			answer.Text = taken < 0 ? "That isn't a finish, or you have the most already." : _system.FinishCount > before ? "Added \u201c" + _system.FinishName( taken ) + "\u201d." : "You have it already: \u201c" + _system.FinishName( taken ) + "\u201d.";
		};
		importRow.AddChild( new PicassoButton( "Import", "secondary", take ) );

		var index = _finishPick;
		System.Action remove = () => DeleteFinish( index );
		_frame.Footer.AddChild( new PicassoButton( "Delete", "destructive", remove ) );
		var choice = index.ToString();
		System.Action publish = () => Publish( "finish", choice );
		var publishButton = _frame.Footer.AddChild( new PicassoButton( "Publish", "secondary", publish ) );
		var offline = PicassoWorkshopSystem.OfflineWhy();
		if ( offline != "" ) publishButton.SetEnabled( false, offline );
		System.Action done = () => Open( "main" );
		_frame.Footer.AddChild( new PicassoButton( "Done", "primary", done ) );
	}

	// ---- Gallery, code

	void BuildPresets()
	{
		_frame.Title = "Presets";
		_gallery = _body.AddChild( new PicassoWeaponPresetGallery( _system, _key ) );
		_gallery.Search( _query );
		System.Action<string> used = name =>
		{
			PicassoToasts.Show( this, name + " is on the " + _system.WeaponName( _key ), "ok", "", null );
			Open( "main" );
		};
		_gallery.Used = used;
		System.Action<int> skinForked = index =>
		{
			_system.UseSkin( _key, index );
			Open( "code" );
		};
		_gallery.SkinForked = skinForked;
		System.Action<int> finishForked = OpenFinishIndex;
		_gallery.FinishForked = finishForked;

		System.Action fork = () => _gallery.Fork( _gallery.Picked );
		_galleryFork = _frame.Footer.AddChild( new PicassoButton( "Edit code", "secondary", fork ) );
		System.Action use = () => _gallery.Use( _gallery.Picked );
		_galleryUse = _frame.Footer.AddChild( new PicassoButton( "Use", "primary", use ) );
		System.Action picked = ShowGalleryFooter;
		_gallery.PickChanged = picked;
		ShowGalleryFooter();
	}

	void ShowGalleryFooter()
	{
		var picked = _gallery is not null && _gallery.Picked != "";
		_galleryUse?.SetEnabled( picked, "Pick a preset first" );
		_galleryFork?.SetEnabled( picked, "Pick a preset first" );
	}

	void BuildCode()
	{
		var skin = _system.ActiveSkin( _key );
		if ( skin < 0 )
		{
			_frame.Title = "Code";
			Empty( "code", "As made has no code", "Use or make a skin first: its code shows here." );
			return;
		}
		_frame.Title = _system.SkinName( _key, skin );
		_codeView = _body.AddChild( new PicassoWeaponCodeView( _system, _key, skin ) );
		System.Action changed = () => _look = _system.SkinLook( _key, _system.ActiveSkin( _key ) );
		_codeView.Changed = changed;
		System.Action apply = () =>
		{
			if ( _codeView is not null ) _codeView.Apply();
		};
		_frame.Footer.AddChild( new PicassoButton( "Apply code", "primary", apply ) );
	}

	// ---- Editing

	void Hook( PicassoWeaponPaintEditor editor, string part )
	{
		System.Action changed = Commit;
		editor.Changed = changed;
		editor.Opened = Opened;
		System.Action<PicassoPropertyRow> rowMenu = RowMenu;
		editor.RowMenu = rowMenu;
	}

	// A row's Copy, Paste, Reset (a value travels as text between rows of one kind)
	string _rowCopied = "";
	string _rowCopiedKind = "";

	void RowMenu( PicassoPropertyRow row )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( row.Title );
		System.Action copy = () =>
		{
			_rowCopied = row.Value;
			_rowCopiedKind = row.Kind;
		};
		System.Action paste = () => row.Paste( _rowCopied );
		System.Action reset = () => row.Reset();
		var canCopy = row.Slider is not null || row.Dropdown is not null || row.Toggle is not null;
		menu.Add( "copy", "Copy", "", canCopy, "Pick the value instead", copy );
		menu.Add( "paste", "Paste", "", canCopy && _rowCopiedKind == row.Kind && _rowCopied != "", "Copy a value of this kind first", paste );
		menu.Add( "reset", "Reset", "Double-click", row.IsChanged, "It is at its default", reset );
	}

	// The look edited, written as the skin's code; a first change on "As made" starts a new skin
	void Commit()
	{
		var skin = EnsureSkin();
		if ( skin < 0 ) return;
		_system.SetSkinLook( _key, skin, _look );
		if ( _view == "main" && _partsBox is not null ) ShowParts();
	}

	// The skin in use, made (and used) when the item is as made; -1 when it has no room
	int EnsureSkin()
	{
		var skin = _system.ActiveSkin( _key );
		if ( skin >= 0 ) return skin;
		skin = _system.CreateSkin( _key, "Skin " + (_system.SkinCount( _key ) + 1) );
		if ( skin < 0 )
		{
			PicassoToasts.Show( this, "No room for another skin on this item (32 at most)", "error", "", null );
			return -1;
		}
		_system.UseSkin( _key, skin );
		ShowSkins();
		return skin;
	}

	static PicassoItemPaint Copy( PicassoItemPaint paint )
	{
		var copy = new PicassoItemPaint();
		copy.CopyLook( paint );
		return copy;
	}

	// One dropdown open at a time: the other one is the one the mouse isn't over (panels can't be compared)
	void Opened( PicassoDropdown dropdown )
	{
		if ( _openDropdown is not null && _openDropdown.IsValid() && !_openDropdown.HasHovered ) _openDropdown.Close();
		_openDropdown = dropdown;
	}

	// ---- Publishing: the workshop's publish wizard on that skin or finish (the menu switches to the workshop)

	void Publish( string kind, string choice )
	{
		var menu = _scene.GetAllComponents<PicassoMenu>().FirstOrDefault();
		if ( menu is null ) return;
		menu.OpenPublish( kind, choice );
	}

	// ---- Search

	void Filter()
	{
		if ( _view == "presets" )
		{
			_gallery?.Search( _query );
			return;
		}
		if ( _view != "main" && _view != "part" )
		{
			_editor?.Filter( _query );
			return;
		}
		ShowStrip();
		ShowSkins();
		for ( int i = 0; i < _listRows.Count; i++ ) _listRows[i].SetClass( "hidden", _query != "" && !_listNames[i].ToLowerInvariant().Contains( _query ) );
		_editor?.Filter( _query );
		if ( _query != "" )
		{
			_partsSection?.SetOpen( true );
			_finishesSection?.SetOpen( true );
		}
	}

	// ---- The weapon in 3D

	void Pressed( string button )
	{
		var camera = _scene.Camera;
		if ( camera is null || button != "left" ) return;
		var ray = camera.ScreenPixelToRay( Mouse.Position );
		if ( !_system.HitsHeld( ray ) ) return;

		_key = _system.Held;
		_followHeld = true;
		var part = _system.HeldPartAt( ray );
		if ( part != "" ) OpenPart( part );
		else Open( "main" );
	}

	// The 3D right-click menu over the held weapon: the part's own actions
	void WorldMenu( PicassoContextMenu menu )
	{
		var camera = _scene.Camera;
		if ( camera is null || _system.Held == "" ) return;
		var part = _system.HeldPartAt( camera.ScreenPixelToRay( Mouse.Position ) );
		if ( part == "" ) return;
		_key = _system.Held;
		if ( _view != "main" && _view != "part" ) Open( "main" );
		FillPartMenu( menu, part );
	}

	void Key( PicassoKey key )
	{
		if ( _view == "presets" && _gallery is not null && !key.Ctrl && _gallery.Key( key.Button ) )
		{
			key.Used = true;
			return;
		}
		if ( _view == "main" && _skinPager is not null && !key.Ctrl && _skinPager.Key( key.Button ) ) key.Used = true;
	}

	public override void Tick()
	{
		base.Tick();

		// The page follows the weapon in your hands until you pick another
		var held = _system.Held;
		if ( _followHeld && held != "" && held != _key )
		{
			_key = held;
			_view = _view == "part" || _view == "code" ? "main" : _view;
			Rebuild();
		}
		else if ( _view == "main" && _system.Changes != _changesShown && !HasFocusedField() )
		{
			// Skins changed elsewhere (the 3D menu, the workshop, the code): show them again
			_changesShown = _system.Changes;
			ShowSkins();
		}

		if ( _view == "main" && _partsShown == 0 && _system.PartsReady( _key ) && _system.PartCount( _key ) > 0 ) ShowParts();
		Hover();
	}

	bool HasFocusedField() => _renaming >= 0;

	// The part under the mouse outlined on the weapon (the open part while the mouse is over the page), a few times a second
	void Hover()
	{
		if ( _key != _system.Held ) return;
		if ( RealTime.Now - _hoveredAt < HoverSeconds ) return;
		_hoveredAt = RealTime.Now;

		var hovered = "";
		var camera = _scene.Camera;
		if ( !HasHovered && camera is not null ) hovered = _system.HeldPartAt( camera.ScreenPixelToRay( Mouse.Position ) );
		var shown = hovered != "" ? hovered : _view == "part" ? _part : "";
		if ( shown == _hovered ) return;
		_hovered = shown;
		_system.OutlineHeld( shown );
	}

	// ---- Small pieces

	PicassoPropertySection Section( string title, bool open )
	{
		return _body.AddChild( new PicassoPropertySection( title, open ) );
	}

	static Sandbox.UI.Label Hint( Sandbox.UI.Panel parent, string text )
	{
		var hint = parent.AddChild( new Sandbox.UI.Label( text ) );
		hint.AddClass( "picasso-hint" );
		return hint;
	}

	void Empty( string icon, string title, string text )
	{
		var empty = _body.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		PicassoIcons.Add( empty, icon ).AddClass( "empty-icon" );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
	}

	string MainColour( PicassoItemLook look )
	{
		if ( look is null ) return "#888888";
		if ( look.Whole.Colour != "" ) return look.Whole.Colour;
		var finish = _system.FindFinish( look.Whole.Finish );
		if ( finish is not null ) return finish.Colour;
		return look.Whole.Motion != "" ? "#21918c" : "#888888";
	}

	static Color ColourOf( string hex )
	{
		var colour = PicassoColours.Parse( hex );
		return colour.HasValue ? colour.Value : Color.Gray;
	}
}
