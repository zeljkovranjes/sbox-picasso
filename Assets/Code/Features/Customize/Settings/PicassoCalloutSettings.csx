/// <summary>
/// How Customize's callouts lay out on screen, in UI pixels. Read live, so they tune in play.
/// </summary>
public sealed class PicassoCalloutSettings
{
	/// <summary>Space between the body's outline on screen and the label columns.</summary>
	[Property, Range( 0f, 200f )] public float ColumnGap { get; set; } = 48f;

	/// <summary>Space between two labels in one column.</summary>
	[Property, Range( 0f, 40f )] public float LabelGap { get; set; } = 8f;

	/// <summary>
	/// How far an anchor must be past the character's middle line on screen, at its own height, before its label
	/// moves to that side. Keeps a part right on the line from flicking between sides as you orbit.
	/// </summary>
	[Property, Range( 0f, 60f )] public float SideSwitchMargin { get; set; } = 6f;

	/// <summary>
	/// How much further from the camera than the spine (at its height) an anchor may be and still count as seen,
	/// in inches on a citizen-sized model. Further than this and it's round the far side of the body, so its
	/// callout hides.
	/// </summary>
	[Property, Range( 0f, 20f )] public float OcclusionTolerance { get; set; } = 3f;

	/// <summary>
	/// How far round from straight on (degrees) the camera may see a front-only part (the face, the chest) and still
	/// show its callout.
	/// </summary>
	[Property, Range( 0f, 180f )] public float FrontViewAngle { get; set; } = 80f;

	/// <summary>Space between an open part's anchor and its panel.</summary>
	[Property, Range( 0f, 400f )] public float FocusGap { get; set; } = 150f;

	/// <summary>
	/// How far round from straight in front the camera looks at an open part with a front (face, chest), in degrees.
	/// </summary>
	[Property, Range( -90f, 90f )] public float FocusYaw { get; set; } = 15f;

	/// <summary>How far the camera looks down at an open part, in degrees.</summary>
	[Property, Range( -60f, 60f )] public float FocusPitch { get; set; } = 5f;

	/// <summary>How far a feature moves at a full pull when you shape the face, in inches on a citizen-sized model.</summary>
	[Property, Range( 0.2f, 3f )] public float FaceReach { get; set; } = 0.8f;

	/// <summary>How far past its outermost features the face can be taken hold of, in inches on a citizen-sized model.</summary>
	[Property, Range( 0.2f, 3f )] public float FaceMargin { get; set; } = 0.9f;

	/// <summary>
	/// How close labels may come to the screen's edges: the left one clears the badge buttons, the right one
	/// the page side.
	/// </summary>
	[Property, Range( 0f, 400f )] public float LeftMargin { get; set; } = 120f;
	[Property, Range( 0f, 400f )] public float RightMargin { get; set; } = 32f;
	[Property, Range( 0f, 200f )] public float TopMargin { get; set; } = 24f;
	[Property, Range( 0f, 200f )] public float BottomMargin { get; set; } = 24f;

	/// <summary>The flat run of the leader line from its elbow into the label.</summary>
	[Property, Range( 0f, 60f )] public float TailLength { get; set; } = 12f;

	/// <summary>How thick a leader line is (the spec's world labels: 2px).</summary>
	[Property, Range( 1f, 10f )] public float LineThickness { get; set; } = 2f;
}
