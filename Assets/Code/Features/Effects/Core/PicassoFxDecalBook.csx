/// <summary>
/// Which effect decals are alive in the world and whether another may be made (<see cref="Admit"/>): at most
/// <see cref="PicassoFxCaps.DecalsPerPlayer"/> a player and <see cref="PicassoFxCaps.DecalsInWorld"/> in all (the
/// oldest, the player's own first, make room), each living at most <see cref="PicassoFxCaps.DecalMostSeconds"/>, and a
/// player making no more than <see cref="PicassoFxCaps.DecalsPerSecond"/> a second (a bucket of
/// <see cref="PicassoFxCaps.DecalBurst"/>). Slots are numbered; the engine keeps a decal object per slot and removes
/// the one in <see cref="Evicted"/> when a new one takes its place. Engine-free and allocation-free once its players are known.
/// </summary>
public sealed class PicassoFxDecalBook
{
	public const int Slots = PicassoFxCaps.DecalsInWorld * 2;
	const int MostOwners = 64;

	public string[] Owner { get; set; } = new string[Slots];
	public float[] Born { get; set; } = new float[Slots];
	public float[] Dies { get; set; } = new float[Slots];
	public bool[] Alive { get; set; } = new bool[Slots];

	/// <summary>The slot the last <see cref="Admit"/> gave the new decal, and the slot whose decal it pushed out (-1 for none).</summary>
	public int Slot { get; private set; } = -1;
	public int Evicted { get; private set; } = -1;

	/// <summary>The host's effects level (the effects system's <see cref="PicassoFxCaps"/>); null: the caps as written.</summary>
	public PicassoFxCaps Caps { get; set; }

	int Scaled( int cap ) => Caps is null ? cap : Caps.Scaled( cap );

	/// <summary>How many were refused by the rate since the start (for checks).</summary>
	public int Refused { get; private set; }

	string[] _owners = new string[MostOwners];
	float[] _tokens = new float[MostOwners];
	float[] _filled = new float[MostOwners];
	int _ownerCount;

	public int AliveCount
	{
		get
		{
			var n = 0;
			for ( int i = 0; i < Slots; i++ ) if ( Alive[i] ) n++;
			return n;
		}
	}

	public int CountOf( string owner )
	{
		var n = 0;
		for ( int i = 0; i < Slots; i++ ) if ( Alive[i] && Owner[i] == owner ) n++;
		return n;
	}

	/// <summary>Marks decals whose time is up dead at <paramref name="now"/>; the engine removes their objects (<see cref="Alive"/> false).</summary>
	public void Step( float now )
	{
		for ( int i = 0; i < Slots; i++ ) if ( Alive[i] && now >= Dies[i] ) Alive[i] = false;
	}

	/// <summary>
	/// Whether <paramref name="owner"/> may make a decal living <paramref name="seconds"/> at <paramref name="now"/>.
	/// True: it goes in <see cref="Slot"/> (its old decal, if any, in <see cref="Evicted"/>, must be removed).
	/// False: the player is over their rate.
	/// </summary>
	public bool Admit( string owner, float seconds, float now )
	{
		Slot = -1;
		Evicted = -1;
		owner = owner ?? "";
		var o = OwnerIndex( owner );
		var tokens = Math.Min( PicassoFxCaps.DecalBurst, _tokens[o] + (now - _filled[o]) * PicassoFxCaps.DecalsPerSecond );
		_filled[o] = now;
		if ( tokens < 1f )
		{
			_tokens[o] = tokens;
			Refused++;
			return false;
		}
		_tokens[o] = tokens - 1f;

		// Room: the player's oldest when they are at their cap, else a free slot, else the world's oldest
		var slot = -1;
		if ( CountOf( owner ) >= Math.Min( Scaled( PicassoFxCaps.DecalsPerPlayer ), Slots ) ) slot = Oldest( owner );
		if ( slot < 0 )
		{
			if ( AliveCount < Math.Min( Scaled( PicassoFxCaps.DecalsInWorld ), Slots ) )
			{
				for ( int i = 0; i < Slots && slot < 0; i++ ) if ( !Alive[i] ) slot = i;
			}
		}
		if ( slot < 0 ) slot = Oldest( null );
		if ( Alive[slot] ) Evicted = slot;

		seconds = seconds != seconds ? 0f : Math.Clamp( seconds, 0.1f, PicassoFxCaps.DecalMostSeconds );
		Owner[slot] = owner;
		Born[slot] = now;
		Dies[slot] = now + seconds;
		Alive[slot] = true;
		Slot = slot;
		return true;
	}

	/// <summary>How far through its fade slot <paramref name="slot"/> is at <paramref name="now"/>: 1 until its last second, then down to 0.</summary>
	public float Opacity( int slot, float now ) => Alive[slot] ? Math.Clamp( Dies[slot] - now, 0f, 1f ) : 0f;

	int Oldest( string owner )
	{
		var best = -1;
		for ( int i = 0; i < Slots; i++ )
		{
			if ( !Alive[i] || (owner is not null && Owner[i] != owner) ) continue;
			if ( best < 0 || Born[i] < Born[best] ) best = i;
		}
		return best;
	}

	int OwnerIndex( string owner )
	{
		for ( int i = 0; i < _ownerCount; i++ ) if ( _owners[i] == owner ) return i;
		if ( _ownerCount == MostOwners )
		{
			// Forget the first player known (their bucket starts full again)
			for ( int i = 1; i < MostOwners; i++ )
			{
				_owners[i - 1] = _owners[i];
				_tokens[i - 1] = _tokens[i];
				_filled[i - 1] = _filled[i];
			}
			_ownerCount--;
		}
		var at = _ownerCount++;
		_owners[at] = owner;
		_tokens[at] = PicassoFxCaps.DecalBurst;
		_filled[at] = -1000f;
		return at;
	}
}
