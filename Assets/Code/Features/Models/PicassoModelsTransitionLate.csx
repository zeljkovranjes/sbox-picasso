/// <summary>
/// The character-switch transitions' late look: at the very end of every frame's update, after the features have
/// dressed the bodies (FinishUpdate 0 to 20) and the character watch has settled (1000), each transition that waits or
/// plays (<see cref="PicassoModelsTransition.Late"/>) covers what was put on its body this frame (the citizen's cosmetics,
/// paint and held items coming back at the swap) before the frame is drawn. Transitions follow it themselves while they
/// run. Nothing is allocated per frame.
/// </summary>
public sealed class PicassoModelsTransitionLate : GameObjectSystem
{
	List<PicassoModelsTransition> _following = new List<PicassoModelsTransition>();

	public PicassoModelsTransitionLate( Scene scene ) : base( scene )
	{
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 2000, Look, "PicassoModelsTransitionLate" );
	}

	/// <summary>How many transitions it looks at now (for checks).</summary>
	public int Following => _following.Count;

	/// <summary>Looks at <paramref name="transition"/> at the end of every frame, until <see cref="Unfollow"/>.</summary>
	public void Follow( PicassoModelsTransition transition )
	{
		if ( transition is not null && !_following.Contains( transition ) ) _following.Add( transition );
	}

	public void Unfollow( PicassoModelsTransition transition )
	{
		_following.Remove( transition );
	}

	// Backwards: one that finishes in its look unfollows
	void Look()
	{
		for ( int i = _following.Count - 1; i >= 0; i-- )
			if ( i < _following.Count ) _following[i].Late();
	}
}
