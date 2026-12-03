/// <summary>
/// One thing of photo mode's set as it stands in the world (<see cref="PicassoPhotoStaging"/>): its root object, and
/// for a stand-in its body, pose player and appearance stand-in, for a prop its loader, for a light its light. What it
/// was made from (<see cref="Key"/>) and the pose last put on it (<see cref="PoseKey"/>), so a change remakes or poses
/// only what changed.
/// </summary>
public sealed class PicassoPhotoStaged
{
	public string Key { get; set; } = "";
	public string Kind { get; set; } = "";
	public GameObject Root { get; set; }
	public SkinnedModelRenderer Body { get; set; }
	public PicassoPosePlayer Player { get; set; }
	public string StandInId { get; set; } = "";
	/// <summary>A copy of you: your picked player model going on its citizen, and your look on it once that is on.</summary>
	public PicassoModelsStillBody ModelsBody { get; set; }
	public PicassoAppearancePeer Peer { get; set; }
	public string PoseKey { get; set; } = "";
	public PicassoPoseProps Props { get; set; }
	public SkinnedModelRenderer Anchor { get; set; }
	public string PropKey { get; set; } = "";
	public PointLight Point { get; set; }
	public SpotLight Spot { get; set; }
	public string LightKey { get; set; } = "";
	public HighlightOutline Outline { get; set; }
}
