/// <summary>
/// Your s&box avatar's clothing on one body, as the game's <c>Dresser</c> put it there: its garment objects ("Clothing -
/// name", tagged clothing, children of the body), each known by its clothing resource's path (see
/// <see cref="PicassoAvatarClothes"/>). Picasso wears an adopted avatar item itself (the rack's copy), so the game's
/// garment is hidden once that copy shows, and a taken-off one is hidden outright; body groups only taken-off items hide
/// (feet under removed shoes) are shown again. The game dresses a body again whenever it likes (a respawn, another
/// model, the avatar loading late): the garments are looked at again when the body's children change, and everything
/// is put right in the same frame (FinishUpdate, before anything draws). Only objects this hid are shown again, and
/// only body groups it showed are given back.
/// </summary>
public sealed class PicassoAvatarWardrobe
{
	const string ClothingTag = "clothing";
	// The body groups clothing can hide (Clothing.BodyGroups bits; the head's is Customize's, never touched)
	string[] _groupNames = new string[] { "Chest", "Legs", "Hands", "Feet" };
	int[] _groupBits = new int[] { 2, 4, 8, 16 };
	// The copy Customize paints a piece on names itself after it ("Picasso paint: legs", PicassoPiecePaint): while it shows,
	// the body's group is the copy's to hide
	string[] _copyNames = new string[] { "Picasso paint: chest", "Picasso paint: legs", "Picasso paint: hands", "Picasso paint: feet" };

	PicassoCosmeticCatalog _catalog;
	SkinnedModelRenderer _body;
	int _children = -1;

	// The game's garments on the body now: object, renderer, key ("" when its clothing wasn't found) and the body groups
	// it hides
	List<GameObject> _objects = new List<GameObject>();
	List<SkinnedModelRenderer> _renderers = new List<SkinnedModelRenderer>();
	List<int> _hides = new List<int>();
	List<bool> _off = new List<bool>();
	// Each garment's underwear part and the parts it covers (PicassoCosmeticRules.UnderwearOf / CoverOf), found once per
	// key and name: the avatar's underwear hides under trousers worn over it, the avatar's trousers hide Picasso's
	List<int> _under = new List<int>();
	List<int> _covers = new List<int>();
	Dictionary<string, int> _partsOf = new Dictionary<string, int>();
	PicassoCosmeticRules _rules = new PicassoCosmeticRules();
	// What the game's own garments (those Picasso doesn't wear for them) covered at the last look
	int _outside;
	// Each garment's key by "name|model", found once
	Dictionary<string, string> _keyOf = new Dictionary<string, string>();
	Dictionary<string, int> _hidesOf = new Dictionary<string, int>();

	// Garments this hid, and the body groups this showed with the choice each had
	List<GameObject> _hidden = new List<GameObject>();
	List<string> _shownGroups = new List<string>();
	List<int> _groupsWere = new List<int>();
	// Body groups the body's model lacks, and the model they were found for
	Model _groupsOf;
	List<string> _noGroup = new List<string>();
	// The game's Dresser on the body (its skin age and tone), and the body's skin material for its model and skin
	Dresser _dresser;
	Model _skinOf;
	string _skinGroup;
	Material _skin;

	public PicassoAvatarWardrobe( PicassoCosmeticCatalog catalog )
	{
		_catalog = catalog;
	}

	/// <summary>The avatar items on the body, by key, in the game's order ("" for a garment whose clothing wasn't found).</summary>
	public List<string> Keys { get; set; } = new List<string>();

	/// <summary>The body looked at, or null.</summary>
	public SkinnedModelRenderer Body => _body;

	/// <summary>
	/// Looks at <paramref name="body"/>'s garments again when they may have changed (another body, its children
	/// changed, a garment gone); true when the avatar items on it differ from the last look.
	/// </summary>
	public bool Scan( SkinnedModelRenderer body )
	{
		if ( body != _body )
		{
			Release();
			_body = body;
			_children = -1;
			_dresser = PicassoCharacterWatch.DresserOf( body );
		}
		if ( _body is null || !_body.IsValid() ) return false;

		var count = _body.GameObject.Children.Count;
		var stale = count != _children;
		for ( int i = 0; i < _objects.Count && !stale; i++ )
			if ( !_objects[i].IsValid() ) stale = true;
		if ( !stale ) return false;
		_children = count;

		var before = Keys;
		Keys = new List<string>();
		_objects.Clear();
		_renderers.Clear();
		_hides.Clear();
		_under.Clear();
		_covers.Clear();
		foreach ( var child in _body.GameObject.Children )
		{
			if ( child is null || !child.IsValid() || !child.Name.StartsWith( PicassoAvatarClothes.ObjectPrefix ) || !child.Tags.Has( ClothingTag ) ) continue;
			var renderer = child.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelf );
			if ( renderer is null || renderer.Model is null ) continue;
			var key = KeyOf( child.Name, renderer.Model.ResourcePath ?? "" );
			_objects.Add( child );
			_renderers.Add( renderer );
			Keys.Add( key );
			_hides.Add( key != "" && _hidesOf.ContainsKey( key ) ? _hidesOf[key] : 0 );
			var parts = PartsOf( key, child.Name );
			_under.Add( parts & 15 );
			_covers.Add( parts >> 4 );
		}
		for ( int i = _hidden.Count - 1; i >= 0; i-- )
			if ( !_hidden[i].IsValid() ) _hidden.RemoveAt( i );

		if ( before.Count != Keys.Count ) return true;
		for ( int i = 0; i < before.Count; i++ )
			if ( before[i] != Keys[i] ) return true;
		return false;
	}

	/// <summary>
	/// Gives a copy that follows the body (<paramref name="renderer"/>) the body's skin, as the game's Dresser gives its
	/// garments: a garment that shows skin (underwear brings the legs') wears the body's skin material, age and tone.
	/// </summary>
	public void DressSkin( SkinnedModelRenderer renderer )
	{
		if ( _body is null || !_body.IsValid() || renderer is null ) return;
		var skin = SkinMaterial();
		if ( skin is not null && PicassoPaintOverlay.HasSkin( renderer.Model ) ) renderer.SetMaterialOverride( skin, "skin" );
		if ( _dresser is null || !_dresser.IsValid() ) return;
		renderer.Attributes.Set( "skin_age", _dresser.ManualAge );
		renderer.Attributes.Set( "skin_tint", _dresser.ManualTint );
	}

	// The body's skin in the skin (material group) it shows: its first body material, of its own sex where the group
	// holds both; found once per model and skin
	Material SkinMaterial()
	{
		var model = _body.Model;
		var group = _body.MaterialGroup ?? "";
		if ( model == _skinOf && group == _skinGroup ) return _skin;
		_skinOf = model;
		_skinGroup = group;
		_skin = null;
		if ( model is null || model.MaterialGroupCount == 0 ) return null;

		// The human citizen is one model whose sex is a skin: its group's name says it ("female_skin_dark")
		var female = (model.ResourcePath ?? "").ToLowerInvariant().Contains( "female" ) || group.ToLowerInvariant().Contains( "female" );
		Material any = null;
		foreach ( var material in model.GetMaterials( group == "" ? "default" : group ) )
		{
			var name = (material?.Name ?? "").ToLowerInvariant();
			if ( !name.Contains( "/bodies/" ) ) continue;
			if ( any is null ) any = material;
			if ( name.Contains( "/female/" ) == female )
			{
				_skin = material;
				return _skin;
			}
		}
		_skin = any;
		return _skin;
	}

	/// <summary>The body's skin material in the skin it shows (null without a body or a skin material).</summary>
	public Material Skin => _body is null || !_body.IsValid() ? null : SkinMaterial();

	/// <summary>The avatar's colour for <paramref name="key"/> (the game tints some items as the avatar chose), white when none.</summary>
	public Color TintOf( string key )
	{
		for ( int i = 0; i < Keys.Count; i++ )
			if ( Keys[i] == key && _renderers[i].IsValid() ) return _renderers[i].Tint;
		return Color.White;
	}

	/// <summary>
	/// Shows the body groups that only <paramref name="removed"/> items hide (none hides them now), and gives back those it
	/// showed that one of them hides again. Before the cosmetics are placed: they refit when body groups change.
	/// </summary>
	/// <param name="look">The body's look (null for none): a group it picks is the look's, never shown here.</param>
	public void Groups( List<string> removed, PicassoLook look )
	{
		if ( _body is null || !_body.IsValid() ) return;
		_off.Clear();
		for ( int i = 0; i < Keys.Count; i++ ) _off.Add( Keys[i] != "" && removed is not null && removed.Contains( Keys[i] ) );
		var uncovered = PicassoAvatarClothes.Uncovered( _hides, _off );
		if ( uncovered == 0 && _shownGroups.Count == 0 ) return;

		for ( int g = 0; g < _groupNames.Length; g++ )
		{
			var name = _groupNames[g];
			var at = _shownGroups.IndexOf( name );
			// The look picks this group (a look, or None): it's the look's to show
			if ( look is not null && look.BodyGroup( name ) >= 0 )
			{
				if ( at >= 0 )
				{
					_shownGroups.RemoveAt( at );
					_groupsWere.RemoveAt( at );
				}
				continue;
			}
			// Customize paints this piece on a copy of it, which hid the body's own: shown again here, body and copy fight
			// (gold legs flickering through the skin). Let go without restoring: the copy holds the group now
			if ( HandedToCopy( g ) )
			{
				if ( at >= 0 )
				{
					_shownGroups.RemoveAt( at );
					_groupsWere.RemoveAt( at );
				}
				continue;
			}
			if ( (uncovered & _groupBits[g]) != 0 )
			{
				var choice = ChoiceOf( name );
				if ( choice <= 0 ) continue;
				if ( at < 0 )
				{
					_shownGroups.Add( name );
					_groupsWere.Add( choice );
				}
				else _groupsWere[at] = choice;
				_body.SetBodyGroup( name, 0 );
			}
			else if ( at >= 0 )
			{
				if ( ChoiceOf( name ) == 0 ) _body.SetBodyGroup( name, _groupsWere[at] );
				_shownGroups.RemoveAt( at );
				_groupsWere.RemoveAt( at );
			}
		}
	}

	// Whether body group <paramref name="g"/> (of _groupNames) is handed to an enabled paint copy under the body
	bool HandedToCopy( int g )
	{
		foreach ( var child in _body.GameObject.Children )
			if ( child.Enabled && child.Name == _copyNames[g] ) return true;
		return false;
	}

	// The choice body group <paramref name="name"/> shows, or -1 when the body's model has no such group (the game's
	// GetBodyGroup throws for one): found once per model
	int ChoiceOf( string name )
	{
		if ( _body.Model != _groupsOf )
		{
			_groupsOf = _body.Model;
			_noGroup.Clear();
		}
		if ( _noGroup.Contains( name ) ) return -1;
		try
		{
			return _body.GetBodyGroup( name );
		}
		catch ( Exception e )
		{
			_noGroup.Add( name );
			return -1;
		}
	}

	/// <summary>
	/// Hides each garment taken off (<paramref name="removed"/>) or worn by Picasso (an avatar entry of
	/// <paramref name="worn"/> whose copy in <paramref name="rack"/> shows now), and shows again those it hid that are
	/// neither any more (put back, the copy hidden far away or not fitted yet). After the cosmetics are placed.
	/// </summary>
	public void Hide( List<PicassoCosmetic> worn, PicassoCosmeticRack rack, List<string> removed )
	{
		for ( int i = 0; i < _objects.Count; i++ )
		{
			var garment = _objects[i];
			if ( !garment.IsValid() ) continue;
			var key = Keys[i];
			var hide = key != "" && ((removed is not null && removed.Contains( key )) || Shows( worn, rack, key ));
			// The avatar's underwear while anything covers its part (Picasso's clothes, or the avatar's own trousers)
			if ( !hide && _under[i] != 0 && rack is not null && (_under[i] & (rack.CoverParts | _outside)) != 0 ) hide = true;
			if ( hide && garment.Enabled )
			{
				garment.Enabled = false;
				_hidden.Add( garment );
			}
			else if ( !hide && !garment.Enabled && _hidden.Contains( garment ) )
			{
				garment.Enabled = true;
				_hidden.Remove( garment );
			}
		}
	}

	/// <summary>Shows again what this hid and gives back the body groups it showed (the body is let go).</summary>
	public void Release()
	{
		foreach ( var garment in _hidden )
			if ( garment.IsValid() && !garment.Enabled ) garment.Enabled = true;
		_hidden.Clear();
		if ( _body is not null && _body.IsValid() )
			for ( int i = 0; i < _shownGroups.Count; i++ )
				if ( ChoiceOf( _shownGroups[i] ) == 0 ) _body.SetBodyGroup( _shownGroups[i], _groupsWere[i] );
		_shownGroups.Clear();
		_groupsWere.Clear();
		_objects.Clear();
		_renderers.Clear();
		_hides.Clear();
		_under.Clear();
		_covers.Clear();
		_outside = 0;
		Keys = new List<string>();
		_children = -1;
	}

	/// <summary>
	/// The parts (<see cref="PicassoCosmeticRules.Hips"/>, <see cref="PicassoCosmeticRules.Chest"/>) the game's own garments
	/// cover now: those shown that Picasso doesn't wear for the avatar (an avatar entry of <paramref name="worn"/> is
	/// Picasso's copy, which counts on the rack instead). Picasso's underwear under them hides. No allocation.
	/// </summary>
	public int CoveringOutside( List<PicassoCosmetic> worn )
	{
		var parts = 0;
		for ( int i = 0; i < _objects.Count; i++ )
		{
			if ( _covers[i] == 0 || !_objects[i].IsValid() || !_objects[i].Enabled ) continue;
			if ( Keys[i] != "" && worn is not null && PicassoAvatarClothes.AvatarIndex( worn, Keys[i] ) >= 0 ) continue;
			parts |= _covers[i];
		}
		_outside = parts;
		return parts;
	}

	// A garment's underwear part (low 4 bits) and the parts it covers (above), by its clothing's category and slots, else
	// by its name; found once per key and name
	int PartsOf( string key, string objectName )
	{
		var cached = key + "|" + objectName;
		if ( _partsOf.ContainsKey( cached ) ) return _partsOf[cached];
		var clothing = key.EndsWith( ".clothing" ) ? GameResource.Load<Clothing>( key ) : null;
		var category = clothing is not null ? clothing.Category.ToString() : "";
		var slots = clothing is not null ? (int)clothing.SlotsUnder | (int)clothing.SlotsOver : 0;
		var words = objectName + " " + key;
		var covers = _rules.CoverOf( category, slots, words ) | _rules.MouthOf( slots, words );
		var parts = _rules.UnderwearOf( category, words ) | (covers << 4);
		_partsOf[cached] = parts;
		return parts;
	}

	// Whether Picasso's copy of avatar item <paramref name="key"/> stands in for it on the body now: shown, or covered by
	// a garment worn over it (boxers under jeans: the game's own boxers stay hidden too)
	static bool Shows( List<PicassoCosmetic> worn, PicassoCosmeticRack rack, string key )
	{
		if ( worn is null || rack is null ) return false;
		var on = rack.At( PicassoAvatarClothes.AvatarIndex( worn, key ) );
		return on is not null && on.Object is not null && on.Object.IsValid() && on.Object.Active && on.Renderer is not null && on.Renderer.IsValid() && (on.Renderer.Enabled || on.Covered);
	}

	// A garment's clothing path: where its name says it is beside its model (colour variants share a model), else the
	// stock item with that model; "" when neither loads. Found once per name and model
	string KeyOf( string objectName, string model )
	{
		var name = PicassoAvatarClothes.NameOf( objectName );
		var cached = name + "|" + model;
		if ( _keyOf.ContainsKey( cached ) ) return _keyOf[cached];

		// Beside the models folder ("hat/beanie/beanie.clothing"), or in it ("vest/tactical_vest/models/….clothing"),
		// as the catalog spells it (Linux installs can hold a folder twice in two cases)
		var key = "";
		var found = _catalog.Resolve( PicassoAvatarClothes.ClothingPathFor( model, name ) );
		if ( found is null ) found = _catalog.Resolve( PicassoAvatarClothes.ClothingBesideModel( model, name ) );
		if ( found is null ) found = _catalog.WithModel( model );
		if ( found is not null ) key = found.Path;
		if ( key != "" && !_hidesOf.ContainsKey( key ) )
		{
			var clothing = GameResource.Load<Clothing>( key );
			_hidesOf[key] = clothing is null ? 0 : (int)clothing.HideBody;
		}
		// A workshop item still downloading resolves later: only found keys are kept
		if ( key != "" ) _keyOf[cached] = key;
		return key;
	}
}
