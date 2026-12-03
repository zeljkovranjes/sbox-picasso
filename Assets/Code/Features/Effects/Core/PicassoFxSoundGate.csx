/// <summary>
/// The limits every listener puts on effect sounds, whoever made them: each owner (a player, or the scene's objects
/// together) plays at most <see cref="PerSecond"/> a second on average (<see cref="Burst"/> at once), everyone together
/// at most <see cref="AllPerSecond"/>, nothing past <see cref="Reach"/>, and another player's sound is never louder than
/// <see cref="OthersLoudest"/>. Your own sounds go through the same counts (an effect that spams sound is caught in its
/// editor's preview) but not the loudness cap. Engine-free.
/// </summary>
public sealed class PicassoFxSoundGate
{
	public const float PerSecond = 4f;
	public const float Burst = 6f;
	public const float AllPerSecond = 16f;
	public const float AllBurst = 16f;
	/// <summary>Inches from the listener past which an effect sound isn't played.</summary>
	public const float Reach = 1500f;
	/// <summary>The loudest another player's (or an object's) effect sound plays, 0 to 1, before your own volume for them.</summary>
	public const float OthersLoudest = 0.6f;
	/// <summary>Owners kept at once; the longest quiet goes first.</summary>
	public const int MostOwners = 64;

	List<string> _owners = new List<string>();
	List<float> _tokens = new List<float>();
	List<float> _at = new List<float>();
	float _all = AllBurst;
	float _allAt = -1f;

	/// <summary>Whether <paramref name="owner"/> may play one more sound at <paramref name="now"/> (seconds); takes it if so.</summary>
	public bool Take( string owner, float now )
	{
		owner = owner ?? "";
		if ( _allAt < 0f ) _allAt = now;
		_all = Math.Min( AllBurst, _all + Math.Max( 0f, now - _allAt ) * AllPerSecond );
		_allAt = now;
		if ( _all < 1f ) return false;

		var i = _owners.IndexOf( owner );
		if ( i < 0 )
		{
			if ( _owners.Count >= MostOwners ) Forget( Quietest() );
			_owners.Add( owner );
			_tokens.Add( Burst );
			_at.Add( now );
			i = _owners.Count - 1;
		}
		var tokens = Math.Min( Burst, _tokens[i] + Math.Max( 0f, now - _at[i] ) * PerSecond );
		_at[i] = now;
		if ( tokens < 1f )
		{
			_tokens[i] = tokens;
			return false;
		}
		_tokens[i] = tokens - 1f;
		_all -= 1f;
		return true;
	}

	/// <summary>
	/// How loud a sound plays, 0 to 1 (0: not at all): <paramref name="asked"/> by the effect, capped for others'
	/// (<paramref name="mine"/> false), times the listener's own volume for that owner (<paramref name="listener"/>, 0 to
	/// 1; muted is 0); nothing past <see cref="Reach"/> (<paramref name="distance"/> inches).
	/// </summary>
	public static float Volume( float asked, bool mine, float listener, float distance )
	{
		if ( !float.IsFinite( asked ) || !float.IsFinite( listener ) || !float.IsFinite( distance ) || distance > Reach ) return 0f;
		var loudest = mine ? 1f : OthersLoudest;
		return Math.Min( Math.Clamp( asked, 0f, 1f ), loudest ) * Math.Clamp( listener, 0f, 1f );
	}

	/// <summary>A sound's pitch held to 0.5..2 (1 when it isn't a number).</summary>
	public static float CleanPitch( float pitch ) => float.IsFinite( pitch ) ? Math.Clamp( pitch, 0.5f, 2f ) : 1f;

	/// <summary>A sound's asked volume held to 0..1 (1 when it isn't a number).</summary>
	public static float CleanVolume( float volume ) => float.IsFinite( volume ) ? Math.Clamp( volume, 0f, 1f ) : 1f;

	int Quietest()
	{
		var best = 0;
		for ( int i = 1; i < _at.Count; i++ )
		{
			if ( _at[i] < _at[best] ) best = i;
		}
		return best;
	}

	void Forget( int i )
	{
		_owners.RemoveAt( i );
		_tokens.RemoveAt( i );
		_at.RemoveAt( i );
	}
}
