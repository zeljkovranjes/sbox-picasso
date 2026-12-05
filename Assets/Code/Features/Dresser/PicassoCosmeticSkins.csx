/// <summary>
/// The picked cosmetic's skins, like a weapon's: several per cosmetic, kept by the weapon system's skin library keyed by
/// the cosmetic's clothing path (so every copy you wear shows the one in use, and other players see it). A list with
/// "As made" (the cosmetic's own colours, edited on the Colour tab) and each skin: click one to use it, and per row rename,
/// duplicate and delete (with Undo); a new skin starts as made. While a skin is in use, its look is edited here: the
/// part (the whole item, or one of a rigid item's parts, also picked on the item in 3D), its finish, its colour (hex
/// with a live swatch, or the colour picker) and its pattern. Every change shows at once; the weapon system saves.
/// </summary>
public sealed class PicassoCosmeticSkins : Sandbox.UI.Panel
{
	const string Whole = "";
	const string AsMade = "Original";

	PicassoDresserSystem _dresser;
	Scene _scene;
	int _index = -1;
	string _key = "";
	string _part = Whole;
	// What the list shows (skin count, the one in use, the row being renamed): built again when these change
	int _listedCount = -1;
	int _listedActive = -2;
	int _renaming = -1;
	string _listedKey = "";
	int _partsListed = -1;
	int _outlined = -1;

	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _look;
	PicassoPropertyRow _partRow;
	PicassoDropdown _partPick;
	PicassoDropdown _finish;
	PicassoDropdown _pattern;
	PicassoColourSwatch _swatch;
	PicassoTextField _hex;
	string _hexShown = "";
	PicassoIconButton _clear;

	public PicassoCosmeticSkins( PicassoDresserSystem dresser, Scene scene )
	{
		_dresser = dresser;
		_scene = scene;
		AddClass( "cosmetic-skins" );

		var head = AddChild<Sandbox.UI.Panel>( "skins-head" );
		head.AddChild( new Sandbox.UI.Label( "Skins" ) ).AddClass( "paint-heading" );
		System.Action add = NewSkin;
		var buttons = head.AddChild<Sandbox.UI.Panel>( "skin-tools" );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "cosmetics" );
		buttons.AddChild( new PicassoIconButton( "code", "Edit your cosmetics and their skins as code", "", code ) );
		buttons.AddChild( new PicassoIconButton( "add", "New skin", "", add ) );
		_list = AddChild<Sandbox.UI.Panel>( "skins-list picasso-scroll" );

		_look = AddChild<Sandbox.UI.Panel>( "skin-look" );
		_partRow = new PicassoPropertyRow( "Part", "skin-part" );
		_look.AddChild( _partRow );
		_partPick = _partRow.AddDropdown();
		System.Action<string> part = value =>
		{
			_part = value;
			ShowLook();
		};
		_partPick.Changed = part;

		var finishRow = _look.AddChild( new PicassoPropertyRow( "Finish", "skin-finish" ) );
		_finish = finishRow.AddDropdown();
		System.Action<string> finish = value => Edit( "finish", value );
		_finish.Changed = finish;

		var colourRow = _look.AddChild( new PicassoPropertyRow( "Colour", "skin-colour" ) );
		var field = colourRow.AddControl( new Sandbox.UI.Panel() );
		field.AddClass( "skin-colour-field" );
		_swatch = field.AddChild( new PicassoColourSwatch() );
		_hex = field.AddChild( new PicassoTextField() );
		_hex.AddClass( "skin-hex" );
		_hex.Placeholder = "Original colour";
		_swatch.Watch( _hex );
		System.Action pick = OpenPicker;
		_swatch.Clicked = pick;
		System.Action typed = () => TakeTyped();
		_hex.AddEventListener( "onsubmit", typed );
		System.Action clear = () => Edit( "colour", "" );
		_clear = field.AddChild( new PicassoIconButton( "reset", "Back to its original colour", "", clear ) );

		var patternRow = _look.AddChild( new PicassoPropertyRow( "Pattern", "skin-pattern" ) );
		_pattern = patternRow.AddDropdown();
		System.Action<string> pattern = value => Edit( "pattern", value );
		_pattern.Changed = pattern;
		SetClass( "hidden", true );
	}

	PicassoWeaponSystem Weapons() => _scene.GetSystem<PicassoWeaponSystem>();

	/// <summary>Whether the picked cosmetic wears one of its skins (its own colours don't show then).</summary>
	public bool SkinActive
	{
		get
		{
			var weapons = Weapons();
			return weapons is not null && _key != "" && weapons.ActiveSkin( _key ) >= 0;
		}
	}

	/// <summary>The cosmetic's key: its clothing path ("" for none).</summary>
	public string Key => _key;

	/// <summary>Shows the skins of the worn cosmetic at <paramref name="index"/> (-1 hides).</summary>
	public void Show( int index )
	{
		var worn = _dresser.Cosmetics.Worn;
		var key = index >= 0 && index < worn.Count ? worn[index].Item ?? "" : "";
		if ( index != _index || key != _key )
		{
			Outline( -1 );
			_index = index;
			_key = key;
			_part = Whole;
			_renaming = -1;
			_partsListed = -1;
		}
		SetClass( "hidden", _key == "" || Weapons() is null );
		Refresh();
	}

	// The list again when the skins changed (here or elsewhere: the 3D menu's Skins ▸), and the look editor
	void Refresh()
	{
		var weapons = Weapons();
		if ( weapons is null || _key == "" ) return;

		var count = weapons.SkinCount( _key );
		var active = weapons.ActiveSkin( _key );
		if ( count != _listedCount || active != _listedActive || _key != _listedKey ) List();
		_look.SetClass( "hidden", active < 0 );
		if ( active >= 0 ) ShowLook();
	}

	void List()
	{
		var weapons = Weapons();
		_listedCount = weapons.SkinCount( _key );
		_listedActive = weapons.ActiveSkin( _key );
		_listedKey = _key;
		_list.DeleteChildren( true );

		Row( -1, AsMade );
		for ( int i = 0; i < _listedCount; i++ ) Row( i, weapons.SkinName( _key, i ) );
		PicassoMotion.Stagger( _list );
	}

	void Row( int index, string name )
	{
		var skin = index;
		var row = _list.AddChild<Sandbox.UI.Panel>( "skin-row" );
		row.SetClass( "picked", index == _listedActive );
		System.Action use = () => Use( skin );

		if ( index >= 0 && index == _renaming )
		{
			var entry = row.AddChild( new PicassoTextField() );
			entry.AddClass( "skin-rename" );
			entry.Text = name;
			System.Action done = () =>
			{
				Weapons().RenameSkin( _key, skin, entry.Text ?? "" );
				_renaming = -1;
				List();
			};
			entry.AddEventListener( "onsubmit", done );
			System.Action<Sandbox.UI.PanelEvent> escape = e =>
			{
				e.StopPropagation();
				_renaming = -1;
				List();
			};
			entry.AddEventListener( "onescape", escape );
			entry.Focus();
			return;
		}

		var label = row.AddChild( new Sandbox.UI.Label( name ) );
		label.AddClass( "skin-name" );
		row.Tooltip = index < 0 ? "Its own colours, set on the Colour tab" : "Use " + name;
		row.TooltipClass = "picasso-tooltip";
		row.AddEventListener( "onclick", use );
		if ( index < 0 ) return;

		var tools = row.AddChild<Sandbox.UI.Panel>( "skin-tools" );
		System.Action rename = () =>
		{
			_renaming = skin;
			List();
		};
		tools.AddChild( new PicassoIconButton( "edit", "Rename", "", rename ) );
		System.Action duplicate = () => Duplicate( skin );
		tools.AddChild( new PicassoIconButton( "duplicate", "Duplicate", "", duplicate ) );
		System.Action delete = () => Delete( skin );
		tools.AddChild( new PicassoIconButton( "delete", "Delete", "", delete ) );
	}

	/// <summary>Takes the skin in use off: the cosmetic shows its own colours again.</summary>
	public void UseOwnColours() => Use( -1 );

	/// <summary>Whether its tab shows: the part under the mouse is outlined and a click on the item picks a part only then.</summary>
	public bool Active { get; set; } = true;

	void Use( int index )
	{
		Weapons().UseSkin( _key, index );
		_part = Whole;
		_partsListed = -1;
		Refresh();
	}

	void NewSkin()
	{
		var weapons = Weapons();
		if ( weapons is null || _key == "" ) return;
		var index = weapons.CreateSkin( _key, "Skin " + (weapons.SkinCount( _key ) + 1) );
		if ( index < 0 )
		{
			PicassoToasts.Show( this, "This cosmetic has all the skins it can hold: delete one first", "error", "", null );
			return;
		}
		Use( index );
	}

	void Duplicate( int index )
	{
		var copy = Weapons().DuplicateSkin( _key, index );
		if ( copy < 0 )
		{
			PicassoToasts.Show( this, "This cosmetic has all the skins it can hold: delete one first", "error", "", null );
			return;
		}
		Use( copy );
	}

	// Deleted at once, with Undo: the skin comes back (in use again if it was)
	void Delete( int index )
	{
		var weapons = Weapons();
		var key = _key;
		var json = weapons.ExportSkin( key, index );
		var name = weapons.SkinName( key, index );
		var wasActive = weapons.ActiveSkin( key ) == index;
		weapons.DeleteSkin( key, index );
		Refresh();
		if ( json == "" ) return;

		System.Action undo = () =>
		{
			var back = Weapons().ImportSkin( json );
			if ( back >= 0 && wasActive ) Weapons().UseSkin( key, back );
			Refresh();
		};
		PicassoToasts.Show( this, "Deleted " + name, "info", "Undo", undo );
	}

	// The skin in use's paint for the picked part, as it is now (a copy)
	PicassoItemPaint Paint( PicassoItemLook look )
	{
		if ( _part == Whole ) return look.Whole;
		var found = look.Find( _part );
		return found ?? new PicassoItemPaint();
	}

	void ShowLook()
	{
		var weapons = Weapons();
		var active = weapons.ActiveSkin( _key );
		if ( active < 0 ) return;

		ListParts();
		var paint = Paint( weapons.SkinLook( _key, active ) );
		ListChoices( weapons );
		_finish.Set( paint.Finish, false );
		_pattern.Set( paint.Pattern, false );
		if ( !_hex.HasFocus && paint.Colour != _hexShown )
		{
			_hexShown = paint.Colour;
			_hex.Text = paint.Colour;
		}
		_clear.SetEnabled( paint.Colour != "", "It already shows its original colour" );
	}

	bool _choicesListed;

	void ListChoices( PicassoWeaponSystem weapons )
	{
		if ( _choicesListed ) return;
		_choicesListed = true;
		_finish.Add( "", AsMade );
		foreach ( var name in weapons.FinishNames() ) _finish.Add( name, name );
		_finish.Default = "";
		_pattern.Add( "", "None" );
		foreach ( var name in weapons.PatternNames() ) _pattern.Add( name, name );
		_pattern.Default = "";
	}

	// The item's parts once worked out (a rigid item's): the whole item first
	void ListParts()
	{
		var shape = Shape();
		var count = shape is not null && shape.Ready ? shape.Parts.Count : 0;
		_partRow.SetClass( "hidden", count < 2 );
		if ( count == _partsListed ) return;

		_partsListed = count;
		_partPick.ClearChoices();
		_partPick.Add( Whole, "Whole item" );
		if ( count >= 2 )
			foreach ( var part in shape.Parts ) _partPick.Add( part.Name, part.Name );
		_partPick.Set( _part, false );
	}

	PicassoItemShape Shape()
	{
		var on = _index >= 0 ? _dresser.WornAt( _index ) : null;
		return on is null || on.Skin is null ? null : on.Skin.Shape;
	}

	// One property of the picked part's paint, written into the skin's code
	void Edit( string property, string value )
	{
		var weapons = Weapons();
		var active = weapons is null ? -1 : weapons.ActiveSkin( _key );
		if ( active < 0 ) return;

		var look = weapons.SkinLook( _key, active );
		var paint = _part == Whole ? look.Whole : look.Part( _part );
		if ( paint is null ) return;
		if ( property == "finish" ) paint.Finish = value ?? "";
		else if ( property == "pattern" ) paint.Pattern = value ?? "";
		else paint.Colour = value ?? "";
		look.Tidy();
		weapons.SetSkinLook( _key, active, look );
		ShowLook();
	}

	void TakeTyped()
	{
		var typed = (_hex.Text ?? "").Trim();
		if ( typed == "" )
		{
			Edit( "colour", "" );
			return;
		}
		var colour = PicassoColours.Parse( typed );
		if ( colour.HasValue ) Edit( "colour", PicassoColours.Hex( colour.Value ) );
	}

	/// <summary>Opens the colour picker for the skin in use (the 3D menu's Colour…): every move shows live; Escape puts the colour back as it was.</summary>
	public void OpenPicker()
	{
		var weapons = Weapons();
		var active = weapons is null ? -1 : weapons.ActiveSkin( _key );
		if ( active < 0 ) return;

		var was = Paint( weapons.SkinLook( _key, active ) ).Colour;
		var start = was != "" ? was : "#FFFFFF";
		System.Action<string> preview = hex => Edit( "colour", hex == start ? was : hex );
		PicassoColourPanel.OpenBelow( _swatch, start, preview, preview );
	}

	/// <summary>A click on the item while a skin is in use: picks the part under the mouse; true when it met one.</summary>
	public bool TakeClick()
	{
		if ( !SkinActive ) return false;
		var index = PartUnderMouse();
		var shape = Shape();
		if ( index < 0 || shape is null ) return false;
		_part = shape.Parts[index].Name;
		ShowLook();
		_partPick.Set( _part, false );
		return true;
	}

	int PartUnderMouse()
	{
		var on = _index >= 0 ? _dresser.WornAt( _index ) : null;
		var shape = Shape();
		var camera = _scene.Camera;
		if ( on is null || shape is null || !shape.Ready || shape.Parts.Count < 2 || camera is null || !on.Renderer.IsValid() ) return -1;
		var ray = camera.ScreenPixelToRay( Mouse.Position );
		var at = on.Renderer.WorldTransform;
		return shape.PartAt( at.PointToLocal( ray.Position ), at.Rotation.Inverse * ray.Forward, on.Renderer.BodyGroups );
	}

	void Outline( int index )
	{
		if ( index == _outlined ) return;
		_outlined = index;
		var on = _index >= 0 ? _dresser.WornAt( _index ) : null;
		if ( on is not null && on.Skin is not null ) on.Skin.Outline( index );
	}

	public override void Tick()
	{
		base.Tick();
		if ( HasClass( "hidden" ) || _key == "" ) return;
		if ( !Active )
		{
			Outline( -1 );
			return;
		}
		Refresh();
		if ( !SkinActive )
		{
			Outline( -1 );
			return;
		}

		// The part under the mouse on the item, else the picked one
		var shape = Shape();
		var lit = HasHovered ? -1 : PartUnderMouse();
		if ( lit < 0 && shape is not null && shape.Ready && _part != Whole ) lit = shape.IndexOf( _part );
		Outline( lit );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		Outline( -1 );
	}
}
