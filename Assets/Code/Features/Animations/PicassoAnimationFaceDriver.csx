/// <summary>
/// Lays an animation's face (<see cref="PicassoAnimationClip.Faces"/>: each shape's amount this frame) over a body's
/// face morphs: each shape is a few face morphs at a weight (<see cref="PicassoAnimationFaces.MorphsOf"/>: the cartoon
/// citizen's and the human citizen's names),
/// shown on top of the body's own weights (its look's face sculpt), never saved into the look. Morphs the body lacks
/// are left out. <see cref="Restore"/> puts the body's own weights back. The pairs are worked out when a clip starts;
/// nothing is allocated per frame.
/// </summary>
public sealed class PicassoAnimationFaceDriver
{
	const int MostMorphs = 64;

	SkinnedModelRenderer _body;
	List<string> _morphs = new List<string>();
	float[] _own = new float[MostMorphs];
	float[] _sum = new float[MostMorphs];
	// Each (shape, morph) pair: which shape, which morph, how far at amount 1
	List<int> _pairShape = new List<int>();
	List<int> _pairMorph = new List<int>();
	List<float> _pairWeight = new List<float>();

	/// <summary>Whether it touches any morph.</summary>
	public bool Active => _morphs.Count > 0;

	/// <summary>Whether the body closes its eyes with morphs (the human citizen's eyeBlink); else the eyelid bones do.</summary>
	public bool MorphBlinks { get; private set; }

	/// <summary>Works out the morphs <paramref name="clip"/>'s face shapes move on <paramref name="body"/> (the old ones put back first).</summary>
	public void Learn( SkinnedModelRenderer body, PicassoAnimationClip clip )
	{
		Restore();
		_body = body;
		MorphBlinks = false;
		if ( body is null || !body.IsValid() || clip is null || clip.FaceCount == 0 ) return;
		var has = new HashSet<string>();
		foreach ( var name in body.Morphs.Names ) has.Add( name );
		MorphBlinks = has.Contains( "eyeBlink_L" ) && has.Contains( "eyeBlink_R" );
		for ( int k = 0; k < PicassoAnimationFaces.Count; k++ )
		{
			var track = clip.Faces[k];
			if ( track is null || track.Count == 0 ) continue;
			var parts = PicassoAnimationFaces.MorphsOf( k ).Split( ' ' );
			for ( int p = 0; p + 1 < parts.Length; p += 2 )
			{
				if ( !has.Contains( parts[p] ) ) continue;
				var at = _morphs.IndexOf( parts[p] );
				if ( at < 0 )
				{
					if ( _morphs.Count >= MostMorphs ) continue;
					at = _morphs.Count;
					_morphs.Add( parts[p] );
					_own[at] = body.Morphs.Get( parts[p] );
				}
				_pairShape.Add( k );
				_pairMorph.Add( at );
				_pairWeight.Add( PicassoAnimationNumbers.ParseAll( parts[p + 1] ) );
			}
		}
	}

	/// <summary>Shows <paramref name="amounts"/> (one per shape) at <paramref name="weight"/> (the blend in and out).</summary>
	public void Apply( float[] amounts, float weight )
	{
		if ( _morphs.Count == 0 || _body is null || !_body.IsValid() ) return;
		for ( int m = 0; m < _morphs.Count; m++ ) _sum[m] = _own[m];
		for ( int p = 0; p < _pairShape.Count; p++ ) _sum[_pairMorph[p]] += amounts[_pairShape[p]] * _pairWeight[p] * weight;
		for ( int m = 0; m < _morphs.Count; m++ ) _body.Morphs.Set( _morphs[m], Math.Clamp( _sum[m], 0f, 1f ) );
	}

	/// <summary>The body's own weights back on every morph it touched.</summary>
	public void Restore()
	{
		if ( _body is not null && _body.IsValid() )
			for ( int m = 0; m < _morphs.Count; m++ ) _body.Morphs.Set( _morphs[m], _own[m] );
		_morphs.Clear();
		_pairShape.Clear();
		_pairMorph.Clear();
		_pairWeight.Clear();
	}
}
