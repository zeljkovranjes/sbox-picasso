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
/// Racks share what they read from models: bodies and their skins (<see cref="PicassoBodyShape"/>, the citizen's too)
/// and items' points and parts (<see cref="PicassoCosmeticShapes"/>).
/// </summary>
public sealed class PicassoCosmeticRack
{
	const string ClothingTag = "clothing";
	const string FirstPersonHiddenTag = "firstperson-hidden";
	// Carrying an item from the citizen: rounds of the least-squares step and the most of the citizen's skin points a
	// round fits
	const int FitRounds = 20;
	const int MostSkinPoints = 300;
	// A frame's auto-fit work, in skin points compared (see PicassoBodySurface.LastCost). Measured in play on the
	// skeleton's neck (2026-11-29): about 73 script instructions each, a lookup's own cells as ~25 more, so 55,000 are
	// some 4M of the 10M a frame's scripts get. Fitting rounds, depths and push-out rounds stop there and go on next
	// frame. A fitting round's least-squares sums cost about AlignPointCost more a point
	const int WorkAFrame = 55000;
	const int AlignPointCost = 14;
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
	// About 2 px at 1080p (HighlightOutline's Width is ~15 px per unit there); the hovered item's about 1 px, fainter
	const float OutlineWidth = 0.14f;
	const float HoverWidth = 0.07f;
	Color _hoverColour = new Color( 1f, 1f, 1f, 0.45f );
	const string TintAttribute = "g_vColorTint";
	// The skin parts of clothes (and the body), as the engine flags their materials; a tinted garment's skin is kept as the
	// body's through it, put on again every KeepSkinSeconds (Customize letting go of a piece clears the same target)
	const string SkinTarget = "skin";
	const float KeepSkinSeconds = 1f;
	// How fast a lit part pulses, and the colour it pulses towards
	const float LitSpeed = 5f;
	// The looks of a painted item of several materials kept made (lighting a part and back again goes back and forth)
	const int MostLooks = 2;
	Color _litColour = new Color( 0.55f, 0.55f, 0.55f );
	PicassoFinishes _finishes = new PicassoFinishes();
	PicassoFaceColours _colours = new PicassoFaceColours();
	// Each item model's triangles by part, for picking a part on the item
	Dictionary<string, PicassoCosmeticMesh> _meshes = new Dictionary<string, PicassoCosmeticMesh>();
	// Reads and writes brush-stroke code, to leave hidden parts' strokes out
	PicassoItemSkinSource _strokeCode = new PicassoItemSkinSource();

	PicassoCosmeticRules _rules;
	PicassoCosmeticCatalog _catalog;
	PicassoBodyShape _shape;
	PicassoCosmeticShapes _shapes;
	PicassoCosmeticFit _fit = new PicassoCosmeticFit();
	Model _citizen;
	SkinnedModelRenderer _body;
	// The body's model the items were built and fitted for: another model on the same body builds them afresh
	Model _bodyModel;
	// The body's skin (material group) last seen, and whether it is a woman's: the human citizen is one model whose sex is
	// a skin, and a change of sex wears the other version of each item (built afresh)
	string _skinGroup = "";
	bool _female;
	// The body groups shown when the worn items were fitted: another head (Customize) fits them again
	ulong _groups;
	// Every body group of the citizen (it has one head); a field: host constants can't start a script constant
	ulong _everyGroup = ulong.MaxValue;
	List<PicassoWornCosmetic> _worn = new List<PicassoWornCosmetic>();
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
	int _hovered = -1;
	HighlightOutline _hover;
	// This frame's auto-fit work so far (see WorkAFrame)
	int _spent;
	// Work going on over frames, and whose: the depths being noted (on the item's MadeDepths), the skin points carried
	// (_skinPoints), the fitting round being gathered (in _matrix and _values: how far, and its weights' sum), and the
	// push-out being found (its points, which rounds, how far, and the swell and push so far)
	PicassoWornCosmetic _depthsFor;
	PicassoWornCosmetic _skinFor;
	PicassoWornCosmetic _roundFor;
	int _roundAt;
	float _roundTotal;
	PicassoWornCosmetic _refitFor;
	List<Vector3> _refitPlaced = new List<Vector3>();
	bool _refitSwelling;
	int _refitRound;
	int _refitAt;
	float _refitNeed;
	float _refitSwell;
	float _refitPush;

	public PicassoCosmeticRack( PicassoCosmeticRules rules, PicassoCosmeticCatalog catalog, PicassoBodyShape shape, PicassoCosmeticShapes shapes )
	{
		_rules = rules;
		_catalog = catalog;
		_shape = shape;
		_shapes = shapes;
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
			_skinGroup = body.MaterialGroup ?? "";
			_female = _rules.IsFemaleBody( _bodyModel.ResourcePath, _skinGroup );
		}
		// Another skin: rebuilt only when it is the other sex's (worn items have versions made for each)
		if ( (body.MaterialGroup ?? "") != _skinGroup )
		{
			_skinGroup = body.MaterialGroup ?? "";
			var female = _rules.IsFemaleBody( _bodyModel.ResourcePath, _skinGroup );
			if ( female != _female )
			{
				_female = female;
				Clear();
			}
		}
		// The body's measure and skins are kept while someone shown wears it
		_shape.Touch( _bodyModel );

		if ( !Matches( worn ) ) Rebuild( worn );
		if ( body.BodyGroups != _groups )
		{
			_groups = body.BodyGroups;
			foreach ( var on in _worn ) Unfit( on );
		}
		// The game's own garments on the body that cover a part (the avatar's trousers, not worn as Picasso's): underwear
		// of Picasso's under them hides too. Found again when they change
		var outside = Wardrobe is null ? 0 : Wardrobe.CoveringOutside( worn );
		if ( outside != _outside )
		{
			_outside = outside;
			_coverDirty = true;
		}
		Cover();

		// Fitting an item costs a pass over a body's skin or a few hundred skin tests, and so does pushing it out of your
		// skin: one of those a frame (at most WorkAFrame of skin tests, the rest next frame), the rest wait their turn (an
		// item shows once it has been pushed out)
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
			// Clothes placed freely ride a bone, and follow the body again once not: built again the other way
			else if ( on.Item is not null && on.Joint != _rules.JointFor( on.Item.Joint, worn[i].Free ) ) on = BuildAgain( i, worn[i] );
			if ( on.Object is null || !on.Object.IsValid() ) continue;

			// Placed freely, or on a joint auto-fit doesn't know (wristwear): shown at once, no fit waited for; your own
			// items auto-fit knows are still fitted in the background, so turning auto-fit back on keeps them where they are
			var free = on.Pinned && (worn[i].Free || !on.Fits);
			if ( on.Pinned && !on.Fitted && !free )
			{
				if ( busy ) continue;
				busy = true;
				_spent = 0;
				FitStep( on );
				continue;
			}
			if ( free && !on.Fitted && !busy && Player is null )
			{
				busy = true;
				_spent = 0;
				FitStep( on );
			}

			if ( !Skin( on ) ) Colour( on );
			Strokes( on );
			// Clothes that follow the body: shown unless a garment worn over them covers them (see Cover)
			if ( !on.Pinned )
			{
				if ( on.Renderer.Enabled == on.Covered ) on.Renderer.Enabled = !on.Covered;
				continue;
			}

			if ( free )
			{
				if ( !on.FitIsCurrent() )
				{
					_rules.BoundFree( on.Cosmetic );
					on.FitFound();
				}
			}
			else if ( !on.FitIsCurrent() || _refitFor == on )
			{
				var done = false;
				if ( !busy )
				{
					busy = true;
					_spent = 0;
					done = Refit( on );
				}
				// Pushed out over a few frames on a dense skin, or waiting its turn: an item not shown yet waits for it, one
				// shown rides its joint with its last push until then
				if ( !done && !on.Renderer.Enabled ) continue;
			}
			Place( on );
			if ( !on.Renderer.Enabled ) on.Renderer.Enabled = true;
			Follow( on );
		}
		return busy;
	}

	/// <summary>
	/// Whether something shown on the body covers its mouth and jaw now: an item of the rack's (a balaclava, a gas mask),
	/// or the game's own garment (see <see cref="PicassoAvatarWardrobe.CoveringOutside"/>). The face's mouth shapes are held
	/// still under it (see PicassoDresserMouth): no model of those has the face's shapes, so an open mouth would come
	/// through. No allocation.
	/// </summary>
	public bool MouthCovered
	{
		get
		{
			if ( (_outside & PicassoCosmeticRules.Mouth) != 0 ) return true;
			for ( int i = 0; i < _worn.Count; i++ )
			{
				var on = _worn[i];
				if ( !on.Muffles || on.Object is null || !on.Object.IsValid() || !on.Object.Active ) continue;
				if ( on.Renderer is not null && on.Renderer.IsValid() && on.Renderer.Enabled ) return true;
			}
			return false;
		}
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
			// The skin draws from the model as made, its skin parts as the body's
			LetSkinGo( on );
			on.Renderer.MaterialOverride = null;
			on.Renderer.Model = on.Model;
			on.Skin = Player is null ? weapons.NewDresser() : weapons.NewRemoteDresser( Player );
			on.Skin.Rigid = on.Pinned;
		}
		var shown = SkinWithHidden( on, source );
		on.Skin.Show( on.Renderer, weapons.LookFor( shown ), shown, weapons.FinishesVersion );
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
		code = StrokesWithoutHidden( on, code, weapons );
		on.Strokes.Show( on.Renderer, on.Model, code == "" ? null : weapons.LookFor( code ), code, on.Pinned, null );
	}

	// Its hidden parts as a number, to know when they change. No allocation
	static int HiddenHash( PicassoCosmetic c )
	{
		var hash = 17;
		var hidden = c.HiddenParts;
		if ( hidden is null ) return hash;
		var count = Math.Min( hidden.Count, PicassoCosmetic.MostHidden );
		for ( int i = 0; i < count; i++ ) hash = hash * 31 + (hidden[i] ?? "").GetHashCode();
		return hash;
	}

	// The skin's code with each of the item's hidden parts hidden too (the skin then draws it part by part, those parts
	// left out), once the skin's shape of the item is read; made again only when the code or the hidden parts change
	string SkinWithHidden( PicassoWornCosmetic on, string source )
	{
		var shape = on.Skin.Shape;
		if ( !on.HidingParts() || shape is null || !shape.Ready )
		{
			on.SkinFrom = "";
			on.SkinShown = "";
			return source;
		}
		var hash = HiddenHash( on.Cosmetic );
		if ( on.SkinFrom == source && on.SkinHash == hash && on.SkinShown != "" ) return on.SkinShown;

		var text = source;
		foreach ( var part in shape.Parts )
			if ( on.HidesShapePart( part ) && part.Name.IndexOf( '"' ) < 0 && part.Name.IndexOf( '\\' ) < 0 )
				text += "\nPart( \"" + part.Name + "\" ).Hidden = true;";
		on.SkinFrom = source;
		on.SkinHash = hash;
		on.SkinShown = text;
		return text;
	}

	// The brush strokes without those on hidden parts (they would float where the part was), once the item's shape is
	// read; made again only when the code or the hidden parts change
	string StrokesWithoutHidden( PicassoWornCosmetic on, string code, PicassoWeaponSystem weapons )
	{
		if ( code == "" || !on.HidingParts() ) return code;
		var shape = weapons.Shapes.Of( on.Model );
		if ( shape is null || !shape.Ready ) return code;
		var hash = HiddenHash( on.Cosmetic );
		if ( on.StrokesFrom == code && on.StrokesHash == hash ) return on.StrokesShown;

		var look = _strokeCode.Read( code );
		for ( int i = look.Parts.Count - 1; i >= 0; i-- )
		{
			var at = shape.IndexOf( look.Parts[i].Name );
			if ( at >= 0 && on.HidesShapePart( shape.Parts[at] ) ) look.Parts.RemoveAt( i );
		}
		on.StrokesFrom = code;
		on.StrokesHash = hash;
		on.StrokesShown = _strokeCode.Write( look );
		return on.StrokesShown;
	}

	// Each part in its colour (its own, else the whole item's), the lit one pulsing; a part with no colour shows as made;
	// a hidden part (a rigid item of several materials) is left out. Colours and the pulse change the parts' materials in
	// place; the item is put together again only when what a part shows changes (a finish, its colour put on or taken
	// off, lit or not, hidden or not)
	void Colour( PicassoWornCosmetic on )
	{
		var c = on.Cosmetic;
		if ( !on.PartsColour )
		{
			Tint( on, c.Paint );
			return;
		}

		var hiding = on.HidingParts();
		var showing = "";
		for ( int i = 0; i < on.Materials.Count; i++ )
		{
			var name = on.Materials[i];
			var hidden = hiding && c.Hides( name );
			on.Hidden[i] = hidden;
			if ( hidden )
			{
				on.Shown[i] = on.Originals[i];
				showing += "|-";
				continue;
			}
			if ( on.Lit != "" && on.Lit == name )
			{
				on.Shown[i] = Light( on, i );
				// Which lit material: a look kept made shows the one it was made with
				showing += "|lit" + on.LitVersion;
				continue;
			}

			// Skin the item brings (a T-shirt's arms placed freely) takes only a colour given to it, not the whole item's
			var paint = on.SkinPart[i] ? c.FindPart( name ) : c.PaintOf( name );
			if ( paint is null || !paint.IsSet() )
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
		// Every part as made: nothing but the separators
		var asMade = showing.Replace( "|", "" ) == "";
		Model parted = null;
		if ( !asMade && on.Materials.Count != 1 )
		{
			// Its parts are read a share a frame on first need: until then it shows as it did
			parted = Parted( on, showing );
			if ( parted is null ) return;
		}
		on.Showing = showing;
		ShowParts( on, asMade, parted );
	}

	// The item as its parts show now: one material through the renderer's override; several (a pinned item) as a copy of
	// its model made with each part's material (<paramref name="parted"/>), or the model itself while every part shows as
	// made. The avatar's colour (an avatar item's) only tints it as made: a colour you gave it shows as given
	void ShowParts( PicassoWornCosmetic on, bool asMade, Model parted )
	{
		on.Renderer.Tint = asMade ? on.BaseTint : Color.White;
		if ( on.Materials.Count == 1 )
		{
			on.Renderer.MaterialOverride = asMade ? null : on.Shown[0];
			return;
		}

		on.Renderer.Model = asMade ? on.Model : parted;
	}

	// A copy of the item's model, its most detailed level only, each part (draw call) a mesh with the part's material in
	// <paramref name="showing"/>, hidden parts left out (see PicassoCosmeticGeometry, read once per model for every rack).
	// The last few looks are kept made; null while the model's parts are still being read
	Model Parted( PicassoWornCosmetic on, string showing )
	{
		var at = on.Looks.IndexOf( showing );
		if ( at >= 0 ) return on.LookModels[at];

		var parts = _shapes.PartsOf( PathOf( on ), on.Model );
		if ( parts is null ) return null;
		var model = parts.Make( on.Materials, on.Shown, on.Hidden, on.Model.Bounds );
		if ( on.LookModels is null ) on.LookModels = new List<Model>();
		if ( on.Looks.Count >= MostLooks )
		{
			on.Looks.RemoveAt( 0 );
			on.LookModels.RemoveAt( 0 );
		}
		on.Looks.Add( showing );
		on.LookModels.Add( model );
		return model;
	}

	// The item's model's path, what is read from it is kept by
	static string PathOf( PicassoWornCosmetic on ) => on.Model.ResourcePath ?? on.Item.Model;

	// Clothes with several materials bend with the body and can't be put together again: one tint over all of them, the
	// renderer's own (as the game tints clothing). A per-object g_vColorTint attribute changed nothing: clothing materials
	// keep their own. The skin such clothes bring (a T-shirt's arms, boxers' legs) would take the tint too, so while it
	// shows its own colour that skin wears the body's skin made brighter by as much as the tint darkens it (see
	// KeepSkin). Set only when it changes; nothing allocated after the first colour
	void Tint( PicassoWornCosmetic on, PicassoPaint paint )
	{
		var set = paint.IsSet();
		var tint = set ? _colours.Of( null, paint.Hue, paint.Tint ) : on.BaseTint;
		var now = on.Renderer.Tint;
		if ( now.r != tint.r || now.g != tint.g || now.b != tint.b || now.a != tint.a ) on.Renderer.Tint = tint;
		if ( set && on.CarriesSkin ) KeepSkin( on, tint );
		else LetSkinGo( on );
	}

	// A colour multiplies the whole renderer; the skin shader also multiplies its material's g_vColorTint, which takes
	// the colour gamma-encoded (checked in play: 1/tint over-brightened, (1/tint)^(1/2.2) gave the body's own skin).
	// The skin parts are reached through the scene object's attribute override ("skin", 0): it outranks the renderer's
	// "skin" target (the body's skin, Customize's piece paint), which stays in place for when the colour goes. What they
	// wear: Customize's paint of the piece the garment brings (its legs or chest, made as Customize makes it), else the
	// body's skin. A scene object made again (the renderer re-enabled) drops it: put on again then
	void KeepSkin( PicassoWornCosmetic on, Color tint )
	{
		var so = on.Renderer.SceneObject;
		if ( so is null || Wardrobe is null ) return;
		var skin = Wardrobe.Skin;
		if ( skin is null ) return;

		var piece = PieceOver( on );
		Material shown = null;
		var under = Color.White;
		if ( piece is not null )
		{
			if ( on.SkinPiece is null ) on.SkinPiece = new PicassoPaintMaterial();
			var group = _body.MaterialGroup ?? "";
			if ( on.SkinPiece.Stale( piece, -1, group ) ) on.SkinPiece.Make( piece, -1, group, skin, _finishes );
			on.SkinPiece.Colour( piece, _finishes, _colours );
			shown = on.SkinPiece.Made;
			under = on.SkinPiece.Tint;
		}
		else
		{
			if ( on.SkinKept is null ) on.SkinKept = skin.CreateCopy();
			shown = on.SkinKept;
		}
		if ( shown is null ) return;

		// The paint's own colour, brightened by as much as the garment's colour darkens it (a moving paint sets its own
		// colour as it moves: set again every frame then)
		var want = new Color( under.r * Undo( tint.r ), under.g * Undo( tint.g ), under.b * Undo( tint.b ), 1f );
		var was = on.SkinKeptFor;
		var moving = piece is not null && (piece.Motion ?? "") != "";
		if ( moving || shown != on.SkinKeptMaterial || was.r != want.r || was.g != want.g || was.b != want.b )
		{
			on.SkinKeptFor = want;
			shown.Set( TintAttribute, want );
		}
		if ( shown == on.SkinKeptMaterial && on.SkinKeptOn == so && RealTime.Now - on.SkinKeptAt < KeepSkinSeconds ) return;
		so.SetMaterialOverride( shown, SkinTarget, 0 );
		on.SkinKeptMaterial = shown;
		on.SkinKeptOn = so;
		on.SkinKeptAt = RealTime.Now;
	}

	// The body pieces whose paint Customize puts on skin clothing brings (as PicassoPiecePaint: the legs and the chest),
	// and the bones inside each, read once
	List<string> _pieceKeys;
	List<string[]> _pieceBones;

	// Customize's paint of the piece whose skin <paramref name="on"/> brings (a bone of it inside the garment, as
	// Customize finds the clothing it paints), or null. No allocation once the pieces are read
	PicassoPaint PieceOver( PicassoWornCosmetic on )
	{
		if ( Look is null ) return null;
		if ( _pieceKeys is null )
		{
			_pieceKeys = new List<string>();
			_pieceBones = new List<string[]>();
			foreach ( var part in new PicassoCalloutParts().All )
			{
				if ( (part.Paint != "legs" && part.Paint != "chest") || _pieceKeys.Contains( part.Paint ) ) continue;
				var bones = new List<string>();
				bones.AddRange( part.Points );
				bones.AddRange( part.MirrorPoints );
				_pieceKeys.Add( part.Paint );
				_pieceBones.Add( bones.ToArray() );
			}
		}
		for ( int p = 0; p < _pieceKeys.Count; p++ )
		{
			var paint = Look.FindPaint( _pieceKeys[p] );
			if ( paint is null || !paint.IsSet() ) continue;
			var bone = FindBone( _body.Model, _pieceBones[p] );
			if ( bone == "" ) continue;
			if ( on.Renderer.Bounds.Contains( _body.SceneModel.GetBoneWorldTransform( bone ).Position ) ) return paint;
		}
		return null;
	}

	/// <summary>The look on the body it dresses (Customize's paint), set before each <see cref="Apply"/>; null for none.</summary>
	public PicassoLook Look { get; set; }

	// The material factor that cancels a tint channel (gamma-encoded; a black channel can't be cancelled, only lifted)
	static float Undo( float channel ) => MathF.Pow( 1f / MathF.Max( channel, 0.02f ), 1f / 2.2f );

	// The skin parts back to what the renderer gives them (the body's skin, or Customize's piece paint)
	void LetSkinGo( PicassoWornCosmetic on )
	{
		if ( on.SkinKeptOn is null ) return;
		var so = on.Renderer is not null && on.Renderer.IsValid() ? on.Renderer.SceneObject : null;
		if ( so is not null && so == on.SkinKeptOn ) so.SetMaterialOverride( null, SkinTarget, 0 );
		on.SkinKeptOn = null;
		on.SkinKeptMaterial = null;
	}

	// Part <paramref name="index"/> lit: a copy of its own material, pulsing towards yellow
	Material Light( PicassoWornCosmetic on, int index )
	{
		if ( on.LitMaterial is null || on.LitFor != on.Lit )
		{
			on.LitMaterial = on.Originals[index].CreateCopy();
			on.LitFor = on.Lit;
			on.LitVersion++;
		}

		var pulse = 0.35f + 0.35f * MathF.Sin( RealTime.Now * LitSpeed );
		on.LitMaterial.Set( TintAttribute, Color.Lerp( Color.White, _litColour, pulse ) );
		return on.LitMaterial;
	}

	/// <summary>
	/// The part of the cosmetic at <paramref name="index"/> that <paramref name="ray"/> (in the world) meets, or "" when
	/// it misses the item; a hidden part isn't there (the ray goes on to what is behind it). Pinned items only: clothes
	/// bend with the body, away from their model's own shape.
	/// </summary>
	public string PartAt( int index, Ray ray )
	{
		var on = At( index );
		if ( on is null || !on.Pinned || !on.Placed || on.Object is null || !on.Object.IsValid() || on.Model is null ) return "";

		var path = PathOf( on );
		if ( !_meshes.ContainsKey( path ) ) _meshes[path] = new PicassoCosmeticMesh( on.Model );

		var at = on.Object.WorldTransform;
		var from = at.Rotation.Inverse * (ray.Position - at.Position) / at.UniformScale;
		var along = at.Rotation.Inverse * ray.Forward;
		return _meshes[path].PartAt( from, along, on.HidingParts() ? on.Cosmetic : null );
	}

	/// <summary>Outlines the cosmetic at <paramref name="index"/> (-1 for none): the picked one, full white.</summary>
	public void Outline( int index )
	{
		var target = Outlinable( index );
		if ( target == _outlined && (target < 0 || (_outline is not null && _outline.IsValid())) ) return;
		_outline = Mark( target, _outline, Color.White, OutlineWidth );
		_outlined = target;
	}

	/// <summary>Outlines the cosmetic under the mouse (-1 for none), fainter: what a click would pick (never the picked one).</summary>
	public void Hover( int index )
	{
		var target = index == _outlined ? -1 : Outlinable( index );
		if ( target == _hovered && (target < 0 || (_hover is not null && _hover.IsValid())) ) return;
		_hover = Mark( target, _hover, _hoverColour, HoverWidth );
		_hovered = target;
	}

	// <paramref name="index"/> when that cosmetic has an object to outline, else -1
	int Outlinable( int index )
	{
		var on = At( index );
		return on is not null && on.Object is not null && on.Object.IsValid() ? index : -1;
	}

	// <paramref name="outline"/> let go and a new one made on the cosmetic at <paramref name="target"/> (null for -1)
	HighlightOutline Mark( int target, HighlightOutline outline, Color colour, float width )
	{
		if ( outline is not null && outline.IsValid() ) outline.Destroy();
		if ( target < 0 ) return null;
		var made = At( target ).Object.Components.Create<HighlightOutline>();
		made.Color = colour;
		made.Width = width;
		return made;
	}

	/// <summary>
	/// The worn cosmetic <paramref name="ray"/> meets (by its bounds), or -1: what a click on your character picks. Of
	/// several, the smallest: a watch or a hat inside the box of the jacket you wear is what you point at.
	/// </summary>
	public int Hit( Ray ray )
	{
		var found = -1;
		var smallest = float.MaxValue;
		for ( int i = 0; i < _worn.Count; i++ )
		{
			var on = _worn[i];
			if ( on.Renderer is null || !on.Renderer.IsValid() || !on.Renderer.Enabled || !on.Object.Enabled ) continue;

			var box = on.Renderer.Bounds;
			if ( Enters( ray, box ) < 0f ) continue;
			var size = box.Size;
			var volume = MathF.Max( size.x, 0.1f ) * MathF.Max( size.y, 0.1f ) * MathF.Max( size.z, 0.1f );
			if ( volume >= smallest ) continue;
			smallest = volume;
			found = i;
		}
		return found;
	}

	/// <summary>How far along <paramref name="ray"/> it enters <paramref name="box"/>, or -1 when it misses (the slab test).</summary>
	public static float Enters( Ray ray, BBox box )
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
		_hover = null;
		_hovered = -1;
		_depthsFor = null;
		_skinFor = null;
		_roundFor = null;
		_refitFor = null;
		_coverDirty = true;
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

	/// <summary>
	/// Whether <paramref name="worn"/> is on, all of it: built for these items, and every item that could be built shown
	/// (fitted or placed); one the catalog lacks here counts as on (it shows nothing). For a picture taken once it is.
	/// </summary>
	public bool Dressed( List<PicassoCosmetic> worn )
	{
		if ( !Matches( worn ) ) return false;
		foreach ( var on in _worn )
			if ( on.Object is not null && on.Object.IsValid() && on.Renderer is not null && on.Renderer.IsValid() && !on.Renderer.Enabled && !on.Covered ) return false;
		return true;
	}

	// Clothes that follow the body and can't be worn together as the game dresses them (their body slots overlap:
	// Clothing.CanBeWornWith, as ClothingContainer.Add takes the other off) both stay worn, but only the one on top shows:
	// underwear goes under anything else, else the one taking fewer slots, else the one put on first (the game keeps the
	// newest). And underwear (by category, or by name when a Workshop item leaves its category unset: "Y Front Pants")
	// hides while anything covers its part, Picasso's or the game's own garment (_outside): trousers, jeans, a skirt or a
	// dress over the hips, a top over a bra. Boxers under jeans hide while the jeans are worn and show again once they
	// come off. Found again only when what is built, or the game's garments, change
	bool _coverDirty = true;
	int _outside;

	/// <summary>The parts (<see cref="PicassoCosmeticRules.Hips"/>, <see cref="PicassoCosmeticRules.Chest"/>) Picasso's clothes cover now: the game's own underwear under them hides too.</summary>
	public int CoverParts { get; private set; }

	void Cover()
	{
		if ( !_coverDirty ) return;
		_coverDirty = false;
		foreach ( var on in _worn ) on.Covered = false;
		for ( int i = 0; i < _worn.Count; i++ )
		{
			var a = _worn[i];
			if ( !Layered( a ) ) continue;
			for ( int j = i + 1; j < _worn.Count; j++ )
			{
				var b = _worn[j];
				if ( !Layered( b ) || a.Clothing.CanBeWornWith( b.Clothing ) ) continue;
				if ( Under( a, b ) ) a.Covered = true;
				else b.Covered = true;
			}
		}

		var parts = 0;
		foreach ( var on in _worn )
			if ( OnBody( on ) && on.UnderPart == 0 ) parts |= on.CoverParts;
		CoverParts = parts;
		var covering = parts | _outside;
		foreach ( var on in _worn )
			if ( OnBody( on ) && (on.UnderPart & covering) != 0 ) on.Covered = true;
	}

	// Whether the item follows the body (not pinned, not placed freely) and is built
	static bool OnBody( PicassoWornCosmetic on ) => on.Joint == "" && on.Object is not null && on.Object.IsValid();

	// Whether the item is clothing that follows the body (not pinned, not placed freely), built
	static bool Layered( PicassoWornCosmetic on ) => on.Clothing is not null && on.Joint == "" && on.Object is not null && on.Object.IsValid();

	// Whether <paramref name="first"/> (put on before <paramref name="then"/>) goes under it
	static bool Under( PicassoWornCosmetic first, PicassoWornCosmetic then )
	{
		var underwear = IsUnderwear( first.Clothing );
		if ( underwear != IsUnderwear( then.Clothing ) ) return underwear;
		var slots = SlotCount( first.Clothing );
		var other = SlotCount( then.Clothing );
		if ( slots != other ) return slots < other;
		return true;
	}

	static bool IsUnderwear( Clothing clothing )
	{
		var category = clothing.Category;
		return category == Clothing.ClothingCategory.Underwear || category == Clothing.ClothingCategory.Underpants || category == Clothing.ClothingCategory.Bra;
	}

	// How many body slots a garment takes, inner and outer
	static int SlotCount( Clothing clothing )
	{
		var bits = (int)clothing.SlotsUnder | (int)clothing.SlotsOver;
		var count = 0;
		while ( bits != 0 )
		{
			count += bits & 1;
			bits >>= 1;
		}
		return count;
	}

	void Rebuild( List<PicassoCosmetic> worn )
	{
		Clear();
		foreach ( var cosmetic in worn ) _worn.Add( Build( cosmetic ) );
	}

	// The item at <paramref name="index"/> made anew: its object was destroyed under it, or it rides another joint now
	// (placed freely or back), when the old object goes with it
	PicassoWornCosmetic BuildAgain( int index, PicassoCosmetic cosmetic )
	{
		var old = _worn[index];
		// Lets its shared skin materials go first
		if ( old.Skin is not null ) old.Skin.Clear();
		if ( old.Strokes is not null ) old.Strokes.Clear();
		if ( old.Object is not null && old.Object.IsValid() ) old.Object.Destroy();
		Forget( old );
		var on = Build( cosmetic );
		_worn[index] = on;
		_coverDirty = true;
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

		// What it rides: its item's joint, or (one that follows the whole body) none, or once placed freely, a bone. Noted
		// before the model loads, so an item whose model won't load isn't built again every frame (see Apply)
		on.Joint = _rules.JointFor( on.Item.Joint, cosmetic.Free );
		// Its body slots and category, as the game's Dresser reads them (what it can be worn with)
		if ( on.Built.EndsWith( ".clothing" ) ) on.Clothing = GameResource.Load<Clothing>( on.Built );
		// Underwear, and what it covers, by category and slots, else by name (Workshop items often leave both unset)
		var category = on.Clothing is not null ? on.Clothing.Category.ToString() : "";
		var slots = on.Clothing is not null ? (int)on.Clothing.SlotsUnder | (int)on.Clothing.SlotsOver : 0;
		var words = on.Built + " " + on.Item.Title;
		on.UnderPart = _rules.UnderwearOf( category, words );
		on.CoverParts = _rules.CoverOf( category, slots, words );
		on.Muffles = _rules.MouthOf( slots, words ) != 0;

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
			on.Hidden.Add( false );
			on.SkinPart.Add( PicassoPaintOverlay.IsSkin( material ) );
		}
		foreach ( var mesh in model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 ) continue;
			foreach ( var call in mesh.DrawCalls )
			{
				var part = call.Material is not null ? call.Material.ResourceName : "";
				if ( part != "" && !on.NearParts.Contains( part ) ) on.NearParts.Add( part );
			}
		}

		if ( on.Joint == "" )
		{
			on.Renderer.BoneMergeTarget = _body;
			// Skin it brings (underwear's legs) in the body's own skin, as the game dresses it; only on items of several
			// materials (one material is coloured through MaterialOverride, which a target override would undo)
			if ( Wardrobe is not null && on.Materials.Count > 1 ) Wardrobe.DressSkin( on.Renderer );
			on.CarriesSkin = on.Materials.Count > 1 && on.SkinPart.Contains( true );
			return on;
		}

		// Pinned: drawn at its rest pose (a bone-merged renderer takes the body's transform and ignores its own, so
		// nothing bone-merged can be moved, turned or sized) and carried by its bone every frame
		on.Renderer.UseAnimGraph = false;
		on.Bone = _rules.PicksNearest( on.Joint ) ? NearestBone( model, on.Joint ) : FindBone( _body.Model, _rules.BonesOf( on.Joint ) );
		on.Fits = _rules.Fits( on.Joint );
		var next = on.Fits ? FindBone( _body.Model, _rules.BonesOf( on.Joint == "head" ? "neck" : "head" ) ) : "";
		on.NextBone = next != on.Bone ? next : "";
		if ( on.Bone == "" )
		{
			// A model without the joint: worn as clothes are
			on.Renderer.BoneMergeTarget = _body;
			on.Fits = false;
			return on;
		}

		var joint = _body.Model.Bones.GetBone( on.Bone ).LocalTransform;
		var own = model.Bones.GetBone( on.Bone );
		// An item without the joint was made in the body's own space, round the body's joint
		on.Rest = own is not null ? own.LocalTransform : joint;
		// The part's size waits for the body to be measured, the first step of fitting (see Sized)
		var size = model.Bounds.Size;
		on.ItemSize = MathF.Max( size.x, MathF.Max( size.y, size.z ) );

		// A joint auto-fit doesn't know (wristwear, clothes placed freely): it sits on its bone as made, at once, nothing
		// carried, swollen or pushed (Base, Fit, Stretch and the sizes stay as they start: none)
		if ( !on.Fits )
		{
			on.Fitted = true;
			return on;
		}

		// Fitted over the next frames (see FitStep), shown once it is: carried from the citizen unless a version made for
		// your body ships
		on.Carried = made == "";
		on.Renderer.Enabled = false;
		return on;
	}

	// The bone of the body an item on <paramref name="joint"/> rides: of the joint's bones (wristwear: either hand), or
	// of every bone a cosmetic may ride (one placed freely), the one nearest the middle of the item's model as made
	// (each bone where the item's own skeleton has it, else where the body's has it); "" when the body has none
	string NearestBone( Model item, string joint )
	{
		var middle = item.Bounds.Center;
		var found = "";
		var nearest = float.MaxValue;
		var any = _rules.AnyBone( joint );
		var bones = _body.Model.Bones.AllBones;
		var names = any ? null : _rules.BonesOf( joint );
		for ( int i = 0; i < bones.Count; i++ )
		{
			var name = bones[i].Name;
			if ( any ? !_rules.Rides( name ) : !Named( names, name ) ) continue;
			var own = item.Bones.GetBone( name );
			var at = own is not null ? own.LocalTransform.Position : bones[i].LocalTransform.Position;
			var distance = (at - middle).LengthSquared;
			if ( distance >= nearest ) continue;
			nearest = distance;
			found = name;
		}
		return found;
	}

	static bool Named( string[] names, string name )
	{
		foreach ( var one in names )
			if ( one == name ) return true;
		return false;
	}

	// The item's version made for the body worn on, or "": the human citizen's (male or female) on a human citizen
	string MadeFor( PicassoCosmeticItem item )
	{
		var body = (_body.Model.ResourcePath ?? "").ToLowerInvariant();
		if ( !body.Contains( "citizen_human" ) ) return "";
		if ( _female && item.HumanFemaleModel != "" ) return item.HumanFemaleModel;
		return item.HumanModel;
	}

	// Whether this frame's auto-fit work is used up (see WorkAFrame)
	bool Spent => _spent >= WorkAFrame;

	// Whether the skin round <paramref name="bone"/> is made (or found missing); else measuring the body or a share of
	// making the skin is this call's work (they are kept per body for every rack, and made again if they were let go)
	bool SkinReady( Model model, string bone, ulong groups )
	{
		if ( !_shape.Has( model ) )
		{
			_shape.Of( model );
			return false;
		}
		if ( _shape.HasSurface( model, bone, groups ) ) return true;
		_shape.MakeSurface( model, bone, groups );
		return false;
	}

	// The size of the part <paramref name="on"/> sits on, noted once the body is measured (not while building: every
	// rack built at once would measure its body in one frame)
	void Sized( PicassoWornCosmetic on )
	{
		if ( on.PartSize > 0f ) return;
		on.PartSize = _shape.SizeAt( _body.Model, on.Bone, Joint( _body.Model, on.Bone ).Position );
	}

	// The item's points auto-fit tests (see PicassoCosmeticPoints, kept per model for every rack), or null while a share
	// of reading them was this call's work (a share read counts a quarter of the frame's work; what is left goes on)
	List<Vector3> PointsOf( PicassoWornCosmetic on )
	{
		var points = _shapes.PointsOf( PathOf( on ), on.Model );
		if ( !points.Ready )
		{
			points.Build();
			_spent += WorkAFrame / 4;
		}
		return points.Ready ? points.Points : null;
	}

	// One step of fitting <paramref name="on"/>, each a frame's worth: your body's skin round its joint is made, then
	// the item's points read, then (an item carried from the citizen) the citizen's skin, then its first guess, then
	// rounds of fitting onto your skin a frame until it settles; true once it is fitted
	bool FitStep( PicassoWornCosmetic on )
	{
		var body = _body.Model;
		if ( !SkinReady( body, on.Bone, _groups ) ) return false;
		if ( on.NextBone != "" && !SkinReady( body, on.NextBone, _groups ) ) return false;
		var points = PointsOf( on );
		if ( points is null ) return false;
		Sized( on );
		var skin = _shape.SurfaceOf( body, on.Bone, _groups );

		if ( !on.Carried )
		{
			if ( !Settle( on, points, skin ) ) return false;
			on.Fitted = true;
			return true;
		}

		if ( _citizen is null ) _citizen = Model.Load( CitizenPath );
		var citizen = _citizen is not null && !_citizen.IsError && _citizen.Bones.GetBone( on.Bone ) is not null ? _citizen : null;
		if ( citizen is not null )
		{
			_shape.Touch( citizen );
			if ( !SkinReady( citizen, on.Bone, _everyGroup ) ) return false;
		}

		var citizenSkin = citizen is not null ? _shape.SurfaceOf( citizen, on.Bone, _everyGroup ) : null;
		if ( citizenSkin is null || skin is null || !Carry( on, points, citizen, citizenSkin, skin ) )
		{
			if ( !Settle( on, points, skin ) ) return false;
			on.Fitted = true;
			return true;
		}
		return on.Fitted;
	}

	static Transform Joint( Model model, string bone ) => model.Bones.GetBone( bone ).LocalTransform;

	// The item's <paramref name="points"/> round <paramref name="joint"/>, sized by <paramref name="scale"/> along the
	// item's own directions, moved by <paramref name="shift"/> (in the joint's rest directions), unturned, into _placed
	void Lay( PicassoWornCosmetic on, List<Vector3> points, Transform joint, Vector3 scale, Vector3 shift )
	{
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var pivot = joint.Position + heading * shift;
		_placed.Clear();
		foreach ( var point in points ) _placed.Add( pivot + heading * Times( point - on.Rest.Position, scale ) );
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

	// Made for your body (or nothing to carry it by): it sits as made; notes how deep that is and which way it lies. True
	// once all its depths are noted (a share a frame on a dense skin)
	bool Settle( PicassoWornCosmetic on, List<Vector3> points, PicassoBodySurface skin )
	{
		var joint = Joint( _body.Model, on.Bone );
		on.FitScale = 1f;
		on.Stretch = Vector3.One;
		on.Base = Vector3.Zero;
		Lay( on, points, joint, Vector3.One, Vector3.Zero );
		on.Outward = OutwardOf( on, _shape.VolumeOf( _body.Model, on.Bone ), joint );
		return NoteDepths( on, skin, NextSkin( on ) );
	}

	// Carries an item made for the citizen onto your body. First a guess from the two parts' shapes (one size, shifted
	// so it lands on the same place of your part); then the citizen's skin round the joint is fitted onto yours, as many
	// rounds a frame as its work allows (see Align), and the item goes with it. False when it can't be carried (a part
	// not measured)
	bool Carry( PicassoWornCosmetic on, List<Vector3> points, Model citizen, PicassoBodySurface citizenSkin, PicassoBodySurface skin )
	{
		var body = _body.Model;
		var bodyJoint = Joint( body, on.Bone );
		if ( on.Rounds >= 0 )
		{
			// Another item's guess took the skin points meanwhile: guessed again
			if ( _skinFor != on )
			{
				on.Rounds = -1;
				return true;
			}
			if ( !Align( on, skin, bodyJoint ) ) return true;

			// One size (what your sizing multiplies and the bounds hold), and each direction's share of it
			var sizes = on.Stretch;
			var size = MathF.Pow( sizes.x * sizes.y * sizes.z, 1f / 3f );
			on.FitScale = size;
			on.Stretch = sizes / size;
			// It may sink into your skin as deep as it sank into the citizen's, sized
			for ( int i = 0; i < on.MadeDepths.Count; i++ ) on.MadeDepths[i] *= size;
			_skinFor = null;
			on.Fitted = true;
			return true;
		}

		var from = _shape.VolumeOf( citizen, on.Bone );
		var to = _shape.VolumeOf( body, on.Bone );
		if ( from is null || to is null || citizenSkin.Count == 0 ) return false;
		var citizenJoint = Joint( citizen, on.Bone );

		// As made round the citizen's joint: which way it lies, how deep it sinks (a share a frame on a dense skin), and
		// the box it fills
		Lay( on, points, citizenJoint, Vector3.One, Vector3.Zero );
		on.Outward = OutwardOf( on, from, citizenJoint );
		if ( !NoteDepths( on, citizenSkin, null ) ) return true;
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
		_skinFor = on;
		_roundFor = null;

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
	// miss along your skin's normal), the sizes held a little to the guess. Rounds go on, a round's points gathered over
	// frames when its work runs out (the item doesn't move until a round is whole); true once it has settled (or had
	// FitRounds)
	bool Align( PicassoWornCosmetic on, PicassoBodySurface skin, Transform joint )
	{
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var alongX = heading * new Vector3( 1f, 0f, 0f );
		var alongY = heading * new Vector3( 0f, 1f, 0f );
		var alongZ = heading * new Vector3( 0f, 0f, 1f );
		var count = _skinPoints.Count;
		if ( count == 0 ) return true;

		var settled = false;
		while ( !settled )
		{
			if ( _roundFor != on )
			{
				for ( int k = 0; k < 36; k++ ) _matrix[k] = 0f;
				for ( int k = 0; k < 6; k++ ) _values[k] = 0f;
				_roundAt = 0;
				_roundTotal = 0f;
				_roundFor = on;
			}

			var sizes = on.Stretch;
			var pivot = joint.Position + heading * on.Base;
			for ( ; _roundAt < count; _roundAt++ )
			{
				if ( Spent ) return false;
				var i = _roundAt;
				var reach = _skinPoints[i] - on.Rest.Position;
				var miss = skin.Distance( pivot + heading * Times( reach, sizes ) );
				_spent += skin.LastCost + AlignPointCost;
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
				_roundTotal += _skinWeights[i];
			}
			_roundFor = null;
			on.Rounds++;

			// Moves held a little still, sizes held to the guess (a reach of about four inches)
			var total = _roundTotal;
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
			if ( !_fit.Solve( _matrix, _values, 6 ) ) return true;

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
			if ( !settled && Spent ) return false;
		}
		return true;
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
	// than it sat as fitted. Over frames when its work runs out (a dense skin): nothing on the item changes until it is
	// done; true then. A change of settings meanwhile starts it again
	bool Refit( PicassoWornCosmetic on )
	{
		var c = on.Cosmetic;
		var body = _body.Model;
		// Its skins and points (made again, a share a frame, if they were let go)
		if ( !SkinReady( body, on.Bone, _groups ) ) return false;
		if ( on.NextBone != "" && !SkinReady( body, on.NextBone, _groups ) ) return false;
		var points = PointsOf( on );
		if ( points is null ) return false;
		Sized( on );

		var fresh = _refitFor != on || !on.FitIsCurrent();
		if ( fresh )
		{
			_rules.Bound( c, on.PartSize, on.ItemSize, on.FitScale );
			on.FitFound();
		}
		var skin = _shape.SurfaceOf( body, on.Bone, _groups );
		if ( skin is null )
		{
			on.Fit = on.Base;
			on.Swell = 1f;
			_refitFor = null;
			return true;
		}
		var next = NextSkin( on );

		var joint = Joint( body, on.Bone );
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var part = _shape.VolumeOf( body, on.Bone );
		var middle = part is not null ? part.Middle : joint.Position;
		if ( fresh )
		{
			var scale = on.Stretch * (c.Scale * on.FitScale);
			var turned = heading * Rotation.From( c.Pitch, c.Yaw, c.Roll );
			var origin = joint.Position + heading * (on.Base + new Vector3( c.Forward, c.Left, c.Up )) - turned * Times( on.Rest.Position, scale );
			_refitPlaced.Clear();
			foreach ( var point in points ) _refitPlaced.Add( origin + turned * Times( point, scale ) );
			_refitFor = on;
			_refitSwelling = true;
			_refitRound = 0;
			_refitAt = 0;
			_refitNeed = 0f;
			_refitSwell = 1f;
			_refitPush = 0f;
		}
		var placed = _refitPlaced;

		// Each point may sink as deep as it was made to (at least the clearance): a stud through the ear, a hat's hidden
		// inside, but not the rest of the hat. A carried item first swells round its part's middle, up to MostSwell, so its
		// sides, crown and cheeks clear the skin together; whatever still sinks is pushed out along the way it lies
		while ( _refitSwelling )
		{
			if ( _refitRound >= PushRounds || !on.Carried )
			{
				for ( int i = 0; i < placed.Count; i++ ) placed[i] = middle + (placed[i] - middle) * _refitSwell;
				_refitSwelling = false;
				_refitRound = 0;
				_refitAt = 0;
				_refitNeed = 0f;
				break;
			}

			var swell = _refitSwell;
			for ( ; _refitAt < placed.Count; _refitAt++ )
			{
				if ( Spent ) return false;
				var p = _refitAt;
				var reach = (placed[p] - middle) * swell;
				var depth = DepthAt( skin, next, middle + reach );
				if ( depth <= Allowed( on, p ) ) continue;
				// How fast swelling lifts this point off the skin: little where the skin faces across the line from the middle
				var lift = Vector3.Dot( _out, reach ) / swell;
				if ( lift < LeastLift ) continue;
				_refitNeed = MathF.Max( _refitNeed, (depth - Allowed( on, p )) / lift );
			}
			// Swollen enough: on to the push
			if ( _refitNeed < 0.002f ) _refitRound = PushRounds;
			else
			{
				_refitSwell = MathF.Min( swell + _refitNeed, MostSwell );
				_refitRound++;
			}
			_refitAt = 0;
			_refitNeed = 0f;
		}

		// Each round, the push that clears the deepest point, measured along the skin's slope there
		var away = heading * on.Outward;
		while ( _refitRound < PushRounds )
		{
			var shift = away * _refitPush;
			for ( ; _refitAt < placed.Count; _refitAt++ )
			{
				if ( Spent ) return false;
				var p = _refitAt;
				var depth = DepthAt( skin, next, placed[p] + shift );
				if ( depth <= Allowed( on, p ) ) continue;
				var slope = MathF.Max( Vector3.Dot( _out, away ), LeastSlope );
				_refitNeed = MathF.Max( _refitNeed, (depth - Allowed( on, p )) / slope );
			}
			if ( _refitNeed < 0.01f ) break;
			_refitPush = MathF.Min( _refitPush + _refitNeed, on.PartSize );
			_refitRound++;
			_refitAt = 0;
			_refitNeed = 0f;
		}

		on.Swell = _refitSwell;
		on.SwellAbout = heading.Inverse * (middle - joint.Position);
		on.Fit = on.Base + heading.Inverse * (away * _refitPush);
		_refitFor = null;
		return true;
	}

	// How deep point <paramref name="index"/> of the item may sink: as deep as it was made to, at least the clearance
	static float Allowed( PicassoWornCosmetic on, int index )
	{
		var made = index < on.MadeDepths.Count ? on.MadeDepths[index] : 0f;
		return MathF.Max( made, PicassoCosmeticFit.Clearance );
	}

	// Notes how deep each laid point (_placed) sinks into <paramref name="skin"/> (and <paramref name="next"/>, the skin
	// round the joint next to it), going on from the last call's while this frame's work lasts; true once all are noted
	bool NoteDepths( PicassoWornCosmetic on, PicassoBodySurface skin, PicassoBodySurface next )
	{
		if ( _depthsFor != on )
		{
			on.MadeDepths.Clear();
			_depthsFor = on;
		}
		while ( on.MadeDepths.Count < _placed.Count )
		{
			on.MadeDepths.Add( skin is not null ? DepthAt( skin, next, _placed[on.MadeDepths.Count] ) : 0f );
			if ( Spent && on.MadeDepths.Count < _placed.Count ) return false;
		}
		_depthsFor = null;
		return true;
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
	// read across the whole head costing a frame's budget. The way out of the deeper one is left in _out; the lookups
	// count towards this frame's work
	float DepthAt( PicassoBodySurface skin, PicassoBodySurface next, Vector3 point )
	{
		var depth = -skin.Distance( point );
		_spent += skin.LastCost;
		_out = skin.LastNormal;
		if ( next is null || Vector3.Dot( point - _joint, _toward ) <= 0f ) return depth;
		var other = -next.Distance( point );
		_spent += next.LastCost;
		if ( other <= depth ) return depth;
		_out = next.LastNormal;
		return other;
	}

	// A pinned item to fit again (another head): hidden until it is
	void Unfit( PicassoWornCosmetic on )
	{
		// Only what auto-fit fits: an item sitting on its bone as made (wristwear) has no fit to lose
		if ( !on.Pinned || !on.Fits || on.Renderer is null || !on.Renderer.IsValid() ) return;
		on.Fitted = false;
		on.Rounds = -1;
		on.Renderer.Enabled = false;
		on.FitLost();
		Forget( on );
	}

	// Drops any work going on over frames for <paramref name="on"/> (it starts afresh)
	void Forget( PicassoWornCosmetic on )
	{
		if ( _depthsFor == on ) _depthsFor = null;
		if ( _skinFor == on ) _skinFor = null;
		if ( _roundFor == on ) _roundFor = null;
		if ( _refitFor == on ) _refitFor = null;
	}

	// The face shapes a drawn item shares with the body, read once it is drawn, through the renderers (scripts can reach
	// neither a model's nor a drawn model's own list)
	void FaceShapes( PicassoWornCosmetic on )
	{
		on.FaceFound = true;
		on.FaceMorphs.Clear();
		on.FaceShown.Clear();
		var own = on.Renderer.Morphs.Names;
		var body = _body.Morphs.Names;
		if ( own is null || body is null ) return;
		foreach ( var name in own )
		{
			if ( string.IsNullOrEmpty( name ) || !body.Contains( name ) ) continue;
			on.FaceMorphs.Add( name );
			on.FaceShown.Add( float.NaN );
		}
	}

	// A placed pinned item takes the body's face shapes as bone-merged clothes do (only those that changed are set;
	// nothing is made); one showing a parted look (a copy without shapes) doesn't. It stays rigid on its joint otherwise
	void Follow( PicassoWornCosmetic on )
	{
		var scene = on.Renderer.SceneModel;
		if ( scene is null || !scene.IsValid() ) return;
		var own = on.Renderer.Model == on.Model;
		// Bones an older build posed, let go
		if ( on.Bent )
		{
			scene.ClearBoneOverrides();
			on.Bent = false;
		}

		// Its face shapes, once its model is drawn
		if ( own && !on.FaceFound ) FaceShapes( on );
		if ( on.FaceOn != on.Renderer.Model )
		{
			on.FaceOn = on.Renderer.Model;
			for ( int i = 0; i < on.FaceShown.Count; i++ ) on.FaceShown[i] = float.NaN;
		}
		if ( own )
		{
			for ( int i = 0; i < on.FaceMorphs.Count; i++ )
			{
				var weight = _body.Morphs.Get( on.FaceMorphs[i] );
				if ( weight == on.FaceShown[i] ) continue;
				on.FaceShown[i] = weight;
				on.Renderer.Morphs.Set( on.FaceMorphs[i], weight );
			}
		}
	}

	// On its joint as it is posed now, as Refit found it (placed, swollen round its part's middle, pushed out), or
	// placed freely (your move, turn and size alone, at the shape it was made); notes where it is for the gizmo
	void Place( PicassoWornCosmetic on )
	{
		var c = on.Cosmetic;
		// Placed freely, or on a joint auto-fit doesn't know: your settings alone
		var free = c.Free || !on.Fits;
		var joint = _body.SceneModel.GetBoneWorldTransform( on.Bone );
		// The joint's own size: the body's, times any growth Customize's body morpher gave that bone (a thickened limb's
		// scale isn't uniform: its average)
		var size = (joint.Scale.x + joint.Scale.y + joint.Scale.z) / 3f;
		var heading = joint.Rotation * on.Rest.Rotation.Inverse;
		var turned = heading * Rotation.From( c.Pitch, c.Yaw, c.Roll );
		var moved = new Vector3( c.Forward, c.Left, c.Up );
		var scale = free ? Vector3.One * (c.Scale * size) : on.Stretch * (c.Scale * on.FitScale * size * on.Swell);
		var pivot = joint.Position + heading * ((free ? moved : moved + on.Base) * size);
		if ( !free )
		{
			var middle = joint.Position + heading * (on.SwellAbout * size);
			var push = heading * ((on.Fit - on.Base) * size);
			pivot = middle + (pivot - middle) * on.Swell + push;
		}
		on.Object.WorldTransform = new Transform( pivot - turned * Times( on.Rest.Position, scale ), turned, scale );
		on.Heading = heading;
		on.Pivot = pivot;
		on.Size = size;
		on.Centre = on.Renderer.Bounds.Center;
	}
}
