/// <summary>
/// What one player shows of stickers: their set, then the stickers of the skin on the weapon in their hands, keyed to
/// that weapon's world model so they show on it (and, yours, on its first-person model). Made again only when one of
/// them changes: the set's version, the skin's code (compared as text first, then by a fingerprint of its stickers, so
/// live look changes from effects cost nothing here), the held weapon, or the code of a design a skin sticker names.
/// A skin sticker's design is yours or a stock one (yours only for your own stickers), else the one its skin carries
/// (<see cref="PicassoWeaponSystem.StickerDesignCode"/>), shown packed. Another player's own design that didn't come
/// with their skin isn't shown (your design of the same name would be the wrong one).
/// </summary>
public sealed class PicassoStickerWorn
{
	PicassoStickerSet _empty = new PicassoStickerSet();
	// For each skin sticker shown, its index among the skin's stickers
	List<int> _skinIndex = new List<int>();
	// Names whose design came from (or was missing from) what the skin carries, and the code each had
	List<string> _asked = new List<string>();
	List<string> _askedCode = new List<string>();
	string _source = "";
	string _key = "";
	int _setVersion;
	int _fingerprint;
	bool _made;

	/// <summary>The set shown: the player's placements, then the held skin's (the player's own objects: don't change them).</summary>
	public PicassoStickerSet Set { get; private set; } = new PicassoStickerSet();

	/// <summary>Bumped each time <see cref="Set"/> is made again.</summary>
	public int Version { get; private set; }

	/// <summary>Where the skin's stickers start in <see cref="Set"/> (how many of the player's own come first).</summary>
	public int SkinStart { get; private set; }

	/// <summary>How many of the skin's stickers show.</summary>
	public int SkinCount { get; private set; }

	/// <summary>The held weapon's key (its world model's path) the skin's stickers were made for, "" for none.</summary>
	public string Key => _key;

	/// <summary>The index among the skin's own stickers of skin sticker <paramref name="shown"/> (counted from <see cref="SkinStart"/>), -1 for none.</summary>
	public int SkinIndex( int shown ) => shown >= 0 && shown < _skinIndex.Count ? _skinIndex[shown] : -1;

	/// <summary>
	/// Shows <paramref name="set"/> (at <paramref name="setVersion"/>) with the stickers of the skin whose code is
	/// <paramref name="source"/>, on the held weapon <paramref name="key"/> ("" for none). <paramref name="player"/> is
	/// the other player whose they are, null for yours. True when <see cref="Set"/> was made again.
	/// </summary>
	public bool Update( PicassoStickerSet set, int setVersion, PicassoWeaponSystem weapons, string source, string key, GameObject player, PicassoStickerDesigns designs )
	{
		set = set ?? _empty;
		source = source ?? "";
		key = key ?? "";
		var arrived = Arrived( weapons, player );
		if ( _made && !arrived && setVersion == _setVersion && key == _key && source == _source ) return false;

		var look = weapons is null || key == "" || source == "" ? null : weapons.LookFor( source );
		var stickers = look is null ? null : look.Stickers;
		var fingerprint = Fingerprint( stickers, key );
		_source = source;
		if ( _made && !arrived && setVersion == _setVersion && fingerprint == _fingerprint ) return false;

		_made = true;
		_setVersion = setVersion;
		_fingerprint = fingerprint;
		_key = key;
		Make( set, stickers, weapons, player, designs );
		Version++;
		return true;
	}

	/// <summary>Forgets what was shown, so the next <see cref="Update"/> makes it again.</summary>
	public void Reset() => _made = false;

	void Make( PicassoStickerSet set, List<PicassoStickerPlacement> stickers, PicassoWeaponSystem weapons, GameObject player, PicassoStickerDesigns designs )
	{
		var made = new PicassoStickerSet();
		made.Character = set.Character;
		made.Scripts = set.Scripts;
		for ( var i = 0; i < set.Placements.Count; i++ ) made.Placements.Add( set.Placements[i] );
		SkinStart = made.Placements.Count;
		_skinIndex.Clear();
		_asked.Clear();
		_askedCode.Clear();
		if ( stickers is not null && _key != "" )
		{
			for ( var i = 0; i < stickers.Count && _skinIndex.Count < PicassoItemLook.MaxStickers; i++ )
			{
				var s = stickers[i];
				if ( s is null ) continue;
				var p = Shown( s, weapons, player, designs );
				if ( p is null ) continue;
				made.Placements.Add( p );
				_skinIndex.Add( i );
			}
		}

		SkinCount = made.Placements.Count - SkinStart;
		Set = made;
	}

	// A skin sticker as it shows on the held weapon (null when it can't)
	PicassoStickerPlacement Shown( PicassoStickerPlacement s, PicassoWeaponSystem weapons, GameObject player, PicassoStickerDesigns designs )
	{
		var p = s.Copy();
		p.Target = PicassoStickerPlacement.TargetWeapon;
		p.Key = _key;
		if ( s.Packed ) return p.Sanitized();
		var name = s.Sticker ?? "";
		if ( player is null && designs.Library.IndexOf( name ) >= 0 ) return p.Sanitized();
		if ( designs.Stock.CodeOf( name ) != "" ) return p.Sanitized();

		var code = weapons is null ? "" : weapons.StickerDesignCode( player, name ) ?? "";
		_asked.Add( name );
		_askedCode.Add( code );
		var packed = designs.PackCode( code );
		if ( packed != "" )
		{
			p.Sticker = packed;
			p.Packed = true;
			return p.Sanitized();
		}

		// Yours not among your designs yet shows by name once it is; another player's needs what their skin carries
		return player is null ? p.Sanitized() : null;
	}

	// Whether a design code asked for last time changed (arrived with a share or another player's payload)
	bool Arrived( PicassoWeaponSystem weapons, GameObject player )
	{
		if ( weapons is null ) return false;
		for ( var i = 0; i < _asked.Count; i++ )
		{
			var code = weapons.StickerDesignCode( player, _asked[i] ) ?? "";
			if ( code != _askedCode[i] ) return true;
		}

		return false;
	}

	// What the skin's stickers show as, in one number (only worked out when the skin's code changed)
	static int Fingerprint( List<PicassoStickerPlacement> list, string key )
	{
		var h = 17 * 31 + key.GetHashCode();
		if ( list is null ) return h;
		h = h * 31 + list.Count;
		for ( var i = 0; i < list.Count; i++ )
		{
			var p = list[i];
			if ( p is null )
			{
				h = h * 31 + 7;
				continue;
			}

			h = h * 31 + ( p.Sticker ?? "" ).GetHashCode();
			h = h * 31 + ( p.Packed ? 1 : 2 );
			h = h * 31 + p.Px.GetHashCode();
			h = h * 31 + p.Py.GetHashCode();
			h = h * 31 + p.Pz.GetHashCode();
			h = h * 31 + p.Nx.GetHashCode();
			h = h * 31 + p.Ny.GetHashCode();
			h = h * 31 + p.Nz.GetHashCode();
			h = h * 31 + p.Turn.GetHashCode();
			h = h * 31 + p.Size.GetHashCode();
			h = h * 31 + ( p.Mirror ? 1 : 2 );
			h = h * 31 + p.Wear.GetHashCode();
			h = h * 31 + p.Seed;
			h = h * 31 + p.Material;
			h = h * 31 + ( p.Tint ?? "" ).GetHashCode();
		}

		return h;
	}
}
