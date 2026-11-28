/// <summary>
/// Draws a sprite layer's swarm as small models (<c>layer.Model</c>): one child object with a <see cref="ModelRenderer"/>
/// per shown sprite from a pool made up to <see cref="PicassoFxCaps.ModelsPerLayer"/> (the engine batches renderers of
/// one model), placed, turned (a start turn from the sprite's seed, then <c>Tumble</c> degrees a second), sized so the
/// model's longest side is the sprite's size, and tinted with its colour and alpha. Only models from
/// <see cref="PicassoFxModels"/> are loaded. Shadowless. Held to the player's and the world's caps
/// (<see cref="PicassoFxWorldSystem.TakeModels"/>) and thinned by distance and frame time
/// (<see cref="PicassoShaderLodSystem"/>: half at level 1, a quarter at 2). Objects, not raw scene objects: a scene
/// object's size only comes with a whole Transform, which a script makes on the heap each time; an object takes its
/// place, turn and size apart. Nothing allocated per frame once the pool is made.
/// </summary>
public sealed class PicassoFxModelDrawer : Component
{
	const string ViewerTag = "viewer";

	List<ModelRenderer> _pool = new List<ModelRenderer>();
	int _modelId = -1;
	Model _model;
	float _unit = 1f;
	bool _hiddenFromViewer;
	int _shown;

	protected override void OnDisabled() => Hide();

	/// <summary>Draws <paramref name="layer"/>'s sprites as its model, the first <paramref name="most"/> at most, for <paramref name="owner"/>.</summary>
	public void Draw( PicassoFxLayer layer, Vector3 place, Rotation facing, int most, string owner, float time )
	{
		var e = layer.Extras;
		if ( e.ModelId != _modelId ) UseModel( e.ModelId );
		var s = layer.Swarm;
		var count = Math.Min( Math.Min( s.Count, most ), PicassoFxCaps.ModelsPerLayer );
		var lod = Scene.GetSystem<PicassoShaderLodSystem>();
		var step = 1;
		if ( lod is not null )
		{
			var level = lod.LevelFor( place );
			step = level >= 2 ? 4 : level == 1 ? 2 : 1;
		}
		var wanted = (count + step - 1) / step;
		var world = Scene.GetSystem<PicassoFxWorldSystem>();
		var allowed = world is null ? wanted : world.TakeModels( owner, wanted );
		if ( _model is null ) allowed = 0;
		while ( _pool.Count < allowed ) _pool.Add( Make() );

		var shown = 0;
		for ( int i = 0; i < count && shown < allowed; i += step )
		{
			var r = _pool[shown++];
			var go = r.GameObject;
			var at = s.Local ? place + facing * new Vector3( s.Pz[i], -s.Px[i], s.Py[i] ) : new Vector3( s.Px[i], s.Py[i], s.Pz[i] );
			at += facing * new Vector3( s.OutZ[i], -s.OutX[i], s.OutY[i] );
			var seed = s.Seed[i];
			var spin = s.Age[i] * e.Tumble;
			var size = Math.Clamp( s.OutSize[i], 0f, PicassoFxLayer.MaxSize ) * _unit;
			go.WorldPosition = at;
			go.WorldRotation = Rotation.From( seed * 360f + spin, seed * 7919f % 360f + spin * 0.6f, s.OutRoll[i] );
			go.WorldScale = new Vector3( size, size, size );
			r.Tint = new Color( s.OutR[i], s.OutG[i], s.OutB[i], s.OutAlpha[i] );
			if ( !go.Enabled ) go.Enabled = true;
		}
		for ( int i = shown; i < _shown && i < _pool.Count; i++ ) _pool[i].GameObject.Enabled = false;
		_shown = shown;
	}

	/// <summary>Hides every model (the layer is sprites again, hidden, or gone).</summary>
	public void Hide()
	{
		for ( int i = 0; i < _shown && i < _pool.Count; i++ ) _pool[i].GameObject.Enabled = false;
		_shown = 0;
	}

	/// <summary>Hides it from your own first-person camera.</summary>
	public void HideFromViewer( bool hide )
	{
		if ( hide == _hiddenFromViewer ) return;
		_hiddenFromViewer = hide;
		for ( int i = 0; i < _pool.Count; i++ )
		{
			var tags = _pool[i].GameObject.Tags;
			if ( hide ) tags.Add( ViewerTag );
			else tags.Remove( ViewerTag );
		}
	}

	// A listed model only; the pool's renderers take it
	void UseModel( int id )
	{
		_modelId = id;
		var path = PicassoFxModels.PathOf( id );
		_model = path == "" ? null : Model.Load( path );
		if ( _model is not null && _model.IsError ) _model = null;
		_unit = 1f;
		if ( _model is not null )
		{
			var size = _model.Bounds.Size;
			var longest = MathF.Max( size.x, MathF.Max( size.y, size.z ) );
			_unit = longest > 0.01f ? 1f / longest : 1f;
			for ( int i = 0; i < _pool.Count; i++ ) _pool[i].Model = _model;
		}
		Hide();
	}

	// A child object (local only, never saved) with a shadowless renderer of the model, off until shown
	ModelRenderer Make()
	{
		var go = new GameObject( GameObject, false, "Picasso effect model" );
		go.NetworkMode = NetworkMode.Never;
		go.Flags = go.Flags | GameObjectFlags.NotSaved;
		if ( _hiddenFromViewer ) go.Tags.Add( ViewerTag );
		var r = go.Components.Create<ModelRenderer>();
		r.Model = _model;
		r.RenderType = ModelRenderer.ShadowRenderType.Off;
		return r;
	}
}
