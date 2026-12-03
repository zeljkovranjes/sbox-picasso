/// <summary>
/// The body's proportions you can change (Customize's morpher) and the bodies to start from, built for any player
/// model: each bone is put in a stretch of the skeleton by its name (citizen, Unreal, Mixamo and Valve biped names) and
/// its place (the spine bone carrying the neck or the collarbones is the chest), and each dial sizes its stretches.
/// <see cref="Factors"/> turns a look's amounts into each bone's size factors; the engine side
/// (<see cref="PicassoBodyMorpher"/>) poses the bones with them. A model whose bones aren't found has no such dials.
/// </summary>
public sealed class PicassoBodyDials
{
	/// <summary>The part name of dials for the whole body (height): they show in the Body dock, not a part's panel.</summary>
	public const string WholeBody = "Body";

	List<PicassoBodyDial> _all = new List<PicassoBodyDial>();
	List<PicassoBodyPreset> _presets = new List<PicassoBodyPreset>();
	string[] _build = new string[] { "shoulders", "chest", "waist", "hips", "arm_thickness", "leg_thickness" };
	string[] _stature = new string[] { "height", "neck", "arm_length", "leg_length" };

	public PicassoBodyDials()
	{
		Add( "height", "Character size", WholeBody, PicassoBodyDialKind.Grow, 0.15f, new PicassoBodySegment[0] );
		Add( "head", "Head size", "Head", PicassoBodyDialKind.Grow, 0.25f, new PicassoBodySegment[] { PicassoBodySegment.Head } );
		Add( "neck", "Neck length", "Head", PicassoBodyDialKind.Length, 0.6f, new PicassoBodySegment[] { PicassoBodySegment.Neck } );
		Add( "shoulders", "Shoulders", "Torso", PicassoBodyDialKind.Length, 0.35f, new PicassoBodySegment[] { PicassoBodySegment.Clavicle } );
		Add( "chest", "Chest", "Torso", PicassoBodyDialKind.Girth, 0.3f, new PicassoBodySegment[] { PicassoBodySegment.Chest } );
		Add( "waist", "Waist", "Torso", PicassoBodyDialKind.Girth, 0.35f, new PicassoBodySegment[] { PicassoBodySegment.Waist } );
		Add( "hips", "Hips", "Torso", PicassoBodyDialKind.Girth, 0.3f, new PicassoBodySegment[] { PicassoBodySegment.Pelvis } );
		Add( "arm_length", "Arm length", "Arms", PicassoBodyDialKind.Length, 0.25f, new PicassoBodySegment[] { PicassoBodySegment.UpperArm, PicassoBodySegment.LowerArm } );
		Add( "arm_thickness", "Arm width", "Arms", PicassoBodyDialKind.Girth, 0.45f, new PicassoBodySegment[] { PicassoBodySegment.UpperArm, PicassoBodySegment.LowerArm } );
		Add( "hands", "Hand size", "Hands", PicassoBodyDialKind.Grow, 0.3f, new PicassoBodySegment[] { PicassoBodySegment.Hand } );
		Add( "leg_length", "Leg length", "Legs", PicassoBodyDialKind.Length, 0.25f, new PicassoBodySegment[] { PicassoBodySegment.UpperLeg, PicassoBodySegment.LowerLeg } );
		Add( "leg_thickness", "Leg width", "Legs", PicassoBodyDialKind.Girth, 0.45f, new PicassoBodySegment[] { PicassoBodySegment.UpperLeg, PicassoBodySegment.LowerLeg } );
		Add( "feet", "Foot size", "Feet", PicassoBodyDialKind.Grow, 0.3f, new PicassoBodySegment[] { PicassoBodySegment.Foot } );

		// Handles on the body stand about a part's half thickness out
		Find( "head" ).Out = 6f;
		Find( "chest" ).Out = 8f;
		Find( "waist" ).Out = 7f;
		Find( "hips" ).Out = 8f;
		Find( "arm_thickness" ).Out = 2.5f;
		Find( "hands" ).Out = 3.5f;
		Find( "leg_thickness" ).Out = 4f;
		Find( "feet" ).Out = 4f;

		Preset( "slim", "Slim", _build, new string[] { "shoulders", "chest", "waist", "hips", "arm_thickness", "leg_thickness" }, new float[] { -0.2f, -0.45f, -0.55f, -0.35f, -0.5f, -0.5f } );
		Preset( "athletic", "Athletic", _build, new string[] { "shoulders", "chest", "waist", "hips", "arm_thickness", "leg_thickness" }, new float[] { 0.5f, 0.45f, -0.3f, -0.1f, 0.4f, 0.3f } );
		Preset( "heavy", "Heavy", _build, new string[] { "shoulders", "chest", "waist", "hips", "arm_thickness", "leg_thickness" }, new float[] { 0.15f, 0.55f, 0.9f, 0.6f, 0.6f, 0.6f } );
		Preset( "short", "Short", _stature, new string[] { "height", "neck", "arm_length", "leg_length" }, new float[] { -0.7f, -0.2f, -0.1f, -0.35f } );
		Preset( "tall", "Tall", _stature, new string[] { "height", "neck", "arm_length", "leg_length" }, new float[] { 0.7f, 0.15f, 0.15f, 0.35f } );
	}

	/// <summary>Every dial, the whole body's first, then head to feet.</summary>
	public List<PicassoBodyDial> All => _all;

	/// <summary>Slim, Athletic, Heavy (builds), Short, Tall (statures).</summary>
	public List<PicassoBodyPreset> Presets => _presets;

	/// <summary>The dial named <paramref name="name"/>, or null.</summary>
	public PicassoBodyDial Find( string name )
	{
		for ( int i = 0; i < _all.Count; i++ )
			if ( _all[i].Name == name ) return _all[i];
		return null;
	}

	/// <summary>The dials in the panel of the callout part <paramref name="part"/> ("Head", "Torso" …, or <see cref="WholeBody"/>).</summary>
	public List<PicassoBodyDial> For( string part )
	{
		var dials = new List<PicassoBodyDial>();
		for ( int i = 0; i < _all.Count; i++ )
			if ( _all[i].Part == part ) dials.Add( _all[i] );
		return dials;
	}

	/// <summary>Puts <paramref name="preset"/> on <paramref name="look"/>: the dials it owns take its amounts, the rest stay.</summary>
	public void Apply( PicassoBodyPreset preset, PicassoLook look )
	{
		for ( int i = 0; i < preset.Owns.Count; i++ ) look.SetBodyAmount( preset.Owns[i], preset.AmountOf( preset.Owns[i] ) );
	}

	/// <summary>Whether <paramref name="look"/> has exactly <paramref name="preset"/>'s amounts on the dials it owns.</summary>
	public bool Wears( PicassoBodyPreset preset, PicassoLook look )
	{
		var any = false;
		for ( int i = 0; i < preset.Owns.Count; i++ )
		{
			var dial = preset.Owns[i];
			var want = preset.AmountOf( dial );
			if ( MathF.Abs( look.BodyAmount( dial ) - want ) > 0.005f ) return false;
			if ( want != 0f ) any = true;
		}
		return any;
	}

	/// <summary>The stretch a bone named <paramref name="bone"/> belongs to by its name alone (the chest is found by its place, see <see cref="SegmentsOf"/>).</summary>
	public PicassoBodySegment SegmentOf( string bone )
	{
		var name = (bone ?? "").ToLowerInvariant();
		if ( name == "" ) return PicassoBodySegment.Other;
		// Bones that carry things rather than flesh: the weapon's hold, props, IK targets, cameras
		if ( name.Contains( "hold" ) || name.Contains( "weapon" ) || name.Contains( "prop" ) || name.StartsWith( "ik_" ) || name.Contains( "camera" ) || name.Contains( "attach" ) )
			return PicassoBodySegment.Other;
		if ( name.Contains( "finger" ) || name.Contains( "thumb" ) || name.Contains( "index" ) || name.Contains( "middle" ) || name.Contains( "ring" ) || name.Contains( "pinky" ) || name.Contains( "pinkie" ) )
			return PicassoBodySegment.Finger;
		if ( name.Contains( "hand" ) || name.Contains( "wrist" ) || name.Contains( "palm" ) ) return PicassoBodySegment.Hand;
		if ( name.Contains( "forearm" ) || name.Contains( "lowerarm" ) || name.Contains( "arm_lower" ) || name.Contains( "lower_arm" ) ) return PicassoBodySegment.LowerArm;
		if ( name.Contains( "clavicle" ) || name.Contains( "shoulder" ) || name.Contains( "collar" ) ) return PicassoBodySegment.Clavicle;
		if ( name.Contains( "arm" ) && !name.Contains( "armor" ) && !name.Contains( "armature" ) ) return PicassoBodySegment.UpperArm;
		if ( name.Contains( "toe" ) || name.StartsWith( "ball" ) || name.Contains( "_ball" ) ) return PicassoBodySegment.Toe;
		if ( name.Contains( "foot" ) || name.Contains( "ankle" ) ) return PicassoBodySegment.Foot;
		if ( name.Contains( "thigh" ) || name.Contains( "upleg" ) || name.Contains( "leg_upper" ) || name.Contains( "upperleg" ) || name.Contains( "upper_leg" ) )
			return PicassoBodySegment.UpperLeg;
		if ( name.Contains( "calf" ) || name.Contains( "shin" ) || name.Contains( "knee" ) || name.Contains( "leg" ) ) return PicassoBodySegment.LowerLeg;
		if ( name.Contains( "neck" ) ) return PicassoBodySegment.Neck;
		if ( name.Contains( "head" ) ) return PicassoBodySegment.Head;
		if ( name.Contains( "pelvis" ) || name.Contains( "hips" ) ) return PicassoBodySegment.Pelvis;
		if ( name.Contains( "chest" ) ) return PicassoBodySegment.Chest;
		if ( name.Contains( "spine" ) || name.Contains( "abdomen" ) || name.Contains( "waist" ) || name.Contains( "torso" ) ) return PicassoBodySegment.Waist;
		if ( name.Contains( "root" ) ) return PicassoBodySegment.Root;
		return PicassoBodySegment.Other;
	}

	/// <summary>
	/// Which side of the body a bone named <paramref name="bone"/> is on by its name: -1 left, 1 right, 0 down the middle
	/// ("hand_L", "upperarm_l", "LeftArm", "Bip01_L_Calf", "arm_upper_R_twist0").
	/// </summary>
	public int SideOf( string bone )
	{
		var name = (bone ?? "").ToLowerInvariant();
		if ( name.Contains( "left" ) || name.EndsWith( "_l" ) || name.Contains( "_l_" ) || name.StartsWith( "l_" ) || name.EndsWith( ".l" ) ) return -1;
		if ( name.Contains( "right" ) || name.EndsWith( "_r" ) || name.Contains( "_r_" ) || name.StartsWith( "r_" ) || name.EndsWith( ".r" ) ) return 1;
		return 0;
	}

	/// <summary>
	/// Each bone's stretch into <paramref name="into"/>, by name, then by place: a spine bone carrying the neck or a
	/// collarbone is the chest (spine_2 on the citizen, Spine2 on Mixamo, spine_03 on Unreal), so the waist is the rest.
	/// <paramref name="parents"/>[i] is bone i's parent (-1 for a root).
	/// </summary>
	public void SegmentsOf( string[] names, int[] parents, PicassoBodySegment[] into )
	{
		for ( int i = 0; i < names.Length; i++ ) into[i] = SegmentOf( names[i] );
		for ( int i = 0; i < names.Length; i++ )
		{
			if ( into[i] != PicassoBodySegment.Neck && into[i] != PicassoBodySegment.Clavicle ) continue;
			var parent = parents[i];
			if ( parent >= 0 && into[parent] == PicassoBodySegment.Waist ) into[parent] = PicassoBodySegment.Chest;
		}
	}

	/// <summary>
	/// Each bone's size factors for <paramref name="look"/>'s amounts: <paramref name="grow"/> (the bone and all on it,
	/// given once at the top of a stretch: the head, not again for a bone under it named head too), <paramref name="length"/>
	/// (along the bone) and <paramref name="girth"/> (across it). Whole-body dials grow the roots. True when any factor
	/// differs from 1 (the body needs posing).
	/// </summary>
	public bool Factors( PicassoBodySegment[] segments, int[] parents, PicassoLook look, float[] grow, float[] length, float[] girth )
	{
		var count = segments.Length;
		for ( int i = 0; i < count; i++ )
		{
			grow[i] = 1f;
			length[i] = 1f;
			girth[i] = 1f;
		}

		var any = false;
		for ( int d = 0; d < _all.Count; d++ )
		{
			var dial = _all[d];
			var amount = look.BodyAmount( dial.Name );
			if ( amount == 0f ) continue;
			var factor = dial.Factor( amount );

			for ( int i = 0; i < count; i++ )
			{
				var parent = parents[i];
				if ( dial.IsWhole() )
				{
					if ( parent >= 0 ) continue;
				}
				else
				{
					if ( !dial.Segments.Contains( segments[i] ) ) continue;
					// Grown once, at the top of its stretch: the bones under it follow
					if ( dial.Kind == PicassoBodyDialKind.Grow && parent >= 0 && segments[parent] == segments[i] ) continue;
				}

				if ( dial.Kind == PicassoBodyDialKind.Grow ) grow[i] *= factor;
				else if ( dial.Kind == PicassoBodyDialKind.Length ) length[i] *= factor;
				else girth[i] *= factor;
				any = true;
			}
		}
		return any;
	}

	void Add( string name, string label, string part, PicassoBodyDialKind kind, float reach, PicassoBodySegment[] segments )
	{
		var dial = new PicassoBodyDial();
		dial.Name = name;
		dial.Label = label;
		dial.Part = part;
		dial.Kind = kind;
		dial.Reach = reach;
		dial.Segments.AddRange( segments );
		_all.Add( dial );
	}

	void Preset( string name, string label, string[] owns, string[] dials, float[] amounts )
	{
		var preset = new PicassoBodyPreset();
		preset.Name = name;
		preset.Label = label;
		preset.Owns.AddRange( owns );
		for ( int i = 0; i < dials.Length; i++ )
		{
			var amount = new PicassoBodyAmount();
			amount.Dial = dials[i];
			amount.Amount = amounts[i];
			preset.Amounts.Add( amount );
		}
		_presets.Add( preset );
	}
}
