/// <summary>
/// Undo and redo for your stickers: each step keeps what it changed as it was before (your whole set, or one weapon
/// skin's stickers; they are small), at most <see cref="MostSteps"/>. Undoing a step keeps the same thing as it is now
/// for redo, so the caller hands that in (<see cref="NextUndo"/> says what it is).
/// </summary>
public sealed class PicassoStickerHistory
{
	public const int MostSteps = 64;

	List<PicassoStickerStep> _undo = new List<PicassoStickerStep>();
	List<PicassoStickerStep> _redo = new List<PicassoStickerStep>();

	public bool CanUndo => _undo.Count > 0;
	public bool CanRedo => _redo.Count > 0;
	public int Steps => _undo.Count;

	/// <summary>The step <see cref="Undo"/> takes back next (null for none).</summary>
	public PicassoStickerStep NextUndo => _undo.Count == 0 ? null : _undo[_undo.Count - 1];

	/// <summary>The step <see cref="Redo"/> puts back next (null for none).</summary>
	public PicassoStickerStep NextRedo => _redo.Count == 0 ? null : _redo[_redo.Count - 1];

	/// <summary>Keeps your set <paramref name="now"/> as the state a new step undoes to (and forgets what could be redone).</summary>
	public void Keep( PicassoStickerSet now ) => Add( PicassoStickerStep.OfSet( now ) );

	/// <summary>Keeps a weapon skin's stickers <paramref name="now"/> as the state a new step undoes to.</summary>
	public void KeepSkin( string key, int skin, List<PicassoStickerPlacement> now ) => Add( PicassoStickerStep.OfSkin( key, skin, now ) );

	void Add( PicassoStickerStep step )
	{
		_undo.Add( step );
		if ( _undo.Count > MostSteps ) _undo.RemoveAt( 0 );
		_redo.Clear();
	}

	/// <summary>
	/// The state before the last step (null when none); <paramref name="now"/> (the same thing as it is now, see
	/// <see cref="NextUndo"/>) becomes redoable.
	/// </summary>
	public PicassoStickerStep Undo( PicassoStickerStep now )
	{
		if ( _undo.Count == 0 ) return null;
		var step = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		_redo.Add( now );
		return step;
	}

	/// <summary>The state the last undo took back (null when none); <paramref name="now"/> (see <see cref="NextRedo"/>) becomes undoable.</summary>
	public PicassoStickerStep Redo( PicassoStickerStep now )
	{
		if ( _redo.Count == 0 ) return null;
		var step = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		_undo.Add( now );
		return step;
	}

	public void Clear()
	{
		_undo.Clear();
		_redo.Clear();
	}
}
