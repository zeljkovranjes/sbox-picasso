/// <summary>
/// Stickers on the world while playing: placed with the Picasso stickers tool (<see cref="PicassoWorldStickerTool"/>)
/// on any surface, as decals of the sticker's print (stock designs by name, your own packed in, a Workshop sticker you
/// took among them), turned, sized and tinted. The host keeps the list (<see cref="PicassoWorldStickerBook"/>: per
/// player count and size caps, the server's total, a player's go when they leave) on one network object
/// (<see cref="PicassoWorldStickerNet"/>); every machine shows it as local decals, except the players it hides
/// (<see cref="Hide"/>, this machine only). The host or an admin can clear everyone's.
/// </summary>
public sealed class PicassoWorldStickerSystem : GameObjectSystem
{
	const float LookSeconds = 1f;
	const float LeaversSeconds = 2f;
	// Placing is metered per player: a burst of PlaceBurst, then PlacePerSecond
	const float PlaceBurst = 5f;
	const float PlacePerSecond = 4f;
	const int MostJson = 600000;
	const int MostPlacementJson = 9000;

	PicassoWorldStickerNet _net;
	PicassoWorldStickerBook _book;
	PicassoWorldStickerBook _shown;
	PicassoShapePack _pack = new PicassoShapePack();
	float _lookedAt = -10f;
	float _leaversAt = -10f;
	int _written = -1;
	string _read = "";
	GameObject _root;
	Dictionary<int, PicassoWorldStickerDecal> _decals = new Dictionary<int, PicassoWorldStickerDecal>();
	List<int> _gone = new List<int>();
	HashSet<string> _hidden = new HashSet<string>();
	Dictionary<string, float> _placedAt = new Dictionary<string, float>();
	Dictionary<string, float> _placeTokens = new Dictionary<string, float>();
	PicassoWorldStickerDecal _preview;

	public PicassoWorldStickerSystem( Scene scene ) : base( scene )
	{
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 12, Update, "PicassoWorldStickers" );
	}

	/// <summary>The stickers on the world as this machine last read them (the host's list, cleaned again).</summary>
	public List<PicassoWorldSticker> Stickers => Shown.Stickers;

	/// <summary>Goes up whenever the list or the hidden players change.</summary>
	public int Changes { get; private set; }

	public bool IsHost => !Networking.IsActive || Networking.IsHost;

	/// <summary>Your Steam id ("local" without a connection).</summary>
	public string Me => Connection.Local is null ? "local" : Connection.Local.SteamId.ToString();

	/// <summary>Whether you may clear everyone's stickers (the host, an admin).</summary>
	public bool MayClearAll => Connection.Local is null || PicassoScenesHost.IsUnlimited( Connection.Local );

	/// <summary>How many decals show now (for checks).</summary>
	public int DecalsShown
	{
		get
		{
			var count = 0;
			foreach ( var d in _decals.Values )
			{
				if ( d.Ready ) count++;
			}

			return count;
		}
	}

	PicassoStickerSystem StickerSystem => Scene.GetSystem<PicassoStickerSystem>();

	PicassoWorldStickerBook Book
	{
		get
		{
			if ( _book is null ) _book = new PicassoWorldStickerBook( StickerSystem.Designs.Stock );
			return _book;
		}
	}

	PicassoWorldStickerBook Shown
	{
		get
		{
			if ( _shown is null ) _shown = new PicassoWorldStickerBook( StickerSystem.Designs.Stock );
			return _shown;
		}
	}

	PicassoWorldStickerNet Net => _net is not null && _net.IsValid() ? _net : null;

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		var now = RealTime.Now;
		if ( Net is null && now - _lookedAt >= LookSeconds )
		{
			_lookedAt = now;
			FindNet();
		}
		var net = Net;
		if ( net is null ) return;

		if ( IsHost )
		{
			if ( Networking.IsActive && now - _leaversAt >= LeaversSeconds )
			{
				_leaversAt = now;
				var present = new List<string>();
				foreach ( var c in Connection.All ) present.Add( c.SteamId.ToString() );
				present.Add( Me );
				Book.KeepOnly( present );
			}
			if ( Book.Version != _written )
			{
				_written = Book.Version;
				net.Stickers = Book.Stickers.Count == 0 ? "" : Json.Serialize( Book.Stickers );
			}
		}

		var text = net.Stickers ?? "";
		if ( text != _read )
		{
			_read = text;
			Shown.Load( ReadList( text ) );
			Changes++;
			Refresh();
		}
		Settle();
	}

	void FindNet()
	{
		_net = Scene.GetAllComponents<PicassoWorldStickerNet>().FirstOrDefault();
		if ( _net is not null || !IsHost ) return;
		var holder = new GameObject( true, "Picasso world stickers" );
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		_net = holder.Components.Create<PicassoWorldStickerNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn();
	}

	static List<PicassoWorldSticker> ReadList( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > MostJson ) return new List<PicassoWorldSticker>();
		try
		{
			return Json.Deserialize<List<PicassoWorldSticker>>( text ) ?? new List<PicassoWorldSticker>();
		}
		catch ( Exception )
		{
			return new List<PicassoWorldSticker>();
		}
	}

	// ---- Asking (any machine)

	/// <summary>
	/// Sticks <paramref name="placement"/> (world point, normal, turn, size, tint; the design by name) on the world;
	/// "" when it was sent, else why not. Your own design is packed in so others see it.
	/// </summary>
	public string Place( PicassoStickerPlacement placement )
	{
		var net = Net;
		if ( net is null ) return "Stickers on the world aren't ready yet.";
		if ( placement is null ) return "Pick a sticker first.";
		var sent = placement.Copy();
		sent.Packed = false;
		var designs = StickerSystem.Designs;
		if ( designs.Library.IndexOf( sent.Sticker ?? "" ) >= 0 )
		{
			var design = designs.Named( sent.Sticker );
			if ( design is null ) return "That sticker can't be drawn.";
			sent.Sticker = _pack.PackDesign( design );
			sent.Packed = true;
		}
		if ( Book.Clean( sent ) is null ) return sent.Packed && sent.Sticker.Length > PicassoStickerDesigns.PackedMost ? "That design is too big to stick on the world." : "That sticker can't go on the world.";
		net.Place( Json.Serialize( sent ) );
		return "";
	}

	/// <summary>Takes your sticker <paramref name="id"/> off (anyone's, for the host or an admin).</summary>
	public void Remove( int id )
	{
		var net = Net;
		if ( net is not null ) net.Remove( id );
	}

	/// <summary>Takes all of yours off.</summary>
	public void ClearMine()
	{
		var net = Net;
		if ( net is not null ) net.ClearMine();
	}

	/// <summary>Takes everyone's off (the host or an admin only; the host refuses anyone else).</summary>
	public void ClearAll()
	{
		var net = Net;
		if ( net is not null ) net.ClearAll();
	}

	/// <summary>Hides (or shows again) <paramref name="owner"/>'s stickers on this machine.</summary>
	public void Hide( string owner, bool hidden )
	{
		if ( string.IsNullOrEmpty( owner ) ) return;
		var changed = hidden ? _hidden.Add( owner ) : _hidden.Remove( owner );
		if ( !changed ) return;
		Changes++;
		Refresh();
	}

	/// <summary>Whether <paramref name="owner"/>'s stickers are hidden here.</summary>
	public bool IsHidden( string owner ) => _hidden.Contains( owner ?? "" );

	/// <summary>How many players' stickers are hidden here.</summary>
	public int HiddenCount => _hidden.Count;

	/// <summary>Shows every hidden player's stickers again.</summary>
	public void ShowAll()
	{
		if ( _hidden.Count == 0 ) return;
		_hidden.Clear();
		Changes++;
		Refresh();
	}

	/// <summary>How many stickers <paramref name="owner"/> has on the world.</summary>
	public int CountOf( string owner ) => Shown.CountOf( owner );

	/// <summary>The shown sticker nearest <paramref name="point"/> within its own half width (plus <paramref name="reach"/> inches); null for none.</summary>
	public PicassoWorldSticker StickerAt( Vector3 point, float reach )
	{
		PicassoWorldSticker best = null;
		var bestDistance = float.MaxValue;
		foreach ( var s in Shown.Stickers )
		{
			if ( _hidden.Contains( s.Owner ) ) continue;
			var p = s.Placement;
			var d = new Vector3( p.Px, p.Py, p.Pz ).Distance( point );
			if ( d > p.Size * 0.5f + reach || d >= bestDistance ) continue;
			best = s;
			bestDistance = d;
		}

		return best;
	}

	// ---- The host

	/// <summary>On the host: <paramref name="caller"/> asks to stick a placement (JSON) on the world.</summary>
	public void HostPlace( Connection caller, string json )
	{
		if ( !IsHost || string.IsNullOrEmpty( json ) || json.Length > MostPlacementJson ) return;
		var owner = OwnerOf( caller );
		var now = RealTime.Now;
		var tokens = PlaceBurst;
		if ( _placedAt.ContainsKey( owner ) )
		{
			var since = Math.Max( 0f, now - _placedAt[owner] );
			tokens = Math.Min( PlaceBurst, _placeTokens[owner] + since * PlacePerSecond );
		}
		_placedAt[owner] = now;
		if ( tokens < 1f )
		{
			_placeTokens[owner] = tokens;
			return;
		}
		_placeTokens[owner] = tokens - 1f;
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is not null && caller is not null && rules.IsMuted( owner, "stickers" ) ) return;
		PicassoStickerPlacement placement = null;
		try
		{
			placement = Json.Deserialize<PicassoStickerPlacement>( json );
		}
		catch ( Exception )
		{
			return;
		}
		Book.Add( owner, caller is null ? "You" : caller.DisplayName ?? "", placement, Unlimited( caller ) );
	}

	public void HostRemove( Connection caller, int id )
	{
		if ( !IsHost ) return;
		Book.Remove( OwnerOf( caller ), id, Unlimited( caller ) );
	}

	public void HostClearMine( Connection caller )
	{
		if ( !IsHost ) return;
		Book.ClearOwner( OwnerOf( caller ) );
	}

	public void HostClearAll( Connection caller )
	{
		if ( !IsHost || !Unlimited( caller ) ) return;
		Book.ClearAll();
	}

	string OwnerOf( Connection caller ) => caller is null ? Me : caller.SteamId.ToString();

	static bool Unlimited( Connection caller ) => caller is null || PicassoScenesHost.IsUnlimited( caller );

	// ---- Showing

	// The decals as the list and the hidden players say: new ones made (their pictures asked for), gone ones removed
	void Refresh()
	{
		_gone.Clear();
		foreach ( var id in _decals.Keys )
		{
			var s = Find( id );
			if ( s is null || _hidden.Contains( s.Owner ) ) _gone.Add( id );
		}
		foreach ( var id in _gone )
		{
			_decals[id].Destroy( StickerSystem.Textures );
			_decals.Remove( id );
		}

		foreach ( var s in Shown.Stickers )
		{
			if ( _hidden.Contains( s.Owner ) || _decals.ContainsKey( s.Id ) ) continue;
			var decal = new PicassoWorldStickerDecal();
			decal.Show( Root(), s.Placement, DesignOf( s.Placement ), StickerSystem.Textures, 1f );
			_decals[s.Id] = decal;
		}
	}

	// Decals whose pictures were still being drawn, given them once they are
	void Settle()
	{
		foreach ( var decal in _decals.Values ) decal.Settle();
		if ( _preview is not null ) _preview.Settle();
	}

	PicassoWorldSticker Find( int id )
	{
		foreach ( var s in Shown.Stickers )
		{
			if ( s.Id == id ) return s;
		}

		return null;
	}

	// The design a world sticker shows: packed in it, or stock by name (never a design of yours under the same name)
	PicassoStickerDesign DesignOf( PicassoStickerPlacement p )
	{
		var designs = StickerSystem.Designs;
		return p.Packed ? designs.Of( p ) : designs.Stock.DesignOf( p.Sticker );
	}

	GameObject Root()
	{
		if ( _root is not null && _root.IsValid() ) return _root;
		_root = Scene.CreateObject( true );
		_root.Name = "Picasso world sticker decals";
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved;
		return _root;
	}

	// ---- The tool's preview (this machine only)

	/// <summary>Shows <paramref name="placement"/> (a design of yours or stock, by name) faintly where it would go.</summary>
	public void Preview( PicassoStickerPlacement placement, float opacity )
	{
		if ( placement is null )
		{
			HidePreview();
			return;
		}
		var designs = StickerSystem.Designs;
		var design = designs.Named( placement.Sticker );
		if ( design is null )
		{
			HidePreview();
			return;
		}
		if ( _preview is null ) _preview = new PicassoWorldStickerDecal();
		_preview.Show( Root(), placement, design, StickerSystem.Textures, opacity );
	}

	public void HidePreview()
	{
		if ( _preview is not null ) _preview.Hide();
	}

	/// <summary>Removes the preview's decal (the tool was put away).</summary>
	public void EndPreview()
	{
		if ( _preview is null ) return;
		_preview.Destroy( StickerSystem.Textures );
		_preview = null;
	}
}
