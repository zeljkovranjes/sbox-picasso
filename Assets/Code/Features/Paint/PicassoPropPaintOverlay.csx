/// <summary>
/// Shows a prop's brush strokes (paint code, the same strokes items keep: <see cref="PicassoItemLook"/>) on its
/// <c>ModelRenderer</c>, on every machine: a renderer per painted part, the part's own model (<see cref="PicassoItemShape"/>)
/// in a lit translucent material holding the part's canvas, under the prop so it moves with it, casting no shadow.
/// Canvases come from the weapons' shared store (<see cref="PicassoItemCanvases"/>, shared by content and laid a share a
/// frame). While you paint the prop, a part being painted shows its live canvas. Call <see cref="Show"/> every frame or
/// when the code changes; it does work only when the code, what is ready or the live painting changes.
/// </summary>
public sealed class PicassoPropPaintOverlay
{
	const string HolderName = "Picasso prop paint";

	ModelRenderer _renderer;
	string _codeShown;
	string _stateShown = "";
	GameObject _holder;
	List<ModelRenderer> _drawn = new List<ModelRenderer>();
	List<int> _levels = new List<int>();
	List<PicassoItemCanvas> _used = new List<PicassoItemCanvas>();

	/// <summary>The renderer it shows paint on (null once cleared).</summary>
	public ModelRenderer Renderer => _renderer;

	/// <summary>
	/// Shows <paramref name="code"/>'s strokes on <paramref name="renderer"/> ("" shows none, unless <paramref name="mine"/>
	/// and a part of it is being painted live now).
	/// </summary>
	public void Show( ModelRenderer renderer, string code, bool mine, PicassoWeaponSystem weapons )
	{
		if ( renderer is null || !renderer.IsValid() || renderer.Model is null || weapons is null )
		{
			Clear( weapons );
			return;
		}
		code ??= "";
		var canvases = weapons.Canvases;
		var shape = weapons.Shapes.Of( renderer.Model );
		var live = mine && canvases.Painting && canvases.HasLive( shape );
		if ( code == "" && !live )
		{
			Clear( weapons );
			return;
		}
		if ( _renderer != renderer )
		{
			Clear( weapons );
			_renderer = renderer;
		}
		var state = (shape is not null && shape.Ready ? "r" : "-") + (mine ? canvases.LiveVersion : 0);
		if ( code != _codeShown || state != _stateShown || (_holder is not null && !_holder.IsValid()) )
		{
			_codeShown = code;
			_stateShown = state;
			Apply( renderer, code == "" ? new PicassoItemLook() : weapons.LookFor( code ), shape, mine, canvases );
		}
		Keep();
	}

	/// <summary>Takes the paint off and lets its canvases go.</summary>
	public void Clear( PicassoWeaponSystem weapons )
	{
		if ( _holder is not null && _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_drawn.Clear();
		_levels.Clear();
		if ( weapons is not null ) foreach ( var canvas in _used ) weapons.Canvases.Release( canvas );
		_used.Clear();
		_renderer = null;
		_codeShown = null;
		_stateShown = "";
	}

	void Apply( ModelRenderer renderer, PicassoItemLook paint, PicassoItemShape shape, bool mine, PicassoItemCanvases canvases )
	{
		var was = new List<PicassoItemCanvas>( _used );
		_used.Clear();
		if ( _holder is not null && _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_drawn.Clear();
		_levels.Clear();
		if ( shape is not null && shape.Ready )
		{
			for ( int i = 0; i < shape.Parts.Count; i++ )
			{
				var part = shape.Parts[i];
				if ( part.Model is null ) continue;
				var canvas = CanvasFor( shape, i, paint, mine, canvases );
				if ( canvas is null ) continue;
				var drawn = Holder( renderer.GameObject ).Components.Create<ModelRenderer>( false );
				drawn.Model = part.Model;
				drawn.MaterialOverride = canvas.Look;
				drawn.RenderType = ModelRenderer.ShadowRenderType.Off;
				drawn.Enabled = true;
				_drawn.Add( drawn );
				_levels.Add( -1 );
			}
		}
		foreach ( var canvas in was ) canvases.Release( canvas );
	}

	// The canvas showing part index's strokes (the one being painted live, while you paint it); null when it has none
	PicassoItemCanvas CanvasFor( PicassoItemShape shape, int index, PicassoItemLook paint, bool mine, PicassoItemCanvases canvases )
	{
		var name = shape.Parts[index].Name;
		var live = mine ? canvases.LiveOf( shape, name ) : null;
		if ( live is not null )
		{
			live.Users++;
			_used.Add( live );
			return live;
		}
		var painted = paint.Find( name );
		if ( painted is null || !painted.HasStrokes ) return null;
		var canvas = canvases.Acquire( PicassoItemCanvases.KeyOf( shape, name, painted.Strokes ), shape );
		if ( !canvas.Laid )
		{
			canvas.Lay( index, painted.Strokes );
			canvas.Laid = true;
		}
		_used.Add( canvas );
		return canvas;
	}

	GameObject Holder( GameObject parent )
	{
		if ( _holder is not null && _holder.IsValid() ) return _holder;
		_holder = new GameObject( parent, true, HolderName );
		_holder.NetworkMode = NetworkMode.Never;
		_holder.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		return _holder;
	}

	// Shown while the prop is, each part at the shaders' level of detail
	void Keep()
	{
		if ( _holder is null || !_holder.IsValid() ) return;
		var shown = _renderer.Enabled && _renderer.GameObject.Active;
		if ( _holder.Enabled != shown ) _holder.Enabled = shown;
		if ( !shown ) return;
		var lod = _renderer.Scene.GetSystem<PicassoShaderLodSystem>();
		if ( lod is null ) return;
		for ( int i = 0; i < _drawn.Count; i++ )
			if ( _drawn[i] is not null && _drawn[i].IsValid() ) _levels[i] = lod.Keep( _drawn[i], _levels[i] );
	}
}
