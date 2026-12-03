/// <summary>
/// The shared finish materials of the game's scene (<see cref="PicassoFinishSystem.Shared"/>), for callers that hold no
/// scene: <c>renderer.MaterialOverride = PicassoFinishMaterials.Get( item.Finish );</c>
/// </summary>
public static class PicassoFinishMaterials
{
	/// <summary>The shared material for finish code <paramref name="code"/>; null for "" or code that isn't a finish.</summary>
	public static Material Get( string code )
	{
		if ( string.IsNullOrWhiteSpace( code ) ) return null;
		var scene = Game.ActiveScene;
		var system = scene is null ? null : scene.GetSystem<PicassoFinishSystem>();
		return system is null ? null : system.Shared( code );
	}
}
