/// <summary>
/// What an effect asks of the world it runs in: traces for colliding sprites (<see cref="Trace"/>, held to a budget a
/// frame: <see cref="TracesLeft"/>) and decals (<see cref="Decal"/>). The engine's adapter overrides it; on its own
/// (tests, the editor's checks) nothing is ever hit and no decal is made.
/// </summary>
public class PicassoFxWorld
{
	/// <summary>Traces left this frame for every effect together; the engine refills it each frame.</summary>
	public int TracesLeft { get; set; } = PicassoFxCaps.TracesPerFrame;

	/// <summary>Traces made since the start (for measuring).</summary>
	public int TracesMade { get; set; }

	/// <summary>Where the last <see cref="Trace"/> hit, and the surface's normal there.</summary>
	public float HitX { get; set; }
	public float HitY { get; set; }
	public float HitZ { get; set; }
	public float NormalX { get; set; }
	public float NormalY { get; set; } 
	public float NormalZ { get; set; } = 1f;

	// Each player's traces this frame (at most PicassoFxCaps.TracesPerPlayer)
	// (Properties, not fields: a script class deriving from this one can't reach its base's private fields in Breen)
	const int MostOwners = 64;
	public string[] TraceOwners { get; set; } = new string[MostOwners];
	public int[] TraceOwnerLeft { get; set; } = new int[MostOwners];
	public int TraceOwnerCount { get; set; }
	public int TraceOwner { get; set; } = -1;

	/// <summary>Each player's traces a frame (set by <see cref="NewFrame"/>).</summary>
	public int PlayerTraces { get; set; } = PicassoFxCaps.TracesPerPlayer;

	/// <summary>A new frame: every budget full again, <paramref name="frameTraces"/> for everyone and <paramref name="playerTraces"/> a player (the caps at the host's level: <see cref="PicassoFxCaps.Scaled"/>).</summary>
	public void NewFrame( int frameTraces, int playerTraces )
	{
		TracesLeft = Math.Max( 0, frameTraces );
		PlayerTraces = Math.Max( 0, playerTraces );
		TraceOwnerCount = 0;
		TraceOwner = -1;
	}

	/// <summary>The traces from now on are <paramref name="owner"/>'s (the wearer whose effect runs), held to their share a frame.</summary>
	public void ForOwner( string owner )
	{
		owner = owner ?? "";
		for ( int i = 0; i < TraceOwnerCount; i++ )
		{
			if ( TraceOwners[i] != owner ) continue;
			TraceOwner = i;
			return;
		}
		if ( TraceOwnerCount == MostOwners )
		{
			TraceOwner = -1;
			return;
		}
		TraceOwner = TraceOwnerCount++;
		TraceOwners[TraceOwner] = owner;
		TraceOwnerLeft[TraceOwner] = PlayerTraces;
	}

	/// <summary>Traces the current owner may still make this frame.</summary>
	public int OwnerTracesLeft => TraceOwner < 0 ? 0 : Math.Min( TracesLeft, TraceOwnerLeft[TraceOwner] );

	/// <summary>Traces from one point to another: true when something solid is in the way (its place and normal in Hit*/Normal*). Takes one from the frame's and the owner's budgets (<see cref="ForOwner"/>); none left: false.</summary>
	public bool Trace( float fromX, float fromY, float fromZ, float toX, float toY, float toZ )
	{
		if ( OwnerTracesLeft <= 0 ) return false;
		TracesLeft--;
		TraceOwnerLeft[TraceOwner]--;
		TracesMade++;
		return Cast( fromX, fromY, fromZ, toX, toY, toZ );
	}

	/// <summary>The trace itself, for the engine to override.</summary>
	public virtual bool Cast( float fromX, float fromY, float fromZ, float toX, float toY, float toZ ) => false;

	/// <summary>The surface word (<see cref="PicassoFxStep.Surfaces"/>) the last <see cref="Probe"/> found, "" when none.</summary>
	public string HitSurface { get; set; } = "";

	/// <summary>A trace as <see cref="Trace"/> (the same budgets) that also reads what the surface is (<see cref="HitSurface"/>); false when nothing is hit or no trace is left.</summary>
	public bool Probe( float fromX, float fromY, float fromZ, float toX, float toY, float toZ )
	{
		HitSurface = "";
		if ( OwnerTracesLeft <= 0 ) return false;
		TracesLeft--;
		TraceOwnerLeft[TraceOwner]--;
		TracesMade++;
		return CastSurface( fromX, fromY, fromZ, toX, toY, toZ );
	}

	/// <summary>The probe itself, for the engine to override: as <see cref="Cast"/>, and sets <see cref="HitSurface"/>.</summary>
	public virtual bool CastSurface( float fromX, float fromY, float fromZ, float toX, float toY, float toZ ) => false;

	/// <summary>
	/// Asks for a decal of <paramref name="kind"/> (<see cref="PicassoFxDecalKinds"/>) for <paramref name="owner"/> (the
	/// wearer's id) at a place facing out along a normal, <paramref name="size"/> inches across, tinted, living
	/// <paramref name="seconds"/>. The caps (<see cref="PicassoFxDecalBook"/>) decide; true when one was made.
	/// </summary>
	public virtual bool Decal( string owner, int kind, Vector3 at, Vector3 normal, float size, Color tint, float seconds ) => false;
}
