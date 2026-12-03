/// <summary>
/// Another player as this client shows them: their appearance object (null for a stand-in body, see
/// <see cref="PicassoAppearanceSystem.StandIn"/>), their controller and body, each section as it last arrived and as
/// it was last handed to the features (a section is read again only when the two differ).
/// </summary>
public sealed class PicassoAppearancePeer
{
	/// <summary>Their connection id (a stand-in's own name).</summary>
	public string Id { get; set; } = "";

	public PicassoAppearanceNet Net { get; set; }
	public PlayerController Player { get; set; }
	public SkinnedModelRenderer Body { get; set; }

	/// <summary>How much of them is worked on this frame (distance, on screen); shared with every feature showing them.</summary>
	public PicassoAppearanceSight Sight { get; set; } = new PicassoAppearanceSight();

	/// <summary>The body's model when the sections were handed on: another character hands them on again.</summary>
	public string Character { get; set; } = "";

	/// <summary>The body's model as last seen: compared every frame, so a model switch is handed on that frame.</summary>
	public Model BodyModel { get; set; }

	/// <summary>
	/// The game's Dresser on their body (found once per body; null for none), and whether it was dressing last frame:
	/// a dressing that ends has cleared material overrides, so their look's paints go on again.
	/// </summary>
	public Dresser BodyDresser { get; set; }
	public bool DresserFound { get; set; }
	public bool Dressing { get; set; }

	/// <summary>The appearance object's revision last read, and when its sections were last read anyway.</summary>
	public int Revision { get; set; } = -1;
	public float ReadAt { get; set; }

	/// <summary>Each section (see <see cref="PicassoAppearanceSystem.Sections"/>) as it arrived; a stand-in's are set directly.</summary>
	public string[] Incoming { get; set; } = new string[PicassoAppearanceSystem.Sections];

	/// <summary>Each section as it was last handed to the features (null: not yet).</summary>
	public string[] Shown { get; set; } = new string[PicassoAppearanceSystem.Sections];

	/// <summary>The server rules' mask for this player when their sections were last handed on (-1: not yet): a change in what the rules let them show hands everything on again.</summary>
	public int RulesMask { get; set; } = -1;

	/// <summary>The models feature's fallback version for this player last seen (a change hands the look and cosmetics on again).</summary>
	public int ModelsVersion { get; set; }

	/// <summary>
	/// A stand-in drawn off-screen (a card's picture, made far below the world): counts as near and on screen whatever the
	/// camera sees, so every section is handed to it. Never set for players.
	/// </summary>
	public bool AlwaysSeen { get; set; }

	/// <summary>Hands every section on again next frame (a new body, another character, other server rules).</summary>
	public void Reshow()
	{
		for ( int i = 0; i < Shown.Length; i++ ) Shown[i] = null;
	}
}
