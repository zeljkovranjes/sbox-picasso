/// <summary>
/// One of your own finishes in the finish editor (<see cref="PicassoFinishPanel"/>: presets, material, colour,
/// metalness, roughness, glow, iridescence, holographic, a layer and its motion). Every change is saved and shows at
/// once on everything using the finish. Its name is the Weapons window's header field.
/// </summary>
public sealed class PicassoWeaponFinishEditor : Sandbox.UI.Panel
{
	public PicassoWeaponFinishEditor( PicassoWeaponSystem system, int index )
	{
		AddClass( "picasso-weapon-finish" );
		var finish = system.Finish( index );
		if ( finish is null ) return;

		// Everything (material, colour, metalness, roughness, glow, effects, layer, motion, presets): the finish editor,
		// live; each change is written as the finish's code
		System.Action<PicassoItemFinish> changed = f => system.SetFinishSource( index, new PicassoItemFinishSource().Write( f ) );
		AddChild( new PicassoFinishPanel( finish, changed ) );
	}
}
