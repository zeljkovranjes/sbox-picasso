/// <summary>
/// Draws a skin's part props (<see cref="PicassoItemPaint.Prop"/>) on one dressed item, for
/// <see cref="PicassoItemSkinDresser"/>: each prop a <c>ModelRenderer</c> of a listed model (<see cref="PicassoItemProps"/>:
/// nothing else is ever loaded) in the part's place, fitted so its longest side is the part's, then moved, turned and
/// sized by the part's PropOffset, PropAngles and PropScale in the model's own axes. It wears the part's own paint (a
/// tint, or a shared <see cref="PicassoItemSurface"/> for a finish, pattern or motion), never the whole item's.
/// - A rigid item (the weapons' world models): the part's bounds from its <see cref="PicassoItemShape"/>, under the
///   item's object.
/// - An animated item (a view model): the matching world part's place, as a share of the world model's bounds, put in
///   this model's bounds; riding the bone named like the part ("magazine" for "Magazine full"), else the weapon bone,
///   under that bone's object (placed at its bind pose inverted), so the prop moves with the reload as the part did.
/// Each prop sits in a frame object (<see cref="FrameOf"/>: the model's own space) holding its place object
/// (<see cref="PlaceOf"/>), which the gizmo moves. Rebuilt only when the code, the item or readiness changes; a frame
/// costs a few comparisons and allocates nothing.
/// </summary>
public sealed class PicassoItemPropDresser
{
	const string HolderName = "Picasso props";
	const int MaxLosses = 3;

	PicassoItemFinishCatalog _finishes;
	PicassoItemPatterns _patterns;
	PicassoItemSurfaces _surfaces;
	PicassoItemCode _code = new PicassoItemCode();
	PicassoItemPaint _merged = new PicassoItemPaint();
	PicassoItemPaint _bare = new PicassoItemPaint();

	ModelRenderer _renderer;
	string _modelShown = "";
	string _codeShown;
	bool _readyShown;
	int _finishesShown = -1;
	int _losses;

	// One entry per prop shown, in the look's part order
	List<string> _parts = new List<string>();
	List<GameObject> _frames = new List<GameObject>();
	List<GameObject> _places = new List<GameObject>();
	List<ModelRenderer> _drawn = new List<ModelRenderer>();
	List<PicassoItemSurface> _used = new List<PicassoItemSurface>();

	public PicassoItemPropDresser( PicassoItemFinishCatalog finishes, PicassoItemPatterns patterns, PicassoItemSurfaces surfaces )
	{
		_finishes = finishes;
		_patterns = patterns;
		_surfaces = surfaces;
	}

	/// <summary>How many props show now.</summary>
	public int Count => _drawn.Count;

	/// <summary>
	/// The object a part's prop is placed in: the model's own space (its rotation and scale are the gizmo's axes); null
	/// when the part shows no prop.
	/// </summary>
	public GameObject FrameOf( string part )
	{
		var at = _parts.IndexOf( part ?? "" );
		return at < 0 || _frames[at] is null || !_frames[at].IsValid() ? null : _frames[at];
	}

	/// <summary>The object a part's prop is drawn from: the part's middle plus its offset, turned and sized; null for none.</summary>
	public GameObject PlaceOf( string part )
	{
		var at = _parts.IndexOf( part ?? "" );
		return at < 0 || _places[at] is null || !_places[at].IsValid() ? null : _places[at];
	}

	/// <summary>
	/// Shows <paramref name="look"/>'s props on <paramref name="renderer"/> (call every frame while it is dressed).
	/// <paramref name="shape"/> is the item's own parts when it is rigid, <paramref name="match"/> the world model's when
	/// it is animated (either may be null); <paramref name="renderType"/> is how the item casts shadows as made.
	/// </summary>
	public void Show( ModelRenderer renderer, PicassoItemLook look, string source, bool rigid, PicassoItemShape shape, PicassoItemShape match, ModelRenderer.ShadowRenderType renderType, int finishes )
	{
		var path = renderer.Model.ResourcePath ?? "";
		if ( _renderer != renderer || path != _modelShown )
		{
			Clear();
			_renderer = renderer;
			_modelShown = path;
		}

		var code = look is null || look.PropCount() == 0 ? "" : source ?? "";
		var parts = rigid ? shape : match;
		var ready = parts is not null && parts.Ready;
		if ( code != _codeShown || ready != _readyShown || finishes != _finishesShown )
		{
			_codeShown = code;
			_readyShown = ready;
			_finishesShown = finishes;
			Apply( look, code == "" ? null : parts, rigid, renderType );
		}
		Keep();
	}

	/// <summary>Takes every prop away.</summary>
	public void Clear()
	{
		Remove();
		_renderer = null;
		_modelShown = "";
		_codeShown = null;
		_losses = 0;
	}

	void Remove()
	{
		foreach ( var frame in _frames )
			if ( frame is not null && frame.IsValid() ) frame.Destroy();
		_frames.Clear();
		_places.Clear();
		_drawn.Clear();
		_parts.Clear();
		_models.Clear();
		_middles.Clear();
		_fits.Clear();
		_signature = "";
		Use( 0 );
	}

	// Which part wears which prop, in order: the props are built again only when it changes
	static string Signature( PicassoItemLook look )
	{
		var signature = "";
		foreach ( var paint in look.Parts )
			if ( paint.Prop != "" ) signature += paint.Name + "=" + paint.Prop + "\n";
		return signature;
	}

	// Each prop's model, its part's middle (in the frame's space) and the scale that fits it to the part
	List<Model> _models = new List<Model>();
	List<Vector3> _middles = new List<Vector3>();
	List<float> _fits = new List<float>();
	string _signature = "";

	void Apply( PicassoItemLook look, PicassoItemShape parts, bool rigid, ModelRenderer.ShadowRenderType renderType )
	{
		if ( look is null || parts is null || !parts.Ready || _losses >= MaxLosses )
		{
			Remove();
			return;
		}

		// The same props on the same parts (a drag of the gizmo, a colour): placed and painted again where they are
		var signature = Signature( look );
		if ( signature == _signature && Intact() )
		{
			var at = 0;
			foreach ( var paint in look.Parts )
			{
				if ( paint.Prop == "" || at >= _places.Count || _parts[at] != paint.Name ) continue;
				Place( _places[at], paint, _middles[at], _fits[at] );
				var old = _used[at];
				_used[at] = null;
				Paint( at, paint, _models[at] );
				if ( old is not null ) _surfaces.Release( old );
				at++;
			}
			return;
		}

		Remove();
		_signature = signature;
		var renderer = _renderer;
		var model = renderer.Model;
		var bounds = model.Bounds;
		var whole = Bounds( parts );

		foreach ( var paint in look.Parts )
		{
			if ( paint.Prop == "" ) continue;
			var path = PicassoItemProps.PathOf( paint.Prop );
			if ( path == "" ) continue;
			var prop = Model.Load( path );
			if ( prop is null || prop.IsError ) continue;
			var part = Find( parts, paint.Name );

			// The part's middle and size in this model's own space
			var middle = bounds.Center;
			var size = bounds.Size * 0.25f;
			if ( part is not null && rigid )
			{
				middle = (part.Min + part.Max) * 0.5f;
				size = part.Max - part.Min;
			}
			else if ( part is not null )
			{
				// The world part's place as a share of the world model's bounds, in this model's bounds
				var span = whole.Size;
				var share = Share( (part.Min + part.Max) * 0.5f - whole.Mins, span );
				var extent = Share( part.Max - part.Min, span );
				middle = bounds.Mins + new Vector3( share.x * bounds.Size.x, share.y * bounds.Size.y, share.z * bounds.Size.z );
				size = new Vector3( extent.x * bounds.Size.x, extent.y * bounds.Size.y, extent.z * bounds.Size.z );
			}

			// The frame: the model's own space, on the part's bone for an animated item
			GameObject parent = renderer.GameObject;
			var bind = new Transform( Vector3.Zero );
			var placedOnBone = false;
			var skinned = renderer as SkinnedModelRenderer;
			if ( !rigid && skinned is not null && model.BoneCount > 0 )
			{
				var bone = BoneFor( model, paint.Name );
				var boneObject = skinned.GetBoneObject( bone );
				if ( boneObject.IsValid() )
				{
					parent = boneObject;
					bind = model.GetBoneTransform( bone );
					placedOnBone = true;
				}
			}
			var frame = new GameObject( parent, true, HolderName );
			frame.NetworkMode = NetworkMode.Never;
			frame.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			CopyTags( renderer.GameObject, frame );
			if ( placedOnBone )
			{
				var unturn = bind.Rotation.Inverse;
				frame.LocalRotation = unturn;
				frame.LocalPosition = -(unturn * bind.Position);
			}

			var propSize = prop.Bounds.Size;
			var longest = MathF.Max( propSize.x, MathF.Max( propSize.y, propSize.z ) );
			var partLongest = MathF.Max( size.x, MathF.Max( size.y, size.z ) );
			var fit = longest > 0.001f && partLongest > 0.001f ? partLongest / longest : 1f;
			var place = new GameObject( frame, true, paint.Name );
			place.NetworkMode = NetworkMode.Never;
			place.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			CopyTags( renderer.GameObject, place );
			Place( place, paint, middle, fit );
			_models.Add( prop );
			_middles.Add( middle );
			_fits.Add( fit );

			var held = new GameObject( place, true, paint.Prop );
			held.NetworkMode = NetworkMode.Never;
			held.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			CopyTags( renderer.GameObject, held );
			held.LocalPosition = -prop.Bounds.Center;
			var drawn = held.Components.Create<ModelRenderer>( false );
			drawn.Model = prop;
			drawn.RenderType = renderType;
			drawn.RenderOptions.Game = renderer.RenderOptions.Game;
			drawn.RenderOptions.Overlay = renderer.RenderOptions.Overlay;
			drawn.RenderOptions.Bloom = renderer.RenderOptions.Bloom;
			drawn.RenderOptions.AfterUI = renderer.RenderOptions.AfterUI;
			drawn.Enabled = true;

			_parts.Add( paint.Name );
			_frames.Add( frame );
			_places.Add( place );
			_drawn.Add( drawn );
			Use( _drawn.Count );
			Paint( _drawn.Count - 1, paint, prop );
		}
	}

	// Whether every prop built is still there (bone objects made again take theirs away)
	bool Intact()
	{
		foreach ( var frame in _frames )
			if ( frame is null || !frame.IsValid() ) return false;
		return _frames.Count > 0;
	}

	// The prop's place in its frame: the part's middle plus its offset, turned, and fitted times its scale
	static void Place( GameObject place, PicassoItemPaint paint, Vector3 middle, float fit )
	{
		place.LocalPosition = middle + new Vector3( paint.PropX, paint.PropY, paint.PropZ );
		place.LocalRotation = Rotation.From( paint.PropPitch, paint.PropYaw, paint.PropRoll );
		var scale = fit * (paint.PropScale > 0f ? paint.PropScale : 1f);
		place.LocalScale = new Vector3( scale, scale, scale );
	}

	// The prop in the part's own paint (the whole item's left out)
	void Paint( int slot, PicassoItemPaint paint, Model prop )
	{
		var drawn = _drawn[slot];
		_merged.Merge( paint, _bare );
		if ( _merged.NeedsMaterial )
		{
			var finish = _finishes.Find( _merged.Finish );
			var key = PicassoItemProps.PathOf( paint.Prop ) + "#prop#" + _merged.Key() + "#" + (finish is null ? "" : finish.Key()) + (_patterns.Ready( _merged.Pattern ) ? "" : "#plain");
			var made = _surfaces.Has( key );
			var surface = _surfaces.Acquire( key );
			if ( !made || surface.Made is null ) surface.Show( _merged, _finishes, _patterns, _surfaces.Animator, OnlyMaterial( prop ), 0.5 );
			_surfaces.Track( surface );
			_used[slot] = surface;
			drawn.MaterialOverride = surface.Made;
			drawn.Tint = Color.White;
			return;
		}
		drawn.MaterialOverride = null;
		drawn.Tint = _merged.Colour != "" ? new Color( _code.Channel( _merged.Colour, 0 ), _code.Channel( _merged.Colour, 1 ), _code.Channel( _merged.Colour, 2 ) ) : Color.White;
	}

	// Every frame: the props show while the item does; a lost bone object (bones made again) builds them again, a few
	// times at most; moving surfaces in view are reported seen
	void Keep()
	{
		var renderer = _renderer;
		if ( renderer is null || !renderer.IsValid() || _frames.Count == 0 ) return;
		var shown = renderer.Enabled;
		for ( int i = 0; i < _frames.Count; i++ )
		{
			var frame = _frames[i];
			if ( frame is null || !frame.IsValid() )
			{
				_losses++;
				_codeShown = null;
				return;
			}
			if ( frame.Enabled != shown ) frame.Enabled = shown;
		}

		if ( !shown ) return;
		var camera = renderer.Scene.Camera;
		if ( camera is null ) return;
		var distance = (renderer.WorldPosition - camera.WorldPosition).Length;
		for ( int i = 0; i < _used.Count; i++ )
		{
			var surface = _used[i];
			if ( surface is not null && surface.Animated ) _surfaces.Seen( surface, distance );
		}
	}

	// Makes room for count slots, giving back the surfaces past them
	void Use( int count )
	{
		for ( int i = _used.Count - 1; i >= count; i-- )
		{
			if ( _used[i] is not null ) _surfaces.Release( _used[i] );
			_used.RemoveAt( i );
		}
		while ( _used.Count < count ) _used.Add( null );
	}

	// The part called name (else the longest part name it starts with word for word, else one starting with it)
	static PicassoItemShapePart Find( PicassoItemShape shape, string name )
	{
		PicassoItemShapePart best = null;
		foreach ( var part in shape.Parts )
		{
			if ( part.Name == name ) return part;
			if ( best is null && part.Name.Equals( name, System.StringComparison.OrdinalIgnoreCase ) ) best = part;
		}
		if ( best is not null ) return best;
		foreach ( var part in shape.Parts )
			if ( part.Name.StartsWith( name + " ", System.StringComparison.OrdinalIgnoreCase ) || name.StartsWith( part.Name + " ", System.StringComparison.OrdinalIgnoreCase ) ) return part;
		return null;
	}

	// The bounds of every part of a shape
	static BBox Bounds( PicassoItemShape shape )
	{
		var lo = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		var hi = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		foreach ( var part in shape.Parts )
		{
			lo = new Vector3( MathF.Min( lo.x, part.Min.x ), MathF.Min( lo.y, part.Min.y ), MathF.Min( lo.z, part.Min.z ) );
			hi = new Vector3( MathF.Max( hi.x, part.Max.x ), MathF.Max( hi.y, part.Max.y ), MathF.Max( hi.z, part.Max.z ) );
		}
		return shape.Parts.Count == 0 ? new BBox( Vector3.Zero, Vector3.Zero ) : new BBox( lo, hi );
	}

	static Vector3 Share( Vector3 value, Vector3 span ) => new Vector3( span.x > 0f ? value.x / span.x : 0.5f, span.y > 0f ? value.y / span.y : 0.5f, span.z > 0f ? value.z / span.z : 0.5f );

	// The bone a part's prop rides: one named after the part's first word ("magazine", else its first three letters),
	// else the weapon bone (weapon_root_children, weapon_root), else the first
	static int BoneFor( Model model, string part )
	{
		var bones = model.Bones;
		var word = (part ?? "").Trim().ToLowerInvariant();
		var space = word.IndexOf( ' ' );
		if ( space > 0 ) word = word.Substring( 0, space );
		if ( word.Length >= 3 )
		{
			var stem = word.Substring( 0, 3 );
			var stemmed = -1;
			foreach ( var bone in bones.AllBones )
			{
				var name = (bone.Name ?? "").ToLowerInvariant();
				if ( name.Contains( word ) ) return bone.Index;
				if ( stemmed < 0 && name.Contains( stem ) ) stemmed = bone.Index;
			}
			if ( stemmed >= 0 ) return stemmed;
		}
		if ( bones.HasBone( "weapon_root_children" ) ) return bones.GetBone( "weapon_root_children" ).Index;
		if ( bones.HasBone( "weapon_root" ) ) return bones.GetBone( "weapon_root" ).Index;
		return 0;
	}

	// A first-person model is drawn by the view-model camera through its tags: what is drawn with it takes the same ones
	static void CopyTags( GameObject from, GameObject to )
	{
		if ( from.Tags.Has( "viewmodel" ) ) to.Tags.Add( "viewmodel" );
		if ( from.Tags.Has( "firstperson" ) ) to.Tags.Add( "firstperson" );
	}

	// The model's material when it has only one, else null (a finish then keeps no texture of the prop's)
	static Material OnlyMaterial( Model model )
	{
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
