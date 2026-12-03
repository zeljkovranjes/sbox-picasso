/// <summary>
/// One thing photo mode puts in the shot, on this machine only: a stand-in character (a copy of you or one of the
/// game's bodies, posed with an emote, a pose or by hand), a prop, or a light. Where it stands is in the photo's own
/// frame: inches and degrees from where your character stood when photo mode opened. Engine-free.
/// </summary>
public sealed class PicassoPhotoThing
{
	public const string StandIn = "standin";
	public const string Prop = "prop";
	public const string Light = "light";
	/// <summary>A stand-in that copies your character as others see it (else <see cref="Body"/> is a body's model path).</summary>
	public const string You = "you";

	/// <summary><see cref="StandIn"/>, <see cref="Prop"/> or <see cref="Light"/>.</summary>
	public string Kind { get; set; } = StandIn;
	public string Name { get; set; } = "";
	public float[] Position { get; set; } = new float[] { 0f, 0f, 0f };
	/// <summary>Pitch, yaw, roll in degrees.</summary>
	public float[] Angles { get; set; } = new float[] { 0f, 0f, 0f };
	public float Scale { get; set; } = 1f;

	/// <summary>A stand-in's body: <see cref="You"/>, or a body's model path from the known list.</summary>
	public string Body { get; set; } = "";
	/// <summary>A stand-in's emote or pose (a catalog id, or a saved pose's id), "" for none.</summary>
	public string Emote { get; set; } = "";
	/// <summary>The emote's frame held (0 to 1), -1 to play it.</summary>
	public float Frame { get; set; } = -1f;
	/// <summary>A pose made by hand (wins over <see cref="Emote"/>), null for none.</summary>
	public PicassoPoseFile Pose { get; set; }

	/// <summary>A prop's model, as a pose's props are (its own place and size are this thing's).</summary>
	public PicassoPoseProp Model { get; set; }

	/// <summary>A light: "point" or "spot".</summary>
	public string Shape { get; set; } = "point";
	/// <summary>A light's colour as #RRGGBB.</summary>
	public string Colour { get; set; } = "#FFFFFF";
	/// <summary>A light's brightness, 0 to <see cref="PicassoPhotoSet.MostBrightness"/>.</summary>
	public float Brightness { get; set; } = 2f;
	/// <summary>How far a light reaches, inches.</summary>
	public float Reach { get; set; } = 300f;

	public Vector3 At() => Position is null || Position.Length != 3 ? Vector3.Zero : new Vector3( Position[0], Position[1], Position[2] );

	public Angles Turn() => Angles is null || Angles.Length != 3 ? new Angles( 0f, 0f, 0f ) : new Angles( Angles[0], Angles[1], Angles[2] );

	public void Place( Vector3 at, Angles turn )
	{
		Position = new float[] { Round( at.x ), Round( at.y ), Round( at.z ) };
		Angles = new float[] { Round( turn.pitch ), Round( turn.yaw ), Round( turn.roll ) };
	}

	static float Round( float value ) => MathF.Round( value * 100f ) / 100f;
}
