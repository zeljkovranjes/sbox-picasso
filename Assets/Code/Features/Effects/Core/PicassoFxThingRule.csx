/// <summary>
/// One "When ... then ..." rule of a thing's design (<see cref="PicassoFxThingRules"/>, saved in
/// <see cref="PicassoFxEntityDesign"/>): when (<see cref="When"/>, with its number <see cref="Value"/>), and what then
/// (<see cref="Then"/> with its colours, numbers and text: a sound's name, an action word, or a Picasso effect's
/// script). Engine-free.
/// </summary>
public sealed class PicassoFxThingRule
{
	public const int WhenAlways = 0;
	public const int WhenActive = 1;
	public const int WhenSpeedAbove = 2;
	public const int WhenSpeedBelow = 3;
	public const int WhenUsed = 4;
	public const int WhenTouched = 5;
	public const int WhenShot = 6;
	public const int WhenSpawned = 7;
	public const int WhenHeightAbove = 8;
	public const int WhenHeightBelow = 9;
	public const int WhenStopped = 10;
	public const int WhenMoving = 11;
	public const int WhenAliveFor = 12;
	public const int WhenKinds = 13;

	public const int ThenColour = 0;
	public const int ThenGlow = 1;
	public const int ThenEffectColour = 2;
	public const int ThenColourShift = 3;
	public const int ThenColourBySpeed = 4;
	public const int ThenPlayEffect = 5;
	public const int ThenPlaySound = 6;
	public const int ThenEffectOn = 7;
	public const int ThenEffectOff = 8;
	public const int ThenAction = 9;
	public const int ThenKinds = 10;

	public int When { get; set; }
	/// <summary>The when's number: a speed (in/s), a height above the ground (inches) or seconds alive.</summary>
	public float Value { get; set; }
	public int Then { get; set; }
	public string Colour { get; set; } = "#ffffff";
	public string Colour2 { get; set; } = "#000000";
	/// <summary>A glow (0 to 1), a shift's speed (times a second) or the slowest speed of a colour by speed.</summary>
	public float A { get; set; } = 1f;
	/// <summary>The fastest speed of a colour by speed.</summary>
	public float B { get; set; } = 400f;
	/// <summary>A shift's way ("pulse", "shift", "rainbow"), a sound's name, an action word or a Picasso effect's script.</summary>
	public string Text { get; set; } = "";

	public static List<string> WhenNames() => new List<string>
	{
		"Always", "While active", "Speed above", "Speed below", "Used", "Touched", "Shot", "Spawned", "Height above",
		"Height below", "Stopped", "Moving", "Alive for",
	};

	public static List<string> ThenNames() => new List<string>
	{
		"Colour", "Glow", "Effect colour", "Colour shift", "Colour by speed", "Play effect", "Play sound", "Effect on",
		"Effect off", "Do",
	};

	public static List<string> ShiftWays() => new List<string> { "pulse", "shift", "rainbow" };

	/// <summary>Whether the when has a number (a speed, a height or seconds).</summary>
	public static bool WhenHasValue( int when ) => when == WhenSpeedAbove || when == WhenSpeedBelow || when == WhenHeightAbove || when == WhenHeightBelow || when == WhenAliveFor;

	/// <summary>Whether the when is a moment (used, touched, shot, spawned) rather than a state that holds or not.</summary>
	public static bool WhenIsMoment( int when ) => when == WhenUsed || when == WhenTouched || when == WhenShot || when == WhenSpawned;

	/// <summary>Whether the then happens once as the when starts (a sound, an action) rather than holding while it does.</summary>
	public static bool ThenIsOnce( int then ) => then == ThenPlaySound || then == ThenAction;
}
