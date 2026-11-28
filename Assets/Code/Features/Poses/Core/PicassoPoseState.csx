/// <summary>
/// What other players see of your emote or pose (the network's emote section, JSON): the emote playing or held (by
/// catalog id) and its frame, a custom pose (bones, face, at most a few props), the weapon hidden, the worn cosmetics
/// hidden (by slot), and a count that goes up on each new start so the same emote plays again. Engine-free.
/// </summary>
public sealed class PicassoPoseState
{
	/// <summary>The catalog emote ("" for none, or for a custom pose in <see cref="Pose"/>).</summary>
	public string Emote { get; set; } = "";
	/// <summary>Held at this frame (0 to 1); below 0 it plays.</summary>
	public float Frame { get; set; } = -1f;
	/// <summary>A custom pose (no picture), or null.</summary>
	public PicassoPoseFile Pose { get; set; }
	public bool HideWeapon { get; set; }
	/// <summary>Worn cosmetic slots hidden while posing.</summary>
	public List<int> Hidden { get; set; } = new List<int>();
	/// <summary>Goes up on every start.</summary>
	public int Serial { get; set; }

	public bool IsActive => Emote != "" || Pose is not null;

	/// <summary>Why it can't be sent or shown, or "".</summary>
	public string Refusal()
	{
		if ( Emote is null || Emote.Length > 40 ) return "The emote is malformed.";
		if ( Emote != "" && !PicassoPoseLimits.IsIdent( Emote ) ) return "The emote is malformed.";
		if ( !float.IsFinite( Frame ) || Frame > 1f ) return "The frame is malformed.";
		if ( Hidden is null || Hidden.Count > 64 ) return "Too many hidden cosmetics.";
		foreach ( var slot in Hidden )
			if ( slot < 0 || slot > 255 ) return "A hidden cosmetic is malformed.";
		if ( Pose is not null )
		{
			if ( Pose.Picture is not null ) return "A pose sent to others carries no picture.";
			var why = PicassoPoseLimits.Refusal( Pose, true );
			if ( why != "" ) return why;
		}
		return "";
	}
}
