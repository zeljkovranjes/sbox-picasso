/// <summary>
/// Lays an effect's face (<see cref="PicassoFxFace"/>: <c>Face.Set( "smile", 0.8 )</c>) over its wearer's body: each
/// name is an expression (a few of the citizen's morphs, <see cref="PicassoFxFace.ExpressionOf"/>) or one of the body's
/// own morphs; names the body lacks are left out. Each morph shows the body's own weight plus the shown amounts,
/// never saved into the look; <see cref="Restore"/> puts the body's own weights back. A pose (the animation graph off,
/// <see cref="PicassoPosePlayer"/>) owns the face while it holds: the effect's face steps aside. Names are worked out
/// again only when the face's names change; nothing is allocated per frame.
/// </summary>
public sealed class PicassoFxFaceDrawer
{
	// The most morphs the face touches at once: 8 names, an expression sets at most 8 morphs
	const int MostMorphs = 64;

	SkinnedModelRenderer _body;
	int _version = -1;
	// Every morph touched, the body's own weight before, and this frame's sum
	List<string> _morphs = new List<string>();
	float[] _own = new float[MostMorphs];
	float[] _sum = new float[MostMorphs];
	// Each (name, morph) pair: which face name, which morph, how far at amount 1
	List<int> _pairName = new List<int>();
	List<int> _pairMorph = new List<int>();
	List<float> _pairWeight = new List<float>();
	bool _posed;

	/// <summary>Shows <paramref name="face"/> on <paramref name="body"/> this frame.</summary>
	public void Apply( SkinnedModelRenderer body, PicassoFxFace face )
	{
		if ( body != _body )
		{
			Restore();
			_body = body;
			_version = -1;
		}

		// A pose holds the face: give it back and wait
		if ( !body.UseAnimGraph )
		{
			if ( !_posed ) Restore();
			_posed = true;
			_body = body;
			return;
		}
		if ( _posed )
		{
			_posed = false;
			_version = -1;
		}

		if ( face.Version != _version ) Learn( body, face );
		for ( int m = 0; m < _morphs.Count; m++ ) _sum[m] = _own[m];
		for ( int p = 0; p < _pairName.Count; p++ ) _sum[_pairMorph[p]] += face.Shown[_pairName[p]] * _pairWeight[p];
		for ( int m = 0; m < _morphs.Count; m++ ) body.Morphs.Set( _morphs[m], Math.Clamp( _sum[m], 0f, 1f ) );
	}

	// Works out the pairs for the face's names against the body's morphs (when its names change)
	void Learn( SkinnedModelRenderer body, PicassoFxFace face )
	{
		_version = face.Version;
		// Back to the body's own weights first, so they are read as they are
		for ( int m = 0; m < _morphs.Count; m++ ) body.Morphs.Set( _morphs[m], _own[m] );
		_morphs.Clear();
		var has = new HashSet<string>();
		foreach ( var name in body.Morphs.Names ) has.Add( name );
		_pairName.Clear();
		_pairMorph.Clear();
		_pairWeight.Clear();
		for ( int n = 0; n < face.Names.Count; n++ )
		{
			var name = face.Names[n];
			var expression = PicassoFxFace.ExpressionOf( name );
			if ( expression == "" )
			{
				if ( has.Contains( name ) ) Pair( body, n, name, 1f );
				continue;
			}

			var parts = expression.Split( ' ' );
			for ( int k = 0; k + 1 < parts.Length; k += 2 )
			{
				if ( !has.Contains( parts[k] ) ) continue;
				Pair( body, n, parts[k], Weight( parts[k + 1] ) );
			}
		}
	}

	// "0.6" as a number, whatever the machine's language (the expressions' weights: digits and one point)
	static float Weight( string text )
	{
		var value = 0f;
		var scale = 0f;
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c == '.' )
			{
				scale = 0.1f;
				continue;
			}
			if ( c < '0' || c > '9' ) continue;
			if ( scale > 0f )
			{
				value += (c - '0') * scale;
				scale *= 0.1f;
			}
			else value = value * 10f + (c - '0');
		}
		return value;
	}

	void Pair( SkinnedModelRenderer body, int name, string morph, float weight )
	{
		var at = _morphs.IndexOf( morph );
		if ( at < 0 )
		{
			if ( _morphs.Count >= MostMorphs ) return;
			at = _morphs.Count;
			_morphs.Add( morph );
			_own[at] = body.Morphs.Get( morph );
		}

		_pairName.Add( name );
		_pairMorph.Add( at );
		_pairWeight.Add( weight );
	}

	/// <summary>Puts the body's own weights back on every morph it touched (the effect stopped, or its face went).</summary>
	public void Restore()
	{
		if ( _body is not null && _body.IsValid() && !_posed )
		{
			for ( int m = 0; m < _morphs.Count; m++ ) _body.Morphs.Set( _morphs[m], _own[m] );
		}

		_morphs.Clear();
		_pairName.Clear();
		_pairMorph.Clear();
		_pairWeight.Clear();
		_version = -1;
	}
}
