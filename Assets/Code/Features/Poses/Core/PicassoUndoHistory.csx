/// <summary>
/// Undo and redo over whole snapshots (text: JSON of whatever is edited): each step keeps what it was before and after,
/// with a label ("Turn arm"). New steps after an undo drop the redo side. At most <see cref="MostSteps"/> kept.
/// Engine-free.
/// </summary>
public sealed class PicassoUndoHistory
{
	public const int MostSteps = 100;

	List<string> _labels = new List<string>();
	List<string> _before = new List<string>();
	List<string> _after = new List<string>();
	// Steps done (the next undo is _done - 1)
	int _done;

	public bool CanUndo => _done > 0;
	public bool CanRedo => _done < _labels.Count;

	/// <summary>The next undo's label ("" for none).</summary>
	public string UndoLabel => CanUndo ? _labels[_done - 1] : "";
	public string RedoLabel => CanRedo ? _labels[_done] : "";

	/// <summary>How many steps there are to undo.</summary>
	public int Count => _done;

	/// <summary>Bumps on every step kept, undone, redone or cleared (a view shows Undo and Redo again when it moves).</summary>
	public int Version { get; private set; }

	/// <summary>Keeps a step; nothing when before and after are the same.</summary>
	public void Record( string label, string before, string after )
	{
		if ( before == after ) return;
		while ( _labels.Count > _done )
		{
			_labels.RemoveAt( _labels.Count - 1 );
			_before.RemoveAt( _before.Count - 1 );
			_after.RemoveAt( _after.Count - 1 );
		}
		_labels.Add( label ?? "" );
		_before.Add( before ?? "" );
		_after.Add( after ?? "" );
		_done = _labels.Count;
		Version++;
		while ( _labels.Count > MostSteps )
		{
			_labels.RemoveAt( 0 );
			_before.RemoveAt( 0 );
			_after.RemoveAt( 0 );
			_done--;
		}
	}

	/// <summary>Steps back: the snapshot to put back, or null when there is nothing to undo.</summary>
	public string Undo()
	{
		if ( !CanUndo ) return null;
		_done--;
		Version++;
		return _before[_done];
	}

	/// <summary>Steps forward again: the snapshot to put back, or null.</summary>
	public string Redo()
	{
		if ( !CanRedo ) return null;
		_done++;
		Version++;
		return _after[_done - 1];
	}

	public void Clear()
	{
		_labels.Clear();
		_before.Clear();
		_after.Clear();
		_done = 0;
		Version++;
	}
}
