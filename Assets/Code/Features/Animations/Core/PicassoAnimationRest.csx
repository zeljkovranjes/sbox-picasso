/// <summary>
/// A skeleton's rest pose as animations need it: where each humanoid bone (<see cref="PicassoAnimationBones"/>) rests,
/// in the character's model space (feet at 0, forward X, left Y, up Z). Clips are made on the citizen's rest
/// (<see cref="Standard"/> stands in for it where the model can't be read); another rest's limbs are lined up onto it
/// (<see cref="Align"/>), so an animation made on an A-pose plays the same on a T-pose rig. Engine-free.
/// </summary>
public sealed class PicassoAnimationRest
{
	public Vector3[] Positions { get; set; } = new Vector3[PicassoAnimationBones.Count];
	public bool[] Has { get; set; } = new bool[PicassoAnimationBones.Count];

	public void Set( int bone, Vector3 position )
	{
		if ( bone < 0 || bone >= PicassoAnimationBones.Count ) return;
		Positions[bone] = position;
		Has[bone] = true;
	}

	/// <summary>How high the pelvis rests above the ankles (0 when unknown).</summary>
	public float Height
	{
		get
		{
			if ( !Has[PicassoAnimationBones.Pelvis] ) return 0f;
			var feet = 0f;
			var count = 0;
			if ( Has[PicassoAnimationBones.AnkleL] )
			{
				feet += Positions[PicassoAnimationBones.AnkleL].z;
				count++;
			}
			if ( Has[PicassoAnimationBones.AnkleR] )
			{
				feet += Positions[PicassoAnimationBones.AnkleR].z;
				count++;
			}
			if ( count == 0 ) return 0f;
			return MathF.Max( 0f, Positions[PicassoAnimationBones.Pelvis].z - feet / count );
		}
	}

	/// <summary>The way bone <paramref name="bone"/>'s limb points at rest (see <see cref="PicassoAnimationBones.AimOf"/>), unit length; zero when this rest can't tell.</summary>
	public Vector3 Direction( int bone )
	{
		var from = PicassoAnimationBones.AlignFrom( bone );
		var aim = PicassoAnimationBones.AimOf( from );
		if ( aim < 0 || !Has[from] || !Has[aim] ) return Vector3.Zero;
		var d = Positions[aim] - Positions[from];
		var length = d.Length;
		return length < 0.0001f ? Vector3.Zero : d / length;
	}

	/// <summary>
	/// Per bone, the turn that lines this rest's limb up with <paramref name="onto"/>'s (identity where either can't
	/// tell): a pose made on <paramref name="onto"/> (model-space turns M) plays here as M times this turn on each
	/// bone's own rest.
	/// </summary>
	public void Align( PicassoAnimationRest onto, Rotation[] into )
	{
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var mine = Direction( b );
			var theirs = onto is null ? Vector3.Zero : onto.Direction( b );
			into[b] = mine.Length < 0.5f || theirs.Length < 0.5f ? Rotation.Identity : PicassoIkMath.Between( mine, theirs );
		}
	}

	/// <summary>
	/// A citizen-like rest in inches: standing, facing forward, arms hanging out at 45 degrees (an A-pose), used where
	/// the citizen's own can't be read.
	/// </summary>
	public static PicassoAnimationRest Standard()
	{
		var rest = new PicassoAnimationRest();
		rest.Set( 0, new Vector3( 0f, 0f, 40f ) );
		rest.Set( 1, new Vector3( 0f, 0f, 43f ) );
		rest.Set( 2, new Vector3( 0f, 0f, 48f ) );
		rest.Set( 3, new Vector3( 0f, 0f, 53f ) );
		rest.Set( 4, new Vector3( 0f, 0f, 60f ) );
		rest.Set( 5, new Vector3( 0f, 0f, 63f ) );
		for ( int side = 0; side < 2; side++ )
		{
			var y = side == 0 ? 1f : -1f;
			var o = side * 4;
			rest.Set( 6 + o, new Vector3( 0f, 2f * y, 57f ) );
			rest.Set( 7 + o, new Vector3( 0f, 7f * y, 57f ) );
			rest.Set( 8 + o, new Vector3( 0f, 14f * y, 50f ) );
			rest.Set( 9 + o, new Vector3( 0f, 21f * y, 43f ) );
			rest.Set( 14 + o, new Vector3( 0f, 4f * y, 38f ) );
			rest.Set( 15 + o, new Vector3( 0f, 4f * y, 21f ) );
			rest.Set( 16 + o, new Vector3( 0f, 4f * y, 4f ) );
			rest.Set( 17 + o, new Vector3( 5f, 4f * y, 1f ) );
		}
		return rest;
	}
}
