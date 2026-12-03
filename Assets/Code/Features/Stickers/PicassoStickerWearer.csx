/// <summary>
/// One player's stickers shown on their models: the body, each cosmetic (any renderer on the body drawing the
/// placement's clothing model), the held weapon's world model and (yours) its first-person view model, the sticker
/// mapped there through the two models' bounds. An overlay per drawn model (<see cref="PicassoStickerOverlay"/>).
/// Worked out again only when what it shows changes (the set, the body, the weapon, the worn renderers); otherwise a
/// frame only puts on pictures as they are drawn and plays reactions.
/// </summary>
public sealed class PicassoStickerWearer
{
	PicassoStickerDesigns _designs;
	PicassoStickerTextures _textures;
	List<PicassoStickerOverlay> _overlays = new List<PicassoStickerOverlay>();
	PicassoStickerSet _set = new PicassoStickerSet();
	int _setVersion = -1;
	int _shownVersion = -2;
	SkinnedModelRenderer _body;
	ModelRenderer _world;
	ModelRenderer _view;
	int _children = -1;
	string _worldModel = "";
	Dictionary<string, string> _clothingModels = new Dictionary<string, string>();
	// The pictures its slots show, each taken once per slot (see PicassoStickerTextures.Use)
	List<PicassoStickerTexture> _held = new List<PicassoStickerTexture>();

	/// <summary>Every slot shown (a placement on several models has one each), for reactions.</summary>
	public List<PicassoStickerSlot> AllSlots { get; private set; } = new List<PicassoStickerSlot>();

	/// <summary>Bumped each time the slots are made again (worn effects follow it).</summary>
	public int Built { get; private set; }

	/// <summary>Each placement's slot as last shown (null where it shows on nothing), for reactions and picking.</summary>
	public List<PicassoStickerSlot> Slots { get; private set; } = new List<PicassoStickerSlot>();

	/// <summary>The set shown (as given).</summary>
	public PicassoStickerSet Set => _set;

	/// <summary>How many models carry stickers now.</summary>
	public int OverlayCount => _overlays.Count;

	public PicassoStickerWearer( PicassoStickerDesigns designs, PicassoStickerTextures textures )
	{
		_designs = designs;
		_textures = textures;
	}

	/// <summary>Shows <paramref name="set"/> (a new <paramref name="version"/> when it changed).</summary>
	public void Wear( PicassoStickerSet set, int version )
	{
		_set = set ?? new PicassoStickerSet();
		_setVersion = version;
	}

	/// <summary>Keeps it on these models this frame (any may be null).</summary>
	public void Tick( SkinnedModelRenderer body, ModelRenderer world, ModelRenderer view, bool reactions )
	{
		var children = body is not null && body.IsValid() ? body.GameObject.Children.Count : -1;
		var changed = _shownVersion != _setVersion || !Same( body, _body ) || !Same( world, _world ) || !Same( view, _view ) || children != _children;
		if ( !changed )
		{
			foreach ( var overlay in _overlays )
			{
				if ( !overlay.Alive )
				{
					changed = true;
					break;
				}
			}
		}

		if ( changed )
		{
			_body = body;
			_world = world;
			_view = view;
			_children = children;
			_shownVersion = _setVersion;
			Rebuild();
		}

		foreach ( var overlay in _overlays ) overlay.Tick( reactions );
	}

	/// <summary>Takes every sticker off.</summary>
	public void Clear()
	{
		foreach ( var overlay in _overlays ) overlay.Remove();
		_overlays.Clear();
		Slots.Clear();
		foreach ( var was in _held ) _textures.Release( was );
		_held.Clear();
		_shownVersion = -2;
	}

	static bool Same( ModelRenderer a, ModelRenderer b )
	{
		var aLive = a is not null && a.IsValid();
		var bLive = b is not null && b.IsValid();
		if ( aLive != bLive ) return false;
		if ( !aLive ) return true;
		return a.Id == b.Id && a.Model == b.Model;
	}

	void Rebuild()
	{
		var wanted = new List<ModelRenderer>();
		var lists = new List<List<PicassoStickerSlot>>();
		Slots.Clear();
		AllSlots.Clear();
		_worldModel = _world is not null && _world.IsValid() && _world.Model is not null ? _world.Model.ResourcePath ?? "" : "";
		for ( var i = 0; i < _set.Placements.Count; i++ )
		{
			var p = _set.Placements[i];
			Slots.Add( null );
			var design = _designs.Of( p );
			if ( design is null ) continue;
			var pictures = _textures.Of( PicassoStickerDesigns.Pictured( design ) );
			var rows = PicassoStickerFrame.Rows( p );
			PicassoStickerSlot first = null;
			if ( p.Target == PicassoStickerPlacement.TargetBody )
			{
				first = Put( wanted, lists, _body, rows, p, design, pictures, i );
			}
			else if ( p.Target == PicassoStickerPlacement.TargetWeapon )
			{
				if ( _worldModel != "" && SamePath( p.Key, _worldModel ) )
				{
					first = Put( wanted, lists, _world, rows, p, design, pictures, i );
					if ( _view is not null && _view.IsValid() && _view.Model is not null )
					{
						var from = BoundsOf( _world.Model );
						var to = BoundsOf( _view.Model );
						var mapped = PicassoStickerFrame.Mapped( rows, from, to );
						var shown = Put( wanted, lists, _view, mapped, p, design, pictures, i );
						if ( shown is not null )
						{
							shown.MapFrom = from;
							shown.MapTo = to;
						}

						if ( first is null ) first = shown;
					}
				}
			}
			else if ( _body is not null && _body.IsValid() )
			{
				var model = ClothingModel( p.Key );
				foreach ( var renderer in _body.GameObject.GetComponentsInChildren<SkinnedModelRenderer>( true ) )
				{
					if ( renderer.GameObject.Name.StartsWith( "Picasso" ) && !renderer.GameObject.Name.StartsWith( "Picasso cosmetic" ) ) continue;
					if ( renderer.Model is null || !SamePath( renderer.Model.ResourcePath ?? "", model ) ) continue;
					var shown = Put( wanted, lists, renderer, rows, p, design, pictures, i );
					if ( first is null ) first = shown;
				}
			}

			Slots[i] = first;
		}

		// Keep the overlays of models still wanted, make the new ones, let the rest go
		var kept = new List<PicassoStickerOverlay>();
		for ( var w = 0; w < wanted.Count; w++ )
		{
			PicassoStickerOverlay overlay = null;
			foreach ( var o in _overlays )
			{
				if ( o.Alive && o.Target.Id == wanted[w].Id ) { overlay = o; break; }
			}

			if ( overlay is null ) overlay = new PicassoStickerOverlay( wanted[w] );
			overlay.Show( lists[w] );
			kept.Add( overlay );
		}

		foreach ( var o in _overlays )
		{
			var still = false;
			foreach ( var k in kept )
			{
				if ( k.Target is not null && o.Target is not null && k.Target.IsValid() && o.Target.IsValid() && k.Target.Id == o.Target.Id ) { still = true; break; }
			}

			if ( !still ) o.Remove();
		}

		_overlays = kept;
		// The pictures shown now are taken before those shown before are let go (a picture in both stays)
		var held = new List<PicassoStickerTexture>();
		foreach ( var shownSlot in AllSlots )
		{
			if ( shownSlot.Pictures is null ) continue;
			_textures.Use( shownSlot.Pictures );
			held.Add( shownSlot.Pictures );
		}

		foreach ( var was in _held ) _textures.Release( was );
		_held = held;
		Built++;
	}

	PicassoStickerSlot Put( List<ModelRenderer> wanted, List<List<PicassoStickerSlot>> lists, ModelRenderer renderer, float[] rows,
		PicassoStickerPlacement p, PicassoStickerDesign design, PicassoStickerTexture pictures, int index )
	{
		if ( renderer is null || !renderer.IsValid() || renderer.Model is null ) return null;
		var at = -1;
		for ( var w = 0; w < wanted.Count; w++ )
		{
			if ( wanted[w].Id == renderer.Id ) { at = w; break; }
		}

		if ( at < 0 )
		{
			wanted.Add( renderer );
			lists.Add( new List<PicassoStickerSlot>() );
			at = wanted.Count - 1;
		}

		var slot = SlotOf( p, design, pictures, rows, index );
		slot.Renderer = renderer;
		slot.Placement = p;
		lists[at].Add( slot );
		AllSlots.Add( slot );
		return slot;
	}

	/// <summary>The shader's values for a placement of a design.</summary>
	public static PicassoStickerSlot SlotOf( PicassoStickerPlacement p, PicassoStickerDesign design, PicassoStickerTexture pictures, float[] rows, int index )
	{
		var slot = new PicassoStickerSlot();
		slot.Rows = rows;
		slot.Pictures = pictures;
		slot.Index = index;
		var seed = ( p.Seed & 1023 ) / 97f;
		slot.Look = new Vector4( design.Material, p.Wear, seed, design.Border );
		// This copy's own tint (a weapon skin's .Tint( … )), else the design's
		var tint = PicassoStickerMaterials.IsColour( p.Tint ) ? p.Tint : design.Tint;
		slot.Tint = new Vector4( PicassoStickerMaterials.Channel( tint, 0 ), PicassoStickerMaterials.Channel( tint, 1 ), PicassoStickerMaterials.Channel( tint, 2 ), design.Strength );
		slot.Params = new Vector4( design.Pattern, design.Flakes, design.Edge, pictures is not null && pictures.HasBack ? 1f : 0f );
		slot.Border = new Vector4( PicassoStickerMaterials.Channel( design.BorderColour, 0 ), PicassoStickerMaterials.Channel( design.BorderColour, 1 ), PicassoStickerMaterials.Channel( design.BorderColour, 2 ), 0f );
		slot.Fx = new Vector4( 0f, 0f, 0f, 0f );
		return slot;
	}

	// A model's bounds as min x, y, z, max x, y, z
	static float[] BoundsOf( Model model )
	{
		var b = model.Bounds;
		return new float[] { b.Mins.x, b.Mins.y, b.Mins.z, b.Maxs.x, b.Maxs.y, b.Maxs.z };
	}

	// The model a cosmetic key names: a model path as it is, a .clothing path through its clothing
	string ClothingModel( string key )
	{
		key = key ?? "";
		if ( _clothingModels.ContainsKey( key ) ) return _clothingModels[key];
		var path = key;
		if ( key.EndsWith( ".clothing" ) )
		{
			var clothing = GameResource.Load<Clothing>( key );
			path = clothing is null ? "" : clothing.Model ?? "";
		}

		_clothingModels[key] = path;
		return path;
	}

	/// <summary>Whether two model paths name the same model (any case, either slash, compiled or not).</summary>
	public static bool SamePath( string a, string b )
	{
		return Plain( a ) == Plain( b ) && Plain( a ) != "";
	}

	static string Plain( string path )
	{
		var p = ( path ?? "" ).Replace( '\\', '/' ).ToLowerInvariant();
		if ( p.EndsWith( "_c" ) ) p = p.Substring( 0, p.Length - 2 );
		return p;
	}
}
