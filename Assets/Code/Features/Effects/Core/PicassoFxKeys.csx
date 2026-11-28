/// <summary>
/// The keys a player holds down, as their effects read them (<c>Key.Held( "g" )</c>, <c>Key.HeldFor( "g" )</c>): a letter
/// or number key is down from its press (<c>OnKey</c> / <c>OnKeyDown</c>) until it is let go (<c>OnKeyUp</c>); both are
/// relayed to other players, so a hold plays on their screens too. An up can be lost on the way (events travel
/// unreliably), so a key with no news for <see cref="ReleaseSeconds"/> lets go by itself (your own keys are kept fresh
/// while really held). One a player, shared by their effects; fixed arrays, nothing allocated.
/// </summary>
public sealed class PicassoFxKeys
{
	/// <summary>Letters a to z, then numbers 0 to 9.</summary>
	public const int Count = 36;
	/// <summary>How long a key stays held with no news of it, seconds.</summary>
	public const float ReleaseSeconds = 10f;

	// When each key went down, and when it was last heard of (the player's clock, seconds); -1 for up
	float[] _downAt = new float[Count];
	float[] _heardAt = new float[Count];

	public PicassoFxKeys()
	{
		Release();
	}

	/// <summary>The slot of a key's name ("g", "5", any case), -1 for none.</summary>
	public static int SlotOf( string key )
	{
		if ( key is null || key.Length != 1 ) return -1;
		var c = key[0];
		if ( c >= 'A' && c <= 'Z' ) c = (char)(c + 32);
		if ( c >= 'a' && c <= 'z' ) return c - 'a';
		if ( c >= '0' && c <= '9' ) return 26 + (c - '0');
		return -1;
	}

	/// <summary>Every key's name, a to z then 0 to 9 (what <c>OnKey</c> and <c>Key.Held</c> take).</summary>
	public static List<string> Names()
	{
		var names = new List<string>();
		for ( int i = 0; i < 26; i++ ) names.Add( ((char)('a' + i)).ToString() );
		for ( int i = 0; i < 10; i++ ) names.Add( i.ToString() );
		return names;
	}

	/// <summary>A key went down at <paramref name="now"/> (a repeat while held keeps its start).</summary>
	public void Down( string key, float now )
	{
		var slot = SlotOf( key );
		if ( slot < 0 ) return;
		if ( _downAt[slot] < 0f ) _downAt[slot] = now;
		_heardAt[slot] = now;
	}

	/// <summary>A held key is still held at <paramref name="now"/> (your own, polled).</summary>
	public void Still( string key, float now )
	{
		var slot = SlotOf( key );
		if ( slot >= 0 && _downAt[slot] >= 0f ) _heardAt[slot] = now;
	}

	public void Up( string key )
	{
		var slot = SlotOf( key );
		if ( slot >= 0 ) _downAt[slot] = -1f;
	}

	/// <summary>Lets go of every key with no news since <see cref="ReleaseSeconds"/> before <paramref name="now"/>.</summary>
	public void Expire( float now )
	{
		for ( int i = 0; i < Count; i++ )
		{
			if ( _downAt[i] >= 0f && now - _heardAt[i] > ReleaseSeconds ) _downAt[i] = -1f;
		}
	}

	/// <summary>Every key up (the player's effects stopped or were forgotten).</summary>
	public void Release()
	{
		for ( int i = 0; i < Count; i++ )
		{
			_downAt[i] = -1f;
			_heardAt[i] = -1f;
		}
	}

	/// <summary>Whether any key is held.</summary>
	public bool AnyHeld
	{
		get
		{
			for ( int i = 0; i < Count; i++ )
				if ( _downAt[i] >= 0f ) return true;
			return false;
		}
	}

	public bool Held( string key )
	{
		var slot = SlotOf( key );
		return slot >= 0 && _downAt[slot] >= 0f;
	}

	/// <summary>How long <paramref name="key"/> has been held at <paramref name="now"/>, seconds; 0 when it is up.</summary>
	public float HeldFor( string key, float now )
	{
		var slot = SlotOf( key );
		return slot >= 0 && _downAt[slot] >= 0f ? MathF.Max( 0f, now - _downAt[slot] ) : 0f;
	}
}
