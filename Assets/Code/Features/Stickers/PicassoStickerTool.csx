/// <summary>
/// The Stickers tool on the paint page (K): a picker of stock and your own stickers (material chips, pages of 12, each
/// picture asked for once when its page shows and drawn in the background, or read from disk), placing by a click on your body, a cosmetic or your weapon, and editing the
/// picked sticker: drag to move, R/Shift+R turn, [ ] size, M mirror, PageUp/PageDown layer, Delete, Ctrl+D, undo/redo,
/// and its right-click menu (material, effects, layer, duplicate, remove). Everything goes through
/// <see cref="PicassoStickerSystem"/> (its <see cref="PicassoStickerSystem.Editable"/> list): body and cosmetic
/// stickers are kept per character and sent to other players; one placed on the weapon in your hands goes into the
/// skin in use on it (a "Stickers" skin when it wears none), and that skin's stickers are picked and edited the same
/// way. Weapon stickers kept before skins carried them still edit where they are.
/// </summary>
public sealed class PicassoStickerTool : Sandbox.UI.Panel
{
	const int PerPage = 12;
	const float TurnStep = 15f;
	const float SizeStep = 1.1f;
	const float DefaultSize = 3f;
	// A click within this share of a sticker's size from its middle picks it instead of placing a new one
	const float PickReach = 0.6f;

	Scene _scene;
	PicassoStickerSystem _stickers;
	Sandbox.UI.Panel _chips;
	Sandbox.UI.Panel _grid;
	PicassoPager _pager;
	Sandbox.UI.Label _status;
	PicassoSlider _size;
	PicassoSlider _turn;
	PicassoSlider _wear;
	Sandbox.UI.Panel _editRow;
	List<Sandbox.UI.Panel> _chipPanels = new List<Sandbox.UI.Panel>();
	List<Sandbox.UI.Panel> _cells = new List<Sandbox.UI.Panel>();
	List<string> _cellNames = new List<string>();
	List<bool> _cellDrawn = new List<bool>();
	// The picture each cell shows or waits for (null: none), taken while its page shows (see PicassoStickerTextures.Use)
	List<PicassoStickerTexture> _cellPictures = new List<PicassoStickerTexture>();
	int _filter = -1;
	int _page;
	int _namesVersion = -1;
	int _selectedShown = -2;
	List<string> _names = new List<string>();

	/// <summary>The sticker a click places (a design name).</summary>
	public string Chosen { get; private set; } = "";

	/// <summary>The placed sticker being edited (its layer index), -1 for none.</summary>
	public int Selected { get; private set; } = -1;

	bool _dragging;
	// The held weapon the selection was made on: another weapon's skin stickers are other stickers
	string _editKey = "";

	public PicassoStickerTool( Scene scene )
	{
		_scene = scene;
		_stickers = scene.GetSystem<PicassoStickerSystem>();
		StyleSheet.Load( "/Code/Features/Stickers/PicassoStickers.scss" );
		AddClass( "sticker-tool" );

		var head = AddChild<Sandbox.UI.Panel>( "sticker-head" );
		head.AddChild( new Sandbox.UI.Label( "STICKERS" ) ).AddClass( "dock-type" );
		System.Action create = () => OpenEditor( "" );
		head.AddChild( new PicassoButton( "New sticker", "secondary", create ) );

		_chips = AddChild<Sandbox.UI.Panel>( "sticker-chips" );
		Chip( -1, "All" );
		for ( int m = 0; m < PicassoStickerMaterials.Count; m++ ) Chip( m, PicassoStickerMaterials.TitleOf( m ) );

		_grid = AddChild<Sandbox.UI.Panel>( "sticker-grid" );
		for ( int i = 0; i < PerPage; i++ )
		{
			var cell = _grid.AddChild<Sandbox.UI.Panel>( "sticker-cell" );
			int at = i;
			System.Action pick = () => Choose( at );
			cell.AddEventListener( "onclick", pick );
			cell.TooltipClass = "picasso-tooltip";
			_cells.Add( cell );
			_cellNames.Add( "" );
			_cellDrawn.Add( false );
			_cellPictures.Add( null );
		}

		_pager = AddChild( new PicassoPager() );
		System.Action<int> turned = page => { _page = page; Fill(); };
		_pager.Changed = turned;

		_editRow = AddChild<Sandbox.UI.Panel>( "sticker-edit" );
		_size = Slider( _editRow, "Size", PicassoStickerPlacement.MinSize, PicassoStickerPlacement.MaxSize, DefaultSize, "in", p => p.Size = _size.Value );
		_turn = Slider( _editRow, "Turn", -180f, 180f, 0f, "°", p => p.Turn = _turn.Value );
		_wear = Slider( _editRow, "Wear", 0f, 1f, 0f, "", p => p.Wear = _wear.Value );

		_status = AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "sticker-status" );

		// Stickers on the world (stuck with the toolgun's Picasso stickers mode): yours, the players you hid, the host's clear
		_worldRow = AddChild<Sandbox.UI.Panel>( "sticker-world" );
	}

	Sandbox.UI.Panel _worldRow;
	int _worldShown = -1;
	float _clearArmedAt = -10f;

	// The world row again when the world's stickers or the hidden players changed
	void ShowWorld()
	{
		var world = _scene.GetSystem<PicassoWorldStickerSystem>();
		if ( world is null || _worldRow is null ) return;
		var key = world.Changes * 4 + (world.MayClearAll ? 1 : 0) + (world.HiddenCount > 0 ? 2 : 0);
		if ( key == _worldShown ) return;
		_worldShown = key;
		_worldRow.DeleteChildren( true );
		_worldRow.AddChild( new Sandbox.UI.Label( "ON THE WORLD" ) ).AddClass( "dock-type" );
		var mine = world.CountOf( world.Me );
		var text = mine == 0 ? "None of yours. Stick them with the toolgun's Picasso stickers mode." : mine + " of yours, at most " + PicassoWorldStickerBook.MostPerPlayer + ". They go when you leave.";
		if ( world.HiddenCount > 0 ) text += " " + world.HiddenCount + (world.HiddenCount == 1 ? " player hidden." : " players hidden.");
		PicassoText.Clamp( _worldRow.AddChild( new Sandbox.UI.Label( text ) ), 2, 18f ).AddClass( "sticker-world-text" );
		var buttons = _worldRow.AddChild<Sandbox.UI.Panel>( "sticker-world-buttons" );
		System.Action clearMine = world.ClearMine;
		buttons.AddChild( new PicassoButton( "Clear yours", "secondary", clearMine ) ).SetEnabled( mine > 0, "You have none on the world" );
		if ( world.HiddenCount > 0 )
		{
			System.Action showAll = world.ShowAll;
			buttons.AddChild( new PicassoButton( "Show hidden", "ghost", showAll ) );
		}
		if ( world.MayClearAll )
		{
			// It can't be undone: the first click asks for a second within a few seconds
			System.Action clearAll = () =>
			{
				if ( RealTime.Now - _clearArmedAt < 4f && RealTime.Now >= _clearArmedAt )
				{
					_clearArmedAt = -10f;
					world.ClearAll();
					return;
				}
				_clearArmedAt = RealTime.Now;
				PicassoToasts.Show( this, "Click Clear everyone's again to take every player's stickers off the world", "info", "", null );
			};
			buttons.AddChild( new PicassoButton( "Clear everyone's", "destructive", clearAll ) ).SetEnabled( world.Stickers.Count > 0, "There are none on the world" );
		}
	}

	void Chip( int material, string title )
	{
		var chip = _chips.AddChild<Sandbox.UI.Panel>( "sticker-chip" );
		chip.AddChild( new Sandbox.UI.Label( title.ToUpperInvariant() ) );
		System.Action pick = () =>
		{
			_filter = material;
			_page = 0;
			_namesVersion = -1;
		};
		chip.AddEventListener( "onclick", pick );
		chip.SetClass( "active", material == _filter );
		_chipPanels.Add( chip );
	}

	PicassoSlider Slider( Sandbox.UI.Panel parent, string label, float min, float max, float initial, string unit, System.Action<PicassoStickerPlacement> apply )
	{
		var row = parent.AddChild<Sandbox.UI.Panel>( "sticker-slider" );
		row.AddChild( new Sandbox.UI.Label( label.ToUpperInvariant() ) ).AddClass( "dock-type" );
		var slider = row.AddChild( new PicassoSlider() );
		slider.Min = min;
		slider.Max = max;
		slider.Default = initial;
		slider.Unit = unit;
		slider.Decimals = 1;
		slider.Set( initial, false );
		var stepTaken = false;
		System.Action<float> changed = v =>
		{
			if ( _stickers is null || Selected < 0 || Selected >= _stickers.Editable.Placements.Count ) return;
			var p = _stickers.Editable.Placements[Selected].Copy();
			apply( p );
			// One undo step per slider grab: the first change of a run takes it
			_stickers.Edit( Selected, p, !stepTaken );
			stepTaken = true;
		};
		slider.Changed = changed;
		System.Action released = () => stepTaken = false;
		slider.AddEventListener( "onmouseup", released );
		return slider;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _stickers is null ) return;
		ShowWorld();
		for ( int i = 0; i < _chipPanels.Count; i++ ) _chipPanels[i].SetClass( "active", i - 1 == _filter );
		if ( _namesVersion != _stickers.Changes ) Refill();
		DrawPictures();
		// Another weapon in your hands: a skin sticker picked on the last one is gone
		if ( _editKey != _stickers.EditableKey )
		{
			_editKey = _stickers.EditableKey;
			if ( Selected >= _stickers.SkinStart ) Selected = -1;
		}

		if ( Selected >= _stickers.Editable.Placements.Count ) Selected = -1;
		var shownKey = Selected < 0 ? -1 : Selected * 1000 + _stickers.EditableVersion % 1000;
		if ( shownKey != _selectedShown )
		{
			_selectedShown = shownKey;
			ShowSelected();
		}
	}

	// The names for this filter, and the page holding them
	void Refill()
	{
		_namesVersion = _stickers.Changes;
		_names.Clear();
		foreach ( var name in _stickers.DesignNames() )
		{
			if ( _filter < 0 ) { _names.Add( name ); continue; }
			var design = _stickers.Designs.Named( name );
			if ( design is not null && design.Material == _filter ) _names.Add( name );
		}

		var pages = Math.Max( 1, ( _names.Count + PerPage - 1 ) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		_pager.Set( _page, pages );
		Fill();
	}

	// This page's pictures, asked for once each (the last cell first: the latest asked is drawn first, so they come in
	// reading order); those of the page before are let go
	void Fill()
	{
		for ( int i = PerPage - 1; i >= 0; i-- )
		{
			var at = _page * PerPage + i;
			var name = at < _names.Count ? _names[at] : "";
			_cellNames[i] = name;
			_cellDrawn[i] = false;
			_cells[i].SetClass( "empty", name == "" );
			_cells[i].SetClass( "loading", name != "" );
			_cells[i].SetClass( "chosen", name != "" && name == Chosen );
			_cells[i].Tooltip = name;
			_cells[i].Style.BackgroundImage = null;
			var was = _cellPictures[i];
			var design = name == "" ? null : _stickers.Designs.Named( name );
			_cellPictures[i] = design is null ? null : _stickers.Textures.Thumb( design );
			_stickers.Textures.Use( _cellPictures[i] );
			_stickers.Textures.Release( was );
		}
	}

	// Each picture shows once it is drawn
	void DrawPictures()
	{
		for ( int i = 0; i < PerPage; i++ )
		{
			var picture = _cellPictures[i];
			if ( _cellDrawn[i] || picture is null || !picture.Ready || picture.Colour is null ) continue;
			_cells[i].Style.BackgroundImage = picture.Colour;
			_cells[i].SetClass( "loading", false );
			_cellDrawn[i] = true;
		}
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _stickers is null ) return;
		for ( int i = 0; i < _cellPictures.Count; i++ )
		{
			_stickers.Textures.Release( _cellPictures[i] );
			_cellPictures[i] = null;
		}
	}

	void Choose( int cell )
	{
		var name = _cellNames[cell];
		if ( name == "" ) return;
		Chosen = name;
		for ( int i = 0; i < PerPage; i++ ) _cells[i].SetClass( "chosen", _cellNames[i] == Chosen );
		_selectedShown = -2;
		// A picked placed sticker becomes this one
		if ( Selected >= 0 && Selected < _stickers.Editable.Placements.Count )
		{
			var p = _stickers.Editable.Placements[Selected].Copy();
			p.Sticker = name;
			p.Packed = false;
			_stickers.Edit( Selected, p, true );
		}
	}

	void ShowSelected()
	{
		var has = Selected >= 0;
		_editRow.SetClass( "hidden", !has );
		if ( has )
		{
			var p = _stickers.Editable.Placements[Selected];
			_size.Set( p.Size, false );
			_turn.Set( p.Turn, false );
			_wear.Set( p.Wear, false );
		}

		var keys = "Drag to move, R turns, M mirrors, Delete removes";
		if ( !has )
			_status.Text = Chosen == "" ? "Pick a sticker, then click your character, a cosmetic or your weapon"
				: "Click to place " + Chosen + ". On your weapon it goes into the skin in use. Click a placed sticker to edit it";
		else if ( _stickers.OnSkin( Selected ) )
		{
			var skin = _stickers.EditedSkinName();
			var where = skin == "" ? "on your weapon's skin" : "on the skin " + skin;
			_status.Text = $"Sticker {Selected - _stickers.SkinStart + 1} of {_stickers.SkinCount} {where}. {keys}";
		}
		else _status.Text = $"Sticker {Selected + 1} of {_stickers.SkinStart}. {keys}";
	}

	// ---- The world: clicks, drags and keys the paint page passes on while this tool is on

	public PicassoStickerHit HitAt( Vector2 screen )
	{
		var camera = _scene.Camera;
		if ( _stickers is null || !camera.IsValid() ) return null;
		return _stickers.Placer.Hit( _scene, camera.ScreenPixelToRay( screen ) );
	}

	/// <summary>The placed sticker under a hit (the top one), -1 for none.</summary>
	public int PlacedAt( PicassoStickerHit hit )
	{
		if ( hit is null || _stickers is null ) return -1;
		var list = _stickers.Editable.Placements;
		for ( int i = list.Count - 1; i >= 0; i-- )
		{
			var p = list[i];
			if ( p.Target != hit.Target || ( p.Target != PicassoStickerPlacement.TargetBody && !PicassoStickerWearer.SamePath( p.Key, hit.Key ) ) ) continue;
			var d = hit.ModelPosition.Distance( new Vector3( p.Px, p.Py, p.Pz ) );
			if ( d <= p.Size * PickReach ) return i;
		}

		return -1;
	}

	public void Pressed( string button )
	{
		if ( button != "left" || _stickers is null ) return;
		var hit = HitAt( Mouse.Position );
		if ( hit is null )
		{
			Selected = -1;
			return;
		}

		var under = PlacedAt( hit );
		if ( under >= 0 )
		{
			Selected = under;
			_dragging = true;
			_stickers.StepFor( under );
			return;
		}

		if ( Chosen == "" )
		{
			_status.Text = "Pick a sticker first";
			return;
		}

		var size = Selected >= 0 && Selected < _stickers.Editable.Placements.Count ? _stickers.Editable.Placements[Selected].Size : DefaultSize;
		var placement = hit.Placement( Chosen, size, 0f );
		placement.Seed = Game.Random.Int( 0, 100000 );
		var onSkin = _stickers.OnHeldWeapon( placement );
		Selected = _stickers.Place( placement );
		if ( Selected >= 0 ) return;
		_status.Text = onSkin ? $"A skin holds at most {PicassoItemLook.MaxStickers} stickers"
			: $"That's as many stickers as you can wear ({PicassoStickerSet.MostPlacements})";
	}

	public void Released( string button )
	{
		if ( button == "left" ) _dragging = false;
	}

	/// <summary>While dragging: the picked sticker follows the mouse over what it is on.</summary>
	public void Drag()
	{
		if ( !_dragging || Selected < 0 || Selected >= _stickers.Editable.Placements.Count ) return;
		var hit = HitAt( Mouse.Position );
		if ( hit is null ) return;
		var p = _stickers.Editable.Placements[Selected].Copy();
		hit.Into( p );
		// A skin's sticker stays on the weapon wearing the skin
		if ( _stickers.OnSkin( Selected ) && !_stickers.OnHeldWeapon( p ) ) return;
		_stickers.Edit( Selected, p, false );
	}

	public bool Key( PicassoKey key )
	{
		if ( _stickers is null ) return false;
		if ( key.Ctrl && key.Button == "z" )
		{
			if ( key.Shift ) _stickers.Redo();
			else _stickers.Undo();
			return true;
		}
		if ( key.Ctrl && key.Button == "y" )
		{
			_stickers.Redo();
			return true;
		}
		if ( key.Button == "escape" && Selected >= 0 )
		{
			Selected = -1;
			return true;
		}
		if ( _pager.Key( key.Button ) ) return true;
		if ( Selected < 0 ) return false;
		if ( key.Ctrl && key.Button == "d" )
		{
			var copy = _stickers.Duplicate( Selected );
			if ( copy >= 0 ) Selected = copy;
			return true;
		}
		if ( key.Ctrl || key.Alt ) return false;
		if ( key.Button == "delete" || key.Button == "backspace" ) { Remove(); return true; }
		if ( key.Button == "r" ) { Change( p => p.Turn = Wrap( p.Turn + ( key.Shift ? -TurnStep : TurnStep ) ) ); return true; }
		if ( key.Button == "m" ) { Change( p => p.Mirror = !p.Mirror ); return true; }
		if ( key.Button == "]" || key.Button == "rightbracket" ) { Change( p => p.Size = Math.Min( p.Size * SizeStep, PicassoStickerPlacement.MaxSize ) ); return true; }
		if ( key.Button == "[" || key.Button == "leftbracket" ) { Change( p => p.Size = Math.Max( p.Size / SizeStep, PicassoStickerPlacement.MinSize ) ); return true; }
		if ( key.Button == "pageup" ) { Selected = _stickers.Reorder( Selected, 1 ); return true; }
		if ( key.Button == "pagedown" ) { Selected = _stickers.Reorder( Selected, -1 ); return true; }
		return false;
	}

	static float Wrap( float degrees )
	{
		while ( degrees > 180f ) degrees -= 360f;
		while ( degrees < -180f ) degrees += 360f;
		return degrees;
	}

	void Change( System.Action<PicassoStickerPlacement> apply )
	{
		if ( Selected < 0 || Selected >= _stickers.Editable.Placements.Count ) return;
		var p = _stickers.Editable.Placements[Selected].Copy();
		apply( p );
		_stickers.Edit( Selected, p, true );
	}

	void Remove()
	{
		if ( Selected < 0 ) return;
		_stickers.Remove( Selected );
		Selected = -1;
		System.Action undo = () => { _stickers.Undo(); };
		PicassoToasts.Show( this, "Sticker removed", "info", "Undo", undo );
	}

	/// <summary>The right-click menu: the sticker under the mouse (material, effects, layer, duplicate, remove).</summary>
	public void Menu( PicassoContextMenu menu )
	{
		if ( _stickers is null ) return;
		var under = PlacedAt( HitAt( Mouse.Position ) );
		if ( under < 0 ) under = Selected;
		if ( under < 0 )
		{
			menu.Add( "sticker", "Place " + ( Chosen == "" ? "a sticker" : Chosen ), "Click", Chosen != "", "Pick a sticker first", () => Pressed( "left" ) );
			return;
		}

		Selected = under;
		var p = _stickers.Editable.Placements[under];
		var design = _stickers.Designs.Of( p );
		menu.AddHeading( design is null ? p.Sticker : design.Name );
		System.Action<PicassoContextMenu> materials = sub =>
		{
			var current = p.Material >= 0 ? p.Material : design is null ? 0 : design.Material;
			for ( int m = 0; m < PicassoStickerMaterials.Count; m++ )
			{
				int pick = m;
				sub.Add( m == current ? "check" : "", PicassoStickerMaterials.TitleOf( m ), "", true, "", () => Change( x => x.Material = pick ) );
			}
		};
		menu.AddSubmenu( "material", "Material", materials );
		System.Action<PicassoContextMenu> effects = sub => FillEffects( sub, under );
		menu.AddSubmenu( "effects", "Effects", effects );
		menu.AddSeparator();
		menu.Add( "mirror", p.Mirror ? "Unmirror" : "Mirror", "M", true, "", () => Change( x => x.Mirror = !x.Mirror ) );
		menu.Add( "layer-up", "Bring forward", "PgUp", under < _stickers.LayerLast( under ), "Already on top", () => { Selected = _stickers.Reorder( under, 1 ); } );
		menu.Add( "layer-down", "Send backward", "PgDn", under > _stickers.LayerFirst( under ), "Already at the bottom", () => { Selected = _stickers.Reorder( under, -1 ); } );
		var full = _stickers.OnSkin( under ) ? $"A skin holds at most {PicassoItemLook.MaxStickers} stickers" : "That's as many as you can wear";
		menu.Add( "duplicate", "Duplicate", "Ctrl+D", _stickers.CanDuplicate( under ), full, () => { var copy = _stickers.Duplicate( under ); if ( copy >= 0 ) Selected = copy; } );
		menu.Add( "edit", "Edit design", "", true, "", () => OpenEditor( design is null ? "" : design.Name ) );
		// Shared through the workshop (greyed while the Picasso workshop is offline)
		var offline = PicassoWorkshopSystem.OfflineWhy();
		System.Action publish = () => { PicassoWorkshopStickers.Publish( design.Name, new PicassoStickerCode().Write( design, "Sticker" ) ); };
		menu.Add( "upload", "Publish to the workshop", "", design is not null && offline == "", design is null ? "This sticker's design can't be read" : offline, publish );
		menu.AddSeparator();
		menu.Add( "delete", "Remove", "Delete", true, "", Remove );
	}

	// Effects are part of a design: wearing one on a stock sticker keeps a copy of it as yours with the effect on
	void FillEffects( PicassoContextMenu sub, int index )
	{
		var effects = _scene.GetSystem<PicassoEffectsSystem>();
		var names = effects is null ? new List<string>() : effects.EffectNames();
		if ( names.Count == 0 )
		{
			sub.Add( "", "No effects yet: make one on the Effects page", "", false, "", null );
			return;
		}

		var design = _stickers.Designs.Of( _stickers.Editable.Placements[index] );
		if ( design is null ) return;
		foreach ( var name in names )
		{
			var effect = name;
			var on = design.Effects.Any( a => a.Effect == effect );
			sub.Add( on ? "check" : "", effect, "", on || design.Effects.Count < PicassoStickerDesign.MostEffects, "A sticker wears up to 4 effects", () => ToggleEffect( index, effect, false ) );
			sub.Add( "", effect + " along the border", "", true, "", () => ToggleEffect( index, effect, true ) );
		}
	}

	void ToggleEffect( int index, string effect, bool border )
	{
		var p = _stickers.Editable.Placements[index].Copy();
		var design = _stickers.Designs.Of( p );
		if ( design is null ) return;
		var copy = design.Copy();
		var at = copy.Effects.FindIndex( a => a.Effect == effect && a.Border == border );
		if ( at >= 0 ) copy.Effects.RemoveAt( at );
		else
		{
			var attach = new PicassoStickerAttach();
			attach.Effect = effect;
			attach.Border = border;
			copy.Effects.Add( attach );
		}

		var mine = _stickers.Store.Library.IndexOf( design.Name ) >= 0;
		p.Sticker = _stickers.SaveDesign( copy, mine ? design.Name : "" );
		p.Packed = false;
		_stickers.Edit( index, p, true );
	}

	void OpenEditor( string name )
	{
		var modal = PicassoModal.Open( this, "l", name == "" ? "New sticker" : "Edit " + name, "Shapes, text, colours, material and border" );
		modal.Layer.ScrimCloses = false;
		var editor = modal.Body.AddChild( new PicassoStickerEditor( _scene, name ) );
		System.Action cancel = modal.Close;
		modal.AddAction( "Cancel", "secondary", cancel );
		System.Action save = () =>
		{
			var saved = editor.Save();
			if ( saved == "" ) return;
			Chosen = saved;
			_namesVersion = -1;
			modal.Close();
		};
		modal.AddAction( "Save sticker", "primary", save );
	}
}
