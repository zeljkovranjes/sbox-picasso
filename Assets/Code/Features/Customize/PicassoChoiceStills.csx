/// <summary>
/// Pictures for a part's Style tiles and the Body's skin tones: the worn model with one body group's choice shown alone
/// (every other group on its choice that shows nothing), in a skin, seen a little round from the front, through a
/// <see cref="PicassoStillCache"/> kept on disk (picasso/choice-stills). A hands group is framed round the left hand
/// (the stand-in stands with its arms out); everything else by what was drawn. One per <see cref="PicassoLookSystem"/>,
/// stepped every frame.
/// </summary>
public sealed class PicassoChoiceStills
{
	const string Tag = "picasso-choice-still";
	const string Folder = "picasso/choice-stills";
	const int Size = 128;
	// Frames a still is dressed before it is taken (body groups and the skin settle)
	const int DressFrames = 2;
	// The radius framed round a hand, in inches
	const float HandRadius = 5f;
	// Part of every key on disk: a still drawn another way is drawn again
	const string Drawing = "c1";

	PicassoStillCache _cache;
	PicassoBodyDials _dials;
	PicassoBodyChoices _choices = new PicassoBodyChoices();
	// The picture being dressed: its data as read once (group, choice, skin), and the frames it has been dressed
	string _dressing = "";
	string _group = "";
	int _choice;
	string _skin = "";
	int _dressed;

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
		return _dressed >= DressFrames;
	}

	// A hands group: round the left hand (the arms are out to the sides); anything else by what was drawn
	Vector4 FocusOn( SkinnedModelRenderer stand )
	{
		if ( stand is null || stand.Model is null || !_group.ToLowerInvariant().Contains( "hand" ) ) return Vector4.Zero;
		var model = stand.Model;
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			var name = model.GetBoneName( b );
			if ( _dials.SegmentOf( name ) != PicassoBodySegment.Hand || _dials.SideOf( name ) >= 0 ) continue;
			var at = PicassoEyesFollow.EyeWorldOf( stand, b );
			if ( at.w <= 0f ) return Vector4.Zero;
			return new Vector4( at.x, at.y, at.z, HandRadius * at.w );
		}
		return Vector4.Zero;
	}
}
