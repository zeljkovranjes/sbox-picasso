/// <summary>
/// A hand-drawn eye on the pad (<see cref="PicassoEyeDrawPad"/>): the iris colour behind everything, the pupil, the
/// symmetry new marks are drawn with (<see cref="Symmetry"/> copies round the centre, mirrored or not) and the marks
/// (<see cref="PicassoEyeMark"/>) in drawing order. Keeps the selection (marks, and the copy they were picked in, so
/// moving that copy moves it under the mouse and every other copy with it), copy and paste as text, and undo/redo as
/// whole snapshots (<see cref="Text"/>). Coordinates are iris radii, y up, +x the eye's outer corner. Engine-free.
/// </summary>
public sealed class PicassoEyeDrawing
{
	public const int MostMarks = 400;
	public const int MostUndo = 64;
	/// <summary>A stroke keeps a point once the pen moved this far from the last (iris radii).</summary>
	public const float LeastStep = 0.008f;
	/// <summary>How far a stroke's kept points may stray from its line once it ends (iris radii).</summary>
	public const float StrokeTolerance = 0.002f;
	/// <summary>Points round a drawn circle.</summary>
	public const int CirclePoints = 48;

	public string Iris { get; set; } = "#5a3a22";
	/// <summary>round, slit, bar, cross, star, ring or none.</summary>
	public string Pupil { get; set; } = "round";
	/// <summary>The pupil's size (EyePupil's: 0.2 to 3).</summary>
	public float PupilSize { get; set; } = 1f;
	public string PupilColour { get; set; } = "#000000";
	/// <summary>Copies round the centre new marks are drawn with, 1 to 12.</summary>
	public int Symmetry { get; set; } = 1;
	/// <summary>New marks are mirrored too (across the upright line through the centre, and each copy's).</summary>
	public bool Mirrored { get; set; }
	public List<PicassoEyeMark> Marks { get; set; } = new List<PicassoEyeMark>();
	/// <summary>The selected marks' indices.</summary>
	public List<int> Selected { get; set; } = new List<int>();
	/// <summary>The copy the selection is seen in: its turn round the centre (degrees) and whether it is a mirrored one.</summary>
	public float ViewTurn { get; private set; }
	public bool ViewMirror { get; private set; }
	/// <summary>Bumped on every change of what is drawn (the selection alone doesn't).</summary>
	public int Revision { get; private set; }
	/// <summary>Bumped when the selection alone changes.</summary>
	public int Picks { get; private set; }

	List<string> _undo = new List<string>();
	List<string> _redo = new List<string>();
	string _gesture = "";
	float[] _middle = new float[2];

	public bool CanUndo => _undo.Count > 0;
	public bool CanRedo => _redo.Count > 0;

	public void Changed() => Revision++;

	/// <summary>Keeps the drawing as it is for <see cref="Undo"/>, before a change.</summary>
	public void Remember()
	{
		_gesture = "";
		Push( _undo, Text() );
		_redo.Clear();
	}

	/// <summary>
	/// <see cref="Remember"/> once for a run of changes of one thing (a slider dragged, a colour picked): again only
	/// after anything else was remembered.
	/// </summary>
	public void Gesture( string key )
	{
		if ( _gesture == key ) return;
		Remember();
		_gesture = key;
	}

	/// <summary>Drops the last <see cref="Remember"/> when nothing changed since (a press that didn't move).</summary>
	public void Settle()
	{
		if ( _undo.Count > 0 && _undo[_undo.Count - 1] == Text() ) _undo.RemoveAt( _undo.Count - 1 );
	}

	public bool Undo() => Step( _undo, _redo );
	public bool Redo() => Step( _redo, _undo );

	bool Step( List<string> from, List<string> to )
	{
		if ( from.Count == 0 ) return false;
		_gesture = "";
		Push( to, Text() );
		var text = from[from.Count - 1];
		from.RemoveAt( from.Count - 1 );
		Read( text );
		return true;
	}

	static void Push( List<string> stack, string text )
	{
		stack.Add( text );
		if ( stack.Count > MostUndo ) stack.RemoveAt( 0 );
	}

	// Drawing

	/// <summary>Starts a pen (or eraser) stroke at (x, y) with the symmetry now; null when the drawing is full.</summary>
	public PicassoEyeMark BeginStroke( string colour, float width, bool erase, float x, float y )
	{
		if ( Marks.Count >= MostMarks ) return null;
		Remember();
		var mark = New( PicassoEyeMark.Stroke, colour, width );
		mark.Erase = erase;
		mark.Points.Add( x );
		mark.Points.Add( y );
		Marks.Add( mark );
		Changed();
		return mark;
	}

	/// <summary>Adds (x, y) to a stroke once it is <see cref="LeastStep"/> from its last point; true when kept.</summary>
	public bool Extend( PicassoEyeMark mark, float x, float y )
	{
		var n = mark.Points.Count;
		if ( mark.PointCount >= PicassoEyeMark.MostPoints ) return false;
		var dx = x - mark.Points[n - 2];
		var dy = y - mark.Points[n - 1];
		if ( dx * dx + dy * dy < LeastStep * LeastStep ) return false;
		mark.Points.Add( x );
		mark.Points.Add( y );
		Changed();
		return true;
	}

	/// <summary>Ends a stroke: its points thinned to the line it draws.</summary>
	public void EndStroke( PicassoEyeMark mark )
	{
		mark.Points = Thin( mark.Points, 0, mark.PointCount, StrokeTolerance );
		Changed();
	}

	public PicassoEyeMark AddLine( string colour, float width, float x0, float y0, float x1, float y1 )
	{
		if ( Marks.Count >= MostMarks ) return null;
		Remember();
		var mark = New( PicassoEyeMark.Stroke, colour, width );
		mark.Points.Add( x0 );
		mark.Points.Add( y0 );
		mark.Points.Add( x1 );
		mark.Points.Add( y1 );
		Marks.Add( mark );
		Changed();
		return mark;
	}

	/// <summary>A circle round (cx, cy): filled at width 0, else outlined that wide.</summary>
	public PicassoEyeMark AddCircle( string colour, float width, float cx, float cy, float radius )
	{
		if ( Marks.Count >= MostMarks || radius <= 0f ) return null;
		Remember();
		var mark = New( PicassoEyeMark.Shape, colour, width );
		mark.X = cx;
		mark.Y = cy;
		for ( int i = 0; i < CirclePoints; i++ )
		{
			var a = i * MathF.PI * 2f / CirclePoints;
			mark.Points.Add( MathF.Cos( a ) * radius );
			mark.Points.Add( MathF.Sin( a ) * radius );
		}
		Marks.Add( mark );
		Changed();
		return mark;
	}

	/// <summary>Floods the colour under (x, y) with <paramref name="colour"/> (each copy's point too).</summary>
	public PicassoEyeMark AddFill( string colour, float x, float y )
	{
		if ( Marks.Count >= MostMarks ) return null;
		Remember();
		var mark = New( PicassoEyeMark.Fill, colour, 0f );
		mark.Points.Add( x );
		mark.Points.Add( y );
		Marks.Add( mark );
		Changed();
		return mark;
	}

	PicassoEyeMark New( int kind, string colour, float width )
	{
		var mark = new PicassoEyeMark();
		mark.Kind = kind;
		mark.Colour = PicassoEyes.Rgb( colour ) is null ? "#000000" : colour.ToLowerInvariant();
		mark.Width = Math.Clamp( width, 0f, 1f );
		mark.Copies = Math.Clamp( Symmetry, 1, 12 );
		mark.Mirror = Mirrored;
		return mark;
	}

	/// <summary>Removes every mark (undoable).</summary>
	public void Clear()
	{
		if ( Marks.Count == 0 ) return;
		Remember();
		Marks.Clear();
		Selected.Clear();
		Changed();
	}

	// Selection

	public bool HasSelection => Selected.Count > 0;

	/// <summary>
	/// Selects the mark a pad pixel shows (<see cref="PicassoEyeDrawRaster.Ids"/>: mark × 32 + copy slot), seen in that
	/// copy; with <paramref name="add"/> it joins the selection (or leaves it). A pixel of no mark clears it.
	/// </summary>
	public void SelectId( int id, bool add )
	{
		var index = id < 0 ? -1 : id / 32;
		if ( index < 0 || index >= Marks.Count )
		{
			if ( !add ) Deselect();
			return;
		}
		if ( add && Selected.Contains( index ) )
		{
			Selected.Remove( index );
			Picks++;
			return;
		}
		if ( !add || Selected.Count == 0 )
		{
			Selected.Clear();
			var mark = Marks[index];
			var slot = id % 32;
			ViewTurn = mark.CopyTurn( slot );
			ViewMirror = mark.CopyMirrored( slot );
		}
		Selected.Add( index );
		Picks++;
	}

	/// <summary>Selects every mark one of whose copies has its middle inside <paramref name="loop"/> (x, y pairs).</summary>
	public void SelectLasso( List<float> loop, bool add )
	{
		if ( !add ) Selected.Clear();
		for ( int m = 0; m < Marks.Count; m++ )
		{
			if ( Selected.Contains( m ) ) continue;
			var mark = Marks[m];
			mark.Middle( _middle );
			for ( int slot = 0; slot < mark.Drawn; slot++ )
			{
				var turn = mark.CopyTurn( slot ) * MathF.PI / 180f;
				var x = mark.CopyMirrored( slot ) ? -_middle[0] : _middle[0];
				var y = _middle[1];
				if ( !Inside( loop, MathF.Cos( turn ) * x - MathF.Sin( turn ) * y, MathF.Sin( turn ) * x + MathF.Cos( turn ) * y ) ) continue;
				if ( Selected.Count == 0 )
				{
					ViewTurn = mark.CopyTurn( slot );
					ViewMirror = mark.CopyMirrored( slot );
				}
				Selected.Add( m );
				break;
			}
		}
		Picks++;
	}

	public void Deselect()
	{
		if ( Selected.Count == 0 ) return;
		Selected.Clear();
		ViewTurn = 0f;
		ViewMirror = false;
		Picks++;
	}

	/// <summary>Point (x, y) of the first copy as the selection is seen: into <paramref name="at"/>[0..1].</summary>
	public void ToView( float x, float y, float[] at )
	{
		var vx = ViewMirror ? -x : x;
		var turn = ViewTurn * MathF.PI / 180f;
		at[0] = MathF.Cos( turn ) * vx - MathF.Sin( turn ) * y;
		at[1] = MathF.Sin( turn ) * vx + MathF.Cos( turn ) * y;
	}

	/// <summary>Back from the seen copy to the first: into <paramref name="at"/>[0..1].</summary>
	public void FromView( float x, float y, float[] at )
	{
		var turn = -ViewTurn * MathF.PI / 180f;
		var bx = MathF.Cos( turn ) * x - MathF.Sin( turn ) * y;
		at[0] = ViewMirror ? -bx : bx;
		at[1] = MathF.Sin( turn ) * x + MathF.Cos( turn ) * y;
	}

	/// <summary>The selection's box as seen (left, bottom, right, top) into <paramref name="box"/>; false when nothing is selected.</summary>
	public bool SelectionBox( float[] box )
	{
		if ( Selected.Count == 0 ) return false;
		box[0] = float.MaxValue;
		box[1] = float.MaxValue;
		box[2] = float.MinValue;
		box[3] = float.MinValue;
		foreach ( var index in Selected )
		{
			var mark = Marks[index];
			mark.Prepare();
			var pad = mark.Kind == PicassoEyeMark.Fill ? 0.03f : mark.Width * mark.Scale * 0.5f;
			for ( int i = 0; i < mark.PointCount; i++ )
			{
				ToView( mark.WorldX( i ), mark.WorldY( i ), _middle );
				box[0] = MathF.Min( box[0], _middle[0] - pad );
				box[1] = MathF.Min( box[1], _middle[1] - pad );
				box[2] = MathF.Max( box[2], _middle[0] + pad );
				box[3] = MathF.Max( box[3], _middle[1] + pad );
			}
		}
		return true;
	}

	/// <summary>Moves the selection by (dx, dy) as seen; every copy follows.</summary>
	public void MoveSelection( float dx, float dy )
	{
		FromView( dx, dy, _middle );
		foreach ( var index in Selected ) Marks[index].Move( _middle[0], _middle[1] );
		Changed();
	}

	/// <summary>
	/// Turns (degrees), scales and flips (left to right) the selection round (cx, cy) as seen; worked out for the
	/// first copy so the seen one does exactly that.
	/// </summary>
	public void TransformSelection( float cx, float cy, float turn, float scale, bool flip )
	{
		FromView( cx, cy, _middle );
		var v = ViewTurn;
		var baseTurn = flip ? (ViewMirror ? 2f * v - turn : turn - 2f * v) : (ViewMirror ? -turn : turn);
		foreach ( var index in Selected ) Marks[index].Apply( _middle[0], _middle[1], baseTurn, scale, flip );
		Changed();
	}

	/// <summary>The selection takes the symmetry now (copies, mirrored).</summary>
	public void SnapSelection()
	{
		if ( Selected.Count == 0 ) return;
		Remember();
		foreach ( var index in Selected )
		{
			Marks[index].Copies = Math.Clamp( Symmetry, 1, 12 );
			Marks[index].Mirror = Mirrored;
		}
		ViewTurn = 0f;
		ViewMirror = false;
		Changed();
	}

	public void DeleteSelection()
	{
		if ( Selected.Count == 0 ) return;
		Remember();
		for ( int i = Marks.Count - 1; i >= 0; i-- )
			if ( Selected.Contains( i ) ) Marks.RemoveAt( i );
		Selected.Clear();
		Changed();
	}

	/// <summary>The selected marks as text (lines of <see cref="PicassoEyeMark.Write"/>), in drawing order.</summary>
	public string SelectionText()
	{
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i < Marks.Count; i++ )
		{
			if ( !Selected.Contains( i ) ) continue;
			if ( text.Length > 0 ) text.Append( '\n' );
			Marks[i].Write( text );
		}
		return text.ToString();
	}

	/// <summary>
	/// The selection as a shape to keep (<see cref="PicassoEyeShapeLibrary"/>): its middle moved to the centre, one
	/// copy each (stamping gives it the symmetry of the time).
	/// </summary>
	public string SelectionShape()
	{
		var box = new float[4];
		if ( !SelectionBox( box ) ) return "";
		var middle = new float[2];
		FromView( (box[0] + box[2]) * 0.5f, (box[1] + box[3]) * 0.5f, middle );
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i < Marks.Count; i++ )
		{
			if ( !Selected.Contains( i ) ) continue;
			var mark = Marks[i].Clone();
			mark.Move( -middle[0], -middle[1] );
			mark.Copies = 1;
			mark.Mirror = false;
			if ( text.Length > 0 ) text.Append( '\n' );
			mark.Write( text );
		}
		return text.ToString();
	}

	/// <summary>
	/// Adds the marks in <paramref name="text"/> moved by (dx, dy), selected; with <paramref name="symmetry"/> they take
	/// the symmetry now, with a <paramref name="colour"/> ("" keeps theirs) its colour. Returns how many came in.
	/// </summary>
	public int Paste( string text, float dx, float dy, bool symmetry, string colour )
	{
		var marks = new List<PicassoEyeMark>();
		foreach ( var line in (text ?? "").Split( '\n' ) )
		{
			var mark = PicassoEyeMark.Read( line.Trim() );
			if ( mark is null || Marks.Count + marks.Count >= MostMarks ) continue;
			mark.Move( dx, dy );
			if ( symmetry )
			{
				mark.Copies = Math.Clamp( Symmetry, 1, 12 );
				mark.Mirror = Mirrored;
			}
			var rgb = PicassoEyes.Rgb( colour );
			if ( !(rgb is null) ) mark.Colour = colour.ToLowerInvariant();
			marks.Add( mark );
		}
		if ( marks.Count == 0 ) return 0;
		Remember();
		Selected.Clear();
		ViewTurn = 0f;
		ViewMirror = false;
		foreach ( var mark in marks )
		{
			Selected.Add( Marks.Count );
			Marks.Add( mark );
		}
		Changed();
		return marks.Count;
	}

	/// <summary>A copy of the selection beside it, selected.</summary>
	public int Duplicate()
	{
		var view = ViewTurn;
		var mirror = ViewMirror;
		var offset = new float[2];
		FromView( 0.05f, -0.05f, offset );
		var count = Paste( SelectionText(), offset[0], offset[1], false, "" );
		ViewTurn = view;
		ViewMirror = mirror;
		return count;
	}

	// Text

	/// <summary>
	/// The whole drawing as text: a first line "eye|iris|pupil|pupil size|pupil colour|symmetry|mirrored", then a
	/// line per mark.
	/// </summary>
	public string Text()
	{
		var text = new System.Text.StringBuilder();
		text.Append( "eye|" ).Append( Iris ).Append( '|' ).Append( Pupil ).Append( '|' ).Append( PicassoEyeMark.Whole( PupilSize ) ).Append( '|' )
			.Append( PupilColour ).Append( '|' ).Append( Symmetry ).Append( '|' ).Append( Mirrored ? 1 : 0 );
		foreach ( var mark in Marks )
		{
			text.Append( '\n' );
			mark.Write( text );
		}
		return text.ToString();
	}

	/// <summary>Becomes the drawing <see cref="Text"/> wrote (undo and redo stay); false, unchanged, when it doesn't read.</summary>
	public bool Read( string text )
	{
		var lines = (text ?? "").Split( '\n' );
		var head = lines[0].Trim().Split( '|' );
		if ( head.Length != 7 || head[0] != "eye" || PicassoEyes.Rgb( head[1] ) is null || PicassoEyes.Rgb( head[4] ) is null ) return false;
		if ( PicassoEyeShapes.PupilIndexOf( head[2] ) < 0 ) return false;
		Iris = head[1].ToLowerInvariant();
		Pupil = head[2];
		PupilSize = Math.Clamp( PicassoEyeMark.Int( head[3] ) / PicassoEyeMark.Unit, 0.2f, 3f );
		PupilColour = head[4].ToLowerInvariant();
		Symmetry = Math.Clamp( PicassoEyeMark.Int( head[5] ), 1, 12 );
		Mirrored = head[6] == "1";
		Marks.Clear();
		for ( int i = 1; i < lines.Length && Marks.Count < MostMarks; i++ )
		{
			var mark = PicassoEyeMark.Read( lines[i].Trim() );
			if ( mark is null ) continue;
			Marks.Add( mark );
		}
		Selected.Clear();
		ViewTurn = 0f;
		ViewMirror = false;
		Changed();
		return true;
	}

	// Geometry

	/// <summary>Whether (x, y) is inside <paramref name="loop"/> (x, y pairs, closed), even-odd.</summary>
	public static bool Inside( List<float> loop, float x, float y )
	{
		var inside = false;
		var n = loop.Count / 2;
		for ( int i = 0; i < n; i++ )
		{
			var j = i == 0 ? n - 1 : i - 1;
			var yi = loop[i * 2 + 1];
			var yj = loop[j * 2 + 1];
			if ( (yi > y) == (yj > y) ) continue;
			var cross = loop[i * 2] + (y - yi) / (yj - yi) * (loop[j * 2] - loop[i * 2]);
			if ( x < cross ) inside = !inside;
		}
		return inside;
	}

	/// <summary>
	/// The open line of <paramref name="count"/> points from point <paramref name="from"/> in <paramref name="xy"/>,
	/// thinned (Douglas-Peucker): the points that keep it within <paramref name="tolerance"/>, its ends always.
	/// </summary>
	public static List<float> Thin( List<float> xy, int from, int count, float tolerance )
	{
		var kept = new List<float>();
		if ( count <= 2 )
		{
			for ( int i = from; i < from + count; i++ )
			{
				kept.Add( xy[i * 2] );
				kept.Add( xy[i * 2 + 1] );
			}
			return kept;
		}
		var keep = new bool[count];
		keep[0] = true;
		keep[count - 1] = true;
		var spans = new List<int> { 0, count - 1 };
		while ( spans.Count > 0 )
		{
			var b = spans[spans.Count - 1];
			var a = spans[spans.Count - 2];
			spans.RemoveRange( spans.Count - 2, 2 );
			var ax = xy[(from + a) * 2];
			var ay = xy[(from + a) * 2 + 1];
			var dx = xy[(from + b) * 2] - ax;
			var dy = xy[(from + b) * 2 + 1] - ay;
			var length = dx * dx + dy * dy;
			var worst = -1;
			var far = tolerance;
			for ( int i = a + 1; i < b; i++ )
			{
				var px = xy[(from + i) * 2] - ax;
				var py = xy[(from + i) * 2 + 1] - ay;
				var t = length > 0f ? Math.Clamp( (px * dx + py * dy) / length, 0f, 1f ) : 0f;
				var ex = px - t * dx;
				var ey = py - t * dy;
				var d = MathF.Sqrt( ex * ex + ey * ey );
				if ( d <= far ) continue;
				far = d;
				worst = i;
			}
			if ( worst < 0 ) continue;
			keep[worst] = true;
			spans.Add( a );
			spans.Add( worst );
			spans.Add( worst );
			spans.Add( b );
		}
		for ( int i = 0; i < count; i++ )
		{
			if ( !keep[i] ) continue;
			kept.Add( xy[(from + i) * 2] );
			kept.Add( xy[(from + i) * 2 + 1] );
		}
		return kept;
	}
}
