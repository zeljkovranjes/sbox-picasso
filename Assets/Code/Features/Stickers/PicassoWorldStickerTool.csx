/// <summary>
/// The toolgun's Picasso stickers mode: sticks a sticker (stock, or one of yours, a Workshop sticker you took included)
/// on the world where you aim, shown faintly there first. Primary sticks it; Secondary on a sticker of yours takes it
/// off, on another player's hides that player's stickers for you, on nothing picks the next sticker; Reload turns it
/// 15 degrees. Its settings: the sticker, its size, turn and tint. Everything goes through
/// <see cref="PicassoWorldStickerSystem"/> (the host keeps the list and its caps).
/// </summary>
[Title( "Picasso stickers" )]
[Icon( "🏷️" )]
[ClassName( "picassostickers" )]
[Group( "#tool.group.render" )]
public sealed class PicassoWorldStickerTool : ToolMode
{
	const float TurnStep = 15f;
	const float PreviewOpacity = 0.45f;
	// A sticker under the crosshair within this many inches past its half width counts as aimed at
	const float AimReach = 2f;

	/// <summary>The sticker it sticks, by name: stock or yours ("" the first there is).</summary>
	[Property, Title( "Sticker" )]
	public string Sticker { get; set; } = "";

	/// <summary>How wide it goes on, in inches.</summary>
	[Property, Range( 4f, 64f ), Step( 1f ), Title( "Size" )]
	public float Size { get; set; } = PicassoWorldStickerBook.DefaultSize;

	/// <summary>How far it is turned round the surface's normal, in degrees.</summary>
	[Property, Range( -180f, 180f ), Step( 15f ), Title( "Turn" )]
	public float Turn { get; set; }

	/// <summary>Its tint (white: the design's own colours).</summary>
	[Property, Title( "Tint" )]
	public Color Tint { get; set; } = Color.White;

	public override string Description => "Stick a Picasso sticker on the world: stock ones and yours. Others see it until you leave; the host can clear them all.";

	bool _aimed;
	Vector3 _at;
	Vector3 _normal;
	PicassoWorldSticker _aimedSticker;
	PicassoStickerPlacement _shown;

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, StickName, Stick );
		RegisterAction( ToolInput.Secondary, SecondaryName, Secondary );
		RegisterAction( ToolInput.Reload, () => "Turn it", TurnIt );
	}

	PicassoWorldStickerSystem World => Scene.GetSystem<PicassoWorldStickerSystem>();

	public override void OnControl()
	{
		Aim();
		IsValidState = _aimed;
		base.OnControl();
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( IsProxy ) return;
		var toolgun = Toolgun;
		var player = Player;
		var active = toolgun.IsValid() && player.IsValid() && player.GetComponent<PlayerInventory>()?.ActiveWeapon == toolgun;
		var system = World;
		if ( system is null ) return;
		if ( !active || !_aimed )
		{
			if ( _shown is not null ) system.HidePreview();
			_shown = null;
			return;
		}

		// A new preview only when what it shows changed (no allocation while aiming still)
		if ( _shown is not null && Shows( _shown ) ) return;
		_shown = Placement();
		system.Preview( _shown, PreviewOpacity );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_shown = null;
		var system = World;
		if ( system is not null ) system.EndPreview();
	}

	// Where the crosshair meets the map (static world only: a sticker never rides a prop or a player)
	void Aim()
	{
		_aimed = false;
		_aimedSticker = null;
		var select = TraceSelect();
		if ( !select.IsValid() || !select.IsWorld ) return;
		var place = select.WorldTransform();
		_at = place.Position;
		_normal = place.Rotation.Forward;
		_aimed = true;
		var system = World;
		if ( system is not null ) _aimedSticker = system.StickerAt( _at, AimReach );
	}

	PicassoStickerPlacement Placement()
	{
		var p = new PicassoStickerPlacement();
		p.Sticker = Chosen();
		p.Px = _at.x;
		p.Py = _at.y;
		p.Pz = _at.z;
		p.Nx = _normal.x;
		p.Ny = _normal.y;
		p.Nz = _normal.z;
		p.Turn = Turn;
		p.Size = Math.Clamp( Size, PicassoWorldStickerBook.MinSize, PicassoWorldStickerBook.MostSize );
		p.Tint = TintText();
		return p;
	}

	static bool IsWhite( Color c ) => c.r >= 0.995f && c.g >= 0.995f && c.b >= 0.995f;

	// Whether the preview shows what the tool would stick now
	bool Shows( PicassoStickerPlacement p ) => p.Sticker == Chosen() && p.Px == _at.x && p.Py == _at.y && p.Pz == _at.z
		&& p.Nx == _normal.x && p.Ny == _normal.y && p.Nz == _normal.z && p.Turn == Turn
		&& p.Size == Math.Clamp( Size, PicassoWorldStickerBook.MinSize, PicassoWorldStickerBook.MostSize ) && p.Tint == TintText();

	string TintText()
	{
		var tint = Tint;
		if ( IsWhite( tint ) ) return "";
		if ( tint != _tintOf )
		{
			_tintOf = tint;
			_tintText = PicassoStickerMaterials.ColourOf( tint.r, tint.g, tint.b );
		}
		return _tintText;
	}

	Color _tintOf = Color.White;
	string _tintText = "";

	// The sticker picked in the settings, or the first there is when it names none that exists (looked up again when
	// the setting or your designs change, never every frame)
	string Chosen()
	{
		var stickers = Scene.GetSystem<PicassoStickerSystem>();
		if ( stickers is null ) return Sticker ?? "";
		var wanted = Sticker ?? "";
		if ( wanted == _chosenFor && stickers.Changes == _chosenAt ) return _chosen;
		_chosenFor = wanted;
		_chosenAt = stickers.Changes;
		var names = stickers.DesignNames();
		_chosen = names.Contains( wanted ) ? wanted : names.Count > 0 ? names[0] : "";
		_stickName = _chosen == "" ? "Stick a sticker" : "Stick " + _chosen;
		return _chosen;
	}

	string StickName()
	{
		Chosen();
		return _stickName;
	}

	string _stickName = "Stick a sticker";

	string _chosen = "";
	string _chosenFor = "\n";
	int _chosenAt = -1;

	string SecondaryName()
	{
		var system = World;
		if ( _aimedSticker is null || system is null ) return "Next sticker";
		if ( _aimedSticker.Owner == system.Me || system.MayClearAll ) return "Take it off";
		if ( _hideNameFor != _aimedSticker.Owner )
		{
			_hideNameFor = _aimedSticker.Owner;
			_hideName = "Hide " + (_aimedSticker.OwnerName == "" ? "their" : _aimedSticker.OwnerName + "'s") + " stickers";
		}
		return _hideName;
	}

	string _hideNameFor = "";
	string _hideName = "";

	void Stick()
	{
		var system = World;
		if ( system is null || !_aimed ) return;
		var refused = system.Place( Placement() );
		if ( refused == "" ) Sound.Play( "weapons/toolgun/sounds/shoot.decal.sound", Toolgun.GetMuzzleTransform().Position );
	}

	void Secondary()
	{
		var system = World;
		if ( system is null ) return;
		if ( _aimedSticker is null )
		{
			NextSticker();
			return;
		}
		if ( _aimedSticker.Owner == system.Me || system.MayClearAll ) system.Remove( _aimedSticker.Id );
		else system.Hide( _aimedSticker.Owner, true );
	}

	void NextSticker()
	{
		var stickers = Scene.GetSystem<PicassoStickerSystem>();
		if ( stickers is null ) return;
		var names = stickers.DesignNames();
		if ( names.Count == 0 ) return;
		var at = names.IndexOf( Chosen() );
		Sticker = names[(at + 1) % names.Count];
	}

	void TurnIt()
	{
		var turned = Turn + TurnStep;
		if ( turned > 180f ) turned -= 360f;
		Turn = turned;
	}
}
