/// <summary>
/// What another player's effects may carry over the network, checked by the host before it takes or relays anything
/// and again by every receiver: the effects section's lists (<see cref="MostWorn"/> worn, <see cref="MostWeapon"/> of
/// the held weapon, each script at most <see cref="MostSource"/> characters, each name <see cref="MostName"/>), and an
/// effect event (a shot or a key: text up to <see cref="MostText"/>, finite points within <see cref="MostReach"/> of the
/// player's body). The host relays at most <see cref="RelayedPerSecond"/> events a second per player (a burst of
/// <see cref="RelayedBurst"/>).
/// </summary>
public static class PicassoEffectsNetLimits
{
	public const int MostWorn = 4;
	public const int MostWeapon = 4;
	public const int MostSource = PicassoFxCompiler.MaxSourceLength;
	public const int MostName = PicassoFxEffect.MaxNameLength;
	public const int MostText = 24;
	public const float MostReach = 20000f;
	/// <summary>The owner sends at most 6 a second; the burst allows two seconds' worth arriving together.</summary>
	public const float RelayedPerSecond = 6f;
	public const float RelayedBurst = 12f;

	/// <summary>
	/// Whether a list of shared effects fits: null or at most <paramref name="most"/> entries, each with a script within
	/// <see cref="MostSource"/>, a name within <see cref="MostName"/> and overrides that fit (<see cref="ParamsFit"/>).
	/// </summary>
	public static bool SharesFit( List<PicassoEffectShare> shares, int most )
	{
		if ( shares is null ) return true;
		if ( shares.Count > most ) return false;
		for ( int i = 0; i < shares.Count; i++ )
		{
			var share = shares[i];
			if ( share is null ) continue;
			if ( share.Source is not null && share.Source.Length > MostSource ) return false;
			if ( share.Name is not null && share.Name.Length > MostName ) return false;
			if ( !ParamsFit( share.Params ) ) return false;
		}
		return true;
	}

	/// <summary>
	/// Whether a share's knob overrides fit: null or empty, or at most <see cref="PicassoFxCaps.ParamsMostText"/>
	/// characters that clean to themselves (<see cref="PicassoFxParams.Clean"/>). Values are held to their declared
	/// ranges again where the script declares them.
	/// </summary>
	public static bool ParamsFit( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return true;
		return text.Length <= PicassoFxCaps.ParamsMostText && PicassoFxParams.Clean( text ) == text;
	}

	/// <summary>Whether events of <paramref name="kind"/> (<see cref="PicassoFxEvent"/>) travel between players: only shots (clicks) and keys (pressed and let go) do.</summary>
	public static bool Relayed( int kind ) => kind == PicassoFxEvent.Shoot || IsKey( kind );

	/// <summary>Whether <paramref name="kind"/> is a key's press or its letting go.</summary>
	public static bool IsKey( int kind ) => kind == PicassoFxEvent.Key || kind == PicassoFxEvent.KeyUp;

	/// <summary>Whether a key event's text is one key effects can name (a to z or 0 to 9, any case; see <see cref="PicassoFxKeys"/>).</summary>
	public static bool KeyFits( string text ) => PicassoFxKeys.SlotOf( text ) >= 0;

	/// <summary>Whether an event's text (a weapon's name, a key) fits.</summary>
	public static bool TextFits( string text ) => text is not null && text.Length <= MostText;

	/// <summary>Whether a shot from <paramref name="from"/> to <paramref name="to"/> is finite and within <see cref="MostReach"/> of the body at <paramref name="body"/>.</summary>
	public static bool ShotFits( Vector3 from, Vector3 to, Vector3 body ) => Near( from, body ) && Near( to, body );

	static bool Near( Vector3 point, Vector3 body )
	{
		if ( !float.IsFinite( point.x ) || !float.IsFinite( point.y ) || !float.IsFinite( point.z ) ) return false;
		return (point - body).Length <= MostReach;
	}
}
