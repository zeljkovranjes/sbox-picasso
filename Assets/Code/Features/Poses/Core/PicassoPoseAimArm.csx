/// <summary>
/// The arms of a held weapon's aim (<see cref="PicassoPoseAim"/>), engine-free so it is tested: where each hand goes
/// for a hold type, and a two-bone arm solve that puts the hand there with only the upper arm and forearm turning (the
/// body's IK bent the spine and shoulder to reach, which the aim then dropped, so the hands fell short).
/// Model space: x forward, y left, z up.
/// </summary>
public static class PicassoPoseAimArm
{
	/// <summary>How straight a fully reached arm ends: a little bent, never locked.</summary>
	public const float MostReach = 0.97f;

	/// <summary>
	/// Where a hand goes for <paramref name="holdtype"/>, from the right shoulder in shares of the body's height
	/// (forward, left, up): the right hand's when <paramref name="right"/>, else the left's. Null: that hand stays the
	/// animgraph's (or the hold type is unknown).
	/// </summary>
	public static float[] Target( string holdtype, bool right )
	{
		switch ( holdtype )
		{
			// Out front at shoulder height, the arm nearly straight
			case "pistol": return right ? new float[] { 0.42f, 0.04f, -0.02f } : null;
			// The right hand at the chest by the shoulder, the left forward on the barrel
			case "rifle": return right ? new float[] { 0.12f, 0.05f, -0.1f } : new float[] { 0.32f, 0.07f, -0.08f };
			case "shotgun": return right ? new float[] { 0.12f, 0.05f, -0.11f } : new float[] { 0.3f, 0.07f, -0.1f };
			// The tube on the right shoulder: the right hand just below and in front of it, the left forward under it
			case "rpg": return right ? new float[] { 0.07f, 0.01f, -0.07f } : new float[] { 0.24f, 0f, -0.05f };
		}
		return null;
	}

	/// <summary>Which way the elbow points: down and out to the arm's own side.</summary>
	public static Vector3 Pole( bool right ) => new Vector3( 0f, right ? -0.6f : 0.6f, -1f ).Normal;

	/// <summary>
	/// The turns (model space, from the bind pose) of the upper arm and forearm (<c>[upper, lower]</c>) that bring the
	/// hand from its bind place <paramref name="hand"/> to <paramref name="target"/>, the shoulder staying at
	/// <paramref name="shoulder"/> and the elbow (bind place <paramref name="elbow"/>) bending towards
	/// <paramref name="pole"/>. A target out of reach is reached towards, the arm <see cref="MostReach"/> straight.
	/// </summary>
	public static Rotation[] Solve( Vector3 shoulder, Vector3 elbow, Vector3 hand, Vector3 target, Vector3 pole )
	{
		var a = (elbow - shoulder).Length;
		var b = (hand - elbow).Length;
		var toward = target - shoulder;
		var along = toward.Length;
		if ( a < 0.001f || b < 0.001f || along < 0.001f ) return new Rotation[] { Rotation.Identity, Rotation.Identity };
		var direction = toward / along;
		var reach = Math.Clamp( along, MathF.Abs( a - b ) + 0.01f, (a + b) * MostReach );
		// The elbow: law of cosines for its angle at the shoulder, out of the line towards the pole
		var cos = Math.Clamp( (a * a + reach * reach - b * b) / (2f * a * reach), -1f, 1f );
		var sin = MathF.Sqrt( MathF.Max( 0f, 1f - cos * cos ) );
		var side = PicassoIkMath.PlaneProject( pole, direction );
		if ( side.Length < 0.001f ) side = PicassoIkMath.PlaneProject( new Vector3( 0f, 0f, -1f ), direction );
		if ( side.Length < 0.001f ) side = PicassoIkMath.PlaneProject( new Vector3( 1f, 0f, 0f ), direction );
		side = side.Normal;
		var elbowNow = shoulder + direction * (a * cos) + side * (a * sin);
		var handNow = shoulder + direction * reach;
		var upper = PicassoIkMath.BetweenVectors( elbow - shoulder, elbowNow - shoulder );
		var forearm = upper * (hand - elbow);
		var lower = PicassoIkMath.Normalize( PicassoIkMath.BetweenVectors( forearm, handNow - elbowNow ) * upper );
		return new Rotation[] { upper, lower };
	}
}
