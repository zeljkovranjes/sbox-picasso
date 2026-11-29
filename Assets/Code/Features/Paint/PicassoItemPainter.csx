/// <summary>
/// Painting on items: the weapon in your hands (its world model) and each cosmetic you wear. Finds what a ray meets
/// (the triangle, its part and the texture coordinate there: rigid items through their shape
/// (<see cref="PicassoItemShape.HitAt"/>), clothes that bend with the body through their posed mesh
/// (<see cref="PicassoBodyMesh"/>)), lays strokes live on a copy of the part's canvas (shown on the item meanwhile,
/// <see cref="PicassoItemCanvases.SetLive"/>), and records each stroke as points (<see cref="PicassoItemPaintStroke"/>)
/// kept where the item's paint belongs: the weapon's skin in use (one is made, "Painted", when none is), or the worn
/// cosmetic's <see cref="PicassoCosmetic.PaintCode"/>. Each part keeps to its own texels (its mask).
/// </summary>
public sealed class PicassoItemPainter
{
	const float MinDabTexels = 0.5f;
	const float MaxDabTexels = 32f;
	const string PaintedSkin = "Painted";

	Scene _scene;
	PicassoItemSkinSource _code = new PicassoItemSkinSource();
	PicassoPaintTools _tools = new PicassoPaintTools();
	// Clothes that bend with the body: their meshes posed as they stand, by model path, and the frame each was posed for
	Dictionary<string, PicassoBodyMesh> _meshes = new Dictionary<string, PicassoBodyMesh>();
	Dictionary<string, int> _meshFrames = new Dictionary<string, int>();
	int _frame;
	System.Random _seeds = new System.Random( 2611 );

	// The stroke being laid
	bool _stroking;
	PicassoPaintTarget _target;
	PicassoItemShape _shape;
	int _part;
	PicassoItemCanvas _canvas;
	PicassoItemPaintStroke _stroke;
	System.Text.StringBuilder _points = new System.Text.StringBuilder();
	PicassoPaintStrokeRun _run = new PicassoPaintStrokeRun();
	PicassoPaintBrush _brush = new PicassoPaintBrush();
	List<PicassoItemPaintStroke> _before;
	int _skin = -1;
	// The canvas a stroke is highlighted on (its key), so the highlight can be taken off again
	string _highlightKey = "";
	int _highlightId;

	public PicassoItemPainter( Scene scene )
	{
		_scene = scene;
	}

	PicassoWeaponSystem Weapons => _scene.GetSystem<PicassoWeaponSystem>();
	PicassoDresserSystem Dresser => _scene.GetSystem<PicassoDresserSystem>();

	/// <summary>Whether a stroke is being laid.</summary>
	public bool Stroking => _stroking;

	/// <summary>What the last stroke couldn't do, in words ("" when it was fine): the item's paint is full.</summary>
	public string Refused { get; private set; } = "";

	/// <summary>The step to undo the last stroke ended (a fill ends where it begins), null for none; the caller takes it.</summary>
	public PicassoPaintUndo Finished { get; set; }

	/// <summary>A frame while the Paint section is open: clothes that bend with the body get their meshes bound, a share a frame.</summary>
	public void Tick()
	{
		_frame++;
		var dresser = Dresser;
		if ( dresser is null ) return;
		for ( int i = 0; i < dresser.Cosmetics.Worn.Count; i++ )
		{
			var on = dresser.WornAt( i );
			if ( on is null || on.Pinned || on.Model is null || on.Renderer is null || !on.Renderer.IsValid() ) continue;
			var mesh = MeshOf( on.Model, on.Renderer );
			if ( mesh.Usable ) mesh.Prepare( on.Renderer.BodyGroups );
		}
	}

	/// <summary>The Paint section closed: the clothes' meshes (whole vertex copies) go; opening it again reads and binds them anew.</summary>
	public void Release()
	{
		_meshes.Clear();
		_meshFrames.Clear();
	}

	// ---- What a ray meets

	/// <summary>The nearest item part <paramref name="ray"/> meets (the held weapon, a worn cosmetic), or null.</summary>
	public PicassoPaintHit Hit( Ray ray )
	{
		PicassoPaintHit best = null;
		var weapons = Weapons;
		var renderer = weapons is null ? null : weapons.HeldRenderer;
		if ( renderer is not null && renderer.Enabled && renderer.Model is not null )
			best = Nearer( best, RigidHit( ray, renderer, renderer.Model, PicassoPaintTarget.Weapon, weapons.Held, -1, weapons.WeaponName( weapons.Held ) ) );

		var dresser = Dresser;
		if ( dresser is null ) return best;
		for ( int i = 0; i < dresser.Cosmetics.Worn.Count; i++ )
		{
			var on = dresser.WornAt( i );
			if ( on is null || on.Model is null || on.Renderer is null || !on.Renderer.IsValid() || on.Object is null || !on.Object.Active ) continue;
			if ( on.Pinned && !on.Fitted ) continue;
			var title = on.Item is null ? "Cosmetic" : on.Item.Title;
			var key = on.Cosmetic.Item ?? "";
			best = Nearer( best, on.Pinned
				? RigidHit( ray, on.Renderer, on.Model, PicassoPaintTarget.Cosmetic, key, i, title )
				: SkinnedHit( ray, on.Renderer, on.Model, key, i, title ) );
		}
		return best;
	}

	static PicassoPaintHit Nearer( PicassoPaintHit a, PicassoPaintHit b )
	{
		if ( b is null ) return a;
		if ( a is null ) return b;
		return b.Distance < a.Distance ? b : a;
	}

	// A rigid item (no bones moving it: a weapon's world model, a pinned cosmetic): its shape, in the item's own space
	PicassoPaintHit RigidHit( Ray ray, SkinnedModelRenderer renderer, Model model, int kind, string item, int index, string title )
	{
		if ( PicassoItemShape.Enters( ray.Position, ray.Forward, renderer.Bounds.Mins, renderer.Bounds.Maxs ) < 0f ) return null;
		var shape = Weapons.Shapes.Of( model );
		if ( shape is null || !shape.Ready ) return null;

		var at = renderer.WorldTransform;
		var from = at.PointToLocal( ray.Position );
		var along = (at.PointToLocal( ray.Position + ray.Forward ) - from).Normal;
		var found = shape.HitAt( from, along, renderer.BodyGroups );
		if ( found is null ) return null;

		var t = found.Triangle;
		var a = at.PointToWorld( shape.CornerAt( t, 0 ) );
		var b = at.PointToWorld( shape.CornerAt( t, 1 ) );
		var c = at.PointToWorld( shape.CornerAt( t, 2 ) );
		var hit = new PicassoPaintHit();
		hit.Kind = kind;
		hit.Item = item;
		hit.Index = index;
		hit.Title = title;
		hit.Part = found.Part;
		hit.PartName = shape.Parts[found.Part].Name;
		hit.Triangle = t;
		hit.Uv = found.Uv;
		hit.Position = at.PointToWorld( found.Point );
		hit.Distance = (hit.Position - ray.Position).Length;
		var normal = Vector3.Cross( b - a, c - a );
		hit.Normal = Vector3.Dot( normal, ray.Forward ) > 0f ? -normal.Normal : normal.Normal;
		hit.UvPerInch = PicassoItemTriangles.UvPerInch( a, b, c, shape.CornerUv( t, 0 ), shape.CornerUv( t, 1 ), shape.CornerUv( t, 2 ) );
		return hit;
	}

	// Clothes that bend with the body: their mesh posed bone by bone as it stands this frame; the part from its shape
	PicassoPaintHit SkinnedHit( Ray ray, SkinnedModelRenderer renderer, Model model, string item, int index, string title )
	{
		if ( PicassoItemShape.Enters( ray.Position, ray.Forward, renderer.Bounds.Mins, renderer.Bounds.Maxs ) < 0f ) return null;
		var shape = Weapons.Shapes.Of( model );
		if ( shape is null || !shape.Ready ) return null;
		var mesh = MeshOf( model, renderer );
		if ( !mesh.Usable ) return null;
		var path = model.ResourcePath ?? "";
		if ( !_meshFrames.ContainsKey( path ) || _meshFrames[path] != _frame )
		{
			_meshFrames[path] = _frame;
			mesh.NewFrame( renderer );
		}

		var hit = mesh.Hit( ray, renderer.BodyGroups );
		if ( hit is null ) return null;
		var part = shape.PartOf( hit.Triangle );
		if ( part < 0 ) return null;
		hit.Kind = PicassoPaintTarget.Cosmetic;
		hit.Layer = "";
		hit.Item = item;
		hit.Index = index;
		hit.Title = title;
		hit.Part = part;
		hit.PartName = shape.Parts[part].Name;
		return hit;
	}

	PicassoBodyMesh MeshOf( Model model, SkinnedModelRenderer renderer )
	{
		var path = model.ResourcePath ?? "";
		if ( !_meshes.ContainsKey( path ) )
		{
			var mesh = new PicassoBodyMesh();
			mesh.Use( model );
			_meshes[path] = mesh;
		}
		return _meshes[path];
	}

	/// <summary>The shape of the item <paramref name="target"/> names (worked out, or being), or null when it isn't there.</summary>
	public PicassoItemShape ShapeOf( PicassoPaintTarget target )
	{
		var weapons = Weapons;
		if ( weapons is null || target is null ) return null;
		if ( target.Kind == PicassoPaintTarget.Weapon )
		{
			var renderer = weapons.HeldRenderer;
			return renderer is null || target.Item != weapons.Held ? null : weapons.Shapes.Of( renderer.Model );
		}
		if ( target.Kind != PicassoPaintTarget.Cosmetic ) return null;
		var on = Dresser?.WornAt( target.Index );
		return on is null || on.Model is null || (on.Cosmetic.Item ?? "") != target.Item ? null : weapons.Shapes.Of( on.Model );
	}

	// ---- Strokes

	/// <summary>
	/// Starts a stroke (or a fill) of <paramref name="brush"/> on the item part <paramref name="hit"/> names; false when
	/// it can't take paint yet (its part's mask or paint still being worked out).
	/// </summary>
	public bool Begin( PicassoPaintHit hit, PicassoPaintBrush brush, PicassoPaintTarget target )
	{
		_stroking = false;
		Refused = "";
		var shape = ShapeOf( target );
		if ( shape is null || !shape.Ready || hit.Part < 0 || hit.Part >= shape.Parts.Count ) return false;
		var canvases = Weapons.Canvases;
		var name = shape.Parts[hit.Part].Name;
		var before = StrokesOf( target, -1 );

		// The live canvas starts as what shows now: a copy of the part's canvas, or nothing. Clothes in one piece show
		// their paint through one canvas for every part, so the part's own is laid here when there is none yet (a few
		// frames; the drag starts the stroke once it is ready)
		PicassoItemCanvas shown = null;
		if ( before.Count > 0 )
		{
			shown = canvases.Acquire( PicassoItemCanvases.KeyOf( shape, name, before ), shape );
			if ( !shown.Laid )
			{
				shown.Lay( hit.Part, before );
				shown.Laid = true;
			}
			if ( !shown.Ready )
			{
				canvases.Release( shown );
				return false;
			}
		}
		var canvas = canvases.Fresh( shape );
		if ( !canvas.UseMask( hit.Part, canvases.Masks ) )
		{
			canvases.Release( shown );
			canvases.Release( canvas );
			return false;
		}
		if ( shown is not null )
		{
			canvas.CopyFrom( shown );
			canvases.Release( shown );
		}

		_target = target;
		_shape = shape;
		_part = hit.Part;
		_canvas = canvas;
		_before = before;
		_skin = target.Kind == PicassoPaintTarget.Weapon ? Weapons.ActiveSkin( target.Item ) : -1;
		canvases.SetLive( shape, name, canvas );

		_stroke = new PicassoItemPaintStroke();
		_stroke.Tool = brush.Tool.Name;
		_stroke.Colour = _code.Code.HexOf( brush.Red, brush.Green, brush.Blue );
		// Kept as code writes it, so the stroke played back is the stroke painted
		_stroke.Softness = _code.Code.Number( _code.Code.Write( brush.Softness ) );
		_stroke.Seed = _seeds.Next( 1, 1000000 );
		_points.Clear();
		PicassoItemPaintPlayer.Dress( _brush, _stroke, _tools );
		_stroking = true;
		canvas.Raster.BeginStroke( before.Count + 1, 1f, "" );

		if ( _brush.Tool.Fills )
		{
			canvas.Raster.Fill( 1, _brush.Colour() );
			End();
			return true;
		}
		_run.Begin( canvas.Raster, _brush, 1, _stroke.Seed );
		Continue( hit, brush );
		return true;
	}

	/// <summary>Carries the stroke to <paramref name="hit"/> (on the stroke's part: the caller checks).</summary>
	public void Continue( PicassoPaintHit hit, PicassoPaintBrush brush )
	{
		if ( !_stroking || hit is null ) return;
		var radius = Math.Clamp( brush.Radius() * hit.UvPerInch * PicassoItemPaintPoints.Size, MinDabTexels, MaxDabTexels );
		var u = PicassoItemPaintPoints.Coordinate( hit.Uv.x );
		var v = PicassoItemPaintPoints.Coordinate( hit.Uv.y );
		var r = PicassoItemPaintPoints.Radius( radius );
		if ( _run.Add( PicassoItemPaintPoints.CoordinateOf( u ), PicassoItemPaintPoints.CoordinateOf( v ), PicassoItemPaintPoints.RadiusOf( r ) ) )
			PicassoItemPaintPoints.Add( _points, u, v, r );
	}

	/// <summary>
	/// Ends the stroke: kept where the item's paint belongs, the live canvas filed as that paint's. Returns the step to
	/// undo it, or null when nothing was laid (or the item's paint is full: <see cref="Refused"/> says so).
	/// </summary>
	public PicassoPaintUndo End()
	{
		if ( !_stroking ) return null;
		_stroking = false;
		var canvases = Weapons.Canvases;
		var name = _shape.Parts[_part].Name;
		_stroke.Points = _points.ToString();
		var laid = _stroke.Fills || _stroke.Points != "";

		var after = new List<PicassoItemPaintStroke>( _before );
		if ( laid ) after.Add( _stroke );
		var stored = laid && Store( _target, name, after, _skin );
		if ( stored ) canvases.Rekey( _canvas, PicassoItemCanvases.KeyOf( _shape, name, after ) );
		canvases.SetLive( _shape, name, null );
		canvases.Release( _canvas );
		_canvas = null;
		if ( !stored ) return null;

		var step = new PicassoPaintUndo();
		step.Target = _target.Copy();
		step.Target.Part = name;
		step.Skin = _target.Kind == PicassoPaintTarget.Weapon ? Weapons.ActiveSkin( _target.Item ) : -1;
		step.Strokes = _before;
		Finished = step;
		return step;
	}

	/// <summary>Drops the stroke being laid without keeping it: the part shows its paint as it was.</summary>
	public void Cancel()
	{
		if ( !_stroking ) return;
		_stroking = false;
		var canvases = Weapons.Canvases;
		canvases.SetLive( _shape, _shape.Parts[_part].Name, null );
		canvases.Release( _canvas );
		_canvas = null;
	}

	/// <summary>Takes every stroke off <paramref name="target"/>'s part; the step to undo it, or null when it had none.</summary>
	public PicassoPaintUndo ClearPart( PicassoPaintTarget target )
	{
		var shape = ShapeOf( target );
		if ( shape is null || !shape.Ready || target.Part == "" ) return null;
		var before = StrokesOf( target, -1 );
		if ( before.Count == 0 ) return null;
		var step = Snapshot( target, -1 );
		return Store( target, target.Part, new List<PicassoItemPaintStroke>(), -1 ) ? step : null;
	}

	/// <summary>The step that brings <paramref name="target"/>'s part back as it is now (for redo after an undo, or undo after a redo).</summary>
	public PicassoPaintUndo Snapshot( PicassoPaintTarget target, int skin )
	{
		var step = new PicassoPaintUndo();
		step.Target = target.Copy();
		step.Skin = target.Kind == PicassoPaintTarget.Weapon ? (skin >= 0 ? skin : Weapons.ActiveSkin( target.Item )) : -1;
		if ( target.Whole )
		{
			step.Source = SourceOf( target, step.Skin );
			return step;
		}
		step.Strokes = StrokesOf( target, step.Skin );
		return step;
	}

	/// <summary>Puts <paramref name="step"/>'s strokes back on its part (its picture shown at once); false when its item is gone.</summary>
	public bool Restore( PicassoPaintUndo step )
	{
		var target = step.Target;
		if ( step.Source is not null ) return SetSource( target, step.Skin, step.Source );
		var strokes = step.Strokes ?? new List<PicassoItemPaintStroke>();
		if ( !Store( target, target.Part, strokes, step.Skin ) ) return false;

		// The part's canvas as it was is usually still kept (shown at once); else it is laid again a share a frame
		var shape = ShapeOf( target );
		if ( shape is null || !shape.Ready || strokes.Count == 0 ) return true;
		var canvases = Weapons.Canvases;
		var canvas = canvases.Acquire( PicassoItemCanvases.KeyOf( shape, target.Part, strokes ), shape );
		if ( !canvas.Laid )
		{
			canvas.Lay( shape.IndexOf( target.Part ), strokes );
			canvas.Laid = true;
		}
		canvases.Release( canvas );
		return true;
	}

	// ---- Whole items

	// The whole paint of target's item as kept: the weapon skin's code (skin, -1 the one in use; "" for none), the cosmetic's paint code
	string SourceOf( PicassoPaintTarget target, int skin )
	{
		if ( target.Kind == PicassoPaintTarget.Weapon )
		{
			var weapons = Weapons;
			var index = skin >= 0 ? skin : weapons.ActiveSkin( target.Item );
			return index < 0 ? "" : weapons.SkinSource( target.Item, index );
		}
		var cosmetic = CosmeticOf( target );
		return cosmetic is null ? "" : cosmetic.PaintCode ?? "";
	}

	// Puts back the whole paint of target's item from SourceOf; false when the item (or skin) is gone
	bool SetSource( PicassoPaintTarget target, int skin, string source )
	{
		if ( target.Kind == PicassoPaintTarget.Weapon )
		{
			var weapons = Weapons;
			if ( skin < 0 || skin >= weapons.SkinCount( target.Item ) ) return false;
			weapons.SetSkinSource( target.Item, skin, source );
			return true;
		}
		return CosmeticOf( target ) is not null && Dresser.SetPaint( target.Index, source );
	}

	/// <summary>
	/// Takes every stroke off every part of <paramref name="target"/>'s item (the weapon's skin in use, the worn
	/// cosmetic), its colours and finishes kept; the step to undo it (one), or null when it had none.
	/// </summary>
	public PicassoPaintUndo ClearItem( PicassoPaintTarget target )
	{
		var whole = target.WholeThing();
		var look = LookOf( whole, -1 );
		if ( look is null || !look.HasPaint ) return null;
		var step = Snapshot( whole, -1 );
		foreach ( var part in look.Parts ) part.Strokes.Clear();
		look.Tidy();
		if ( whole.Kind == PicassoPaintTarget.Weapon ) Weapons.SetSkinLook( whole.Item, step.Skin, look );
		else if ( !Dresser.SetPaint( whole.Index, _code.Write( look ) ) ) return null;
		return step;
	}

	// ---- Single strokes

	/// <summary>
	/// The finished stroke on top where <paramref name="hit"/> (on an item part) lies, from the part's canvas's stroke
	/// ids (one lookup), or null for none (no paint there, or the canvas still being laid).
	/// </summary>
	public PicassoPaintStrokePick StrokeAt( PicassoPaintHit hit, PicassoPaintTarget target )
	{
		if ( hit is null || target is null || target.Whole ) return null;
		var shape = ShapeOf( target );
		if ( shape is null || !shape.Ready ) return null;
		var strokes = StrokesOf( target, -1 );
		if ( strokes.Count == 0 ) return null;
		var canvases = Weapons.Canvases;
		var canvas = canvases.Find( PicassoItemCanvases.KeyOf( shape, target.Part, strokes ) );
		if ( canvas is null ) return null;
		var id = canvas.Ready ? canvas.Raster.IdAt( hit.Uv.x, hit.Uv.y ) : 0;
		canvases.Release( canvas );
		if ( id <= 0 || id > strokes.Count ) return null;
		var pick = new PicassoPaintStrokePick();
		pick.Target = target.Copy();
		pick.Index = id - 1;
		pick.Stroke = strokes[id - 1];
		pick.Count = strokes.Count;
		return pick;
	}

	/// <summary>The strokes <paramref name="pick"/>'s part has now (a copy of the list).</summary>
	public List<PicassoItemPaintStroke> StrokesOf( PicassoPaintStrokePick pick ) => StrokesOf( pick.Target, -1 );

	/// <summary>
	/// Keeps <paramref name="edit"/> (worked out from the part's strokes now) on <paramref name="pick"/>'s part: a copy of
	/// the shown canvas has its stroke ids renumbered and only the edit's rectangle drawn again, then is filed as the new
	/// strokes' canvas. Returns the step to undo it, or null when it couldn't (the canvas still being laid, the item
	/// gone, its paint full: <see cref="Refused"/> says so).
	/// </summary>
	public PicassoPaintUndo Edit( PicassoPaintStrokePick pick, PicassoPaintStrokeEdit edit )
	{
		Refused = "";
		var target = pick.Target;
		var shape = ShapeOf( target );
		if ( edit is null || shape is null || !shape.Ready ) return null;
		var part = shape.IndexOf( target.Part );
		if ( part < 0 ) return null;
		var canvases = Weapons.Canvases;
		var before = StrokesOf( target, -1 );
		var shown = canvases.Find( PicassoItemCanvases.KeyOf( shape, target.Part, before ) );
		if ( shown is null || !shown.Ready )
		{
			canvases.Release( shown );
			return null;
		}
		var canvas = canvases.Fresh( shape );
		if ( !canvas.UseMask( part, canvases.Masks ) )
		{
			canvases.Release( shown );
			canvases.Release( canvas );
			return null;
		}
		canvas.CopyFrom( shown );
		canvases.Release( shown );

		var step = Snapshot( target, -1 );
		if ( !Store( target, target.Part, edit.Strokes, -1 ) )
		{
			canvases.Release( canvas );
			return null;
		}
		canvas.Raster.Renumber( edit.Map );
		if ( edit.Strokes.Count > 0 )
		{
			canvas.Rerender( edit.Strokes, edit.Left, edit.Top, edit.Right, edit.Bottom );
			canvases.Rekey( canvas, PicassoItemCanvases.KeyOf( shape, target.Part, edit.Strokes ) );
		}
		canvases.Release( canvas );
		return step;
	}

	/// <summary>
	/// Outlines stroke <paramref name="index"/> of <paramref name="target"/>'s part on its canvas (-1 or a null target:
	/// the outline goes); the last outlined stroke's goes first.
	/// </summary>
	public void Highlight( PicassoPaintTarget target, int index )
	{
		var key = "";
		var strokes = target is null || target.Whole || index < 0 ? null : StrokesOf( target, -1 );
		var shape = strokes is null ? null : ShapeOf( target );
		if ( shape is not null && shape.Ready && index < strokes.Count ) key = PicassoItemCanvases.KeyOf( shape, target.Part, strokes );
		if ( key == _highlightKey && (key == "" || _highlightId == index + 1) ) return;

		var canvases = Weapons.Canvases;
		if ( _highlightKey != "" )
		{
			var old = canvases.Find( _highlightKey );
			if ( old is not null ) old.Raster.SetHighlight( 0, 0, 0, -1, -1 );
			canvases.Release( old );
		}
		_highlightKey = key;
		_highlightId = key == "" ? 0 : index + 1;
		if ( key == "" ) return;
		var canvas = canvases.Find( key );
		if ( canvas is not null )
		{
			var at = PicassoPaintStrokeEdit.Bounds( strokes[index], canvas.Raster.Size );
			if ( at is not null ) canvas.Raster.SetHighlight( index + 1, at[0], at[1], at[2], at[3] );
		}
		canvases.Release( canvas );
	}

	// ---- Where an item's paint is kept

	/// <summary>The strokes on <paramref name="target"/>'s part as kept now (in weapon skin <paramref name="skin"/>, -1 the one in use); empty for none.</summary>
	public List<PicassoItemPaintStroke> StrokesOf( PicassoPaintTarget target, int skin )
	{
		var look = LookOf( target, skin );
		var part = look is null ? null : look.Find( target.Part );
		return part is null ? new List<PicassoItemPaintStroke>() : new List<PicassoItemPaintStroke>( part.Strokes );
	}

	/// <summary>Whether <paramref name="target"/> (a whole item, or a part) has strokes.</summary>
	public bool HasPaint( PicassoPaintTarget target )
	{
		var look = LookOf( target, -1 );
		if ( look is null ) return false;
		if ( target.Whole ) return look.HasPaint;
		var part = look.Find( target.Part );
		return part is not null && part.HasStrokes;
	}

	// The paint kept for target's item (a copy to edit): the weapon's skin (skin, -1 the one in use), the cosmetic's own
	PicassoItemLook LookOf( PicassoPaintTarget target, int skin )
	{
		if ( target is null ) return null;
		if ( target.Kind == PicassoPaintTarget.Weapon )
		{
			var weapons = Weapons;
			var index = skin >= 0 ? skin : weapons.ActiveSkin( target.Item );
			return index < 0 ? new PicassoItemLook() : weapons.SkinLook( target.Item, index );
		}
		var cosmetic = CosmeticOf( target );
		return cosmetic is null ? null : _code.Read( cosmetic.PaintCode ?? "" );
	}

	PicassoCosmetic CosmeticOf( PicassoPaintTarget target )
	{
		var dresser = Dresser;
		if ( dresser is null || target.Kind != PicassoPaintTarget.Cosmetic ) return null;
		var worn = dresser.Cosmetics.Worn;
		if ( target.Index < 0 || target.Index >= worn.Count || (worn[target.Index].Item ?? "") != target.Item ) return null;
		return worn[target.Index];
	}

	// Keeps strokes on part of target's item: in the weapon's skin (skin; -1: the one in use, made when there is none),
	// or on the cosmetic; false when it can't (the item's gone, or its paint would be over the cap)
	bool Store( PicassoPaintTarget target, string part, List<PicassoItemPaintStroke> strokes, int skin )
	{
		if ( target.Kind == PicassoPaintTarget.Weapon )
		{
			var weapons = Weapons;
			var key = target.Item;
			var index = skin >= 0 && skin < weapons.SkinCount( key ) ? skin : weapons.ActiveSkin( key );
			if ( index < 0 )
			{
				if ( strokes.Count == 0 ) return true;
				index = weapons.CreateSkin( key, PaintedSkin );
				if ( index < 0 )
				{
					Refused = "This weapon has as many skins as it can hold: delete one to paint it";
					return false;
				}
				weapons.UseSkin( key, index );
			}
			var look = weapons.SkinLook( key, index );
			Put( look, part, strokes );
			if ( look.PaintLength() > PicassoItemLook.MostPaint )
			{
				Refused = "This skin holds no more paint: undo or clear a part first";
				return false;
			}
			weapons.SetSkinLook( key, index, look );
			return true;
		}

		var cosmetic = CosmeticOf( target );
		if ( cosmetic is null ) return false;
		var own = _code.Read( cosmetic.PaintCode ?? "" );
		Put( own, part, strokes );
		var code = _code.Write( own );
		if ( code.Length > PicassoCosmetic.MostPaint )
		{
			Refused = "This cosmetic holds no more paint: undo or clear a part first";
			return false;
		}
		return Dresser.SetPaint( target.Index, code );
	}

	static void Put( PicassoItemLook look, string part, List<PicassoItemPaintStroke> strokes )
	{
		var paint = strokes.Count > 0 ? look.Part( part ) : look.Find( part );
		if ( paint is null ) return;
		paint.Strokes = new List<PicassoItemPaintStroke>( strokes );
		look.Tidy();
	}
}
