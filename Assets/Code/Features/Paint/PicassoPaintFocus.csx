/// <summary>
/// Shows what the Paint section paints on: a faint outline on what the brush is over, and, while one target is
/// isolated, a full outline on it and a light shade over everything else (the body, the worn cosmetics, the held
/// weapon; an item's other parts, the body's other parts). Outlines are clear copies of the part with a
/// <c>HighlightOutline</c>; shades are copies in a translucent black (the body's through its paint overlay, kept to
/// the other parts' texels with a picture drawn from its triangles). Everything is local, made only when the hover or
/// the isolation changes, and checked each frame with a few comparisons.
/// </summary>
public sealed class PicassoPaintFocus
{
	const string GhostName = "Picasso paint focus";
	const string ClearSource = "models/citizen_clothes/hair/hair_longbob/textures/hair_longbob_cap.vmat";
	// The shade over what isn't isolated: a dark grey laid over 78% of it, so its colours lose about 55% of their
	// light and most of their saturation (a black shade would darken them but keep their hue as strong)
	static Color ShadeColour() => new Color( 0.12f, 0.12f, 0.12f, 0.78f );
	// The paint on what is shaded, dimmed and thinned to match the shade (translucent paint can draw over the shade,
	// which alone would leave it bright)
	static Color DimTint() => new Color( 0.3f, 0.3f, 0.3f, 0.6f );
	const string ClothingTag = "clothing";
	const string ItemPaintName = "Picasso item paint";
	const string BodyPaintName = "Picasso paint layer";
	// HighlightOutline's Width is about 15 px per unit at 1080p (its shader offsets Width/64 of the view): a hairline
	const float HoverWidth = 0.1f;
	const float IsolatedWidth = 0.14f;

	Scene _scene;
	Material _clear;
	Material _shade;
	Texture _shadeTexture;

	GameObject _hover;
	string _hoverKey = "";
	GameObject _isolated;
	List<GameObject> _shades = new List<GameObject>();
	// The shades' renderers and the shaders' level of detail on each (written only when it changes)
	List<ModelRenderer> _shadeDrawn = new List<ModelRenderer>();
	List<int> _shadeLevels = new List<int>();
	string _shadeKey = "";
	ModelRenderer _shadeWeapon;
	int _shadeWorn = -1;
	PicassoPaintOverlay _bodyShade = new PicassoPaintOverlay();
	List<ModelRenderer> _dimmed = new List<ModelRenderer>();
	Dictionary<string, Material> _bodyShades = new Dictionary<string, Material>();
	// Their pictures (512×512 each), freed when the section closes (Release)
	List<Texture> _bodyShadeTextures = new List<Texture>();
	// The body shade being drawn, a share a frame (its key, "" for none) and its picture
	string _bodyShadeDrawing = "";
	Bitmap _bodyShadePicture;

	public PicassoPaintFocus( Scene scene )
	{
		_scene = scene;
		// Named apart from the body's paint copies, so dimming the paint never dims the shade
		_bodyShade.CopyName = "Picasso paint shade";
	}

	PicassoWeaponSystem Weapons => _scene.GetSystem<PicassoWeaponSystem>();
	PicassoDresserSystem Dresser => _scene.GetSystem<PicassoDresserSystem>();

	/// <summary>Whether a target is shown isolated now (for checks).</summary>
	public bool Shading => _shades.Count > 0 || _shadeKey != "";

	/// <summary>
	/// A frame: a faint outline on <paramref name="hover"/> (null: none; not repeated on the isolated target), and the
	/// isolation of <paramref name="isolated"/> (null: none). <paramref name="paint"/> gives the body's mesh and layers.
	/// </summary>
	public void Show( PicassoPaintTarget hover, PicassoPaintTarget isolated, PicassoBodyPaintSystem paint )
	{
		var hoverKey = hover is null || (isolated is not null && isolated.Holds( hover ) && isolated.Part == hover.Part) ? "" : hover.Key();
		if ( hoverKey != _hoverKey || (_hover is not null && !_hover.IsValid()) )
		{
			Drop( _hover );
			// The eyes get no outline: a body's outline would ring the whole body (Eyes only shows only the eyes)
			_hover = hoverKey == "" || hover.BodyPart == PicassoPaintParts.Eyes ? null : Outline( hover, HoverWidth, new Color( 1f, 1f, 1f, 0.55f ) );
			_hoverKey = hoverKey;
		}

		var key = isolated is null ? "" : isolated.Key();
		var weapons = Weapons;
		var weapon = weapons is null ? null : weapons.HeldRenderer;
		var worn = Dresser is null ? 0 : Dresser.Cosmetics.Worn.Count;
		if ( key != _shadeKey || weapon != _shadeWeapon || worn != _shadeWorn || Lost() )
		{
			Clear( false );
			_shadeKey = key;
			_shadeWeapon = weapon;
			_shadeWorn = worn;
			if ( isolated is not null ) Isolate( isolated, paint );
		}
		if ( isolated is null ) _bodyShade.Hide();
		else KeepBodyShade( isolated, paint );
		KeepShadeLevels();
	}

	/// <summary>Takes every outline and shade away.</summary>
	public void Clear( bool hover )
	{
		if ( hover )
		{
			Drop( _hover );
			_hover = null;
			_hoverKey = "";
		}
		Drop( _isolated );
		_isolated = null;
		foreach ( var shade in _shades ) Drop( shade );
		_shades.Clear();
		_shadeDrawn.Clear();
		_shadeLevels.Clear();
		_shadeKey = "";
		_shadeWeapon = null;
		_shadeWorn = -1;
		_bodyShade.Hide();
		foreach ( var dimmed in _dimmed )
		{
			if ( dimmed.IsValid() ) dimmed.Tint = Color.White;
		}
		_dimmed.Clear();
	}

	/// <summary>
	/// The Paint section closed: every outline and shade goes, and the body's finished shade pictures are freed
	/// (through <paramref name="retired"/>, once nothing can draw them); they are drawn again when a body part is
	/// isolated. A shade half drawn stays, its drawing resumes where it was.
	/// </summary>
	public void Release( PicassoPaintRetired retired )
	{
		Clear( true );
		foreach ( var texture in _bodyShadeTextures ) retired.Add( texture );
		_bodyShadeTextures.Clear();
		_bodyShades.Clear();
	}

	bool Lost()
	{
		if ( _isolated is not null && !_isolated.IsValid() ) return true;
		foreach ( var shade in _shades )
			if ( !shade.IsValid() ) return true;
		return false;
	}

	// ---- Isolation

	void Isolate( PicassoPaintTarget isolated, PicassoBodyPaintSystem paint )
	{
		_isolated = isolated.Kind == PicassoPaintTarget.Body && isolated.BodyPart == PicassoPaintParts.Eyes ? null : Outline( isolated, IsolatedWidth, Color.White );

		var weapons = Weapons;
		var renderer = weapons is null ? null : weapons.HeldRenderer;
		if ( renderer is not null && renderer.Model is not null )
		{
			var mine = isolated.Kind == PicassoPaintTarget.Weapon && isolated.Item == weapons.Held;
			if ( !mine )
			{
				ShadeWhole( renderer, true );
				Dim( renderer.GameObject, ItemPaintName, null, "" );
			}
			else if ( !isolated.Whole )
			{
				var shape = weapons.Shapes.Of( renderer.Model );
				ShadeOtherParts( renderer, shape, isolated.Part );
				Dim( renderer.GameObject, ItemPaintName, shape, isolated.Part );
			}
		}

		var dresser = Dresser;
		if ( dresser is null ) return;
		for ( int i = 0; i < dresser.Cosmetics.Worn.Count; i++ )
		{
			var on = dresser.WornAt( i );
			// Switched off (worn under another garment, or still being fitted): not drawn, so nothing to shade; its copy
			// would stand unposed beside the body
			if ( on is null || on.Renderer is null || !on.Renderer.IsValid() || !on.Renderer.Enabled || on.Model is null ) continue;
			var mine = isolated.Kind == PicassoPaintTarget.Cosmetic && isolated.Index == i;
			if ( !mine )
			{
				ShadeWhole( on.Renderer, on.Pinned );
				Dim( on.Renderer.GameObject, ItemPaintName, null, "" );
			}
			else if ( !isolated.Whole && on.Pinned )
			{
				var shape = weapons.Shapes.Of( on.Model );
				ShadeOtherParts( on.Renderer, shape, isolated.Part );
				Dim( on.Renderer.GameObject, ItemPaintName, shape, isolated.Part );
			}
		}

		// The game's own clothing on the body (not Picasso's cosmetics): clothing that brings skin is left to the
		// body's shade, which covers its skin
		var body = paint.Body;
		if ( body is null || !body.IsValid() ) return;
		// The body's paint while something else is isolated (a body part isolated keeps it all: one copy carries the
		// whole body's paint)
		if ( isolated.Kind != PicassoPaintTarget.Body ) Dim( body.GameObject, BodyPaintName, null, "" );
		foreach ( var worn in body.GameObject.GetComponentsInChildren<SkinnedModelRenderer>( false ) )
		{
			if ( worn == body || !worn.GameObject.Tags.Has( ClothingTag ) || worn.Model is null ) continue;
			if ( Ours( worn.GameObject, body.GameObject ) || PicassoPaintOverlay.HasSkin( worn.Model ) ) continue;
			ShadeWhole( worn, false );
		}
	}

	// Dims the paint renderers under root (objects named paintName): all of them, or with a shape and a part to keep,
	// those drawing one of the shape's other parts
	void Dim( GameObject root, string paintName, PicassoItemShape shape, string keep )
	{
		foreach ( var drawn in root.GetComponentsInChildren<ModelRenderer>( false ) )
		{
			if ( !Under( drawn.GameObject, root, paintName ) ) continue;
			if ( shape is not null && !OtherPart( shape, keep, drawn.Model ) ) continue;
			drawn.Tint = DimTint();
			_dimmed.Add( drawn );
		}
	}

	static bool OtherPart( PicassoItemShape shape, string keep, Model model )
	{
		if ( !shape.Ready || model is null ) return false;
		foreach ( var part in shape.Parts )
		{
			if ( part.Model == model ) return part.Name != keep;
		}
		return false;
	}

	// Whether go is, or sits under, an object named name (below stop)
	static bool Under( GameObject go, GameObject stop, string name )
	{
		for ( var at = go; at is not null && at != stop; at = at.Parent )
		{
			if ( at.Name == name ) return true;
		}
		return false;
	}

	// Whether an object is Picasso's (a cosmetic, a paint copy, a shade or outline) or sits under one
	static bool Ours( GameObject go, GameObject stop )
	{
		for ( var at = go; at is not null && at != stop; at = at.Parent )
		{
			if ( at.Name.StartsWith( "Picasso" ) ) return true;
		}
		return false;
	}

	// The body's shade: all of it while something else is isolated, its other parts while one of its parts is
	void KeepBodyShade( PicassoPaintTarget isolated, PicassoBodyPaintSystem paint )
	{
		var body = paint.Body;
		if ( body is null || !body.IsValid() )
		{
			_bodyShade.Hide();
			return;
		}
		if ( isolated.Kind != PicassoPaintTarget.Body )
		{
			_bodyShade.Show( body, "all", Shade(), "all", Shade(), true );
			return;
		}
		// The eyes: the face's shade would lie over them too (the eyes share its copy), so nothing is shaded
		if ( isolated.BodyPart == PicassoPaintParts.None || isolated.BodyPart == PicassoPaintParts.Eyes )
		{
			_bodyShade.Hide();
			return;
		}
		// One shade is drawn at a time, a share a frame: the skin's, then the face's; each shows once it is done
		var part = isolated.BodyPart;
		var skin = paint.SkinLayerShown;
		var face = paint.FaceLayerShown;
		var skinShade = BodyShade( paint, skin, part );
		var faceShade = skin == "" || skinShade is not null ? BodyShade( paint, face, part ) : null;
		_bodyShade.Show( body, skinShade is null ? "" : skin + "#" + part, skinShade, faceShade is null ? "" : face + "#" + part, faceShade, true );
	}

	// A layer's shade over every part but keep, drawn once per layer and part, a share a frame: null until it is done
	Material BodyShade( PicassoBodyPaintSystem paint, string layer, int keep )
	{
		if ( layer == "" ) return null;
		var key = layer + "#" + keep;
		if ( _bodyShades.ContainsKey( key ) ) return _bodyShades[key];
		if ( _bodyShadeDrawing != key || _bodyShadePicture is null )
		{
			if ( _bodyShadePicture is not null ) _bodyShadePicture.Dispose();
			_bodyShadePicture = new Bitmap( PicassoPaintLayer.Size, PicassoPaintLayer.Size );
			_bodyShadePicture.Clear( Color.Transparent );
			_bodyShadeDrawing = key;
		}
		if ( !paint.DrawShade( layer, keep, _bodyShadePicture, ShadeColour() ) ) return null;
		var texture = _bodyShadePicture.ToTexture( false );
		_bodyShadeTextures.Add( texture );
		var made = PicassoPaintLayer.Translucent( texture );
		// Drawn from both sides' triangles (DrawShade): the mirrored side reads the same picture
		PicassoPaintLayer.Mirror( made, texture, null );
		_bodyShadePicture.Dispose();
		_bodyShadePicture = null;
		_bodyShadeDrawing = "";
		_bodyShades[key] = made;
		return made;
	}

	// A copy of the whole item in the shade (rigid: a plain model renderer per part, so each lies where that part's
	// paint does, else of the whole model; animated: bone-merged)
	void ShadeWhole( ModelRenderer renderer, bool rigid )
	{
		var still = Still( renderer, rigid );
		if ( still && Weapons is not null && ShadeOtherParts( renderer, Weapons.Shapes.Of( renderer.Model ), "" ) > 0 ) return;
		var holder = Ghost( renderer.GameObject );
		if ( still )
		{
			var drawn = holder.Components.Create<ModelRenderer>( false );
			drawn.Model = renderer.Model;
			drawn.MaterialOverride = Shade();
			Dress( drawn, renderer );
			drawn.Enabled = true;
			Shaded( drawn );
		}
		else
		{
			var copy = holder.Components.Create<SkinnedModelRenderer>( false );
			copy.Model = renderer.Model;
			copy.UseAnimGraph = false;
			copy.MaterialOverride = Shade();
			Dress( copy, renderer );
			copy.BoneMergeTarget = renderer as SkinnedModelRenderer;
			copy.BodyGroups = renderer.BodyGroups;
			copy.Enabled = true;
			Shaded( copy );
		}
		_shades.Add( holder );
	}

	// Every part of a rigid item but the one named, in the shade; how many parts that is
	int ShadeOtherParts( ModelRenderer renderer, PicassoItemShape shape, string keep )
	{
		if ( shape is null || !shape.Ready ) return 0;
		GameObject holder = null;
		var shaded = 0;
		foreach ( var part in shape.Parts )
		{
			if ( part.Name == keep || part.Model is null || !part.ShowsWith( renderer.BodyGroups ) ) continue;
			if ( holder is null ) holder = Ghost( renderer.GameObject );
			var drawn = holder.Components.Create<ModelRenderer>( false );
			drawn.Model = part.Model;
			drawn.MaterialOverride = Shade();
			Dress( drawn, renderer );
			drawn.Enabled = true;
			Shaded( drawn );
			shaded++;
		}
		if ( holder is not null ) _shades.Add( holder );
		return shaded;
	}

	// A shade renderer made: its level of detail now, kept by KeepShadeLevels
	void Shaded( ModelRenderer drawn )
	{
		var lod = _scene.GetSystem<PicassoShaderLodSystem>();
		_shadeDrawn.Add( drawn );
		_shadeLevels.Add( lod is null ? -1 : lod.Keep( drawn, -1 ) );
	}

	// Each frame: the combo is written on a shade only when its level changes
	void KeepShadeLevels()
	{
		if ( _shadeDrawn.Count == 0 ) return;
		var lod = _scene.GetSystem<PicassoShaderLodSystem>();
		if ( lod is null ) return;
		for ( int i = 0; i < _shadeDrawn.Count; i++ ) _shadeLevels[i] = lod.Keep( _shadeDrawn[i], _shadeLevels[i] );
	}

	// ---- Outlines

	// An outline round target: a clear copy of the part (rigid items) or of the whole thing, outlined
	GameObject Outline( PicassoPaintTarget target, float width, Color colour )
	{
		ModelRenderer renderer = null;
		Model model = null;
		var rigid = false;
		if ( target.Kind == PicassoPaintTarget.Weapon )
		{
			var weapons = Weapons;
			renderer = weapons is null || weapons.Held != target.Item ? null : weapons.HeldRenderer;
			model = renderer is null ? null : renderer.Model;
			rigid = true;
		}
		else if ( target.Kind == PicassoPaintTarget.Cosmetic )
		{
			var on = Dresser is null ? null : Dresser.WornAt( target.Index );
			renderer = on is null || on.Renderer is null || !on.Renderer.IsValid() ? null : on.Renderer;
			model = on is null ? null : on.Model;
			rigid = on is not null && on.Pinned;
		}
		else if ( target.Kind == PicassoPaintTarget.Prop ) return null;
		else
		{
			var body = _scene.GetSystem<PicassoBodyPaintSystem>().Body;
			renderer = body is not null && body.IsValid() ? body : null;
			model = renderer is null ? null : renderer.Model;
		}
		if ( renderer is null || model is null ) return null;

		var holder = Ghost( renderer.GameObject );
		var shape = rigid && !target.Whole ? Weapons.Shapes.Of( model ) : null;
		var index = shape is not null && shape.Ready ? shape.IndexOf( target.Part ) : -1;
		ModelRenderer drawn;
		if ( index >= 0 && shape.Parts[index].Model is not null )
		{
			drawn = holder.Components.Create<ModelRenderer>( false );
			drawn.Model = shape.Parts[index].Model;
		}
		else if ( Still( renderer, rigid ) )
		{
			drawn = holder.Components.Create<ModelRenderer>( false );
			drawn.Model = model;
		}
		else
		{
			var copy = holder.Components.Create<SkinnedModelRenderer>( false );
			copy.Model = renderer.Model;
			copy.UseAnimGraph = false;
			copy.BoneMergeTarget = renderer as SkinnedModelRenderer;
			copy.BodyGroups = renderer.BodyGroups;
			drawn = copy;
		}
		drawn.MaterialOverride = Clear();
		Dress( drawn, renderer );
		drawn.Enabled = true;
		var outline = holder.Components.Create<HighlightOutline>();
		outline.Color = colour;
		outline.Width = width;
		return holder;
	}

	// ---- Helpers

	GameObject Ghost( GameObject parent )
	{
		var ghost = new GameObject( parent, true, GhostName );
		ghost.NetworkMode = NetworkMode.Never;
		ghost.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		// The menu's studio camera draws only what carries its tag; the parent's tags carry down
		return ghost;
	}

	// Whether an item is drawn as made, in its model's own pose: rigid and boneless, or drawn by a plain renderer (the
	// toolgun's world model), which nothing can be bone-merged onto
	static bool Still( ModelRenderer renderer, bool rigid )
	{
		return rigid && (renderer.Model.BoneCount == 0 || !(renderer is SkinnedModelRenderer));
	}

	static void Dress( ModelRenderer drawn, ModelRenderer renderer )
	{
		drawn.RenderType = ModelRenderer.ShadowRenderType.Off;
		drawn.RenderOptions.Game = renderer.RenderOptions.Game;
		drawn.RenderOptions.Overlay = renderer.RenderOptions.Overlay;
	}

	static void Drop( GameObject ghost )
	{
		if ( ghost is not null && ghost.IsValid() ) ghost.Destroy();
	}

	Material Clear()
	{
		if ( _clear is not null ) return _clear;
		_clear = Material.Load( ClearSource )?.CreateCopy();
		_clear?.Set( "g_tColor", Texture.Transparent );
		return _clear;
	}

	Material Shade()
	{
		if ( _shade is not null ) return _shade;
		var picture = new Bitmap( 4, 4 );
		picture.Clear( ShadeColour() );
		_shadeTexture = picture.ToTexture( false );
		picture.Dispose();
		_shade = PicassoPaintLayer.Translucent( _shadeTexture );
		return _shade;
	}
}
