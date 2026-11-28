/// <summary>
/// Moves a model that animates by its own sequences: picks its idle, walk, run, air (jump, fall) and fly sequences
/// by name once (<see cref="Read"/>), then each frame the one that fits the player's speed and whether they stand on
/// the ground (<see cref="Pick"/>), with a playback rate matched to the speed. Also decides how a model moves at all
/// (<see cref="Plan"/>). Engine-free.
/// </summary>
public sealed class PicassoModelMotion
{
	/// <summary>Below this speed (inches a second) the body idles; above <see cref="RunSpeed"/> it runs.</summary>
	public const float IdleSpeed = 12f;
	public const float RunSpeed = 170f;
	/// <summary>The speeds a walk and a run sequence are taken to be made for (their rate follows the real speed).</summary>
	public const float WalkMadeFor = 90f;
	public const float RunMadeFor = 260f;
	/// <summary>How many of the citizen's key bones a model must share by name to be bone-merged onto it.</summary>
	public const int MergeBones = 14;

	/// <summary>The citizen's key bones, for <see cref="Plan"/>.</summary>
	public static string[] CitizenKeyBones() => new string[] {
		"pelvis", "spine_0", "spine_1", "spine_2", "neck_0", "head",
		"arm_upper_L", "arm_lower_L", "hand_L", "arm_upper_R", "arm_lower_R", "hand_R",
		"leg_upper_L", "leg_lower_L", "ankle_L", "leg_upper_R", "leg_lower_R", "ankle_R" };

	/// <summary>Sequence indices (-1: none).</summary>
	public int Idle { get; private set; } = -1;
	public int Walk { get; private set; } = -1;
	public int Run { get; private set; } = -1;
	public int Air { get; private set; } = -1;
	public int Fly { get; private set; } = -1;

	/// <summary>The rate the picked sequence plays at (see <see cref="Pick"/>).</summary>
	public float Rate { get; private set; } = 1f;

	/// <summary>Whether any sequence was found to play.</summary>
	public bool Any => Idle >= 0 || Walk >= 0 || Run >= 0 || Fly >= 0;

	/// <summary>
	/// How a model moves: <paramref name="kind"/> from its armature, <paramref name="shared"/> how many of
	/// <see cref="CitizenKeyBones"/> it has by name, whether it has an animation graph, and how many sequences.
	/// </summary>
	public static PicassoModelAnimation Plan( PicassoModelKind kind, int shared, bool graph, int sequences )
	{
		if ( shared >= MergeBones ) return PicassoModelAnimation.Merge;
		if ( kind == PicassoModelKind.Human ) return PicassoModelAnimation.Retarget;
		if ( graph ) return PicassoModelAnimation.Graph;
		if ( sequences > 0 ) return PicassoModelAnimation.Sequences;
		return PicassoModelAnimation.Still;
	}

	/// <summary>Picks the sequences from the model's sequence names (in index order).</summary>
	public void Read( List<string> names )
	{
		Idle = Best( names, "idle", "stand", "breath", "rest" );
		Walk = Best( names, "walk", "trot", "move", "crawl" );
		Run = Best( names, "run", "gallop", "sprint", "charge" );
		Fly = Best( names, "fly", "flap", "soar", "glide" );
		Air = Best( names, "fall", "jump", "air", "glide" );
		// Whatever there is stands in for what is missing
		if ( Walk < 0 ) Walk = Run;
		if ( Run < 0 ) Run = Walk;
		if ( Idle < 0 ) Idle = Walk >= 0 ? Walk : names is not null && names.Count > 0 ? 0 : -1;
		if ( Fly < 0 ) Fly = Air;
		if ( Air < 0 ) Air = Fly;
	}

	/// <summary>
	/// The sequence for this frame (-1: none): <paramref name="speed"/> along the ground (inches a second),
	/// <paramref name="grounded"/>, and whether the model is a bird (in the air it flies rather than falls).
	/// Sets <see cref="Rate"/>.
	/// </summary>
	public int Pick( float speed, bool grounded, bool bird )
	{
		Rate = 1f;
		if ( !grounded )
		{
			var air = bird && Fly >= 0 ? Fly : Air;
			if ( air >= 0 ) return air;
		}
		if ( speed < IdleSpeed ) return Idle;
		if ( speed < RunSpeed || Run < 0 )
		{
			Rate = Math.Clamp( speed / WalkMadeFor, 0.5f, 2f );
			return Walk >= 0 ? Walk : Idle;
		}
		Rate = Math.Clamp( speed / RunMadeFor, 0.6f, 2f );
		return Run;
	}

	// The first sequence whose lower-case name holds a word, trying the words in order; reverse/turn/death clips and
	// additive layers are passed over
	static int Best( List<string> names, string a, string b, string c, string d )
	{
		if ( names is null ) return -1;
		var words = new string[] { a, b, c, d };
		foreach ( var word in words )
		{
			for ( int i = 0; i < names.Count; i++ )
			{
				var name = (names[i] ?? "").ToLowerInvariant();
				if ( !name.Contains( word ) ) continue;
				if ( name.Contains( "death" ) || name.Contains( "die" ) || name.Contains( "turn" ) || name.Contains( "back" ) || name.Contains( "additive" ) || name.Contains( "delta" ) || name.Contains( "pose" ) ) continue;
				return i;
			}
		}
		return -1;
	}
}
