/// <summary>
/// Everything that sets the menu's atmosphere besides the lights (<see cref="PicassoMenuLightSettings"/>): the stage,
/// the grade, the dust, each section's mood and the sounds. Read live, so they tune in play.
/// </summary>
public sealed class PicassoMenuAtmosphereSettings
{
	/// <summary>The floor and the backdrop.</summary>
	[Property] public PicassoMenuStageSettings Stage { get; set; } = new PicassoMenuStageSettings();

	/// <summary>The colour grade, grain, vignette and exposure.</summary>
	[Property] public PicassoMenuGradeSettings Grade { get; set; } = new PicassoMenuGradeSettings();

	/// <summary>The dust motes.</summary>
	[Property] public PicassoMenuMoteSettings Motes { get; set; } = new PicassoMenuMoteSettings();

	/// <summary>Each section's mood.</summary>
	[Property] public PicassoMenuMoodSettings Moods { get; set; } = new PicassoMenuMoodSettings();

	/// <summary>The room tone and clicks.</summary>
	[Property] public PicassoUiSoundSettings Sound { get; set; } = new PicassoUiSoundSettings();
}
