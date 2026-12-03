/// <summary>
/// Every <see cref="PicassoItemSurface"/> in use, shared by key (the item, the part, the paint and its finish): many
/// players wearing the same skin draw with the same materials, so an animated skin is moved once a frame however many
/// wear it. <see cref="Tick"/> moves the animated ones seen this frame, as often as the nearest viewer needs: 60 times a
/// second near (under 750 inches), 30 at mid distance (under 2000), 10 far, never while unseen (the Player Model
/// Selector's skin schedule). A surface no item uses any more is dropped.
/// </summary>
public sealed class PicassoItemSurfaces
{
	const float NearDistance = 750f;
	const float MidDistance = 2000f;
	const double NearInterval = 1.0 / 60.0;
	const double MidInterval = 1.0 / 30.0;
	const double FarInterval = 1.0 / 10.0;

	Dictionary<string, PicassoItemSurface> _byKey = new Dictionary<string, PicassoItemSurface>();
	List<PicassoItemSurface> _animated = new List<PicassoItemSurface>();
	PicassoSkinAnimator _animator = new PicassoSkinAnimator();
	int _frame;

	public PicassoSkinAnimator Animator => _animator;

	/// <summary>How many surfaces are in use, and how many of them move (for checks).</summary>
	public int Count => _byKey.Count;
	public int AnimatedCount => _animated.Count;

	/// <summary>The frame number <see cref="Seen"/> compares against.</summary>
	public int Frame => _frame;

	/// <summary>The surface for <paramref name="key"/>, made when no item uses it yet; give it back with <see cref="Release"/>.</summary>
	public PicassoItemSurface Acquire( string key )
	{
		if ( _byKey.ContainsKey( key ) )
		{
			var shared = _byKey[key];
			shared.Users++;
			return shared;
		}

		var surface = new PicassoItemSurface( key );
		surface.Users = 1;
		_byKey[key] = surface;
		return surface;
	}

	/// <summary>Whether <paramref name="key"/>'s surface exists already (made and shown by another item).</summary>
	public bool Has( string key ) => _byKey.ContainsKey( key );

	/// <summary>Says an item no longer uses <paramref name="surface"/>.</summary>
	public void Release( PicassoItemSurface surface )
	{
		if ( surface is null ) return;
		surface.Users--;
		if ( surface.Users > 0 ) return;
		_byKey.Remove( surface.Key );
		_animated.Remove( surface );
	}

	/// <summary>
	/// Gives <paramref name="surface"/> (used by one item only) the key <paramref name="key"/> no surface has yet, so it
	/// can take a new paint in place (<see cref="PicassoItemSurface.Show"/>, its material kept) rather than one being
	/// made; false when it is shared or the key is taken.
	/// </summary>
	public bool Rekey( PicassoItemSurface surface, string key )
	{
		if ( surface is null || surface.Users != 1 || _byKey.ContainsKey( key ) ) return false;
		if ( !_byKey.ContainsKey( surface.Key ) || _byKey[surface.Key] != surface ) return false;
		_byKey.Remove( surface.Key );
		surface.Rename( key );
		_byKey[key] = surface;
		return true;
	}

	/// <summary>Notes whether <paramref name="surface"/> moves, after it was shown.</summary>
	public void Track( PicassoItemSurface surface )
	{
		var listed = _animated.Contains( surface );
		if ( surface.Animated && !listed ) _animated.Add( surface );
		else if ( !surface.Animated && listed ) _animated.Remove( surface );
	}

	/// <summary>Says <paramref name="surface"/> is in view this frame, <paramref name="distance"/> inches from the camera.</summary>
	public void Seen( PicassoItemSurface surface, float distance )
	{
		if ( surface.SeenFrame != _frame )
		{
			surface.SeenFrame = _frame;
			surface.Nearest = distance;
			return;
		}
		if ( distance < surface.Nearest ) surface.Nearest = distance;
	}

	/// <summary>
	/// Once a frame, after every item was shown: moves the animated surfaces seen, as often as they need, at the shared
	/// clock (<see cref="PicassoSkinAnimator.SharedSeconds"/>, read once). No allocation (a for loop: Breen boxes a
	/// list's enumerator).
	/// </summary>
	public void Tick( double now )
	{
		if ( _animated.Count > 0 ) _animator.Clock = PicassoSkinAnimator.SharedSeconds( DateTime.UtcNow.Ticks );
		for ( int i = 0; i < _animated.Count; i++ )
		{
			var surface = _animated[i];
			if ( surface.SeenFrame != _frame ) continue;
			var interval = surface.Nearest < NearDistance ? NearInterval : surface.Nearest < MidDistance ? MidInterval : FarInterval;
			if ( now - surface.LastRun >= interval ) surface.Animate( now, _animator );
		}
		_frame++;
	}
}
