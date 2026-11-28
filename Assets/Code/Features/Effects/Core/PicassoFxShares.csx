/// <summary>
/// What every player's effects may draw a frame of the effect-code additions' own things, per player and for the
/// whole scene: trail points (recorded trails' too), connecting lines, chain segments, texts and lightning segments (see
/// the caps in <see cref="PicassoFxCaps"/>).
/// One is shared by every run in the scene (yours too, so the host's client holds the same caps), refilled each frame
/// (<see cref="NewFrame"/>) at the host's level (<see cref="Factor"/>, as <see cref="PicassoFxCaps.Scaled"/>). A run
/// asks with <see cref="Take"/>; what it isn't given it doesn't draw. Nothing allocates per frame.
/// </summary>
public sealed class PicassoFxShares
{
	public const int TrailPoints = 0;
	public const int ConnectLines = 1;
	public const int ChainSegments = 2;
	public const int Texts = 3;
	/// <summary>Lightning segments (batch 6).</summary>
	public const int ArcSegments = 4;
	public const int Kinds = 5;
	const int MostOwners = 64;

	int[] _world = new int[Kinds];
	string[] _owners = new string[MostOwners];
	int[] _left = new int[MostOwners * Kinds];
	int _ownerCount;
	PicassoFxCaps _caps = new PicassoFxCaps();

	/// <summary>The host's level (1 at Normal; held to <see cref="PicassoFxCaps.LeastFactor"/>..<see cref="PicassoFxCaps.MostFactor"/>).</summary>
	public float Factor { get; private set; } = 1f;

	public PicassoFxShares()
	{
		NewFrame( 1f );
	}

	/// <summary>A count cap at the host's level, through <see cref="PicassoFxCaps.Scaled"/>.</summary>
	public int Scaled( int cap ) => _caps.Scaled( cap );

	/// <summary>The cap a player has of <paramref name="kind"/> a frame, at the host's level.</summary>
	public int PlayerCap( int kind ) => Scaled( kind == TrailPoints ? PicassoFxCaps.TrailPointsPerPlayer : kind == ConnectLines ? PicassoFxCaps.ConnectLinesPerPlayer
		: kind == ChainSegments ? PicassoFxCaps.ChainSegmentsPerPlayer : kind == ArcSegments ? PicassoFxCaps.ArcSegmentsPerPlayer : PicassoFxCaps.TextMostAlive );

	/// <summary>The cap the whole scene has of <paramref name="kind"/> a frame, at the host's level.</summary>
	public int WorldCap( int kind ) => Scaled( kind == TrailPoints ? PicassoFxCaps.TrailPointsInWorld : kind == ConnectLines ? PicassoFxCaps.ConnectLinesInWorld
		: kind == ChainSegments ? PicassoFxCaps.ChainSegmentsInWorld : kind == ArcSegments ? PicassoFxCaps.ArcSegmentsInWorld : PicassoFxCaps.TextsInWorld );

	/// <summary>A new frame: everything full again at the host's level <paramref name="factor"/>.</summary>
	public void NewFrame( float factor )
	{
		_caps.Use( factor );
		Factor = _caps.Factor;
		for ( int k = 0; k < Kinds; k++ ) _world[k] = WorldCap( k );
		_ownerCount = 0;
	}

	/// <summary>Takes up to <paramref name="count"/> of <paramref name="kind"/> for <paramref name="owner"/> this frame; returns how many it may draw.</summary>
	public int Take( string owner, int kind, int count )
	{
		if ( kind < 0 || kind >= Kinds || count <= 0 ) return 0;
		var o = OwnerOf( owner ?? "" );
		if ( o < 0 ) return 0;
		var at = o * Kinds + kind;
		var given = Math.Min( count, Math.Min( _left[at], _world[kind] ) );
		if ( given <= 0 ) return 0;
		_left[at] -= given;
		_world[kind] -= given;
		return given;
	}

	/// <summary>What is left of <paramref name="kind"/> for the whole scene this frame.</summary>
	public int WorldLeft( int kind ) => kind >= 0 && kind < Kinds ? _world[kind] : 0;

	int OwnerOf( string owner )
	{
		for ( int i = 0; i < _ownerCount; i++ ) if ( _owners[i] == owner ) return i;
		if ( _ownerCount == MostOwners ) return -1;
		var o = _ownerCount++;
		_owners[o] = owner;
		for ( int k = 0; k < Kinds; k++ ) _left[o * Kinds + k] = PlayerCap( k );
		return o;
	}
}
