/// <summary>
/// The menu's sounds (<see cref="PicassoUiSound"/>), off by default: a very quiet room tone while the menu is open and
/// soft clicks on hover and select. Each volume is multiplied by your volume in the menu's settings (Sound). Read live.
/// </summary>
public sealed class PicassoUiSoundSettings
{
	/// <summary>The room tone's volume (0–1).</summary>
	[Property, Range( 0f, 1f )] public float Room { get; set; } = 0.7f;

	/// <summary>A hover tick's volume (0–1).</summary>
	[Property, Range( 0f, 1f )] public float Hover { get; set; } = 0.4f;

	/// <summary>A select click's volume (0–1).</summary>
	[Property, Range( 0f, 1f )] public float Select { get; set; } = 0.6f;

	/// <summary>A confirm (click and chime) volume (0–1).</summary>
	[Property, Range( 0f, 1f )] public float Confirm { get; set; } = 0.6f;

	/// <summary>How long the room tone takes to fade in or out, in seconds.</summary>
	[Property, Range( 0f, 5f )] public float RoomFadeSeconds { get; set; } = 1.5f;

	/// <summary>The shortest time between two hover ticks, in seconds (sweeping over a list doesn't rattle).</summary>
	[Property, Range( 0f, 0.5f )] public float HoverGapSeconds { get; set; } = 0.06f;
}
