/// <summary>
/// Live previews (<see cref="PicassoTurntable"/>) kept across a list's rebuilds, by key (a share, a catalog item): a
/// list made again (a vote, a wear, a page turned back) takes the same previews instead of making new scenes.
/// - <see cref="Take"/> while building gives the key's preview (made the first time; null when its model doesn't load,
///   remembered so it isn't tried again).
/// - <see cref="Hold"/> before the list's panels are deleted takes the previews out of them.
/// - <see cref="Sweep"/> after building deletes the previews no card took.
/// - <see cref="Clear"/> when the list goes.
/// </summary>
public sealed class PicassoTurntableShelf
{
	Dictionary<string, PicassoTurntable> _kept = new Dictionary<string, PicassoTurntable>();
	List<string> _gone = new List<string>();

	/// <summary>How many previews it keeps (models that didn't load not counted).</summary>
	public int Count
	{
		get
		{
			var count = 0;
			foreach ( var turntable in _kept.Values )
				if ( turntable is not null ) count++;
			return count;
		}
	}

	/// <summary>
	/// Whether <see cref="Take"/> for <paramref name="key"/> and <paramref name="model"/> costs nothing: its preview is
	/// kept (or its model is known not to load). A new preview is a scene of its own, whose making runs every game
	/// system's constructor in the caller's script budget: make new ones a few a frame.
	/// </summary>
	public bool Has( string key, string model )
	{
		if ( string.IsNullOrEmpty( model ) ) return true;
		var at = key + "|" + model;
		if ( !_kept.ContainsKey( at ) ) return false;
		var kept = _kept[at];
		return kept is null || kept.IsValid();
	}

	/// <summary>The preview for <paramref name="key"/> showing <paramref name="model"/> ("" for none: null).</summary>
	public PicassoTurntable Take( string key, string model )
	{
		if ( string.IsNullOrEmpty( model ) ) return null;
		var at = key + "|" + model;
		if ( _kept.ContainsKey( at ) )
		{
			var kept = _kept[at];
			if ( kept is null || kept.IsValid() ) return kept;
		}
		var made = new PicassoTurntable( model );
		if ( !made.HasModel )
		{
			made.Delete( true );
			made = null;
		}
		_kept[at] = made;
		return made;
	}

	/// <summary>Takes every preview out of its card, so deleting the list's panels leaves them.</summary>
	public void Hold()
	{
		foreach ( var turntable in _kept.Values )
			if ( turntable is not null && turntable.IsValid() && turntable.Parent is not null ) turntable.Parent = null;
	}

	/// <summary>Deletes the previews no card took since <see cref="Hold"/>.</summary>
	public void Sweep()
	{
		_gone.Clear();
		foreach ( var key in _kept.Keys )
		{
			var turntable = _kept[key];
			if ( turntable is null || (turntable.IsValid() && turntable.Parent is not null) ) continue;
			if ( turntable.IsValid() ) turntable.Delete( true );
			_gone.Add( key );
		}
		foreach ( var key in _gone ) _kept.Remove( key );
	}

	/// <summary>Deletes every preview (the list is gone).</summary>
	public void Clear()
	{
		foreach ( var turntable in _kept.Values )
			if ( turntable is not null && turntable.IsValid() ) turntable.Delete( true );
		_kept.Clear();
	}
}
