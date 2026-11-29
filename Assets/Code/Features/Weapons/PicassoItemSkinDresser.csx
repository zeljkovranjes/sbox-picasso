/// <summary>
/// Dresses one rendered item (a weapon's world or view model, a cosmetic, anyone's) in a skin's look, and takes it off
/// again. Call <see cref="Show"/> every frame with the renderer and the look; it does work only when the renderer, its
/// model or body groups, the skin's code or the finishes change, so an unchanged frame costs a few comparisons and
/// allocates nothing.
/// - A rigid item (a model without bones, or one its owner marks <see cref="Rigid"/>: the weapons' world models, pinned
///   cosmetics) whose skin has a finish, pattern or motion, or any part painted, is drawn as its parts
///   (<see cref="PicassoItemShape"/>): a child object holding a <c>ModelRenderer</c> per part, each in its own paint
///   (a tint, or a shared <see cref="PicassoItemSurface"/> material), while the item's own renderer only casts the
///   shadow. Until the parts are worked out it shows the whole item's paint.
/// - An animated item painted part by part (a first-person view model, clothing): bone-merged copies of it, one per
///   paint, each showing only its meshes (several meshes), or rigid pieces riding its weapon bone's object (one mesh);
///   both are children of the item, so they take its transform (a view model's depth squash too) and render pass.
/// - Anything else takes the whole item's paint: <c>Tint</c> for a colour, <c>MaterialOverride</c> for a finish,
///   pattern or motion.
/// A part whose paint says <c>Hidden</c> isn't drawn in the per-part modes (its renderer or piece is off, its meshes in no
/// copy); the whole-item modes ignore it.
/// Animated surfaces are reported seen each frame (with the camera's distance) so <see cref="PicassoItemSurfaces.Tick"/>
/// moves them. The skin's brush strokes show over all of it (<see cref="PicassoItemPaintOverlay"/>). Taking the look off
/// puts back the renderer's tint, material override and shadow mode as they were.
/// </summary>
public sealed class PicassoItemSkinDresser
{
	const string HolderName = "Picasso skin";
	const string GhostName = "Picasso skin outline";
	// About 2 px at 1080p (HighlightOutline's Width is ~15 px per unit there)
	const float OutlineWidth = 0.14f;
	// A lit translucent material (a hair cap's) made fully clear: the outline's copy draws nothing itself
	const string ClearSource = "models/citizen_clothes/hair/hair_longbob/textures/hair_longbob_cap.vmat";
	// Within this many inches an item counts as seen whichever way the camera looks; further, only in front of it
	const float NearAlways = 120f;
	const float InFront = 0.35f;

	PicassoItemShapes _shapes;
	PicassoItemFinishCatalog _finishes;
	PicassoItemPatterns _patterns;
	PicassoItemSurfaces _surfaces;
	PicassoItemPaintOverlay _paint;
	PicassoItemCode _code = new PicassoItemCode();

	SkinnedModelRenderer _renderer;
	string _modelShown = "";
	string _sourceShown;
	int _finishesShown = -1;
	int _patternsShown = -1;
	ulong _groupsShown;
	bool _partsShown;
	PicassoItemShape _shape;

	// An animated item painted part by part: its meshes, and a bone-merged copy of it per paint showing only its meshes
	PicassoItemMeshParts _meshParts;
	GameObject _copyHolder;
	List<SkinnedModelRenderer> _copies = new List<SkinnedModelRenderer>();
	List<ulong> _copyMasks = new List<ulong>();
	List<string> _groupKeys = new List<string>();

	// An animated one-piece item painted part by part: its pieces named after the world model's parts, each a rigid
	// renderer riding the weapon bone
	PicassoItemMappedShape _mapped;
	GameObject _pieceHolder;
	List<ModelRenderer> _pieces = new List<ModelRenderer>();
	bool _piecesShown;
	int _pieceLosses;
	const int MaxPieceLosses = 3;

	// What the renderer had before this dresser touched it
	bool _touched;
	Color _ownTint;
	Material _ownOverride;
	ModelRenderer.ShadowRenderType _ownRenderType;

	GameObject _holder;
	List<ModelRenderer> _parts = new List<ModelRenderer>();
	// The surface each part (or the whole item, last) uses now; null where it is only tinted
	List<PicassoItemSurface> _used = new List<PicassoItemSurface>();
	PicassoItemPaint _merged = new PicassoItemPaint();

	GameObject _ghost;
	int _outlined = -1;
	Material _invisible;

	public PicassoItemSkinDresser( PicassoItemShapes shapes, PicassoItemFinishCatalog finishes, PicassoItemPatterns patterns, PicassoItemSurfaces surfaces, PicassoItemCanvases canvases )
	{
		_shapes = shapes;
		_finishes = finishes;
		_patterns = patterns;
		_surfaces = surfaces;
		_paint = new PicassoItemPaintOverlay( shapes, canvases );
	}

	/// <summary>Whether it dresses one of your own items: a part you are painting shows the paint as it goes on.</summary>
	public bool Mine
	{
		get => _paint.Mine;
		set => _paint.Mine = value;
	}

	/// <summary>The brush strokes shown on the item (for checks).</summary>
	public PicassoItemPaintOverlay Paint => _paint;

	/// <summary>The renderer dressed now, or null.</summary>
	public SkinnedModelRenderer Renderer => _renderer is not null && _renderer.IsValid() ? _renderer : null;

	/// <summary>The dressed item's parts (asked for as soon as an item is shown, worked out over a few frames), or null.</summary>
	public PicassoItemShape Shape => _shape;

	/// <summary>
	/// Whether the item is drawn rigid in its model's own pose though it has bones (a pinned cosmetic: no bone merge, no
	/// animation); the caller knows. Boneless models (the weapons' world models) are rigid anyway.
	/// </summary>
	public bool Rigid { get; set; }

	/// <summary>
	/// The shape of the boneless model of the same item (a weapon's world model, for its first-person model): an
	/// animated one-piece model takes its part names (<see cref="PicassoItemMappedShape"/>). Null: none.
	/// </summary>
	public PicassoItemShape MatchShape { get; set; }

	/// <summary>Whether its parts can be painted one by one (see the class notes).</summary>
	public bool Parted
	{
		get
		{
			var renderer = Renderer;
			if ( renderer is null || renderer.Model is null ) return false;
			return renderer.Model.BoneCount == 0 || Rigid;
		}
	}

	/// <summary>
	/// Shows <paramref name="look"/> (null: nothing) on <paramref name="renderer"/> (null: takes everything off), read from
	/// <paramref name="source"/>, the code it changes with; <paramref name="finishes"/> goes up when any finish is edited.
	/// </summary>
	public void Show( SkinnedModelRenderer renderer, PicassoItemLook look, string source, int finishes )
	{
		if ( renderer is null || !renderer.IsValid() || renderer.Model is null )
		{
			Clear();
			return;
		}

		var path = renderer.Model.ResourcePath ?? "";
		if ( _renderer is null || !_renderer.IsValid() || _renderer != renderer || path != _modelShown )
		{
			Clear();
			_renderer = renderer;
			_modelShown = path;
			_shape = Parted ? _shapes.Of( renderer.Model ) : null;
			_meshParts = !Parted && renderer.Model.BoneCount > 0 ? new PicassoItemMeshParts( renderer.Model ) : null;
		}
		// Shapes this item keeps stay in the shared cache while it shows (one copy for every player wearing the item)
		_shape?.MarkUsed();
		_mapped?.MarkUsed();

		var code = look is null ? "" : source ?? "";
		var wantsParts = look is not null && _shape is not null && !_shape.Failed && (look.Whole.NeedsMaterial || look.HasParts);
		var partsReady = wantsParts && _shape.Ready && _shape.Parts.Count > 0;
		var piecesReady = PiecesReady( renderer, look );
		if ( code != _sourceShown || finishes != _finishesShown || partsReady != _partsShown || piecesReady != _piecesShown
			|| renderer.BodyGroups != _groupsShown || _patterns.Version != _patternsShown )
		{
			_sourceShown = code;
			_finishesShown = finishes;
			_patternsShown = _patterns.Version;
			_groupsShown = renderer.BodyGroups;
			Apply( look, partsReady, piecesReady );
		}
		Keep();
		_paint.Show( renderer, renderer.Model, look, code, Rigid, MatchShape );
	}

	// Whether an animated one-piece item's pieces are worked out for a look painted part by part (asking starts them)
	bool PiecesReady( SkinnedModelRenderer renderer, PicassoItemLook look )
	{
		var match = MatchShape;
		if ( look is null || !look.HasParts || _meshParts is null || _meshParts.Usable || match is null || match.Failed ) return false;
		if ( _mapped is not null && _mapped.World.Path != match.Path ) _mapped = null;
		if ( _mapped is null ) _mapped = _shapes.MappedOf( renderer.Model, match );
		// The pieces ride the weapon bone's own object, so they move (and squash, in first person) with it as made
		return _pieceLosses < MaxPieceLosses && _mapped is not null && _mapped.Ready && _mapped.Parts.Count > 0 && renderer.GetBoneObject( _mapped.Pivot ).IsValid();
	}

	/// <summary>Takes the look off the renderer dressed now (if it is still there) and forgets it.</summary>
	public void Clear()
	{
		_paint.Clear();
		Outline( -1 );
		RemoveParts();
		RemoveCopies();
		RemovePieces();
		ReleaseAll();
		Restore();
		_renderer = null;
		_modelShown = "";
		_sourceShown = null;
		_shape = null;
		_meshParts = null;
		_mapped = null;
		_pieceLosses = 0;
	}

	/// <summary>Outlines part <paramref name="index"/> of the item (-1: none): what the mouse is over, or the picked part.</summary>
	public void Outline( int index )
	{
		var renderer = Renderer;
		var part = renderer is null || _shape is null || !_shape.Ready || index < 0 || index >= _shape.Parts.Count ? null : _shape.Parts[index];
		var target = part is null || part.Model is null ? -1 : index;
		if ( target == _outlined && (target < 0 || (_ghost is not null && _ghost.IsValid())) ) return;

		if ( _ghost is not null && _ghost.IsValid() ) _ghost.Destroy();
		_ghost = null;
		_outlined = target;
		if ( target < 0 ) return;

		_ghost = new GameObject( renderer.GameObject, true, GhostName );
		_ghost.NetworkMode = NetworkMode.Never;
		_ghost.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var ghost = _ghost.Components.Create<ModelRenderer>();
		ghost.Model = part.Model;
		ghost.MaterialOverride = Invisible();
		ghost.RenderType = ModelRenderer.ShadowRenderType.Off;
		var outline = _ghost.Components.Create<HighlightOutline>();
		outline.Color = new Color( 1f, 1f, 1f );
		outline.Width = OutlineWidth;
	}

	// ---- Applying

	void Apply( PicassoItemLook look, bool parts, bool pieces )
	{
		var renderer = _renderer;
		if ( look is null || (look.Whole.IsEmpty && !look.HasParts) )
		{
			RemoveParts();
			RemoveCopies();
			RemovePieces();
			ReleaseAll();
			Restore();
			return;
		}

		Touch();
		if ( parts )
		{
			RemoveCopies();
			RemovePieces();
			ShowParts( look );
			return;
		}

		RemoveParts();
		if ( look.HasParts && _meshParts is not null && _meshParts.Usable )
		{
			RemovePieces();
			ShowMeshParts( look );
			return;
		}

		RemoveCopies();
		if ( pieces )
		{
			ShowPieces( look );
			return;
		}

		RemovePieces();
		var whole = look.Whole;
		Use( 1 );
		if ( whole.NeedsMaterial )
		{
			_merged.Merge( null, whole );
			renderer.MaterialOverride = Surface( 0, "whole", OnlyMaterial( renderer.Model ), 0.5 );
			renderer.Tint = Color.White;
		}
		else
		{
			Swap( 0, null );
			renderer.MaterialOverride = _ownOverride;
			renderer.Tint = whole.Colour != "" ? ColourOf( whole.Colour ) : _ownTint;
		}
	}

	// An animated item part by part: the meshes whose paint is the same share a bone-merged copy of the model that shows
	// only them (its body groups masked to theirs), in that paint; the item itself draws nothing (a clear material) but
	// keeps animating, so the copies follow every bone as made
	void ShowMeshParts( PicassoItemLook look )
	{
		var renderer = _renderer;
		var parts = _meshParts;
		_groupKeys.Clear();
		var partGroup = new List<int>();
		for ( int i = 0; i < parts.Names.Count; i++ )
		{
			// A hidden part is in no copy: the item itself draws nothing, so its meshes don't show
			var own = look.FindLike( parts.Names[i] );
			if ( own is not null && own.Hidden )
			{
				partGroup.Add( -1 );
				continue;
			}
			_merged.Merge( own, look.Whole );
			var key = _merged.Key();
			var group = _groupKeys.IndexOf( key );
			if ( group < 0 )
			{
				group = _groupKeys.Count;
				_groupKeys.Add( key );
			}
			partGroup.Add( group );
		}

		MakeCopies( _groupKeys.Count );
		Use( _groupKeys.Count );
		for ( int g = 0; g < _groupKeys.Count; g++ )
		{
			ulong mask = 0;
			var first = -1;
			var members = 0;
			for ( int i = 0; i < parts.Names.Count; i++ )
			{
				if ( partGroup[i] != g ) continue;
				mask |= parts.Masks[i];
				if ( first < 0 ) first = i;
				members++;
			}
			_copyMasks[g] = mask;

			var copy = _copies[g];
			_merged.Merge( look.FindLike( parts.Names[first] ), look.Whole );
			if ( _merged.NeedsMaterial )
			{
				var original = members == 1 ? parts.Materials[first] : null;
				copy.MaterialOverride = Surface( g, "mesh " + parts.Names[first], original, (first + 0.5) / parts.Names.Count );
				copy.Tint = Color.White;
			}
			else
			{
				Swap( g, null );
				copy.MaterialOverride = null;
				copy.Tint = _merged.Colour != "" ? ColourOf( _merged.Colour ) : _ownTint;
			}
			copy.BodyGroups = renderer.BodyGroups & mask;
		}

		renderer.MaterialOverride = Invisible();
		renderer.Tint = _ownTint;
	}

	// count bone-merged copies of the item under one local child object (inheriting the item's transform, the view
	// model's first-person depth squash included), drawn the way the item is (a first-person model's overlay pass
	// included). Each copy is made disabled and enabled once set up, so its scene object starts with every setting.
	void MakeCopies( int count )
	{
		var renderer = _renderer;
		if ( _copyHolder is null || !_copyHolder.IsValid() )
		{
			_copyHolder = new GameObject( renderer.GameObject, true, HolderName );
			_copyHolder.NetworkMode = NetworkMode.Never;
			_copyHolder.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			CopyTags( renderer.GameObject, _copyHolder );
			_copies.Clear();
			_copyMasks.Clear();
		}

		while ( _copies.Count > count )
		{
			var last = _copies.Count - 1;
			if ( _copies[last] is not null && _copies[last].IsValid() ) _copies[last].Destroy();
			_copies.RemoveAt( last );
			_copyMasks.RemoveAt( last );
		}
		while ( _copies.Count < count )
		{
			// Listed at once, so a failure below can't make a new copy every frame
			var copy = _copyHolder.Components.Create<SkinnedModelRenderer>( false );
			_copies.Add( copy );
			// A typed zero: Breen won't turn an int literal into List<ulong>.Add's ulong (it threw, leaving the lists
			// out of step and the view model half dressed)
			ulong none = 0;
			_copyMasks.Add( none );
			copy.Model = renderer.Model;
			copy.UseAnimGraph = false;
			copy.RenderType = _ownRenderType;
			copy.RenderOptions.Game = renderer.RenderOptions.Game;
			copy.RenderOptions.Overlay = renderer.RenderOptions.Overlay;
			copy.RenderOptions.Bloom = renderer.RenderOptions.Bloom;
			copy.RenderOptions.AfterUI = renderer.RenderOptions.AfterUI;
			copy.BoneMergeTarget = renderer;
			copy.Enabled = true;
		}
	}

	void RemoveCopies()
	{
		if ( _copyHolder is not null && _copyHolder.IsValid() ) _copyHolder.Destroy();
		_copyHolder = null;
		_copies.Clear();
		_copyMasks.Clear();
	}

	// An animated one-piece item part by part: a rigid renderer per piece (named after the world model's parts) under a
	// child of the weapon bone's object, placed once at the bone's bind pose inverted (the pieces are modelled in the
	// model's bind pose), so they follow the bone, and the view model's first-person squash, with no work a frame; the
	// item itself draws nothing but keeps animating
	void ShowPieces( PicassoItemLook look )
	{
		var renderer = _renderer;
		var parts = _mapped.Parts;
		if ( _pieceHolder is null || !_pieceHolder.IsValid() )
		{
			var bind = _mapped.PivotBind;
			var unturn = bind.Rotation.Inverse;
			_pieceHolder = new GameObject( renderer.GetBoneObject( _mapped.Pivot ), true, HolderName );
			_pieceHolder.NetworkMode = NetworkMode.Never;
			_pieceHolder.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_pieceHolder.LocalRotation = unturn;
			_pieceHolder.LocalPosition = -(unturn * bind.Position);
			CopyTags( renderer.GameObject, _pieceHolder );
			_pieces.Clear();
			foreach ( var part in parts )
			{
				ModelRenderer drawn = null;
				if ( part.Model is not null )
				{
					drawn = _pieceHolder.Components.Create<ModelRenderer>( false );
					drawn.Model = part.Model;
					drawn.RenderType = _ownRenderType;
					drawn.RenderOptions.Game = renderer.RenderOptions.Game;
					drawn.RenderOptions.Overlay = renderer.RenderOptions.Overlay;
					drawn.RenderOptions.Bloom = renderer.RenderOptions.Bloom;
					drawn.RenderOptions.AfterUI = renderer.RenderOptions.AfterUI;
					drawn.Enabled = true;
				}
				_pieces.Add( drawn );
			}
		}

		Use( _pieces.Count );
		for ( int i = 0; i < _pieces.Count; i++ )
		{
			var drawn = _pieces[i];
			if ( drawn is null || !drawn.IsValid() ) continue;
			var part = parts[i];
			var own = look.Find( part.Name );
			var hidden = own is not null && own.Hidden;
			if ( drawn.Enabled == hidden ) drawn.Enabled = !hidden;
			if ( hidden )
			{
				Swap( i, null );
				continue;
			}
			_merged.Merge( own, look.Whole );
			if ( _merged.NeedsMaterial )
			{
				drawn.MaterialOverride = Surface( i, "piece " + part.Name, part.Material, (i + 0.5) / _pieces.Count );
				drawn.Tint = Color.White;
			}
			else
			{
				Swap( i, null );
				drawn.MaterialOverride = null;
				drawn.Tint = _merged.Colour != "" ? ColourOf( _merged.Colour ) : _ownTint;
			}
		}
		renderer.MaterialOverride = Invisible();
		renderer.Tint = _ownTint;
		_piecesShown = true;
	}

	void RemovePieces()
	{
		if ( _pieceHolder is not null && _pieceHolder.IsValid() ) _pieceHolder.Destroy();
		_pieceHolder = null;
		_pieces.Clear();
		_piecesShown = false;
	}

	// A first-person model is drawn by the view-model camera through its tags ("viewmodel", "firstperson"): what is
	// drawn in its place takes the same ones
	static void CopyTags( GameObject from, GameObject to )
	{
		if ( from.Tags.Has( "viewmodel" ) ) to.Tags.Add( "viewmodel" );
		if ( from.Tags.Has( "firstperson" ) ) to.Tags.Add( "firstperson" );
	}

	void ShowParts( PicassoItemLook look )
	{
		var renderer = _renderer;
		if ( _holder is null || !_holder.IsValid() ) MakeParts();

		renderer.RenderType = ModelRenderer.ShadowRenderType.ShadowsOnly;
		renderer.MaterialOverride = _ownOverride;
		renderer.Tint = _ownTint;

		var groups = renderer.BodyGroups;
		var bounds = renderer.Model.Bounds;
		var span = bounds.Maxs.x - bounds.Mins.x;
		Use( _parts.Count );
		for ( int i = 0; i < _parts.Count; i++ )
		{
			var drawn = _parts[i];
			if ( drawn is null || !drawn.IsValid() ) continue;
			var part = _shape.Parts[i];
			var own = look.Find( part.Name );
			var hidden = own is not null && own.Hidden;
			drawn.Enabled = part.ShowsWith( groups ) && !hidden;
			if ( hidden )
			{
				Swap( i, null );
				continue;
			}

			_merged.Merge( own, look.Whole );
			if ( _merged.NeedsMaterial )
			{
				// The part's place along the item (back to front) is its band in a motion
				var along = span > 0f ? ((part.Min.x + part.Max.x) * 0.5f - bounds.Mins.x) / span : 0.5f;
				drawn.MaterialOverride = Surface( i, "part" + i, part.Material, along );
				drawn.Tint = Color.White;
			}
			else
			{
				Swap( i, null );
				drawn.MaterialOverride = null;
				drawn.Tint = _merged.Colour != "" ? ColourOf( _merged.Colour ) : Color.White;
			}
		}
		_partsShown = true;
	}

	// The shared surface for _merged on slot (a part, or the whole item) of this model: made and shown by the first item
	// that needs it, reused by every other one
	Material Surface( int slot, string place, Material original, double along )
	{
		var finish = _finishes.Find( _merged.Finish );
		var key = _modelShown + "#" + place + "#" + _merged.Key() + "#" + (finish is null ? "" : finish.Key()) + (_patterns.Ready( _merged.Pattern ) ? "" : "#plain");
		var current = _used[slot];
		if ( current is not null && current.Key == key ) return current.Made;

		var made = _surfaces.Has( key );
		var surface = _surfaces.Acquire( key );
		if ( !made || surface.Made is null ) surface.Show( _merged, _finishes, _patterns, _surfaces.Animator, original, along );
		_surfaces.Track( surface );
		Swap( slot, surface );
		return surface.Made;
	}

	// Puts surface (already acquired) in slot, giving back the one there
	void Swap( int slot, PicassoItemSurface surface )
	{
		var old = _used[slot];
		if ( old is not null ) _surfaces.Release( old );
		_used[slot] = surface;
	}

	// Makes room for count slots, giving back the surfaces past them
	void Use( int count )
	{
		for ( int i = _used.Count - 1; i >= count; i-- )
		{
			_surfaces.Release( _used[i] );
			_used.RemoveAt( i );
		}
		while ( _used.Count < count ) _used.Add( null );
	}

	void ReleaseAll() => Use( 0 );

	// A child object with a renderer per part, local only, drawn where the item is
	void MakeParts()
	{
		_holder = new GameObject( _renderer.GameObject, true, HolderName );
		_holder.NetworkMode = NetworkMode.Never;
		_holder.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_parts.Clear();
		foreach ( var part in _shape.Parts )
		{
			ModelRenderer drawn = null;
			if ( part.Model is not null )
			{
				drawn = _holder.Components.Create<ModelRenderer>();
				drawn.Model = part.Model;
				// The item's own renderer still casts the shadow
				drawn.RenderType = ModelRenderer.ShadowRenderType.Off;
			}
			_parts.Add( drawn );
		}
	}

	void RemoveParts()
	{
		if ( _holder is not null && _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_parts.Clear();
		_partsShown = false;
		if ( _touched && _renderer is not null && _renderer.IsValid() ) _renderer.RenderType = _ownRenderType;
	}

	// Every frame: the parts show while the item does, the item stays a shadow under them, and moving surfaces in view
	// are reported seen
	void Keep()
	{
		var renderer = _renderer;
		if ( _holder is not null && _holder.IsValid() )
		{
			var shown = renderer.Enabled;
			if ( _holder.Enabled != shown ) _holder.Enabled = shown;
			if ( renderer.RenderType != ModelRenderer.ShadowRenderType.ShadowsOnly ) renderer.RenderType = ModelRenderer.ShadowRenderType.ShadowsOnly;
		}

		if ( _copyHolder is not null && _copyHolder.IsValid() )
		{
			var shown = renderer.Enabled;
			if ( _copyHolder.Enabled != shown ) _copyHolder.Enabled = shown;
			if ( renderer.MaterialOverride != _invisible ) renderer.MaterialOverride = Invisible();
			// The game switches body groups (a full or empty magazine): each copy shows its own meshes of what is shown now
			var groups = renderer.BodyGroups;
			for ( int i = 0; i < _copies.Count; i++ )
			{
				var copy = _copies[i];
				var wanted = groups & _copyMasks[i];
				if ( copy is not null && copy.IsValid() && copy.BodyGroups != wanted ) copy.BodyGroups = wanted;
			}
		}

		if ( _piecesShown )
		{
			// The bone objects are made again when the model's bones are: show the pieces again on the new ones, a few
			// times at most (then the whole look), so a renderer remaking its bones every frame can't make objects every frame
			if ( _pieceHolder is null || !_pieceHolder.IsValid() )
			{
				_pieceHolder = null;
				_pieces.Clear();
				_piecesShown = false;
				_pieceLosses++;
				_sourceShown = null;
				return;
			}
			var shown = renderer.Enabled;
			if ( _pieceHolder.Enabled != shown ) _pieceHolder.Enabled = shown;
			if ( renderer.MaterialOverride != _invisible ) renderer.MaterialOverride = Invisible();
		}

		if ( _used.Count == 0 || !renderer.Enabled ) return;
		var camera = renderer.Scene.Camera;
		if ( camera is null ) return;
		var toItem = renderer.WorldPosition - camera.WorldPosition;
		var distance = toItem.Length;
		if ( distance > NearAlways && Vector3.Dot( toItem / distance, camera.WorldRotation.Forward ) < InFront ) return;
		for ( int i = 0; i < _used.Count; i++ )
		{
			var surface = _used[i];
			if ( surface is not null && surface.Animated ) _surfaces.Seen( surface, distance );
		}
	}

	// Remembers what the renderer had, the first time this dresser changes it
	void Touch()
	{
		if ( _touched ) return;
		_touched = true;
		_ownTint = _renderer.Tint;
		_ownOverride = _renderer.MaterialOverride;
		_ownRenderType = _renderer.RenderType;
	}

	void Restore()
	{
		if ( !_touched ) return;
		_touched = false;
		if ( _renderer is null || !_renderer.IsValid() ) return;
		_renderer.Tint = _ownTint;
		_renderer.MaterialOverride = _ownOverride;
		_renderer.RenderType = _ownRenderType;
	}

	Color ColourOf( string hex ) => new Color( _code.Channel( hex, 0 ), _code.Channel( hex, 1 ), _code.Channel( hex, 2 ) );

	Material Invisible()
	{
		if ( _invisible is not null ) return _invisible;
		_invisible = Material.Load( ClearSource )?.CreateCopy();
		_invisible?.Set( "g_tColor", Texture.Transparent );
		return _invisible;
	}

	// The model's material when it has only one (its textures fit every triangle); null for several, whose textures
	// each fit only their own triangles, so a whole-item override can't borrow one
	static Material OnlyMaterial( Model model )
	{
		if ( model is null ) return null;
		Material found = null;
		foreach ( var material in model.Materials )
		{
			if ( material is null ) continue;
			if ( found is not null && (found.ResourcePath ?? found.Name) != (material.ResourcePath ?? material.Name) ) return null;
			found = material;
		}
		return found;
	}
}
