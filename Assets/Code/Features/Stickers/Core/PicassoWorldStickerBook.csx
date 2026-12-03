/// <summary>
/// The stickers players stuck on the world, as the host keeps them (and every machine reads them back): who placed
/// what where, held to the limits. A placement is cleaned (<see cref="Clean"/>: a stock design by name or the placer's
/// own packed inline, no links, finite world numbers, a unit normal, a width in range, a tint or none). Each player
/// keeps at most <see cref="MostPerPlayer"/> (their oldest goes for a new one) and <see cref="MostCharsPerPlayer"/>
/// characters of packed designs; the whole server at most <see cref="MostStickers"/> (the oldest goes). The host
/// (and admins) are not held to the per-player count. A player's stickers go when they leave (<see cref="KeepOnly"/>),
/// the host can clear everyone's. Plain data: the system writes it as JSON on the network object.
/// </summary>
public sealed class PicassoWorldStickerBook
{
	public const int MostPerPlayer = 12;
	public const int MostStickers = 160;
	public const int MostCharsPerPlayer = 16000;
	public const float MinSize = 4f;
	public const float MostSize = 64f;
	public const float DefaultSize = 16f;
	public const float MostCoordinate = 65536f;

	PicassoStickerStock _stock;
	int _next = 1;

	public PicassoWorldStickerBook( PicassoStickerStock stock )
	{
		_stock = stock;
	}

	/// <summary>Every sticker on the world, oldest first.</summary>
	public List<PicassoWorldSticker> Stickers { get; private set; } = new List<PicassoWorldSticker>();

	/// <summary>Goes up on every change.</summary>
	public int Version { get; private set; }

	/// <summary>
	/// Sticks <paramref name="placement"/> on the world for <paramref name="owner"/> (shown as <paramref name="ownerName"/>);
	/// "" when it went on, else why not. <paramref name="unlimited"/> (the host, an admin) lifts the per-player count.
	/// </summary>
	public string Add( string owner, string ownerName, PicassoStickerPlacement placement, bool unlimited )
	{
		if ( string.IsNullOrEmpty( owner ) ) return "Nobody placed it.";
		var clean = Clean( placement );
		if ( clean is null ) return "That sticker can't go on the world: pick a stock sticker or one of yours.";
		var chars = clean.Packed ? clean.Sticker.Length : 0;
		if ( chars > 0 && CharsOf( owner ) + chars > MostCharsPerPlayer )
		{
			// Their oldest packed designs make room first
			while ( CharsOf( owner ) + chars > MostCharsPerPlayer && RemoveOldest( owner, true ) ) { }
			if ( CharsOf( owner ) + chars > MostCharsPerPlayer ) return "That design is too big to stick on the world.";
		}
		if ( !unlimited )
		{
			while ( CountOf( owner ) >= MostPerPlayer && RemoveOldest( owner, false ) ) { }
		}
		while ( Stickers.Count >= MostStickers && Stickers.Count > 0 ) Stickers.RemoveAt( 0 );

		var sticker = new PicassoWorldSticker();
		sticker.Id = _next++;
		sticker.Owner = owner;
		sticker.OwnerName = Cut( ownerName, 64 );
		sticker.Placement = clean;
		Stickers.Add( sticker );
		Version++;
		return "";
	}

	/// <summary>Takes sticker <paramref name="id"/> off: its placer's own, or anyone's for the host (<paramref name="host"/>); false when it isn't there or isn't theirs.</summary>
	public bool Remove( string owner, int id, bool host )
	{
		for ( var i = 0; i < Stickers.Count; i++ )
		{
			var s = Stickers[i];
			if ( s.Id != id ) continue;
			if ( !host && s.Owner != owner ) return false;
			Stickers.RemoveAt( i );
			Version++;
			return true;
		}

		return false;
	}

	/// <summary>Takes every sticker of <paramref name="owner"/> off; how many went.</summary>
	public int ClearOwner( string owner )
	{
		var gone = 0;
		for ( var i = Stickers.Count - 1; i >= 0; i-- )
		{
			if ( Stickers[i].Owner != owner ) continue;
			Stickers.RemoveAt( i );
			gone++;
		}

		if ( gone > 0 ) Version++;
		return gone;
	}

	/// <summary>Takes every sticker off; how many went.</summary>
	public int ClearAll()
	{
		var gone = Stickers.Count;
		Stickers.Clear();
		if ( gone > 0 ) Version++;
		return gone;
	}

	/// <summary>Takes off the stickers of everyone not in <paramref name="present"/> (players who left); how many went.</summary>
	public int KeepOnly( List<string> present )
	{
		var gone = 0;
		for ( var i = Stickers.Count - 1; i >= 0; i-- )
		{
			if ( present.Contains( Stickers[i].Owner ) ) continue;
			Stickers.RemoveAt( i );
			gone++;
		}

		if ( gone > 0 ) Version++;
		return gone;
	}

	/// <summary>How many stickers <paramref name="owner"/> has on the world.</summary>
	public int CountOf( string owner )
	{
		var count = 0;
		foreach ( var s in Stickers )
		{
			if ( s.Owner == owner ) count++;
		}

		return count;
	}

	/// <summary>The characters of packed designs <paramref name="owner"/>'s stickers carry.</summary>
	public int CharsOf( string owner )
	{
		var chars = 0;
		foreach ( var s in Stickers )
		{
			if ( s.Owner == owner && s.Placement.Packed ) chars += s.Placement.Sticker.Length;
		}

		return chars;
	}

	/// <summary>
	/// Takes another machine's list as the book (on a client, what the host sent): each cleaned again, numbered as sent,
	/// at most <see cref="MostStickers"/>; a sticker that doesn't clean is dropped.
	/// </summary>
	public void Load( List<PicassoWorldSticker> sent )
	{
		Stickers.Clear();
		if ( sent is not null )
		{
			foreach ( var s in sent )
			{
				if ( s is null || string.IsNullOrEmpty( s.Owner ) || Stickers.Count >= MostStickers ) continue;
				var clean = Clean( s.Placement );
				if ( clean is null ) continue;
				var kept = new PicassoWorldSticker();
				kept.Id = s.Id;
				kept.Owner = Cut( s.Owner, 32 );
				kept.OwnerName = Cut( s.OwnerName, 64 );
				kept.Placement = clean;
				Stickers.Add( kept );
				if ( s.Id >= _next ) _next = s.Id + 1;
			}
		}

		Version++;
	}

	/// <summary>
	/// <paramref name="p"/> as the world takes it, or null: a stock design by name or a packed one (no links), finite
	/// world numbers, a unit normal, a width from <see cref="MinSize"/> to <see cref="MostSize"/>, a turn from -180 to
	/// 180, a tint or none; not mirrored, no wear, no material of its own (a decal shows the print).
	/// </summary>
	public PicassoStickerPlacement Clean( PicassoStickerPlacement p )
	{
		if ( p is null || string.IsNullOrEmpty( p.Sticker ) ) return null;
		var c = new PicassoStickerPlacement();
		c.Target = PicassoStickerPlacement.TargetWeapon;
		c.Packed = p.Packed;
		if ( p.Packed )
		{
			if ( p.Sticker.Length > PicassoStickerDesigns.PackedMost ) return null;
			var lower = p.Sticker.ToLowerInvariant();
			if ( lower.Contains( "://" ) || lower.Contains( "http" ) || lower.Contains( "www." ) ) return null;
			c.Sticker = p.Sticker;
		}
		else
		{
			if ( _stock.CodeOf( p.Sticker ) == "" ) return null;
			c.Sticker = p.Sticker;
		}

		if ( !Finite( p.Px ) || !Finite( p.Py ) || !Finite( p.Pz ) || !Finite( p.Nx ) || !Finite( p.Ny ) || !Finite( p.Nz ) || !Finite( p.Turn ) || !Finite( p.Size ) ) return null;
		if ( Math.Abs( p.Px ) > MostCoordinate || Math.Abs( p.Py ) > MostCoordinate || Math.Abs( p.Pz ) > MostCoordinate ) return null;
		var length = (float)Math.Sqrt( p.Nx * p.Nx + p.Ny * p.Ny + p.Nz * p.Nz );
		if ( length < 0.001f || length > 1000000f ) return null;
		c.Px = p.Px;
		c.Py = p.Py;
		c.Pz = p.Pz;
		c.Nx = p.Nx / length;
		c.Ny = p.Ny / length;
		c.Nz = p.Nz / length;
		c.Turn = Turned( p.Turn );
		c.Size = Math.Clamp( p.Size, MinSize, MostSize );
		c.Tint = PicassoStickerMaterials.IsColour( p.Tint ) ? p.Tint.ToLowerInvariant() : "";
		return c;
	}

	// A turn from -180 to 180 degrees
	static float Turned( float degrees )
	{
		var d = degrees % 360f;
		if ( d > 180f ) d -= 360f;
		if ( d < -180f ) d += 360f;
		return d;
	}

	bool RemoveOldest( string owner, bool packedOnly )
	{
		for ( var i = 0; i < Stickers.Count; i++ )
		{
			var s = Stickers[i];
			if ( s.Owner != owner || (packedOnly && !s.Placement.Packed) ) continue;
			Stickers.RemoveAt( i );
			Version++;
			return true;
		}

		return false;
	}

	static bool Finite( float value ) => !float.IsNaN( value ) && !float.IsInfinity( value );

	static string Cut( string text, int most )
	{
		text = text ?? "";
		return text.Length > most ? text.Substring( 0, most ) : text;
	}
}
