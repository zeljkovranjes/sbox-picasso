/// <summary>
/// Handles on your character for the open part's body dials (spatial editing of the morpher): a lengthening dial's
/// handle sits at the far end of its stretch (the hand for arm length, the head for neck length) and drags along it; a
/// fattening or growing dial's handle stands out beside the part (on its label's side) and drags away from it or
/// towards it, on the side away from the part's panel. The handle follows the bones as they change, so it stays under the cursor. While one is dragged (or
/// hovered) its name and size show beside it. Placed every frame by <see cref="PicassoCallouts"/> (<see cref="Place"/>).
/// </summary>
public sealed class PicassoBodyHandles : Sandbox.UI.Panel
{
	// Shift: this many times finer
	const float Fine = 0.1f;
	// The handles' places are worked out against a citizen-sized model (72 tall)
	const float MeasuredHeight = 72f;

	PicassoLookSystem _looks;
	List<PicassoBodyDial> _dials;
	PicassoBodyRig _rig;
	// Plain holders code moves every frame (the handles in them have transitions)
	List<Sandbox.UI.Panel> _holders = new List<Sandbox.UI.Panel>();
	List<PicassoBodyHandle> _handles = new List<PicassoBodyHandle>();
	// This frame, per dial: the way a drag counts (on screen, unit), and how far the handle stands from where its size
	// is measured from (UI units)
	Vector2[] _ways;
	float[] _spans;
	bool[] _shown;
	Sandbox.UI.Panel _readoutAt;
	Sandbox.UI.Label _readout;
	int _readFor = -1;
	float _readAmount = float.NaN;

	public PicassoBodyHandles( PicassoLookSystem looks, List<PicassoBodyDial> dials, PicassoBodyRig rig )
	{
		_looks = looks;
		_dials = dials;
		_rig = rig;
		AddClass( "picasso-body-handles" );

		for ( int i = 0; i < dials.Count; i++ )
		{
			var holder = AddChild<Sandbox.UI.Panel>( "handle-at" );
			_holders.Add( holder );
			_handles.Add( holder.AddChild( new PicassoBodyHandle( this, i, dials[i].Label ) ) );
		}
		_ways = new Vector2[dials.Count];
		_spans = new float[dials.Count];
		_shown = new bool[dials.Count];

		_readoutAt = AddChild<Sandbox.UI.Panel>( "handle-at" );
		_readout = _readoutAt.AddChild( new Sandbox.UI.Label( "" ) );
		_readout.AddClass( "handle-readout" );
	}

	/// <summary>Whether a handle is being dragged.</summary>
	public bool Dragging
	{
		get
		{
			for ( int i = 0; i < _handles.Count; i++ )
				if ( _handles[i].Dragging ) return true;
			return false;
		}
	}

	/// <summary>
	/// Puts the handles on <paramref name="body"/> as the camera sees it now. <paramref name="origin"/> is this panel's
	/// top left on screen (screen pixels) and <paramref name="scale"/> screen pixels to UI units;
	/// <paramref name="column"/> the side its handles stand out to (-1 left of the body on screen, 1 right): away from
	/// the part's panel.
	/// </summary>
	public void Place( CameraComponent camera, SkinnedModelRenderer body, Vector2 origin, float scale, int column )
	{
		var size = body.Model.Bounds.Size.z > 0f ? body.Model.Bounds.Size.z / MeasuredHeight : 1f;
		var right = camera.WorldRotation.Right;
		var forward = camera.WorldRotation.Forward;
		var look = _looks.Look;

		for ( int i = 0; i < _dials.Count; i++ )
		{
			var dial = _dials[i];
			_shown[i] = false;

			// The side nearer the camera (both sides change together)
			var top = _rig.TopOf( dial.Segments, -1 );
			var other = _rig.TopOf( dial.Segments, 1 );
			if ( top < 0 ) top = other;
			else if ( other >= 0 && other != top )
			{
				var near = Vector3.Dot( forward, _looks.BonePosed( body, other ).Position - camera.WorldPosition );
				if ( near < Vector3.Dot( forward, _looks.BonePosed( body, top ).Position - camera.WorldPosition ) ) top = other;
			}
			if ( top < 0 ) continue;
			var end = _rig.EndOf( top, dial.Segments );

			// The bones as drawn (posed to the proportions), not as the engine has them when the UI ticks
			var start = _looks.BonePosed( body, top ).Position;
			var finish = _looks.BonePosed( body, end ).Position;
			Vector3 from;
			Vector3 at;
			if ( dial.Kind == PicassoBodyDialKind.Length )
			{
				from = start;
				at = finish;
			}
			else
			{
				// Beside the part, as far out as it is thick (and growing with it)
				from = dial.Kind == PicassoBodyDialKind.Grow ? start + (finish - start) * 0.5f : (start + finish) * 0.5f;
				at = from + right * (column * dial.Out * size * dial.Factor( look.BodyAmount( dial.Name ) ));
			}

			if ( Vector3.Dot( forward, at - camera.WorldPosition ) <= 0f ) continue;
			var a = (camera.PointToScreenPixels( from ) - origin) * scale;
			var b = (camera.PointToScreenPixels( at ) - origin) * scale;
			var way = b - a;
			var span = way.Length;
			if ( span < 4f ) continue;

			_ways[i] = way / span;
			_spans[i] = span;
			_shown[i] = true;
			_holders[i].Style.Left = Sandbox.UI.Length.Pixels( b.x );
			_holders[i].Style.Top = Sandbox.UI.Length.Pixels( b.y );
		}

		var read = -1;
		for ( int i = 0; i < _dials.Count; i++ )
		{
			_handles[i].SetClass( "hidden", !_shown[i] );
			if ( _shown[i] && (_handles[i].Dragging || (read < 0 && _handles[i].HasHovered)) ) read = i;
		}
		ShowReadout( read );
	}

	// The dragged (or hovered) handle's name and size beside it, written only when it changes
	void ShowReadout( int index )
	{
		_readoutAt.SetClass( "hidden", index < 0 );
		if ( index < 0 ) return;
		_readoutAt.Style.Left = _holders[index].Style.Left;
		_readoutAt.Style.Top = _holders[index].Style.Top;
		var dial = _dials[index];
		var amount = _looks.Look.BodyAmount( dial.Name );
		if ( index == _readFor && amount == _readAmount ) return;
		_readFor = index;
		_readAmount = amount;
		_readout.Text = dial.Label + " " + MathF.Round( dial.Factor( amount ) * 100f ) + "%";
	}

	/// <summary>Moves dial <paramref name="index"/> by a drag of <paramref name="delta"/> (UI units).</summary>
	public void Drag( int index, Vector2 delta, bool fine )
	{
		if ( !_shown[index] ) return;
		var dial = _dials[index];
		var look = _looks.Look;
		var amount = look.BodyAmount( dial.Name );
		// The handle stands span away at this size: moving it by d makes the size factor * (1 + d / span)
		var factor = dial.Factor( amount );
		var change = Vector2.Dot( delta, _ways[index] ) * factor / _spans[index];
		if ( fine ) change *= Fine;
		look.SetBodyAmount( dial.Name, amount + change / dial.Reach );
	}

	/// <summary>A drag ended: the look is saved once it settles.</summary>
	public void Dropped() => _looks.SaveSoon();

	/// <summary>Dial <paramref name="index"/> back to the model's own.</summary>
	public void Rest( int index )
	{
		_looks.Look.SetBodyAmount( _dials[index].Name, 0f );
		_looks.SaveSoon();
	}
}
