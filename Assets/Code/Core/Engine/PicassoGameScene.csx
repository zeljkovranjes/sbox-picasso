/// <summary>
/// Whether a scene is the game's own while playing, the one with players, the menu and the HUD. Every scene gets every
/// game system, previews too: a card's turning preview (a <see cref="Sandbox.UI.ScenePanel"/>, any game's or addon's),
/// and the engine's model thumbnails (a scene of its own per picture, ticked eight times). While a preview's scene
/// ticks it is <see cref="Game.ActiveScene"/>, so `Scene == Game.ActiveScene` alone let each system run its full frame
/// in it: a Workshop store saying hello to the cloud, the model picks and caches read from disk, the stock catalog
/// listed and loaded, the server rules' networked holder made, all again for every preview and thumbnail. Preview
/// scenes don't want the system scene (ScenePanel's), and the thumbnails' carries the engine's own name.
/// </summary>
public static class PicassoGameScene
{
	// The name SceneUtility gives the scene it draws a model's or object's thumbnail in
	const string ThumbnailScene = "RenderGameObjectToBitmap";

	/// <summary>True for the game's scene while playing and while it is the active one; false for previews and the editor's.</summary>
	public static bool Is( Scene scene )
	{
		if ( !Game.IsPlaying || scene is null || scene != Game.ActiveScene || scene.IsEditor ) return false;
		return scene.WantsSystemScene && scene.Name != ThumbnailScene;
	}
}
