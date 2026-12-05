/// <summary>
/// Pictures for a part's Style tiles and the Body's skin tones: the worn model with one body group's choice shown alone
/// (every other group on its choice that shows nothing), in a skin, seen a little round from the front, through a
/// <see cref="PicassoStillCache"/> kept on disk (picasso/choice-stills). Each is framed round the bones of what its
/// group shows, by the group's name (a head, the trunk, the legs, the left hand: the stand-in stands with its arms out,
/// the feet); a group named otherwise by what was drawn. One per <see cref="PicassoLookSystem"/>, stepped every frame.
/// </summary>
public sealed class PicassoChoiceStills
{
	const string Tag = "picasso-choice-still";
	const string Folder = "picasso/choice-stills";
	const int Size = 128;
	// Frames and seconds a still is dressed before it is taken: drawn sooner after its body groups and skin changed, the
	// stand-in came out empty (every still after the first few failed, 2026-12-05)
	const int DressFrames = 3;
	const float DressSeconds = 0.2f;
	// Part of every key on disk: a still drawn another way is drawn again
	const string Drawing = "c4";

	PicassoStillCache _cache;
	PicassoBodyDials _dials;
	PicassoBodyChoices _choices = new PicassoBodyChoices();
	// The picture being dressed: its data as read once (group, choice, skin), the frames it has been dressed and since when
	string _dressing = "";
	string _group = "";
	int _choice;
	string _skin = "";
	int _dressed;
	float _dressedSince;

	public PicassoChoiceStills( PicassoBodyDials dials )
	{
		_dials = dials;
	}

	/// <summary>
	/// The picture of <paramref name="model"/> with body group <paramref name="group"/> on choice
	/// <paramref name="choice"/> ("" for no group: the model as it comes) in skin <paramref name="skin"/> ("" the
	/// model's own), or null while it waits its turn (or can't be made, see <see cref="Failed"/>).
	/// </summary>
	public Texture Still( string model, string group, int choice, string skin )
	{
		if ( string.IsNullOrEmpty( model ) ) return null;
		if ( _cache is null ) Make();
		return _cache.Still( KeyOf( model, group, choice, skin ), model, (group ?? "") + "\n" + choice + "\n" + (skin ?? "") );
	}

	/// <summary>Whether that picture couldn't be made (a tile keeps its name alone then).</summary>
	public bool Failed( string model, string group, int choice, string skin )
	{
		if ( _cache is null || string.IsNullOrEmpty( model ) ) return false;
		return _cache.Failed( KeyOf( model, group, choice, skin ) );
	}

	/// <summary>Before a list of pictures is built (with <see cref="Sweep"/> after it): unused pictures go.</summary>
	public void Hold()
	{
		if ( _cache is not null ) _cache.Hold();
	}

	public void Sweep()
	{
		if ( _cache is not null ) _cache.Sweep();
	}

	/// <summary>Every frame: the picture being made goes one step on.</summary>
	public void Step()
	{
		if ( _cache is not null ) _cache.Step();
	}

	public void Destroy()
	{
		if ( _cache is not null ) _cache.Destroy();
		_cache = null;
	}

	void Make()
	{
		_cache = new PicassoStillCache( Tag, Folder, Size );
		_cache.Spot = new Vector3( -8000f, -9000f, -30000f );
		// A little round from the front (the model looks along +x)
		_cache.View = new Angles( 6f, 200f, 0f );
		System.Func<SkinnedModelRenderer, bool> dress = stand => Dress( stand );
		_cache.Dress = dress;
		System.Func<SkinnedModelRenderer, Vector4> focus = stand => FocusOn( stand );
		_cache.Focus = focus;
	}

	// A file name's worth of what the picture shows
	static string KeyOf( string model, string group, int choice, string skin )
	{
		var text = new System.Text.StringBuilder();
		var name = model ?? "";
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		foreach ( var c in (name + "-" + (group ?? "") + "-" + choice + "-" + (skin ?? "") + "-" + Drawing).ToLowerInvariant() )
			text.Append( (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') ? c : '-' );
		var key = text.ToString();
		if ( key.Length <= 80 ) return key;
		// Long names: shortened, the whole one's fingerprint keeping them apart
		return key.Substring( 0, 60 ) + "-" + key.Md5().Substring( 0, 10 );
	}

	bool Dress( SkinnedModelRenderer stand )
	{
		var data = _cache.DressData;
		if ( data != _dressing )
		{
			_dressing = data;
			_dressed = 0;
			_dressedSince = RealTime.Now;
			var parts = data.Split( '\n' );
			_group = parts.Length > 0 ? parts[0] : "";
			_choice = parts.Length > 1 ? int.Parse( parts[1] ) : 0;
			_skin = parts.Length > 2 ? parts[2] : "";
		}
		if ( stand is null || stand.Model is null ) return true;
		if ( _dressed == 0 )
		{
			// The group alone: every other group on its first choice that shows nothing (the rest as they come)
			if ( _group != "" )
			{
				foreach ( var group in stand.Model.BodyParts )
				{
					if ( group.Name == _group )
					{
						stand.SetBodyGroup( group.Name, _choice );
						continue;
					}
					var index = 0;
					foreach ( var choice in group.Choices )
					{
						if ( !_choices.Shows( choice.Name ) )
						{
							stand.SetBodyGroup( group.Name, index );
							break;
						}
						index++;
					}
				}
			}
			stand.MaterialGroup = _skin;
		}
		_dressed++;
		return _dressed >= DressFrames && RealTime.Now - _dressedSince >= DressSeconds;
	}

	// Round the bones of what the group shows, with room for the flesh round them (inches): its name says which
	Vector4 FocusOn( SkinnedModelRenderer stand )
	{
		if ( stand is null || stand.Model is null ) return Vector4.Zero;
		var name = _group.ToLowerInvariant();
		var head = name.Contains( "head" ) || name.Contains( "face" ) || name.Contains( "hair" );
		var hand = name.Contains( "hand" ) || name.Contains( "glove" );
		var feet = name.Contains( "feet" ) || name.Contains( "foot" ) || name.Contains( "shoe" );
		var legs = name.Contains( "leg" ) || name.Contains( "pant" );
		var trunk = name.Contains( "chest" ) || name.Contains( "torso" ) || name.Contains( "body" ) || name.Contains( "top" ) || name.Contains( "shirt" );
		if ( !head && !hand && !feet && !legs && !trunk ) return Vector4.Zero;

		var model = stand.Model;
		var least = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		var most = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		var scale = 0f;
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			var bone = model.GetBoneName( b );
			// IK targets and rules stand anywhere (the citizen's hand_L_IK_target, hand_R_to_L_ikrule): not the part
			var low = bone.ToLowerInvariant();
			if ( low.Contains( "_ik" ) || low.Contains( "ik_" ) || low.Contains( "ikrule" ) ) continue;
			var segment = _dials.SegmentOf( bone );
			bool takes;
			if ( head ) takes = segment == PicassoBodySegment.Head;
			else if ( hand ) takes = (segment == PicassoBodySegment.Hand || segment == PicassoBodySegment.Finger) && _dials.SideOf( bone ) < 0;
			else if ( feet ) takes = segment == PicassoBodySegment.Foot || segment == PicassoBodySegment.Toe;
			else if ( legs ) takes = segment == PicassoBodySegment.Pelvis || segment == PicassoBodySegment.UpperLeg || segment == PicassoBodySegment.LowerLeg;
			else takes = segment == PicassoBodySegment.Chest || segment == PicassoBodySegment.Waist || segment == PicassoBodySegment.Clavicle || segment == PicassoBodySegment.Pelvis;
			if ( !takes ) continue;
			var at = PicassoEyesFollow.EyeWorldOf( stand, b );
			if ( at.w <= 0f ) continue;
			least = new Vector3( MathF.Min( least.x, at.x ), MathF.Min( least.y, at.y ), MathF.Min( least.z, at.z ) );
			most = new Vector3( MathF.Max( most.x, at.x ), MathF.Max( most.y, at.y ), MathF.Max( most.z, at.z ) );
			scale = at.w;
		}
		if ( scale <= 0f ) return Vector4.Zero;

		var centre = (least + most) * 0.5f;
		var half = (most - least) * 0.5f;
		var reach = MathF.Max( half.x, MathF.Max( half.y, half.z ) );
		// A head's bone sits low in it (at the top of the neck): the middle of the face is above it
		if ( head ) return new Vector4( centre.x, centre.y, centre.z + 3f * scale, reach + 5f * scale );
		var room = hand ? 2.5f : feet ? 3.5f : legs ? 5f : 7f;
		return new Vector4( centre.x, centre.y, centre.z, reach + room * scale );
	}
}
