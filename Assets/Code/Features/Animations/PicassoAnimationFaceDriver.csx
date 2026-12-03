/// <summary>
/// Lays an animation's face (<see cref="PicassoAnimationClip.Faces"/>: each shape's amount this frame) over a body's
/// face morphs: each shape is a few face morphs at a weight (<see cref="PicassoAnimationFaces.MorphsOf"/>: the cartoon
/// citizen's and the human citizen's names),
/// shown on top of the body's own weights (its look's face sculpt: a morph someone else overrides), never saved into
/// the look. Morphs the body lacks are left out. <see cref="Restore"/> gives each morph back as it found it: the other
/// override's weight again, or no override at all (the animation drives it again; the engine's Get then reads the
/// animated face, which is no base to add to or to pin). The pairs are worked out when a clip starts;
/// nothing is allocated per frame.
/// </summary>
public sealed class PicassoAnimationFaceDriver
{
	const int MostMorphs = 64;

	SkinnedModelRenderer _body;
	List<string> _morphs = new List<string>();
	float[] _own = new float[MostMorphs];
	// Whether someone else overrode the morph when it was learned (else it was the animation's)
	bool[] _had = new bool[MostMorphs];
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
		// The body's morphs by their matching key (PicassoAnimationFaces.Key)
		var has = new Dictionary<string, string>();
		foreach ( var name in body.Morphs.Names )
		{
			var key = PicassoAnimationFaces.Key( name );
			if ( key != "" && !has.ContainsKey( key ) ) has[key] = name;
		}
		MorphBlinks = (has.ContainsKey( "eyeblinkl" ) && has.ContainsKey( "eyeblinkr" )) || has.ContainsKey( "fcleyeclose" ) || has.ContainsKey( "blink" ) || has.ContainsKey( "まばたき" );
		for ( int k = 0; k < PicassoAnimationFaces.Count; k++ )
		{
			var track = clip.Faces[k];
			if ( track is null || track.Count == 0 ) continue;
			var parts = PicassoAnimationFaces.MorphsOf( k ).Split( ' ' );
			for ( int p = 0; p + 1 < parts.Length; p += 2 )
			{
				var key = PicassoAnimationFaces.Key( parts[p] );
				if ( !has.ContainsKey( key ) ) continue;
				var name = has[key];
				var at = _morphs.IndexOf( name );
				if ( at < 0 )
				{
					if ( _morphs.Count >= MostMorphs ) continue;
					at = _morphs.Count;
					_morphs.Add( name );
					_had[at] = body.Morphs.ContainsOverride( name );
					_own[at] = _had[at] ? body.Morphs.Get( name ) : 0f;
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

	/// <summary>Every morph it touched back as it was: the other override's weight, or the animation's.</summary>
	public void Restore()
	{
		if ( _body is not null && _body.IsValid() )
			for ( int m = 0; m < _morphs.Count; m++ )
			{
				if ( _had[m] ) _body.Morphs.Set( _morphs[m], _own[m] );
				else _body.Morphs.Clear( _morphs[m] );
			}
		_morphs.Clear();
		_pairShape.Clear();
		_pairMorph.Clear();
		_pairWeight.Clear();
	}
}
