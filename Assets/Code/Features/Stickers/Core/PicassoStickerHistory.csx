/// <summary>Undo and redo for your stickers: whole sets before each step (they are small), at most <see cref="MostSteps"/>.</summary>
public sealed class PicassoStickerHistory
{
	public const int MostSteps = 64;

	List<PicassoStickerSet> _undo = new List<PicassoStickerSet>();
	List<PicassoStickerSet> _redo = new List<PicassoStickerSet>();

	public bool CanUndo => _undo.Count > 0;
	public bool CanRedo => _redo.Count > 0;
	public int Steps => _undo.Count;

	/// <summary>Keeps <paramref name="now"/> as the state a new step undoes to (and forgets what could be redone).</summary>
	public void Keep( PicassoStickerSet now )
	{
		_undo.Add( now.Copy() );
		if ( _undo.Count > MostSteps ) _undo.RemoveAt( 0 );
		_redo.Clear();
	}

	/// <summary>The state before the last step (null when none); <paramref name="now"/> becomes redoable.</summary>
	public PicassoStickerSet Undo( PicassoStickerSet now )
	{
		if ( _undo.Count == 0 ) return null;
		var set = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		_redo.Add( now.Copy() );
		return set;
	}

	public PicassoStickerSet Redo( PicassoStickerSet now )
	{
		if ( _redo.Count == 0 ) return null;
		var set = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		_undo.Add( now.Copy() );
		return set;
	}

	public void Clear()
	{
		_undo.Clear();
		_redo.Clear();
	}
}
