/// <summary>
/// Shows an item's brush strokes (the painted parts of a <see cref="PicassoItemLook"/>) on one rendered item, over
/// whatever its skin or own colours show: each painted part's canvas (<see cref="PicassoItemCanvas"/>, shared by
/// content) on a copy of just that part, drawn in a lit translucent material.
/// - Rigid items (boneless world models, pinned cosmetics, anything drawn by a plain <c>ModelRenderer</c> such as the
///   toolgun's world model): a <c>ModelRenderer</c> per painted part, the part's own model
///   (<see cref="PicassoItemShape"/>), under the item.
/// - Animated items with several meshes (a first-person M4, clothing): a bone-merged copy of the model per painted
///   part, showing only that part's meshes (body groups), so it bends with every bone.
/// - Animated one-piece first-person models: the pieces named after the world model's parts
///   (<see cref="PicassoItemMappedShape"/>), riding the weapon bone.
/// - Any other animated item: one bone-merged copy of the whole model wearing one canvas holding every painted part
///   (each kept to its part's texels).
/// Strokes are named after the parts of <c>paintShape</c> (a weapon's world model, for its first-person model too), so
/// both models of a weapon share the canvases. Call <see cref="Show"/> every frame; it does work only when the paint,
/// the item or what is ready changes.
/// </summary>
public sealed class PicassoItemPaintOverlay
{
	const string HolderName = "Picasso item paint";

	PicassoItemShapes _shapes;
	PicassoItemCanvases _canvases;

	ModelRenderer _renderer;
	string _modelShown = "";
	string _codeShown;
	string _stateShown = "";
	GameObject _holder;
	List<ModelRenderer> _rigid = new List<ModelRenderer>();
	List<PicassoItemShapePart> _rigidParts = new List<PicassoItemShapePart>();
	List<SkinnedModelRenderer> _copies = new List<SkinnedModelRenderer>();
	List<ulong> _copyMasks = new List<ulong>();
	// The shaders' level of detail on each rigid part and copy (-1 not set yet), written only when it changes
	List<int> _rigidLevels = new List<int>();
	List<int> _copyLevels = new List<int>();
	List<PicassoItemCanvas> _used = new List<PicassoItemCanvas>();
	PicassoItemMeshParts _meshParts;
	string _meshPartsFor = "";

	public PicassoItemPaintOverlay( PicassoItemShapes shapes, PicassoItemCanvases canvases )
	{
		_shapes = shapes;
		_canvases = canvases;
	}

	/// <summary>Whether this is your own item: parts you are painting show the canvas being painted.</summary>
	public bool Mine { get; set; }

	/// <summary>How many painted parts it shows now (for checks).</summary>
	public int Shown => _rigid.Count + _copies.Count;

	/// <summary>
	/// Shows <paramref name="paint"/>'s strokes (null: none) on <paramref name="renderer"/> (null: takes them off).
	/// <paramref name="model"/> is the item's model as made (what the renderer draws, unless it draws a recoloured
	/// copy); <paramref name="code"/> is the text the paint was read from (it is shown again only when that changes);
	/// <paramref name="rigid"/> says the item is drawn in its model's own pose (a plain renderer always is);
	/// <paramref name="paintShape"/> is the shape the strokes' parts are named on (null: the model's own).
	/// </summary>
	public void Show( ModelRenderer renderer, Model model, PicassoItemLook paint, string code, bool rigid, PicassoItemShape paintShape )
	{
		if ( renderer is null || !renderer.IsValid() || model is null )
		{
			Clear();
			return;
		}
		if ( paint is null || !paint.HasPaint )
		{
			// Nothing kept yet, but your first stroke on it is being painted: shown live like any other
			var live = Mine && _canvases.Painting && (_canvases.HasLive( paintShape ) || _canvases.HasLive( _shapes.Of( model ) ));
			if ( !live )
			{
				Clear();
				return;
			}
			paint ??= new PicassoItemLook();
		}

		var path = model.ResourcePath ?? "";
		if ( _renderer is null || !_renderer.IsValid() || _renderer != renderer || path != _modelShown )
		{
			Clear();
			_renderer = renderer;
			_modelShown = path;
		}

		var skinned = renderer as SkinnedModelRenderer;
		rigid = rigid || model.BoneCount == 0 || skinned is null;
		var own = _shapes.Of( model );
		var named = rigid || paintShape is null ? own : paintShape;
		var state = State( skinned, model, rigid, own, named );
		if ( code != _codeShown || state != _stateShown || (_holder is not null && !_holder.IsValid()) )
		{
			_codeShown = code;
			_stateShown = state;
			Apply( renderer, skinned, model, paint, rigid, own, named );
		}
		Keep();
	}

	// What is ready to show, as text: a change shows the paint again
	string State( SkinnedModelRenderer renderer, Model model, bool rigid, PicassoItemShape own, PicassoItemShape named )
	{
		var state = (named is not null && named.Ready ? "n" : "-") + (rigid ? "r" : "s") + (Mine ? _canvases.LiveVersion : 0);
		if ( rigid ) return state + (own is not null && own.Ready ? "o" : "-");
		var meshes = MeshParts( model );
		if ( meshes.Usable || named is null || named.Path == own.Path ) return state + "m";
		var mapped = _shapes.MappedOf( model, named );
		var pieces = mapped is not null && mapped.Ready && mapped.Parts.Count > 0 && renderer.GetBoneObject( mapped.Pivot ).IsValid();
		return state + (pieces ? "p" : "w");
	}

	PicassoItemMeshParts MeshParts( Model model )
	{
		var path = model.ResourcePath ?? "";
		if ( _meshParts is null || _meshPartsFor != path )
		{
			_meshParts = new PicassoItemMeshParts( model );
			_meshPartsFor = path;
		}
		return _meshParts;
	}

	/// <summary>Takes the paint off and lets its canvases go.</summary>
	public void Clear()
	{
		RemoveHolder();
		ReleaseUsed( null );
		_renderer = null;
		_modelShown = "";
		_codeShown = null;
		_stateShown = "";
	}

	// ---- Showing

	void Apply( ModelRenderer renderer, SkinnedModelRenderer skinned, Model model, PicassoItemLook paint, bool rigid, PicassoItemShape own, PicassoItemShape named )
	{
		var was = new List<PicassoItemCanvas>( _used );
		_used.Clear();
		RemoveHolder();
		if ( named is null || !named.Ready )
		{
			ReleaseUsed( was );
			return;
		}

		if ( rigid ) ShowRigid( renderer, paint, named );
		else if ( MeshParts( model ).Usable ) ShowMeshes( skinned, model, paint, named );
		else if ( named.Path != own.Path && _stateShown.EndsWith( "p" ) ) ShowPieces( skinned, model, paint, named );
		else ShowWhole( skinned, model, paint, named );
		ReleaseUsed( was );
	}

	// A rigid item: a renderer per painted part, its own model, under the item
	void ShowRigid( ModelRenderer renderer, PicassoItemLook paint, PicassoItemShape shape )
	{
		for ( int i = 0; i < shape.Parts.Count; i++ )
		{
			var part = shape.Parts[i];
			var canvas = CanvasFor( shape, i, paint.Find( part.Name ) );
			if ( canvas is null || part.Model is null ) continue;
			var drawn = Holder( renderer.GameObject ).Components.Create<ModelRenderer>( false );
			drawn.Model = part.Model;
			drawn.MaterialOverride = canvas.Look;
			Dress( drawn, renderer );
			drawn.Enabled = true;
			_rigid.Add( drawn );
			_rigidParts.Add( part );
			_rigidLevels.Add( -1 );
		}
	}

	// An animated item with several meshes: a bone-merged copy per painted part, showing only its meshes
	void ShowMeshes( SkinnedModelRenderer renderer, Model model, PicassoItemLook paint, PicassoItemShape shape )
	{
		var meshes = MeshParts( model );
		for ( int i = 0; i < meshes.Names.Count; i++ )
		{
			var painted = paint.FindLike( meshes.Names[i] );
			var index = painted is null ? -1 : shape.IndexOf( painted.Name );
			var canvas = index < 0 ? null : CanvasFor( shape, index, painted );
			if ( canvas is null ) continue;
			Copy( renderer, model, canvas.Look, meshes.Masks[i] );
		}
	}

	// An animated one-piece first-person model: a rigid renderer per painted piece, under the weapon bone, placed at its
	// bind pose inverted (the pieces are modelled in bind pose), as the skin's pieces are
	void ShowPieces( SkinnedModelRenderer renderer, Model model, PicassoItemLook paint, PicassoItemShape shape )
	{
		var mapped = _shapes.MappedOf( model, shape );
		var bone = renderer.GetBoneObject( mapped.Pivot );
		if ( !bone.IsValid() ) return;
		var bind = mapped.PivotBind;
		var unturn = bind.Rotation.Inverse;
		var holder = Holder( bone );
		holder.LocalRotation = unturn;
		holder.LocalPosition = -(unturn * bind.Position);
		foreach ( var part in mapped.Parts )
		{
			var index = shape.IndexOf( part.Name );
			var canvas = index < 0 || part.Model is null ? null : CanvasFor( shape, index, paint.Find( part.Name ) );
			if ( canvas is null ) continue;
			var drawn = holder.Components.Create<ModelRenderer>( false );
			drawn.Model = part.Model;
			drawn.MaterialOverride = canvas.Look;
			Dress( drawn, renderer );
			drawn.Enabled = true;
			_rigid.Add( drawn );
			_rigidParts.Add( null );
			_rigidLevels.Add( -1 );
		}
	}

	// Any other animated item: one copy of the whole model, its canvas holding every painted part; a part painted live
	// now (your own items) shows its live canvas on a copy of its own instead, over the rest
	void ShowWhole( SkinnedModelRenderer renderer, Model model, PicassoItemLook paint, PicassoItemShape shape )
	{
		ulong every = ulong.MaxValue;
		var content = new System.Text.StringBuilder();
		for ( int i = 0; i < shape.Parts.Count; i++ )
		{
			var live = Mine ? _canvases.LiveOf( shape, shape.Parts[i].Name ) : null;
			if ( live is not null )
			{
				live.Users++;
				_used.Add( live );
				Copy( renderer, model, live.Look, every );
				continue;
			}
			var painted = paint.Find( shape.Parts[i].Name );
			if ( painted is null || !painted.HasStrokes ) continue;
			content.Append( i ).Append( ':' ).Append( PicassoItemCanvases.Content( painted.Strokes ) );
		}
		if ( content.Length == 0 ) return;

		var key = shape.Path + "#*#" + content.ToString().Md5();
		var canvas = _canvases.Acquire( key, shape );
		if ( !canvas.Laid )
		{
			for ( int i = 0; i < shape.Parts.Count; i++ )
			{
				if ( Mine && _canvases.LiveOf( shape, shape.Parts[i].Name ) is not null ) continue;
				var painted = paint.Find( shape.Parts[i].Name );
				if ( painted is not null && painted.HasStrokes ) canvas.Lay( i, painted.Strokes );
			}
			canvas.Laid = true;
		}
		_used.Add( canvas );
		Copy( renderer, model, canvas.Look, every );
	}

	// The canvas showing painted's strokes on part index of shape (the one being painted live, on your own items); null
	// when the part has none
	PicassoItemCanvas CanvasFor( PicassoItemShape shape, int index, PicassoItemPaint painted )
	{
		var name = shape.Parts[index].Name;
		var live = Mine ? _canvases.LiveOf( shape, name ) : null;
		if ( live is not null )
		{
			live.Users++;
			_used.Add( live );
			return live;
		}
		if ( painted is null || !painted.HasStrokes ) return null;

		var canvas = _canvases.Acquire( PicassoItemCanvases.KeyOf( shape, name, painted.Strokes ), shape );
		if ( !canvas.Laid )
		{
			canvas.Lay( index, painted.Strokes );
			canvas.Laid = true;
		}
		_used.Add( canvas );
		return canvas;
	}

	void Copy( SkinnedModelRenderer renderer, Model model, Material look, ulong mask )
	{
		var copy = Holder( renderer.GameObject ).Components.Create<SkinnedModelRenderer>( false );
		copy.Model = model;
		copy.UseAnimGraph = false;
		copy.MaterialOverride = look;
		Dress( copy, renderer );
		copy.BoneMergeTarget = renderer;
		copy.BodyGroups = renderer.BodyGroups & mask;
		// No group of its meshes showing: body groups 0 would draw every group's first choice, the whole model
		copy.Enabled = copy.BodyGroups != 0UL;
		_copies.Add( copy );
		_copyMasks.Add( mask );
		_copyLevels.Add( -1 );
	}

	// Drawn the way the item is (a first-person model's overlay pass), casting no shadow
	static void Dress( ModelRenderer drawn, ModelRenderer renderer )
	{
		drawn.RenderType = ModelRenderer.ShadowRenderType.Off;
		drawn.RenderOptions.Game = renderer.RenderOptions.Game;
		drawn.RenderOptions.Overlay = renderer.RenderOptions.Overlay;
		drawn.RenderOptions.Bloom = renderer.RenderOptions.Bloom;
		drawn.RenderOptions.AfterUI = renderer.RenderOptions.AfterUI;
	}

	GameObject Holder( GameObject parent )
	{
		if ( _holder is not null && _holder.IsValid() ) return _holder;
		_holder = new GameObject( parent, true, HolderName );
		_holder.NetworkMode = NetworkMode.Never;
		_holder.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		// A first-person model is drawn by the view-model camera through its tags
		if ( parent.Tags.Has( "viewmodel" ) || _renderer.GameObject.Tags.Has( "viewmodel" ) ) _holder.Tags.Add( "viewmodel" );
		if ( parent.Tags.Has( "firstperson" ) || _renderer.GameObject.Tags.Has( "firstperson" ) ) _holder.Tags.Add( "firstperson" );
		return _holder;
	}

	void RemoveHolder()
	{
		if ( _holder is not null && _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_rigid.Clear();
		_rigidParts.Clear();
		_copies.Clear();
		_copyMasks.Clear();
		_rigidLevels.Clear();
		_copyLevels.Clear();
	}

	// Gives back the canvases in was (null: every one in use)
	void ReleaseUsed( List<PicassoItemCanvas> was )
	{
		var list = was ?? _used;
		foreach ( var canvas in list ) _canvases.Release( canvas );
		if ( was is null ) _used.Clear();
	}

	// Every frame: shown while the item is, each rigid part while its body groups show it, copies in step with the
	// item's body groups
	void Keep()
	{
		if ( _holder is null || !_holder.IsValid() ) return;
		var renderer = _renderer;
		var shown = renderer.Enabled && renderer.GameObject.Active;
		if ( _holder.Enabled != shown ) _holder.Enabled = shown;
		if ( !shown ) return;

		var groups = renderer.BodyGroups;
		var lod = renderer.Scene.GetSystem<PicassoShaderLodSystem>();
		for ( int i = 0; i < _rigid.Count; i++ )
		{
			var part = _rigidParts[i];
			var drawn = _rigid[i];
			if ( part is null || drawn is null || !drawn.IsValid() ) continue;
			var wanted = part.ShowsWith( groups );
			if ( drawn.Enabled != wanted ) drawn.Enabled = wanted;
			if ( wanted && lod is not null ) _rigidLevels[i] = lod.Keep( drawn, _rigidLevels[i] );
		}
		for ( int i = 0; i < _copies.Count; i++ )
		{
			var copy = _copies[i];
			if ( copy is null || !copy.IsValid() ) continue;
			var wanted = groups & _copyMasks[i];
			if ( copy.BodyGroups != wanted ) copy.BodyGroups = wanted;
			var showing = wanted != 0UL;
			if ( copy.Enabled != showing ) copy.Enabled = showing;
			if ( showing && lod is not null ) _copyLevels[i] = lod.Keep( copy, _copyLevels[i] );
		}
	}
}
