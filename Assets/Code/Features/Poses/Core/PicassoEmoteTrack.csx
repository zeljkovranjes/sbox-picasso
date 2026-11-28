/// <summary>
/// One of Picasso's recorded emotes (<c>Assets/poses/emotes/&lt;id&gt;.json</c>): sampled frames of each bone's
/// model-space turn from the citizen's bind pose (as a pose is saved), and the pelvis's move, at <see cref="Fps"/>.
/// Made offline from the animation workspace's retargets (Tools/PicassoEmotes). Bones by citizen name, so any rig the
/// armature mapping knows plays it. Engine-free.
/// </summary>
public sealed class PicassoEmoteTrack
{
	public float Fps { get; set; } = 10f;
	/// <summary>The bones, citizen names.</summary>
	public List<string> Bones { get; set; } = new List<string>();
	/// <summary>Every frame's turns: frame × bone × (x, y, z, w).</summary>
	public float[] Q { get; set; } = new float[0];
	/// <summary>Every frame's pelvis move: frame × (x, y, z), inches.</summary>
	public float[] P { get; set; } = new float[0];

	public int FrameCount => Bones.Count == 0 ? 0 : Q.Length / (Bones.Count * 4);

	public float Seconds => FrameCount <= 1 ? 0f : (FrameCount - 1) / Fps;

	/// <summary>Whether the arrays agree with each other.</summary>
	public bool IsValid => Bones.Count > 0 && Fps > 0f && Q.Length > 0 && Q.Length % (Bones.Count * 4) == 0 && P.Length == FrameCount * 3;

	/// <summary>The pelvis move of the last <see cref="Sample"/>.</summary>
	public Vector3 Root { get; private set; }

	/// <summary>
	/// Bone turns at <paramref name="seconds"/> into <paramref name="turns"/> (one per <see cref="Bones"/>), blended between
	/// the two frames around it; wraps round when <paramref name="loop"/>, else holds the last frame.
	/// </summary>
	public void Sample( float seconds, bool loop, Rotation[] turns )
	{
		var frames = FrameCount;
		if ( frames == 0 ) return;
		var at = seconds * Fps;
		if ( loop && frames > 1 ) at = at % (frames - 1);
		at = Math.Clamp( at, 0f, frames - 1f );
		var first = (int)MathF.Floor( at );
		var second = Math.Min( first + 1, frames - 1 );
		var t = at - first;
		var bones = Bones.Count;
		for ( int b = 0; b < bones && b < turns.Length; b++ )
		{
			var i = (first * bones + b) * 4;
			var j = (second * bones + b) * 4;
			var a = new Rotation( Q[i], Q[i + 1], Q[i + 2], Q[i + 3] );
			var c = new Rotation( Q[j], Q[j + 1], Q[j + 2], Q[j + 3] );
			turns[b] = PicassoIkMath.Normalize( PicassoIkMath.FastLerp( a, c, t ) );
		}
		var p = first * 3;
		var q = second * 3;
		Root = new Vector3( P[p] + (P[q] - P[p]) * t, P[p + 1] + (P[q + 1] - P[p + 1]) * t, P[p + 2] + (P[q + 2] - P[p + 2]) * t );
	}
}
