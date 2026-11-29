/// <summary>
/// How the Face opens instead of a panel: you shape it on the face itself. Every feature the model's morphs can move
/// (see <see cref="PicassoFaceHandles"/>) has a pull, out or in and up or down, -1 to 1, kept here and written to
/// your look's morphs. Two views share the pulls:
/// - your character's face: press anywhere on it (<see cref="PicassoFaceZone"/>) to take the nearest feature and
///   drag it; a dot shows which feature, and goes with it, so it stays under the mouse;
/// - a drawn head in a panel beside it (<see cref="PicassoFaceSketch"/>), whose pieces drag the same way.
/// Both sides move together unless Ctrl is held. <see cref="PicassoCallouts"/> places the face's features on screen
/// every frame (<see cref="Axes"/>, <see cref="Place"/>, <see cref="Fit"/>). Every change shows at once and is
/// written to your look. Clothing hidden while you work comes back when it closes.
/// </summary>
public sealed class PicassoFaceSculpt : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoFaceSculpt.scss";
	// Changes show at once; they are written to disk once they settle
	const float SaveDelaySeconds = 0.5f;

	PicassoLookSystem _looks;
	List<PicassoFaceHandle> _handles;
	System.Action<bool> _hideCosmetics;
	bool _cosmeticsHidden;
	// Each feature's pull, -1 to 1: out (+) or in, up (+) or down
	float[] _x;
	float[] _y;
	// Where each feature is on screen now, in this panel's units, and its dot
	Vector2[] _at;
	List<Sandbox.UI.Panel> _dots = new List<Sandbox.UI.Panel>();
	// The plain holders code moves every frame: a dot has CSS transitions, and moving a panel with transitions starts
	// them again (two copies of its whole style each frame)
	List<Sandbox.UI.Panel> _dotsAt = new List<Sandbox.UI.Panel>();
	PicassoFaceZone _zone;
	PicassoFaceSketch _sketch;
	int _hovered = -1;
	int _held = -1;

	// This frame's screen directions, in this panel's units per inch of the model: toward the character's left, and up
	Vector2 _left;
	Vector2 _up;
	bool _unsaved;
	float _changedAt;

	/// <param name="hideCosmetics">Hides your clothing and accessories from the menu's view (true) or shows them.</param>
	public PicassoFaceSculpt( PicassoCalloutPart part, List<PicassoFaceHandle> handles, PicassoLookSystem looks, float reach, System.Action<bool> hideCosmetics )
	{
		_looks = looks;
		_handles = handles;
		_hideCosmetics = hideCosmetics;
		Reach = reach;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-face-sculpt" );

		var count = handles.Count;
		_x = new float[count];
		_y = new float[count];
		_at = new Vector2[count];
		for ( int i = 0; i < count; i++ )
		{
			var handle = handles[i];
			_x[i] = Weight( handle.OutMorphs ) - Weight( handle.InMorphs );
			_y[i] = Weight( handle.UpMorphs ) - Weight( handle.DownMorphs );
		}

		_zone = AddChild( new PicassoFaceZone( this ) );
		for ( int i = 0; i < count; i++ )
		{
			var holder = AddChild<Sandbox.UI.Panel>( "dot-at" );
			_dotsAt.Add( holder );
			_dots.Add( holder.AddChild<Sandbox.UI.Panel>( "dot" ) );
		}
		_sketch = AddChild( new PicassoFaceSketch( this, part ) );
		// One line under the drawing: how the pieces move (the rest icon sits in its header)
		_sketch.AddChild( new Sandbox.UI.Label( "Drag a feature. Ctrl moves one side." ) ).AddClass( "face-hint" );
	}

	public int Count => _handles.Count;
	public PicassoFaceHandle Handle( int index ) => _handles[index];
	public float X( int index ) => _x[index];
	public float Y( int index ) => _y[index];

	/// <summary>How far a full pull moves a feature, in inches of the model.</summary>
	public float Reach { get; private set; }

	/// <summary>The drawn head's panel: the mouse over it is its own, not the camera's.</summary>
	public Sandbox.UI.Panel Sketch => _sketch;

	/// <summary>
	/// This frame's screen directions per inch of the model (toward the character's left, and up), and whether the
	/// face is turned away from the camera (nothing on it to take hold of then).
	/// </summary>
	public void Axes( Vector2 left, Vector2 up, bool away )
	{
		_left = left;
		_up = up;
		SetClass( "away", away );
	}

	/// <summary>Puts feature <paramref name="index"/> where it rests on screen, moved by its pull.</summary>
	public void Place( int index, Vector2 rest )
	{
		var at = rest + Out( index ) * (_x[index] * Reach) + _up * (_y[index] * Reach);
		_at[index] = at;
		var dot = _dots[index];
		var half = dot.Box.Rect.Width * ScaleFromScreen * 0.5f;
		var holder = _dotsAt[index];
		holder.Style.Left = Sandbox.UI.Length.Pixels( at.x - half );
		holder.Style.Top = Sandbox.UI.Length.Pixels( at.y - half );
	}

	/// <summary>Spreads the face's zone over every feature, <paramref name="margin"/> beyond them (this panel's units).</summary>
	public void Fit( float margin )
	{
		if ( _at.Length == 0 ) return;

		var min = _at[0];
		var max = _at[0];
		for ( int i = 1; i < _at.Length; i++ )
		{
			min = new Vector2( MathF.Min( min.x, _at[i].x ), MathF.Min( min.y, _at[i].y ) );
			max = new Vector2( MathF.Max( max.x, _at[i].x ), MathF.Max( max.y, _at[i].y ) );
		}

		_zone.Style.Left = Sandbox.UI.Length.Pixels( min.x - margin );
		_zone.Style.Top = Sandbox.UI.Length.Pixels( min.y - margin );
		_zone.Style.Width = Sandbox.UI.Length.Pixels( max.x - min.x + margin * 2f );
		_zone.Style.Height = Sandbox.UI.Length.Pixels( max.y - min.y + margin * 2f );
	}

	/// <summary>The feature nearest <paramref name="point"/> on screen (this panel's units); -1 for none.</summary>
	public int Nearest( Vector2 point )
	{
		var nearest = -1;
		var best = float.MaxValue;
		for ( int i = 0; i < _at.Length; i++ )
		{
			if ( !_handles[i].Moves ) continue;
			var distance = (_at[i] - point).LengthSquared;
			if ( distance >= best ) continue;

			best = distance;
			nearest = i;
		}
		return nearest;
	}

	/// <summary>Shows which feature a press would take; -1 for none.</summary>
	public void Hover( int index )
	{
		if ( index == _hovered ) return;
		_hovered = index;
		ShowDots();
	}

	/// <summary>Marks the feature being dragged; -1 when the drag ends.</summary>
	public void Hold( int index )
	{
		_held = index;
		ShowDots();
	}

	void ShowDots()
	{
		var shown = _held >= 0 ? _held : _hovered;
		for ( int i = 0; i < _dots.Count; i++ )
		{
			_dots[i].SetClass( "shown", i == shown );
			_dots[i].SetClass( "held", i == _held );
		}
	}

	// Away from the face's middle: the character's left for its left side and the middle, its right for the right side
	Vector2 Out( int index ) => _handles[index].Side == "R" ? -_left : _left;

	/// <summary>Moves feature <paramref name="index"/> by a mouse move over your character's face.</summary>
	public void DragOnFace( int index, Vector2 move, bool oneSide ) => DragAlong( index, move, oneSide, Out( index ), _up );

	/// <summary>
	/// Moves feature <paramref name="index"/> by a mouse move over the drawn head, whose pixels are
	/// <paramref name="inch"/> to an inch, seen straight on.
	/// </summary>
	public void DragOnSketch( int index, Vector2 move, bool oneSide, float inch )
	{
		var outward = _handles[index].Side == "R" ? -inch : inch;
		DragAlong( index, move, oneSide, new Vector2( outward, 0f ), new Vector2( 0f, -inch ) );
	}

	// The move in the model's inches along out and up, whichever way those lean on screen
	void DragAlong( int index, Vector2 move, bool oneSide, Vector2 across, Vector2 up )
	{
		if ( index < 0 || Reach <= 0f ) return;

		var determinant = across.x * up.y - across.y * up.x;
		if ( MathF.Abs( determinant ) < 0.0001f ) return;

		var outward = (move.x * up.y - move.y * up.x) / determinant;
		var upward = (across.x * move.y - across.y * move.x) / determinant;
		Pull( index, _x[index] + outward / Reach, _y[index] + upward / Reach, oneSide );
	}

	/// <summary>Puts feature <paramref name="index"/> back at rest, and its mirror unless <paramref name="oneSide"/>.</summary>
	public void Rest( int index, bool oneSide )
	{
		if ( index >= 0 ) Pull( index, 0f, 0f, oneSide );
	}

	/// <summary>Puts the whole face back to rest: every feature, and every face shape your look has set.</summary>
	public void RestAll()
	{
		for ( int i = 0; i < _handles.Count; i++ )
		{
			_x[i] = 0f;
			_y[i] = 0f;
		}

		var morphs = _looks.Look.Morphs;
		for ( int i = 0; i < morphs.Count; i++ ) morphs[i].Weight = 0f;
		Changed();
	}

	/// <summary>Hides your clothing and accessories, or shows them again; returns whether they are hidden now.</summary>
	public bool ToggleCosmetics()
	{
		_cosmeticsHidden = !_cosmeticsHidden;
		_hideCosmetics( _cosmeticsHidden );
		return _cosmeticsHidden;
	}

	void Pull( int index, float x, float y, bool oneSide )
	{
		// Only the ways this model can move: a feature with no smile, say, doesn't drift up on the drawing either
		var handle = _handles[index];
		_x[index] = Math.Clamp( x, handle.InMorphs.Count > 0 ? -1f : 0f, handle.OutMorphs.Count > 0 ? 1f : 0f );
		_y[index] = Math.Clamp( y, handle.DownMorphs.Count > 0 ? -1f : 0f, handle.UpMorphs.Count > 0 ? 1f : 0f );
		Apply( index );

		var mirror = _handles[index].Mirror;
		if ( !oneSide && mirror >= 0 )
		{
			_x[mirror] = _x[index];
			_y[mirror] = _y[index];
			Apply( mirror );
		}

		Changed();
	}

	void Changed()
	{
		_sketch.Refresh();
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	// A pull into the look's morph weights: out sets the Out morphs, in the In ones, and so on
	void Apply( int index )
	{
		var handle = _handles[index];
		Set( handle.OutMorphs, MathF.Max( _x[index], 0f ) );
		Set( handle.InMorphs, MathF.Max( -_x[index], 0f ) );
		Set( handle.UpMorphs, MathF.Max( _y[index], 0f ) );
		Set( handle.DownMorphs, MathF.Max( -_y[index], 0f ) );
	}

	void Set( List<string> morphs, float weight )
	{
		for ( int i = 0; i < morphs.Count; i++ ) _looks.Look.SetMorph( morphs[i], weight );
	}

	float Weight( List<string> morphs ) => morphs.Count > 0 ? _looks.Look.Morph( morphs[0] ) : 0f;

	public override void Tick()
	{
		base.Tick();
		if ( _unsaved && RealTime.Now - _changedAt > SaveDelaySeconds ) SaveNow();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _cosmeticsHidden ) _hideCosmetics( false );
		if ( _unsaved ) SaveNow();
	}

	void SaveNow()
	{
		_unsaved = false;
		_looks.Save();
	}
}
