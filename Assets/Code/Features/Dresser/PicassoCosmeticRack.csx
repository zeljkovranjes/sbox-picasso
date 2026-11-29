/// <summary>
/// Puts the cosmetics you wear on your character, and keeps them there as it moves:
/// - clothes follow the whole body (bone-merged onto it, as the Dresser wears clothing);
/// - pinned items (hats, glasses, hair, beards, necklaces …) ride their joint's bone every frame, placed as the Player
///   Model Selector places them: lined up with the joint as they were made round it, carried from the citizen onto your
///   body by auto-fit when they were made for the citizen, then moved, turned and sized by you within the bounds of
///   that part of your body (see <see cref="PicassoCosmeticRules.Bound"/>), and pushed back out of it whenever that
///   would sink them deeper than they were made to sit (see <see cref="PicassoCosmeticFit"/>). One placed freely
///   (<see cref="PicassoCosmetic.Free"/>) skips all of auto-fit: its joint and your settings alone, within
///   <see cref="PicassoCosmeticRules.BoundFree"/>.
/// Each item is a local object under the body it dresses, tagged as clothing (hidden with clothing; head items hidden in
/// first person), so it follows the character everywhere. One rack dresses your body, and one each other player's
/// (their cosmetics heard over the network, see <see cref="PicassoAppearanceSystem"/>). The picked one is outlined.
/// </summary>
public sealed class PicassoCosmeticRack
{
	const string ClothingTag = "clothing";
	const string FirstPersonHiddenTag = "firstperson-hidden";
	// The most of an item's vertices auto-fit tests: plenty to keep a hat's band off a head, few enough to test each frame
	const int MostPoints = 160;
	// Carrying an item from the citizen: rounds of the least-squares step (a few a frame) and the most of the citizen's
	// skin points a round fits (a frame's skin tests stay well inside the script's budget)
	const int FitRounds = 20;
	const int RoundsAFrame = 3;
	const int MostSkinPoints = 300;
	// The skin within this of the item (inches round its box) counts this many times over: the fit is best under it
	const float RegionMargin = 1.5f;
	const float RegionWeight = 6f;
	// How strongly each direction's size is held to the parts' guess (the skin pulling against it), and the most one
	// round may move the item (inches) or change a size
	const float SizeHold = 0.05f;
	const float MostStep = 1f;
	const float MostSizeStep = 0.08f;
	// Rounds of push-out, and how little the skin's slope along the push may count (a glancing touch pushes no further)
	const int PushRounds = 4;
	const float LeastSlope = 0.35f;
	// A carried item swells round its part's middle at most this much to clear your skin, counting only points a swell
	// lifts at least this fast (inches per unit of swell)
	const float MostSwell = 1.2f;
	const float LeastLift = 0.5f;
	// The citizen, the body stock items are made for: what an item without a human version is carried from
	const string CitizenPath = "models/citizen/citizen.vmdl";
	// Each direction's size carried from the citizen onto you stays within this band
	const float LeastCarry = 0.45f;
	const float MostCarry = 1.6f;
	// About 2 px at 1080p (HighlightOutline's Width is ~15 px per unit there)
	const float OutlineWidth = 0.14f;
	const string TintAttribute = "g_vColorTint";
	// How fast a lit part pulses, and the colour it pulses towards
	const float LitSpeed = 5f;
	Color _litColour = new Color( 0.55f, 0.55f, 0.55f );
	PicassoFinishes _finishes = new PicassoFinishes();
	PicassoFaceColours _colours = new PicassoFaceColours();
	// Each item model's triangles by part, for picking a part on the item
	Dictionary<string, PicassoCosmeticMesh> _meshes = new Dictionary<string, PicassoCosmeticMesh>();

	PicassoCosmeticRules _rules;
	PicassoCosmeticCatalog _catalog;
	PicassoBodyShape _shape;
	PicassoCosmeticFit _fit = new PicassoCosmeticFit();
	PicassoBodyShape _citizenShape;
	Model _citizen;
	SkinnedModelRenderer _body;
	// The body's model the items were built and fitted for: another model on the same body builds them afresh
	Model _bodyModel;
	// The body groups shown when the worn items were fitted: another head (Customize) fits them again
	ulong _groups;
	// Every body group of the citizen (it has one head); a field: host constants can't start a script constant
	ulong _everyGroup = ulong.MaxValue;
	List<PicassoWornCosmetic> _worn = new List<PicassoWornCosmetic>();
	// Each item model's vertices, sampled, in its own space
	Dictionary<string, List<Vector3>> _points = new Dictionary<string, List<Vector3>>();
	// Reused by every fit: the item's points where they would be, the citizen's skin points being fitted (in the item's
	// own space) and how much each counts, and the least-squares step's numbers (a move and three sizes)
	List<Vector3> _placed = new List<Vector3>();
	List<Vector3> _skinPoints = new List<Vector3>();
	List<float> _skinWeights = new List<float>();
	float[] _matrix = new float[36];
	float[] _values = new float[6];
	float[] _row = new float[6];
	// The way out of the skin where DepthAt last measured, and the item's joint and the way to the joint next to it (set
	// by NextSkin)
	Vector3 _out;
	Vector3 _joint;
	Vector3 _toward;
	int _outlined = -1;
	HighlightOutline _outline;

	public PicassoCosmeticRack( PicassoCosmeticRules rules, PicassoCosmeticCatalog catalog, PicassoBodyShape shape )
	{
		_rules = rules;
		_catalog = catalog;
		_shape = shape;
		_citizenShape = new PicassoBodyShape( rules );
	}

	/// <summary>The cosmetic worn at <paramref name="index"/> as it is worn now, or null.</summary>
	public PicassoWornCosmetic At( int index ) => index >= 0 && index < _worn.Count ? _worn[index] : null;

	/// <summary>
	/// Wears <paramref name="worn"/> on <paramref name="body"/>: rebuilt when the items change, placed every frame.
	/// Fitting is one heavy job a frame across every rack (yours and other players'): <paramref name="busy"/> says one
	/// already ran this frame; returns whether one has now.
	/// </summary>
	public bool Apply( SkinnedModelRenderer body, List<PicassoCosmetic> worn, bool busy )
	{
		if ( _body != body || _bodyModel != body.Model )
		{
			Clear();
			_body = body;
			_bodyModel = body.Model;
		}

		if ( !Matches( worn ) ) Rebuild( worn );
		if ( body.BodyGroups != _groups )
		{
			_groups = body.BodyGroups;
			foreach ( var on in _worn ) Unfit( on );
		}

		// Fitting an item costs a pass over a body's skin or a few hundred skin tests, and so does pushing it out of your
		// skin: one of those a frame, the rest wait their turn (an item shows once it has been pushed out)
		for ( int i = 0; i < _worn.Count; i++ )
		{
			var on = _worn[i];
			on.Cosmetic = worn[i];
			// Something else took it off: the game's Dresser destroys every child tagged clothing whenever it dresses the
			// body (once the avatar has loaded, which after a restart comes well after the first frame). Built again,
			// fitted afresh
			if ( on.Model is not null && (on.Object is null || !on.Object.IsValid()) ) on = BuildAgain( i, worn[i] );
			// An avatar item the game hadn't finished loading (another player's workshop item still downloading here), or a
			// Workshop item whose package is still being mounted: built once its clothing loads (Resolve tries again every
			// few seconds)
			else if ( on.Item is null && (worn[i].Avatar || !string.IsNullOrEmpty( worn[i].Package )) && _catalog.Resolve( worn[i].Item ) is not null ) on = BuildAgain( i, worn[i] );
			if ( on.Object is null || !on.Object.IsValid() ) continue;

			// Placed freely: shown at once, no fit waited for; your own items are still fitted in the background, so
			// turning auto-fit back on keeps them where they are
			var free = on.Pinned && worn[i].Free;
			if ( on.Pinned && !on.Fitted && !free )
			{
				if ( busy ) continue;
				busy = true;
				FitStep( on );
				continue;
			}
			if ( free && !on.Fitted && !busy && Player is null )
			{
				busy = true;
				FitStep( on );
			}

			if ( !Skin( on ) ) Colour( on );
			Strokes( on );
			if ( !on.Pinned ) continue;

			if ( free )
			{
				if ( !on.FitIsCurrent() )
				{
					_rules.BoundFree( on.Cosmetic );
					on.FitFound();
				}
			}
			else if ( !on.FitIsCurrent() )
			{
				if ( busy ) continue;
				busy = true;
				Refit( on );
			}
			Place( on );
			if ( !on.Renderer.Enabled ) on.Renderer.Enabled = true;
		}
		return busy;
	}

	/// <summary>Whose cosmetics this rack wears: another player's object (their skins come with their appearance), null for yours.</summary>
	public GameObject Player { get; set; }

	/// <summary>The avatar clothing on the body it dresses: an avatar item is built in the avatar's colour.</summary>
	public PicassoAvatarWardrobe Wardrobe { get; set; }

	// Dresses the item in the cosmetic skin shown on it (yours, or the other player's as heard), in place of its own
	// colours; false when none shows, its own colours back
	bool Skin( PicassoWornCosmetic on )
	{
		var weapons = _body.Scene.GetSystem<PicassoWeaponSystem>();
		var key = on.Cosmetic.Item;
		var source = weapons is null ? "" : Player is null ? weapons.ShownSource( key ) : weapons.RemoteSource( Player, key );
		if ( source == "" )
		{
			if ( on.Skin is null ) return false;
			on.Skin.Clear();
			on.Skin = null;
			// Its own colours are put on again in full
			on.Showing = "\u0001";
			return false;
		}

		if ( on.Skin is null )
		{
			// The skin draws from the model as made
			on.Renderer.MaterialOverride = null;
			on.Renderer.Model = on.Model;
			on.Skin = Player is null ? weapons.NewDresser() : weapons.NewRemoteDresser( Player );
			on.Skin.Rigid = on.Pinned;
		}
		on.Skin.Show( on.Renderer, weapons.LookFor( source ), source, weapons.FinishesVersion );
		return true;
	}

	// The brush strokes painted on the item (its PaintCode), over its colours or skin; nothing allocated while unchanged
	void Strokes( PicassoWornCosmetic on )
	{
		var code = on.Cosmetic.PaintCode ?? "";
		var weapons = _body.Scene.GetSystem<PicassoWeaponSystem>();
		// No paint kept: nothing to show, unless your first stroke on it is being painted now
		if ( code == "" && (Player is not null || weapons is null || !weapons.Canvases.Painting) )
		{
			if ( on.Strokes is not null ) on.Strokes.Clear();
			return;
		}
		if ( weapons is null ) return;
		if ( on.Strokes is null ) on.Strokes = weapons.NewPaintOverlay( Player is null );
		on.Strokes.Show( on.Renderer, on.Model, code == "" ? null : weapons.LookFor( code ), code, on.Pinned, null );
	}

	// Each part in its colour (its own, else the whole item's), the lit one pulsing; a part with no colour shows as made.
	// Colours and the pulse change the parts' materials in place; the item is put together again only when what a part
	// shows changes (a finish, its colour put on or taken off, lit or not)
	void Colour( PicassoWornCosmetic on )
	{
		var c = on.Cosmetic;
		if ( !on.PartsColour )
		{
			Tint( on, c.Paint );
			return;
		}

		var showing = "";
		for ( int i = 0; i < on.Materials.Count; i++ )
		{
			var name = on.Materials[i];
			if ( on.Lit != "" && on.Lit == name )
			{
				on.Shown[i] = Light( on, i );
				showing += "|lit";
				continue;
			}

			var paint = c.PaintOf( name );
			if ( !paint.IsSet() )
			{
				on.Shown[i] = on.Originals[i];
				showing += "|";
				continue;
			}

			var made = on.Paints[i];
			if ( made.Stale( paint, 0, "" ) ) made.Make( paint, 0, "", on.Originals[i], _finishes );
			made.Colour( paint, _finishes, _colours );
			on.Shown[i] = made.Made ?? on.Originals[i];
			showing += made.Made is null ? "|" : "|" + paint.Finish + "#" + made.Version;
		}

		if ( showing == on.Showing ) return;
		on.Showing = showing;
		// Every part as made: nothing but the separators
		Show( on, showing.Replace( "|", "" ) == "" );
	}

	// The item as its parts show now: one material through the renderer's override; several (a pinned item) as a copy of
	// its model made with each part's material, or the model itself while every part shows as made. The avatar's colour
	// (an avatar item's) only tints it as made: a colour you gave it shows as given
	void Show( PicassoWornCosmetic on, bool asMade )
	{
		on.Renderer.Tint = asMade ? on.BaseTint : Color.White;
		if ( on.Materials.Count == 1 )
		{
			on.Renderer.MaterialOverride = asMade ? null : on.Shown[0];
			return;
		}

		on.Renderer.Model = asMade ? on.Model : Parted( on );
	}

	// A copy of the item's model, its most detailed level only, each part (draw call) a mesh with the part's material now.
	// GetVertices and GetIndices are that level's meshes one after another, a mesh's draw calls follow one another in
	// the indices (their StartIndex isn't always set), and indices count from the mesh's first vertex
	Model Parted( PicassoWornCosmetic on )
	{
		var vertices = on.Model.GetVertices();
		var indices = on.Model.GetIndices();
		var builder = new ModelBuilder();
		var vertexStart = 0;
		var indexStart = 0;
		foreach ( var mesh in on.Model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 ) continue;

			var corners = new List<Vertex>();
			var end = Math.Min( vertexStart + mesh.Vertices, vertices.Length );
			for ( int v = vertexStart; v < end; v++ ) corners.Add( vertices[v] );

			var first = indexStart;
			foreach ( var call in mesh.DrawCalls )
			{
				var part = on.Materials.IndexOf( call.Material is not null ? call.Material.ResourceName : "" );
				var material = part >= 0 ? on.Shown[part] : call.Material;

				var triangles = new List<int>();
				var last = Math.Min( first + call.Indices, indices.Length );
				for ( int i = first; i < last; i++ ) triangles.Add( (int)indices[i] );
				first += call.Indices;
				if ( corners.Count == 0 || triangles.Count == 0 ) continue;

				var piece = new Mesh( material );
				piece.CreateVertexBuffer<Vertex>( corners.Count, Vertex.Layout, corners );
				piece.CreateIndexBuffer( triangles.Count, triangles );
				piece.Bounds = on.Model.Bounds;
				builder.AddMesh( piece );
			}
			vertexStart += mesh.Vertices;
			indexStart += mesh.Triangles * 3;
		}
		return builder.Create();
	}

	// Clothes with several materials bend with the body and can't be put together again: one tint over all of them
	void Tint( PicassoWornCosmetic on, PicassoPaint paint )
	{
		var tint = paint.IsSet() ? _colours.Of( null, paint.Hue, paint.Tint ) : on.BaseTint;
		var showing = paint.IsSet() ? paint.Hue + "/" + paint.Tint : "";
		if ( showing == on.Showing || on.Renderer.SceneObject is null ) return;

		on.Showing = showing;
		on.Renderer.SceneObject.Attributes.Set( TintAttribute, tint );
	}

	// Part <paramref name="index"/> lit: a copy of its own material, pulsing towards yellow
	Material Light( PicassoWornCosmetic on, int index )
	{
		if ( on.LitMaterial is null || on.LitFor != on.Lit )
		{
			on.LitMaterial = on.Originals[index].CreateCopy();
			on.LitFor = on.Lit;
		}

		var pulse = 0.35f + 0.35f * MathF.Sin( RealTime.Now * LitSpeed );
		on.LitMaterial.Set( TintAttribute, Color.Lerp( Color.White, _litColour, pulse ) );
		return on.LitMaterial;
	}

	/// <summary>
	/// The part of the cosmetic at <paramref name="index"/> that <paramref name="ray"/> (in the world) meets, or "" when
	/// it misses the item. Pinned items only: clothes bend with the body, away from their model's own shape.
	/// </summary>
	public string PartAt( int index, Ray ray )
	{
		var on = At( index );
		if ( on is null || !on.Pinned || !on.Placed || on.Object is null || !on.Object.IsValid() || on.Model is null ) return "";

		var path = on.Model.ResourcePath ?? on.Item.Model;
		if ( !_meshes.ContainsKey( path ) ) _meshes[path] = new PicassoCosmeticMesh( on.Model );

		var at = on.Object.WorldTransform;
		var from = at.Rotation.Inverse * (ray.Position - at.Position) / at.UniformScale;
		var along = at.Rotation.Inverse * ray.Forward;
		return _meshes[path].PartAt( from, along );
	}

	/// <summary>Outlines the cosmetic at <paramref name="index"/> (-1 for none).</summary>
	public void Outline( int index )
	{
		var on = At( index );
		var target = on is not null && on.Object is not null && on.Object.IsValid() ? index : -1;
		if ( target == _outlined && (target < 0 || (_outline is not null && _outline.IsValid())) ) return;

		if ( _outline is not null && _outline.IsValid() ) _outline.Destroy();
		_outline = null;
		_outlined = target;
		if ( target < 0 ) return;

		_outline = on.Object.Components.Create<HighlightOutline>();
		_outline.Color = Color.White;
		_outline.Width = OutlineWidth;
	}

	/// <summary>
	/// The worn cosmetic <paramref name="ray"/> meets first (by its bounds), or -1: what a click on your character picks.
	/// </summary>
	public int Hit( Ray ray )
	{
		var found = -1;
		var nearest = float.MaxValue;
		for ( int i = 0; i < _worn.Count; i++ )
		{
			var on = _worn[i];
			if ( on.Renderer is null || !on.Renderer.IsValid() ) continue;

			var distance = Enters( ray, on.Renderer.Bounds );
			if ( distance < 0f || distance >= nearest ) continue;
			nearest = distance;
			found = i;
		}
		return found;
	}

	// How far along <paramref name="ray"/> it enters <paramref name="box"/>, or -1 when it misses (the slab test)
	static float Enters( Ray ray, BBox box )
	{
		var near = 0f;
		var far = float.MaxValue;
		for ( int axis = 0; axis < 3; axis++ )
		{
			var from = axis == 0 ? ray.Position.x : axis == 1 ? ray.Position.y : ray.Position.z;
			var along = axis == 0 ? ray.Forward.x : axis == 1 ? ray.Forward.y : ray.Forward.z;
			var low = axis == 0 ? box.Mins.x : axis == 1 ? box.Mins.y : box.Mins.z;
			var high = axis == 0 ? box.Maxs.x : axis == 1 ? box.Maxs.y : box.Maxs.z;
			if ( MathF.Abs( along ) < 0.000001f )
			{
				if ( from < low || from > high ) return -1f;
				continue;
			}

			var a = (low - from) / along;
			var b = (high - from) / along;
			near = MathF.Max( near, MathF.Min( a, b ) );
			far = MathF.Min( far, MathF.Max( a, b ) );
			if ( near > far ) return -1f;
		}
		return near;
	}

	/// <summary>Takes every cosmetic off the character.</summary>
	public void Clear()
	{
		foreach ( var on in _worn )
		{
			// Lets its shared skin materials go before the item does
			if ( on.Skin is not null ) on.Skin.Clear();
			if ( on.Strokes is not null ) on.Strokes.Clear();
			if ( on.Object is not null && on.Object.IsValid() ) on.Object.Destroy();
		}
		_worn.Clear();
		_outline = null;
		_outlined = -1;
	}

	/// <summary>Shows or hides every worn item (another player's far away), keeping them as fitted.</summary>
	public void Show( bool shown )
	{
		foreach ( var on in _worn )
			if ( on.Object is not null && on.Object.IsValid() && on.Object.Enabled != shown ) on.Object.Enabled = shown;
	}

	// Whether what is worn now is what was built (by path: an item the catalog lacks stays as built, nothing, instead of
	// rebuilding everything every frame)
	bool Matches( List<PicassoCosmetic> worn )
	{
		if ( worn.Count != _worn.Count ) return false;
		for ( int i = 0; i < worn.Count; i++ )
			if ( _worn[i].Built != (worn[i].Item ?? "") ) return false;
		return true;
	}

	void Rebuild( List<PicassoCosmetic> worn )
	{
		Clear();
		foreach ( var cosmetic in worn ) _worn.Add( Build( cosmetic ) );
	}

	// The item at <paramref name="index"/> made anew (its object was destroyed under it)
	PicassoWornCosmetic BuildAgain( int index, PicassoCosmetic cosmetic )
	{
		var old = _worn[index];
		// Lets its shared skin materials go first
		if ( old.Skin is not null ) old.Skin.Clear();
		if ( old.Strokes is not null ) old.Strokes.Clear();
		var on = Build( cosmetic );
		_worn[index] = on;
		return on;
	}

	PicassoWornCosmetic Build( PicassoCosmetic cosmetic )
	{
		var on = new PicassoWornCosmetic();
		on.Cosmetic = cosmetic;
		on.Built = cosmetic.Item ?? "";
		on.Item = _catalog.Resolve( cosmetic.Item );
		if ( on.Item is null )
		{
			// A Workshop item: its package is mounted (once), and the item built when it is (see Update)
			if ( !string.IsNullOrEmpty( cosmetic.Package ) ) _catalog.Want( cosmetic.Package );
			return on;
		}

		// The version made for this body where one ships (the human citizen's), else the citizen's
		var made = MadeFor( on.Item );
		var model = Model.Load( made != "" ? made : on.Item.Model );
		if ( model is null || model.IsError ) return on;
		on.Model = model;

		on.Object = new GameObject( _body.GameObject, true, "Picasso cosmetic: " + on.Item.Title );
		on.Object.NetworkMode = NetworkMode.Never;
		on.Object.Tags.Add( ClothingTag );
		// As the game's Dresser does: head and neck pieces are hidden in first person
		if ( on.Item.Joint == "head" || on.Item.Joint == "neck" ) on.Object.Tags.Add( FirstPersonHiddenTag );

		on.Renderer = on.Object.Components.Create<SkinnedModelRenderer>();
		on.Renderer.Model = model;
		// A colour variant (a material group of a shared model), and the colour the avatar picked for an avatar item
		if ( on.Item.MaterialGroup != "" ) on.Renderer.MaterialGroup = on.Item.MaterialGroup;
		if ( cosmetic.Avatar && Wardrobe is not null ) on.BaseTint = Wardrobe.TintOf( cosmetic.Item );
		on.Renderer.Tint = on.BaseTint;
		// Its parts, in the renderer's material order (the model's)
		foreach ( var material in model.Materials )
		{
			on.Materials.Add( material is not null ? material.ResourceName : "" );
			on.Originals.Add( material );
			on.Paints.Add( new PicassoPaintMaterial() );
			on.Shown.Add( material );
		}

		if ( !on.Item.Pinned )
		{
			on.Renderer.BoneMergeTarget = _body;
			// Skin it brings (underwear's legs) in the body's own skin, as the game dresses it; only on items of several
			// materials (one material is coloured through MaterialOverride, which a target override would undo)
			if ( Wardrobe is not null && on.Materials.Count > 1 ) Wardrobe.DressSkin( on.Renderer );
			return on;
		}

		on.Renderer.UseAnimGraph = false;
		on.Bone = FindBone( _body.Model, _rules.BonesOf( on.Item.Joint ) );
		var next = FindBone( _body.Model, _rules.BonesOf( on.Item.Joint == "head" ? "neck" : "head" ) );
		on.NextBone = next != on.Bone ? next : "";
		if ( on.Bone == "" )
		{
			// A model without the joint: worn as clothes are
			on.Renderer.BoneMergeTarget = _body;
			return on;
		}

		var joint = _body.Model.Bones.GetBone( on.Bone ).LocalTransform;
		var own = model.Bones.GetBone( on.Bone );
		// An item without the joint was made in the body's own space, round the body's joint
		on.Rest = own is not null ? own.LocalTransform : joint;
		on.PartSize = _shape.SizeAt( _body.Model, on.Bone, joint.Position );
		var size = model.Bounds.Size;
		on.ItemSize = MathF.Max( size.x, MathF.Max( size.y, size.z ) );

		// Fitted over the next frames (see FitStep), shown once it is: carried from the citizen unless a version made for
		// your body ships
		on.Carried = made == "";
		on.Renderer.Enabled = false;
		return on;
	}

	// The item's version made for the body worn on, or "": the human citizen's (male or female) on a human citizen
	string MadeFor( PicassoCosmeticItem item )
	{
		var body = (_body.Model.ResourcePath ?? "").ToLowerInvariant();
		if ( !body.Contains( "citizen_human" ) ) return "";
		if ( body.Contains( "female" ) && item.HumanFemaleModel != "" ) return item.HumanFemaleModel;
		return item.HumanModel;
	}

	// One step of fitting <paramref name="on"/>, each a frame's worth: your body's skin round its joint is made, then
	// (an item carried from the citizen) the citizen's, then its first guess, then a few rounds of fitting onto your skin
	// a frame until it settles; true once it is fitted
	bool FitStep( PicassoWornCosmetic on )
	{
		var body = _body.Model;
		if ( !_shape.HasSurface( body, on.Bone, _groups ) )
		{
			_shape.MakeSurface( body, on.Bone, _groups );
			return false;
		}
		var skin = _shape.SurfaceOf( body, on.Bone, _groups );
		if ( on.NextBone != "" && !_shape.HasSurface( body, on.NextBone, _groups ) )
		{
			_shape.MakeSurface( body, on.NextBone, _groups );
			return false;
		}

		if ( !on.Carried )
		{
			Settle( on, skin );
			on.Fitted = true;
			return true;
		}

		if ( _citizen is null ) _citizen = Model.Load( CitizenPath );
		var citizen = _citizen is not null && !_citizen.IsError && _citizen.Bones.GetBone( on.Bone ) is not null ? _citizen : null;
		if ( citizen is not null && !_citizenShape.HasSurface( citizen, on.Bone, _everyGroup ) )
		{
			_citizenShape.MakeSurface( citizen, on.Bone, _everyGroup );
			return false;
		}

		var citizenSkin = citizen is not null ? _citizenShape.SurfaceOf( citizen, on.Bone, _everyGroup ) : null;
		if ( citizenSkin is null || skin is null || !Carry( on, citizen, citizenSkin, skin ) )
		{
			Settle( on, skin );
			on.Fitted = true;
			return true;
		}
		return on.Fitted;
	}

	static Transform Joint( Model model, string bone ) => model.Bones.GetBone( bone ).LocalTransform;

	// The item's points round <paramref name="joint"/>, sized by <paramref name="scale"/> along the item's own directions,
	// moved by <paramref name="shift"/> (in the joint's rest directions), unturned, into _placed
	void Lay( PicassoWornCosmetic on, Transform joint, Vector3 scale, Vector3 shift )
	{
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var pivot = joint.Position + heading * shift;
		_placed.Clear();
		foreach ( var point in PointsOf( on ) ) _placed.Add( pivot + heading * Times( point - on.Rest.Position, scale ) );
	}

	static Vector3 Times( Vector3 a, Vector3 b ) => new Vector3( a.x * b.x, a.y * b.y, a.z * b.z );

	// Which way the laid item (_placed) lies from <paramref name="part"/> round <paramref name="joint"/>, in the joint's
	// rest directions: the way auto-fit pushes it out
	Vector3 OutwardOf( PicassoWornCosmetic on, PicassoBodyVolume part, Transform joint )
	{
		var lies = _fit.Middle( _placed ) - (part is not null ? part.Middle : joint.Position);
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		return lies.Length > 0.01f ? heading.Inverse * lies.Normal : Vector3.Up;
	}

	// Made for your body (or nothing to carry it by): it sits as made; notes how deep that is and which way it lies
	void Settle( PicassoWornCosmetic on, PicassoBodySurface skin )
	{
		var joint = Joint( _body.Model, on.Bone );
		on.FitScale = 1f;
		on.Stretch = Vector3.One;
		on.Base = Vector3.Zero;
		Lay( on, joint, Vector3.One, Vector3.Zero );
		on.Outward = OutwardOf( on, _shape.VolumeOf( _body.Model, on.Bone ), joint );
		NoteDepths( on, skin, NextSkin( on ) );
	}

	// Carries an item made for the citizen onto your body. First a guess from the two parts' shapes (one size, shifted
	// so it lands on the same place of your part); then the citizen's skin round the joint is fitted onto yours, a few
	// rounds a frame (see Align), and the item goes with it. False when it can't be carried (a part not measured)
	bool Carry( PicassoWornCosmetic on, Model citizen, PicassoBodySurface citizenSkin, PicassoBodySurface skin )
	{
		var body = _body.Model;
		var bodyJoint = Joint( body, on.Bone );
		if ( on.Rounds >= 0 )
		{
			if ( !Align( on, skin, bodyJoint ) ) return true;

			// One size (what your sizing multiplies and the bounds hold), and each direction's share of it
			var sizes = on.Stretch;
			var size = MathF.Pow( sizes.x * sizes.y * sizes.z, 1f / 3f );
			on.FitScale = size;
			on.Stretch = sizes / size;
			// It may sink into your skin as deep as it sank into the citizen's, sized
			for ( int i = 0; i < on.MadeDepths.Count; i++ ) on.MadeDepths[i] *= size;
			on.Fitted = true;
			return true;
		}

		var from = _citizenShape.VolumeOf( citizen, on.Bone );
		var to = _shape.VolumeOf( body, on.Bone );
		if ( from is null || to is null || citizenSkin.Count == 0 ) return false;
		var citizenJoint = Joint( citizen, on.Bone );

		// As made round the citizen's joint: which way it lies, how deep it sinks, and the box it fills
		Lay( on, citizenJoint, Vector3.One, Vector3.Zero );
		on.Outward = OutwardOf( on, from, citizenJoint );
		NoteDepths( on, citizenSkin, null );
		var low = _placed[0];
		var high = _placed[0];
		foreach ( var point in _placed )
		{
			low = Vector3.Min( low, point );
			high = Vector3.Max( high, point );
		}
		var margin = new Vector3( RegionMargin, RegionMargin, RegionMargin );
		low -= margin;
		high += margin;

		// The citizen's skin points to fit, in the item's own space, those near the item counting most
		var back = (citizenJoint.Rotation * on.Rest.Rotation.Inverse).Inverse;
		_skinPoints.Clear();
		_skinWeights.Clear();
		var stride = Math.Max( 1, citizenSkin.Count / MostSkinPoints );
		for ( int i = 0; i < citizenSkin.Count; i += stride )
		{
			var q = citizenSkin.PointAt( i );
			var near = q.x >= low.x && q.x <= high.x && q.y >= low.y && q.y <= high.y && q.z >= low.z && q.z <= high.z;
			_skinPoints.Add( on.Rest.Position + back * (q - citizenJoint.Position) );
			_skinWeights.Add( near ? RegionWeight : 1f );
		}

		var stretch = new Vector3( to.Half.x / from.Half.x, to.Half.y / from.Half.y, to.Half.z / from.Half.z );
		var guess = Math.Clamp( (stretch.x + stretch.y + stretch.z) / 3f, LeastCarry, MostCarry );
		var fromMiddle = citizenJoint.Rotation.Inverse * (from.Middle - citizenJoint.Position);
		var toMiddle = bodyJoint.Rotation.Inverse * (to.Middle - bodyJoint.Position);
		var made = citizenJoint.Rotation.Inverse * (_fit.Middle( _placed ) - citizenJoint.Position);
		var lands = toMiddle + (made - fromMiddle) * stretch;
		on.Guess = guess;
		// While it is fitted, each direction's size is all in Stretch
		on.FitScale = 1f;
		on.Stretch = new Vector3( guess, guess, guess );
		on.Base = on.Rest.Rotation * (lands - made * guess);
		on.Rounds = 0;
		return true;
	}

	// Fits the citizen's skin points (_skinPoints) onto <paramref name="skin"/> (your body's), carried as the item is:
	// each round a least-squares step for the item's move and its size along each of its own directions (each point's
	// miss along your skin's normal), the sizes held a little to the guess. RoundsAFrame rounds a call; true once it has
	// settled (or had FitRounds)
	bool Align( PicassoWornCosmetic on, PicassoBodySurface skin, Transform joint )
	{
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var alongX = heading * new Vector3( 1f, 0f, 0f );
		var alongY = heading * new Vector3( 0f, 1f, 0f );
		var alongZ = heading * new Vector3( 0f, 0f, 1f );
		var count = _skinPoints.Count;
		if ( count == 0 ) return true;

		var settled = false;
		for ( int round = 0; round < RoundsAFrame && !settled; round++ )
		{
			on.Rounds++;
			for ( int k = 0; k < 36; k++ ) _matrix[k] = 0f;
			for ( int k = 0; k < 6; k++ ) _values[k] = 0f;

			var sizes = on.Stretch;
			var pivot = joint.Position + heading * on.Base;
			var total = 0f;
			for ( int i = 0; i < count; i++ )
			{
				var reach = _skinPoints[i] - on.Rest.Position;
				var miss = skin.Distance( pivot + heading * Times( reach, sizes ) );
				if ( !skin.LastFound ) continue;
				var normal = skin.LastNormal;
				// How the miss changes: with a move, along the normal; with a size, along that direction's share of the reach
				_row[0] = normal.x;
				_row[1] = normal.y;
				_row[2] = normal.z;
				_row[3] = Vector3.Dot( normal, alongX ) * reach.x;
				_row[4] = Vector3.Dot( normal, alongY ) * reach.y;
				_row[5] = Vector3.Dot( normal, alongZ ) * reach.z;
				Gather( miss, _skinWeights[i] );
				total += _skinWeights[i];
			}

			// Moves held a little still, sizes held to the guess (a reach of about four inches)
			var still = 0.01f * total;
			_matrix[0] += still;
			_matrix[7] += still;
			_matrix[14] += still;
			var hold = SizeHold * total * 16f;
			_matrix[21] += hold;
			_matrix[28] += hold;
			_matrix[35] += hold;
			_values[3] += hold * (on.Guess - sizes.x);
			_values[4] += hold * (on.Guess - sizes.y);
			_values[5] += hold * (on.Guess - sizes.z);
			if ( !_fit.Solve( _matrix, _values, 6 ) )
			{
				settled = true;
				break;
			}

			var move = new Vector3( _values[0], _values[1], _values[2] );
			if ( move.Length > MostStep ) move = move.Normal * MostStep;
			var growX = Math.Clamp( _values[3], -MostSizeStep, MostSizeStep );
			var growY = Math.Clamp( _values[4], -MostSizeStep, MostSizeStep );
			var growZ = Math.Clamp( _values[5], -MostSizeStep, MostSizeStep );
			on.Base += heading.Inverse * move;
			on.Stretch = new Vector3(
				Math.Clamp( sizes.x + growX, LeastCarry, MostCarry ),
				Math.Clamp( sizes.y + growY, LeastCarry, MostCarry ),
				Math.Clamp( sizes.z + growZ, LeastCarry, MostCarry ) );
			var grew = MathF.Max( MathF.Abs( growX ), MathF.Max( MathF.Abs( growY ), MathF.Abs( growZ ) ) );
			settled = (move.Length < 0.005f && grew < 0.001f) || on.Rounds >= FitRounds;
		}
		return settled;
	}

	// Adds one point's row (_row) to the least-squares step, counted <paramref name="weight"/> times
	void Gather( float miss, float weight )
	{
		for ( int r = 0; r < 6; r++ )
		{
			var weighted = weight * _row[r];
			for ( int k = 0; k < 6; k++ ) _matrix[r * 6 + k] += weighted * _row[k];
			_values[r] -= weighted * miss;
		}
	}

	// The first of <paramref name="names"/> the model has as a bone, or ""
	static string FindBone( Model model, string[] names )
	{
		foreach ( var name in names )
			if ( model.Bones.GetBone( name ) is not null ) return name;
		return "";
	}

	// Bounds the settings, then auto-fits, in the body's model space at its bind pose: fitted onto you, moved, turned and
	// sized as set, it is pushed back out along the way it lies from its part until nothing sinks under your skin deeper
	// than it sat as fitted
	void Refit( PicassoWornCosmetic on )
	{
		var c = on.Cosmetic;
		_rules.Bound( c, on.PartSize, on.ItemSize, on.FitScale );
		on.FitFound();
		on.Fit = on.Base;
		on.Swell = 1f;
		var skin = _shape.SurfaceOf( _body.Model, on.Bone, _groups );
		if ( skin is null ) return;
		var next = NextSkin( on );

		var joint = Joint( _body.Model, on.Bone );
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var scale = on.Stretch * (c.Scale * on.FitScale);
		var turned = heading * Rotation.From( c.Pitch, c.Yaw, c.Roll );
		var origin = joint.Position + heading * (on.Base + new Vector3( c.Forward, c.Left, c.Up )) - turned * Times( on.Rest.Position, scale );
		_placed.Clear();
		foreach ( var point in PointsOf( on ) ) _placed.Add( origin + turned * Times( point, scale ) );

		// Each point may sink as deep as it was made to (at least the clearance): a stud through the ear, a hat's hidden
		// inside, but not the rest of the hat. A carried item first swells round its part's middle, up to MostSwell, so its
		// sides, crown and cheeks clear the skin together; whatever still sinks is pushed out along the way it lies
		var part = _shape.VolumeOf( _body.Model, on.Bone );
		var middle = part is not null ? part.Middle : joint.Position;
		var swell = 1f;
		for ( int round = 0; round < PushRounds && on.Carried; round++ )
		{
			var need = 0f;
			for ( int i = 0; i < _placed.Count; i++ )
			{
				var reach = (_placed[i] - middle) * swell;
				var depth = DepthAt( skin, next, middle + reach );
				if ( depth <= Allowed( on, i ) ) continue;
				// How fast swelling lifts this point off the skin: little where the skin faces across the line from the middle
				var lift = Vector3.Dot( _out, reach ) / swell;
				if ( lift < LeastLift ) continue;
				need = MathF.Max( need, (depth - Allowed( on, i )) / lift );
			}
			if ( need < 0.002f ) break;
			swell = MathF.Min( swell + need, MostSwell );
		}
		for ( int i = 0; i < _placed.Count; i++ ) _placed[i] = middle + (_placed[i] - middle) * swell;
		on.Swell = swell;
		on.SwellAbout = heading.Inverse * (middle - joint.Position);

		// Each round, the push that clears the deepest point, measured along the skin's slope there
		var away = heading * on.Outward;
		var push = 0f;
		for ( int round = 0; round < PushRounds; round++ )
		{
			var shift = away * push;
			var need = 0f;
			for ( int i = 0; i < _placed.Count; i++ )
			{
				var depth = DepthAt( skin, next, _placed[i] + shift );
				if ( depth <= Allowed( on, i ) ) continue;
				var slope = MathF.Max( Vector3.Dot( _out, away ), LeastSlope );
				need = MathF.Max( need, (depth - Allowed( on, i )) / slope );
			}
			if ( need < 0.01f ) break;
			push = MathF.Min( push + need, on.PartSize );
		}
		on.Fit = on.Base + heading.Inverse * (away * push);
	}

	// How deep point <paramref name="index"/> of the item may sink: as deep as it was made to, at least the clearance
	static float Allowed( PicassoWornCosmetic on, int index )
	{
		var made = index < on.MadeDepths.Count ? on.MadeDepths[index] : 0f;
		return MathF.Max( made, PicassoCosmeticFit.Clearance );
	}

	// Notes how deep each laid point (_placed) sinks into <paramref name="skin"/> (and <paramref name="next"/>, the skin
	// round the joint next to it)
	void NoteDepths( PicassoWornCosmetic on, PicassoBodySurface skin, PicassoBodySurface next )
	{
		on.MadeDepths.Clear();
		for ( int i = 0; i < _placed.Count; i++ ) on.MadeDepths.Add( skin is not null ? DepthAt( skin, next, _placed[i] ) : 0f );
	}

	// The skin round the joint next to the item's (your body's), or null; notes the item's joint and the way to that one
	// for DepthAt
	PicassoBodySurface NextSkin( PicassoWornCosmetic on )
	{
		if ( on.NextBone == "" ) return null;
		_joint = Joint( _body.Model, on.Bone ).Position;
		_toward = Joint( _body.Model, on.NextBone ).Position - _joint;
		return _shape.SurfaceOf( _body.Model, on.NextBone, _groups );
	}

	// How deep <paramref name="point"/> sinks into <paramref name="skin"/>, or into <paramref name="next"/> (the skin round
	// the joint next to the item's, from NextSkin) where that is deeper: tested only on that joint's side, the far skin
	// read across the whole head costing a frame's budget. The way out of the deeper one is left in _out
	float DepthAt( PicassoBodySurface skin, PicassoBodySurface next, Vector3 point )
	{
		var depth = -skin.Distance( point );
		_out = skin.LastNormal;
		if ( next is null || Vector3.Dot( point - _joint, _toward ) <= 0f ) return depth;
		var other = -next.Distance( point );
		if ( other <= depth ) return depth;
		_out = next.LastNormal;
		return other;
	}

	// The item's vertices that its triangles use (most detailed level only; a model may carry stray vertices no triangle
	// uses: the human beanie has one inside the skull, which read as the beanie sunk 3" in), at most MostPoints of them,
	// evenly spread
	List<Vector3> PointsOf( PicassoWornCosmetic on )
	{
		var path = on.Model.ResourcePath ?? on.Item.Model;
		if ( _points.ContainsKey( path ) ) return _points[path];

		var vertices = on.Model.GetVertices();
		var indices = on.Model.GetIndices();
		var used = new bool[vertices.Length];
		var count = 0;
		for ( int i = 0; i < indices.Length; i++ )
		{
			var v = (int)indices[i];
			if ( v >= used.Length || used[v] ) continue;
			used[v] = true;
			count++;
		}

		var points = new List<Vector3>();
		var step = Math.Max( 1, count / MostPoints );
		var seen = 0;
		for ( int v = 0; v < vertices.Length; v++ )
		{
			if ( !used[v] ) continue;
			if ( seen++ % step == 0 ) points.Add( vertices[v].Position );
		}
		_points[path] = points;
		return points;
	}

	// A pinned item to fit again (another head): hidden until it is
	void Unfit( PicassoWornCosmetic on )
	{
		if ( !on.Pinned || on.Renderer is null || !on.Renderer.IsValid() ) return;
		on.Fitted = false;
		on.Rounds = -1;
		on.Renderer.Enabled = false;
		on.FitLost();
	}

	// On its joint as it is posed now, as Refit found it (placed, swollen round its part's middle, pushed out), or
	// placed freely (your move, turn and size alone, at the shape it was made); notes where it is for the gizmo
	void Place( PicassoWornCosmetic on )
	{
		var c = on.Cosmetic;
		var joint = _body.SceneModel.GetBoneWorldTransform( on.Bone );
		var size = _body.WorldScale.x;
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var turned = heading * Rotation.From( c.Pitch, c.Yaw, c.Roll );
		var moved = new Vector3( c.Forward, c.Left, c.Up );
		var scale = c.Free ? Vector3.One * (c.Scale * size) : on.Stretch * (c.Scale * on.FitScale * size * on.Swell);
		var pivot = joint.Position + heading * ((c.Free ? moved : moved + on.Base) * size);
		if ( !c.Free )
		{
			var middle = joint.Position + heading * (on.SwellAbout * size);
			var push = heading * ((on.Fit - on.Base) * size);
			pivot = middle + (pivot - middle) * on.Swell + push;
		}
		on.Object.WorldTransform = new Transform( pivot - turned * Times( on.Rest.Position, scale ), turned, scale );
		on.Heading = heading;
		on.Pivot = pivot;
		on.Centre = on.Renderer.Bounds.Center;
	}
}
