/// <summary>
/// A cosmetic as it is worn right now: its object on your character, the joint bone it rides (pinned ones), the joint
/// as the item was made round it, how big that part of your body and the item are, how auto-fit fits it to you, and
/// where it is this frame (for the gizmo).
/// </summary>
public sealed class PicassoWornCosmetic
{
	public PicassoCosmetic Cosmetic { get; set; }
	/// <summary>The item path it was built for (an item the catalog lacks has no <see cref="Item"/>, and is worn as nothing).</summary>
	public string Built { get; set; } = "";
	public PicassoCosmeticItem Item { get; set; }
	public GameObject Object { get; set; }
	public SkinnedModelRenderer Renderer { get; set; }
	public Model Model { get; set; }

	/// <summary>
	/// Whether auto-fit has placed it (a pinned item stays hidden until then: fitting takes a frame or two), and whether
	/// it is carried from the citizen (no version made for your body ships).
	/// </summary>
	public bool Fitted { get; set; }
	public bool Carried { get; set; }

	/// <summary>
	/// How many rounds of fitting the citizen's skin onto yours it has had (-1: not begun; they run a few a frame), and
	/// the size the parts' shapes gave as the first guess, which each direction's size is held towards.
	/// </summary>
	public int Rounds { get; set; } = -1;
	public float Guess { get; set; } = 1f;

	/// <summary>
	/// The item's parts: its materials by the model's material order (their names, as the model has them), and each
	/// one's paint material. Scripts can't swap one material of a renderer, so a coloured item is shown whole: one
	/// material with the renderer's override, several (a pinned item) as a copy of its model made with each part's
	/// material; clothes with several, which bend with the body, take one tint over all of them.
	/// </summary>
	public List<string> Materials { get; set; } = new List<string>();
	public List<Material> Originals { get; set; } = new List<Material>();
	public List<PicassoPaintMaterial> Paints { get; set; } = new List<PicassoPaintMaterial>();
	public List<Material> Shown { get; set; } = new List<Material>();
	/// <summary>Whether each part (by <see cref="Materials"/>) is left out as it shows now (<see cref="PicassoCosmetic.HiddenParts"/>).</summary>
	public List<bool> Hidden { get; set; } = new List<bool>();
	/// <summary>Whether each part (by <see cref="Materials"/>) is body skin the item brings: it keeps the skin under the whole item's colour.</summary>
	public List<bool> SkinPart { get; set; } = new List<bool>();

	/// <summary>
	/// The parts its nearest detail level (LOD0) draws, each name once: the parts it is put together from when it hides
	/// some, and the only ones a player can hide. A model can list a material only its far levels draw (the human Tactical
	/// Helmet's lens): hiding that would change nothing close up.
	/// </summary>
	public List<string> NearParts { get; set; } = new List<string>();

	/// <summary>What the item shows now, part by part (as made, painted in a finish, lit): it is made again when this changes.</summary>
	public string Showing { get; set; } = "";

	/// <summary>
	/// The last few looks of a pinned item of several materials made (its model copied with each part's material), by
	/// what they show (<see cref="Showing"/>), oldest first: lighting a part and back again shows one already made.
	/// </summary>
	public List<string> Looks { get; set; } = new List<string>();
	// Made by the rack on first need (in here Model names the property, which a field initializer can't use)
	public List<Model> LookModels { get; set; }

	/// <summary>
	/// What dresses it while a cosmetic skin shows on it (Features/Weapons' skins, keyed by its clothing path), else null:
	/// then the skin's colours, finishes, patterns and motions take the place of its own colours.
	/// </summary>
	public PicassoItemSkinDresser Skin { get; set; }

	/// <summary>What shows its brush strokes (<see cref="PicassoCosmetic.PaintCode"/>) over its colours or skin; null until it has any.</summary>
	public PicassoItemPaintOverlay Strokes { get; set; }

	/// <summary>Whether its parts can each take a colour (a pinned item, or one with a single material).</summary>
	public bool PartsColour => Materials.Count <= 1 || Pinned;

	/// <summary>
	/// Whether its parts can be hidden one by one: drawn rigid (pinned, or placed freely) with two materials or more, so
	/// it is put together from its parts. Clothes that bend with the body can't be (scripts can't leave one material of
	/// a renderer out), nor an item of one material (that part is the whole item: taken off instead).
	/// </summary>
	public bool PartsHide => NearParts.Count > 1 && Pinned;

	/// <summary>
	/// Whether some of its parts are left out now: it can hide parts (<see cref="PartsHide"/>) and hides some but not all
	/// (every part hidden hides none: the whole item comes off by taking it off). No allocation.
	/// </summary>
	public bool HidingParts()
	{
		if ( !PartsHide || Cosmetic is null || !Cosmetic.HidesAnyPart() ) return false;
		var hidden = 0;
		for ( int i = 0; i < NearParts.Count; i++ )
			if ( Cosmetic.Hides( NearParts[i] ) ) hidden++;
		return hidden > 0 && hidden < NearParts.Count;
	}

	/// <summary>
	/// Whether <paramref name="part"/> of its shape (Features/Weapons' <see cref="PicassoItemShape"/> of its model: a part
	/// per material, or per mesh) is left out now: its material is hidden. What paints or picks on the item skips it.
	/// </summary>
	public bool HidesShapePart( PicassoItemShapePart part ) => part is not null && part.Material is not null && HidingParts() && Cosmetic.Hides( part.Material.ResourceName );

	/// <summary>
	/// The skin code and the brush-stroke code as shown on it, with what its hidden parts take out (the skin's parts
	/// hidden, their strokes dropped), and what each was made from: made again only when that changes.
	/// </summary>
	public string SkinFrom { get; set; } = "";
	public int SkinHash { get; set; }
	public string SkinShown { get; set; } = "";
	public string StrokesFrom { get; set; } = "";
	public int StrokesHash { get; set; }
	public string StrokesShown { get; set; } = "";

	/// <summary>The colour it shows as made: white, or the one the avatar picked for an avatar item (the game tints some).</summary>
	public Color BaseTint { get; set; } = Color.White;

	/// <summary>
	/// Whether it brings skin of its own (a T-shirt's arms, boxers' legs: clothes that bend with the body, several
	/// materials), and, while it shows its own colour over all of them, what that skin wears instead: the body's skin
	/// (<see cref="SkinKept"/>) or Customize's paint of that piece made here (<see cref="SkinPiece"/>), either made
	/// brighter by as much as the colour darkens it; the material on now, the colour it was set to, the scene object it
	/// is on (null: not on) and when it was put on last.
	/// </summary>
	public bool CarriesSkin { get; set; }
	public Material SkinKept { get; set; }
	public PicassoPaintMaterial SkinPiece { get; set; }
	public Material SkinKeptMaterial { get; set; }
	public Color SkinKeptFor { get; set; }
	public SceneObject SkinKeptOn { get; set; }
	public float SkinKeptAt { get; set; }

	/// <summary>The part lit up (picked or under the mouse in the colour panel); "" for none.</summary>
	public string Lit { get; set; } = "";
	public Material LitMaterial { get; set; }
	public string LitFor { get; set; } = "";
	/// <summary>Goes up whenever <see cref="LitMaterial"/> is a new material (a look made with an older one isn't shown again).</summary>
	public int LitVersion { get; set; }

	/// <summary>
	/// The joint it rides ("head", "neck", "hand", "body" for clothes placed freely; "" for clothes that follow the
	/// whole body), and whether auto-fit fits it there (head and neck items; the rest sit on their bone as made).
	/// </summary>
	public string Joint { get; set; } = "";
	public bool Fits { get; set; }

	/// <summary>The body's bone a pinned item rides; "" for clothes that follow the whole body (bone-merged: they can't be moved, turned or sized).</summary>
	public string Bone { get; set; } = "";

	/// <summary>The joint next to it ("" for none): the neck's for a head item, the head's for a neck item. Its skin keeps the item out too (a beard moved down meets the neck).</summary>
	public string NextBone { get; set; } = "";

	/// <summary>That joint in the item's own model, where the item was made to sit round it (model space).</summary>
	public Transform Rest { get; set; }

	/// <summary>How big the part it sits on is, and the item's longest side, in inches.</summary>
	public float PartSize { get; set; }
	public float ItemSize { get; set; }

	/// <summary>
	/// Auto-fit's size for your body: your part's size against the citizen's, the body the item was made for (1 for an
	/// item made for your body). Your own size multiplies it.
	/// </summary>
	public float FitScale { get; set; } = 1f;

	/// <summary>
	/// How much wider, deeper and taller than <see cref="FitScale"/> auto-fit makes it along its own directions (their
	/// product is 1): your jaw is narrower against the citizen's than your crown is tall, and a beard follows it.
	/// </summary>
	public Vector3 Stretch { get; set; } = Vector3.One;

	/// <summary>
	/// How much auto-fit swells it, round the middle of its part, so nothing sinks into your skin (1: not at all), and
	/// that middle from the joint, along its rest directions, in inches: a beanie's sides and a beard's cheeks clear the
	/// skin together, without lifting the whole item.
	/// </summary>
	public float Swell { get; set; } = 1f;
	public Vector3 SwellAbout { get; set; }

	/// <summary>
	/// Auto-fit's move carrying the item from the citizen's part onto yours (0 for an item made for your body), along
	/// the joint's rest directions, in inches.
	/// </summary>
	public Vector3 Base { get; set; }

	/// <summary>
	/// How deep each of the item's points (as auto-fit samples them) sinks into the body it was made for, at your size
	/// (a hat's band into its head, a stud into the ear; less than 0 for a gap, glasses before a face): auto-fit lets
	/// each sink no deeper. Point by point, because a model may hide parts inside the head (the human beanie has a vertex
	/// 3" under the crown), which mustn't let the rest of it sink as far.
	/// </summary>
	public List<float> MadeDepths { get; set; } = new List<float>();

	/// <summary>
	/// Which way the item lies from its part as made (along the joint's rest directions, a unit vector): auto-fit pushes
	/// it out of the body this way, so a hat rises and a beard comes forward, whatever the line from the part's middle.
	/// </summary>
	public Vector3 Outward { get; set; } = Vector3.Up;

	/// <summary>Auto-fit's whole move (the carry, then any push out of the body), along the joint's rest directions, in inches.</summary>
	public Vector3 Fit { get; set; }

	/// <summary>The joint this frame, in the world, for the gizmo: where the item turns round.</summary>
	public Vector3 Pivot { get; set; }

	/// <summary>Where it is this frame, for the gizmo: its middle, and the joint's rest directions, in the world.</summary>
	public Vector3 Centre { get; set; }
	public Rotation Heading { get; set; } = Rotation.Identity;

	/// <summary>How big its joint is this frame (the body's size, times any growth of that bone): inches of its move are this many world units.</summary>
	public float Size { get; set; } = 1f;

	// The settings the fit was found for: a change in any finds it again
	float _foundForward = float.NaN;
	float _foundLeft;
	float _foundUp;
	float _foundPitch;
	float _foundYaw;
	float _foundRoll;
	float _foundScale;
	bool _foundFree;

	public bool Pinned => Bone != "";

	/// <summary>
	/// The face shapes a pinned item shares with the body (expressions, Customize's face), as the game's bone-merged
	/// clothes take them: set again when the body's change. Found once it is drawn.
	/// </summary>
	public List<string> FaceMorphs { get; set; } = new List<string>();
	public List<float> FaceShown { get; set; } = new List<float>();
	/// <summary>The model the face shapes were last set on (a parted look is another model, with none): set again on a change.</summary>
	public Model FaceOn { get; set; }
	/// <summary>Whether its bones were posed by an older build (bend tried in r23): let go when next placed.</summary>
	public bool Bent { get; set; }
	/// <summary>Whether its face shapes were looked for (once it is drawn: a model's list is read from what draws it).</summary>
	public bool FaceFound { get; set; }

	/// <summary>
	/// Its clothing resource (body slots, category), and whether a garment worn over it covers it now: clothes that
	/// follow the body and can't be worn together as the game dresses (their slots overlap) show only the one on top.
	/// </summary>
	public Clothing Clothing { get; set; }
	public bool Covered { get; set; }

	/// <summary>The part it is underwear for (<see cref="PicassoCosmeticRules.Hips"/>, <see cref="PicassoCosmeticRules.Chest"/>; 0: not underwear), and the parts it covers.</summary>
	public int UnderPart { get; set; }
	public int CoverParts { get; set; }
	/// <summary>Whether it covers the mouth and jaw (a balaclava, a gas mask): the face's mouth shapes are held still under it.</summary>
	public bool Muffles { get; set; }

	/// <summary>Whether it is where it shows: fitted, or placed freely (which waits for no fit).</summary>
	public bool Placed => Fitted || (Cosmetic is not null && Cosmetic.Free);

	/// <summary>
	/// Switches <paramref name="c"/> (the cosmetic it wears) between auto-fit and free placement, keeping it where it
	/// shows now: turned free, auto-fit's carry, swell and push go into your move and its size into yours (each
	/// direction's stretch gives way to the item's own shape); back to auto-fit, your move and size count on top of the
	/// fit again, and auto-fit pushes it out of the skin where it sinks. Before a fit, only the flag changes.
	/// </summary>
	public void SetFree( PicassoCosmetic c, bool free )
	{
		if ( c.Free == free ) return;
		if ( Fitted && free )
		{
			var moved = new Vector3( c.Forward, c.Left, c.Up );
			var at = SwellAbout + (moved + Base - SwellAbout) * Swell + (Fit - Base);
			c.Forward = at.x;
			c.Left = at.y;
			c.Up = at.z;
			c.Scale *= FitScale * Swell;
		}
		else if ( Fitted )
		{
			c.Forward -= Base.x;
			c.Left -= Base.y;
			c.Up -= Base.z;
			if ( FitScale > 0f ) c.Scale /= FitScale;
		}
		c.Free = free;
	}

	/// <summary>Whether the fit was found for the cosmetic's settings now.</summary>
	public bool FitIsCurrent()
	{
		var c = Cosmetic;
		return _foundForward == c.Forward && _foundLeft == c.Left && _foundUp == c.Up && _foundPitch == c.Pitch && _foundYaw == c.Yaw && _foundRoll == c.Roll && _foundScale == c.Scale && _foundFree == c.Free;
	}

	/// <summary>Notes the settings the fit was just found for.</summary>
	public void FitFound()
	{
		var c = Cosmetic;
		_foundForward = c.Forward;
		_foundLeft = c.Left;
		_foundUp = c.Up;
		_foundPitch = c.Pitch;
		_foundYaw = c.Yaw;
		_foundRoll = c.Roll;
		_foundScale = c.Scale;
		_foundFree = c.Free;
	}

	/// <summary>Forgets the settings the fit was found for: it is found again next frame.</summary>
	public void FitLost() => _foundForward = float.NaN;
}
