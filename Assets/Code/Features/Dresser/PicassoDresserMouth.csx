/// <summary>
/// Holds a body's mouth still while something covers it (a balaclava, a gas mask: see
/// <see cref="PicassoCosmeticRack.MouthCovered"/>). None of those models has the face's shapes, so an open jaw, lowered
/// lips or a pucker (Customize's face, an expression, a pose) would come out through the cloth: under the cover the
/// face's mouth, jaw, cheek and tongue shapes are set to rest. What the face asks for meanwhile (whoever sets it) is
/// noted, and put back as soon as the cover comes off. Run after everything that sets the face this frame. No
/// allocation per frame.
/// </summary>
public sealed class PicassoDresserMouth
{
	// What a held shape is set to: as good as rest, and told apart from anything the face sets (a 0 included)
	const float Rest = 0.0001f;

	SkinnedModelRenderer _body;
	Model _model;
	// The body's mouth shapes, and per shape what the face asks for (and whether it set it, else its animation drives it)
	List<string> _names = new List<string>();
	List<float> _wanted = new List<float>();
	List<bool> _set = new List<bool>();
	bool _held;

	/// <summary>Holds <paramref name="body"/>'s mouth at rest while <paramref name="covered"/>, and lets it go after.</summary>
	public void Hold( SkinnedModelRenderer body, bool covered )
	{
		if ( body is not null && !body.IsValid() ) body = null;
		var model = body is null ? null : body.Model;
		if ( body != _body || model != _model )
		{
			Release();
			_body = body;
			_model = model;
			Find();
		}
		if ( _body is null || !covered )
		{
			Release();
			return;
		}

		for ( int i = 0; i < _names.Count; i++ )
		{
			var name = _names[i];
			var now = _body.Morphs.Get( name );
			// First held, or set again by the face since: noted
			if ( !_held )
			{
				_wanted[i] = now;
				_set[i] = _body.Morphs.ContainsOverride( name );
			}
			else if ( now != Rest )
			{
				_wanted[i] = now;
				_set[i] = true;
			}
			if ( now != Rest ) _body.Morphs.Set( name, Rest, 0f );
		}
		_held = true;
	}

	/// <summary>Puts the mouth back as the face asks (the shapes set on it, or its animation's).</summary>
	public void Release()
	{
		if ( !_held ) return;
		_held = false;
		if ( _body is null || !_body.IsValid() ) return;
		for ( int i = 0; i < _names.Count; i++ )
		{
			// Set by someone else since this frame's hold: theirs stays
			if ( _body.Morphs.Get( _names[i] ) != Rest ) continue;
			if ( _set[i] ) _body.Morphs.Set( _names[i], _wanted[i], 0.1f );
			else _body.Morphs.Clear( _names[i], 0.1f );
		}
	}

	// The body's mouth shapes: mouth, jaw, cheeks, tongue (not the eyes, brows or nose, which show)
	void Find()
	{
		_names.Clear();
		_wanted.Clear();
		_set.Clear();
		var names = _body is null ? null : _body.Morphs.Names;
		if ( names is null ) return;
		foreach ( var name in names )
		{
			if ( string.IsNullOrEmpty( name ) ) continue;
			var lower = name.ToLowerInvariant();
			if ( !lower.StartsWith( "mouth" ) && !lower.StartsWith( "jaw" ) && !lower.StartsWith( "cheek" ) && !lower.StartsWith( "tongue" ) ) continue;
			_names.Add( name );
			_wanted.Add( 0f );
			_set.Add( false );
		}
	}
}
