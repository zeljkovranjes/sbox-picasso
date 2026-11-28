/// <summary>
/// Finds an effect joint's bone on a rig whose names none of <see cref="PicassoFxJoints.Points"/> spell, the way the
/// humanoid retargeter's auto-mapper reads names (its word tables, Core/Mapping/AutoMapper.cs): a name is cut into
/// words (after any "namespace:", at separators, lower-to-upper case changes and letter-digit changes), helper bones
/// (twist, roll, ik, end, ...) are passed over, the side words (l, left, r, right, ...) give its side, rig words (bip,
/// j, def, ...) and numbers are dropped, and what is left (its core: "forearm", "upperarm", "spine") names the part.
/// The chest is the spine bone nearest seven tenths of the way from the hips up to the neck. Engine-free.
/// </summary>
public sealed class PicassoFxBoneRoles
{
	string[] _left = new string[] { "l", "left", "lft" };
	string[] _right = new string[] { "r", "right", "rgt" };
	string[] _excluded = new string[] { "twist", "roll", "share", "helper", "ik", "end", "nub", "tip", "dummy", "null", "control" };
	// Words a rig puts on every bone (Valve's ValveBiped, bip and bip01, VRM's J_Bip_C_, Blender's DEF-): no part of the name
	string[] _noise = new string[] { "valve", "biped", "valvebiped", "mixamorig", "bip", "j", "c", "def", "mch", "x", "stretch", "jnt", "sk", "b" };
	string[] _hips = new string[] { "hips", "hip", "pelvis" };
	string[] _spine = new string[] { "spine", "chest", "torso", "waist", "lowerback", "abdomen", "vertebrae", "vertebraet", "lumbar", "thoracic", "upperchest" };
	string[] _neck = new string[] { "neck", "vertebraec", "cervical" };
	string[] _head = new string[] { "head", "skull", "cranium" };
	string[] _lowerArm = new string[] { "forearm", "lowerarm", "lowarm", "armlower", "elbow", "radius", "ulna" };
	string[] _hand = new string[] { "hand", "wrist" };
	string[] _lowerLeg = new string[] { "lowerleg", "lowleg", "leglower", "calf", "shin", "knee", "tibia" };
	string[] _foot = new string[] { "foot", "ankle" };
	// How far up from the hips to the neck the chest is looked for
	const float ChestRise = 0.7f;

	List<string> _words = new List<string>();
	// The rig last read: each bone's core and side, by its index
	List<string> _cores = new List<string>();
	List<string> _sides = new List<string>();

	/// <summary>Reads a rig's bone names, in order, once: <see cref="Find"/> answers from them.</summary>
	public void Read( List<string> names )
	{
		_cores.Clear();
		_sides.Clear();
		foreach ( var name in names )
		{
			_cores.Add( Core( name ) );
			_sides.Add( Side( name ) );
		}
	}

	/// <summary>
	/// The index of <paramref name="joint"/>'s bone (a <see cref="PicassoFxJoints"/> id) among the names last
	/// <see cref="Read"/>, or -1. <paramref name="heights"/> is each bone's height in the model's rest pose (for the chest).
	/// </summary>
	public int Find( List<float> heights, int joint )
	{
		if ( joint == PicassoFxJoints.Head || joint == PicassoFxJoints.Eyes || joint == PicassoFxJoints.Crown ) return First( _head, "" );
		if ( joint == PicassoFxJoints.Neck ) return First( _neck, "" );
		if ( joint == PicassoFxJoints.Hips ) return First( _hips, "" );
		if ( joint == PicassoFxJoints.Chest ) return Chest( heights );
		if ( joint == PicassoFxJoints.LeftElbow ) return First( _lowerArm, "l" );
		if ( joint == PicassoFxJoints.RightElbow ) return First( _lowerArm, "r" );
		if ( joint == PicassoFxJoints.LeftHand ) return First( _hand, "l" );
		if ( joint == PicassoFxJoints.RightHand || joint == PicassoFxJoints.Weapon || joint == PicassoFxJoints.Muzzle ) return First( _hand, "r" );
		if ( joint == PicassoFxJoints.LeftKnee ) return First( _lowerLeg, "l" );
		if ( joint == PicassoFxJoints.RightKnee ) return First( _lowerLeg, "r" );
		if ( joint == PicassoFxJoints.LeftFoot ) return First( _foot, "l" );
		if ( joint == PicassoFxJoints.RightFoot ) return First( _foot, "r" );
		return -1;
	}

	/// <summary>A bone name's core ("ValveBiped.Bip01_L_Forearm" is "forearm"), or "" for a helper bone.</summary>
	public string Core( string name )
	{
		if ( !Split( name ) ) return "";
		var core = "";
		foreach ( var word in _words )
		{
			if ( Has( _left, word ) || Has( _right, word ) || Has( _noise, word ) || char.IsDigit( word[0] ) ) continue;
			core += word;
		}
		return core;
	}

	/// <summary>A bone name's side: "l", "r" or "" (the middle).</summary>
	public string Side( string name )
	{
		if ( !Split( name ) ) return "";
		foreach ( var word in _words )
		{
			if ( Has( _left, word ) ) return "l";
			if ( Has( _right, word ) ) return "r";
		}
		return "";
	}

	int First( string[] cores, string side )
	{
		for ( int i = 0; i < _cores.Count; i++ )
			if ( _sides[i] == side && Has( cores, _cores[i] ) ) return i;
		return -1;
	}

	int Chest( List<float> heights )
	{
		var hips = First( _hips, "" );
		var neck = First( _neck, "" );
		var best = -1;
		var bestMiss = float.MaxValue;
		for ( int i = 0; i < _cores.Count && i < heights.Count; i++ )
		{
			if ( _sides[i] != "" || !Has( _spine, _cores[i] ) ) continue;
			// Without the hips and neck to measure between, the highest spine bone
			var miss = hips >= 0 && neck >= 0 ? MathF.Abs( heights[i] - (heights[hips] + (heights[neck] - heights[hips]) * ChestRise) ) : -heights[i];
			if ( miss >= bestMiss ) continue;
			bestMiss = miss;
			best = i;
		}
		return best;
	}

	// Cuts name into lower-case words in _words; false for a helper bone (or nothing)
	bool Split( string name )
	{
		_words.Clear();
		if ( string.IsNullOrEmpty( name ) ) return false;
		var colon = name.LastIndexOf( ':' );
		var text = colon >= 0 ? name.Substring( colon + 1 ) : name;
		var word = new System.Text.StringBuilder();
		for ( int i = 0; i <= text.Length; i++ )
		{
			var c = i < text.Length ? text[i] : ' ';
			// A separator ends the word; a lower-to-upper case change or a letter-digit change starts the next one
			if ( !char.IsLetterOrDigit( c ) )
			{
				Keep( word );
				continue;
			}
			if ( word.Length > 0 )
			{
				var last = word[word.Length - 1];
				if ( (char.IsLower( last ) && char.IsUpper( c )) || char.IsLetter( last ) != char.IsLetter( c ) ) Keep( word );
			}
			word.Append( c );
		}
		foreach ( var w in _words )
			if ( Has( _excluded, w ) ) return false;
		return _words.Count > 0;
	}

	void Keep( System.Text.StringBuilder word )
	{
		if ( word.Length == 0 ) return;
		_words.Add( word.ToString().ToLowerInvariant() );
		word.Clear();
	}

	static bool Has( string[] list, string word )
	{
		foreach ( var each in list )
			if ( each == word ) return true;
		return false;
	}
}
