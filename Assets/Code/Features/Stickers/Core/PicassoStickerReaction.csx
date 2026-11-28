/// <summary>
/// What a sticker does when something happens to its wearer (the effects' events): on <see cref="Event"/> (Shoot, Hit,
/// Reload, Jump, Land, Key with <see cref="Key"/>, Hurt, Kill, Death, Respawn, WeaponChange, Crouch, Sprint) it plays
/// <see cref="Action"/> for <see cref="Seconds"/>: Flash (its finish flares), Glow (its print lights up), BorderRun (a
/// light runs round its border), Material (it turns into the material named in <see cref="Value"/>), Colour (its tint
/// turns to the colour in <see cref="Value"/>), Effect (the effect named in <see cref="Value"/> plays on it, round its
/// border when <see cref="Border"/>).
/// </summary>
public sealed class PicassoStickerReaction
{
	public const string Events = "Shoot Hit Reload Jump Land Key Hurt Kill Death Respawn WeaponChange Crouch Sprint";
	public const string Actions = "Flash Glow BorderRun Material Colour Effect";
	public const float MostSeconds = 30f;

	public string Event { get; set; } = "Shoot";
	/// <summary>The key (a to z, 0 to 9) for a Key event.</summary>
	public string Key { get; set; } = "";
	public string Action { get; set; } = "Flash";
	/// <summary>A material's, colour's or effect's name, for the actions that take one.</summary>
	public string Value { get; set; } = "";
	public bool Border { get; set; }
	public float Seconds { get; set; } = 0.5f;

	public static bool IsEvent( string name ) => name is not null && name != "" && ( " " + Events + " " ).Contains( " " + name + " " );
	public static bool IsAction( string name ) => name is not null && name != "" && ( " " + Actions + " " ).Contains( " " + name + " " );

	public PicassoStickerReaction Copy()
	{
		var r = new PicassoStickerReaction();
		r.Event = Event;
		r.Key = Key;
		r.Action = Action;
		r.Value = Value;
		r.Border = Border;
		r.Seconds = Seconds;
		return r;
	}
}
