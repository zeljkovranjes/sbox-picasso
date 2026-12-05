/// <summary>
/// The one place that knows your character and your first-person view now; every feature reads it instead of
/// looking for itself. Once a frame, before the features put Picasso on (FinishUpdate, order -100), it looks at:
/// - <b>the body</b> (<see cref="Body"/>, <see cref="Character"/>): the local player's renderer, or the body drawn in
///   its place when something hides it and shows its own (the Player Model Selector's "Player Model" child); a model
///   switch on the same renderer (Facepunch's body replacements, a selector setting <c>Renderer.Model</c>), a new
///   body (respawn), and another system rewriting it after Picasso (the game's Dresser re-dressing, a selector putting
///   its body groups, skin, tint or material back) — see <see cref="Version"/> and <see cref="LastChange"/>;
/// - <b>the view</b> (<see cref="ViewObject"/>, <see cref="ViewWeapon"/>, <see cref="Arms"/>): the held weapon's
///   first-person view model, its weapon renderer and the arms renderer on it; a new view model (a weapon switch), the
///   arms or weapon model changing, the arms object replaced, and rewrites of their materials — see
///   <see cref="ViewVersion"/> and <see cref="ViewChange"/>.
/// Rewrites are compared against what the renderers showed when the features had finished the frame before
/// (FinishUpdate, order 1000), and answered once (<see cref="PicassoCharacterSwitch"/> backs off from a system that
/// writes every frame). While nothing changes a frame costs a handful of reference and number compares, no
/// allocation.
/// </summary>
public sealed class PicassoCharacterWatch : GameObjectSystem
{
	// Picasso's own objects (paint copies, cosmetics, effects) start with this: never a body or a rewrite
	const string OwnPrefix = "Picasso";
	const string ClothingTag = "clothing";
	// A child body a selector draws in place of the hidden renderer (Picasso's model selector tags its own)
	const string BodyTag = "playerbody";
	// How often to look for your player while there is none (seconds)
	const float FindSeconds = 0.1f;

	PicassoCharacterSwitch _body = new PicassoCharacterSwitch();
	PicassoCharacterSwitch _view = new PicassoCharacterSwitch();
	int _ids;
	float _lookedAt = -1000f;

	// The controller's renderer as last seen; the body shown for it, its number and model
	PlayerController _player;
	SkinnedModelRenderer _renderer;
	Model _rendererModel;
	bool _rendererDrawn;
	int _rendererChildren = -1;
	int _bodyId;
	Model _bodyModel;
	Dresser _dresser;
	bool _dresserFound;
	bool _dressing;

	// What the body showed when the features had finished: a difference the next frame is someone else's
	bool _settled;
	ulong _groups;
	string _skin = "";
	Color _tint;
	Material _override;
	int _children = -1;
	int _clothing;

	// The view, as last seen, and what it showed when the features had finished
	PlayerInventory _inventory;
	GameObject _inventoryOwner;
	int _viewId;
	int _viewChildren = -1;
	Model _viewWeaponModel;
	Model _armsModel;
	bool _viewSettled;
	string _armsSkin = "";
	ulong _armsGroups;
	Color _armsTint;
	Material _armsOverride;
	string _weaponSkin = "";
	Color _weaponTint;
	Material _weaponOverride;

	public PicassoCharacterWatch( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, -100, Check, "PicassoCharacterWatch" );
		Listen( GameObjectSystem.Stage.FinishUpdate, 1000, Settle, "PicassoCharacterSettle" );
	}

	// ------------------------------------------------------------------ the body

	/// <summary>Your player, or null while there is none.</summary>
	public PlayerController Player => _player.IsValid() ? _player : null;

	/// <summary>Your body as drawn now (the controller's renderer, or the body shown in its place), or null.</summary>
	public SkinnedModelRenderer Body { get; private set; }

	/// <summary>The controller's own renderer (what the game moves, aims and dresses), or null.</summary>
	public SkinnedModelRenderer Renderer => _renderer.IsValid() ? _renderer : null;

	/// <summary>Whether <see cref="Body"/> is drawn in place of the hidden <see cref="Renderer"/>.</summary>
	public bool StandsIn { get; private set; }

	/// <summary>Your character: <see cref="Body"/>'s model path ("" before a body is first seen; kept while dead).</summary>
	public string Character => _body.Character;

	/// <summary>Bumped by every change of your body: first seen, model switch, respawn, gone, rewrite answered.</summary>
	public int Version => _body.Version;

	/// <summary>The last change of your body.</summary>
	public PicassoCharacterChange LastChange => _body.Last;

	/// <summary>How many model switches, respawns and answered rewrites there were (features keep the count they saw).</summary>
	public int Switches => _body.Switches;
	public int Respawns => _body.Respawns;
	public int Redresses => _body.Redresses;

	/// <summary>Rewrites seen, answered or not (for checks).</summary>
	public int Rewrites => _body.Rewrites;

	// ------------------------------------------------------------------ the view

	/// <summary>The held weapon, or null.</summary>
	public BaseCombatWeapon Weapon { get; private set; }

	/// <summary>The held weapon's first-person view model, or null (none, or not held in first person).</summary>
	public GameObject ViewObject { get; private set; }

	/// <summary>The weapon's renderer in the view model, or null.</summary>
	public SkinnedModelRenderer ViewWeapon { get; private set; }

	/// <summary>The first-person arms on the view model, or null.</summary>
	public SkinnedModelRenderer Arms { get; private set; }

	/// <summary>The arms model's path ("" for none; kept while no weapon is held), and the weapon view model's ("" for none).</summary>
	public string ArmsModel => _view.Character;
	public string ViewWeaponModel { get; private set; } = "";

	/// <summary>Bumped by every change of the view: first seen, arms model switch, new view model, gone, rewrite answered.</summary>
	public int ViewVersion => _view.Version;

	/// <summary>The last change of the view.</summary>
	public PicassoCharacterChange ViewChange => _view.Last;

	/// <summary>How many arms model switches, new view models (weapon switches) and answered rewrites there were.</summary>
	public int ArmsSwitches => _view.Switches;
	public int ViewReplaced => _view.Respawns;
	public int ViewRedresses => _view.Redresses;

	// ------------------------------------------------------------------ others

	/// <summary>
	/// The body drawn for <paramref name="renderer"/> (any player's controller renderer): itself, or, when it is hidden
	/// from the game's view, the body something shows in its place (a direct child with its own drawn renderer, not
	/// clothing, not bone-merged onto it, not Picasso's). Null for none.
	/// </summary>
	public static SkinnedModelRenderer ShownBodyOf( SkinnedModelRenderer renderer )
	{
		if ( renderer is null || !renderer.IsValid() ) return null;
		if ( renderer.RenderOptions.Game ) return renderer;
		var standIn = StandInOf( renderer );
		return standIn is not null ? standIn : renderer;
	}

	static SkinnedModelRenderer StandInOf( SkinnedModelRenderer renderer )
	{
		foreach ( var child in renderer.GameObject.Children )
		{
			if ( child is null || !child.IsValid() || !child.Enabled || child.Name.StartsWith( OwnPrefix ) || child.Tags.Has( ClothingTag ) ) continue;
			var shown = child.Components.Get<SkinnedModelRenderer>();
			if ( shown is null || !shown.Enabled || shown.Model is null || !shown.RenderOptions.Game ) continue;
			// Bone-merged children are clothing, unless tagged as a body (the model selector's citizen-rigged models)
			if ( shown.BoneMergeTarget == renderer && !child.Tags.Has( BodyTag ) ) continue;
			return shown;
		}
		return null;
	}

	/// <summary>Looks now (the frame's own look runs by itself; checks call this to time it).</summary>
	public void Check()
	{
		if ( !PicassoGameScene.Is( Scene ) ) return;
		var now = RealTime.Now;
		var player = FindPlayer( now );
		CheckBody( player, now );
		CheckView( player, now );
	}

	PlayerController FindPlayer( float now )
	{
		if ( _player.IsValid() ) return _player;
		if ( now - _lookedAt < FindSeconds ) return null;
		_lookedAt = now;
		_player = Scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		return _player.IsValid() ? _player : null;
	}

	void CheckBody( PlayerController player, float now )
	{
		var renderer = player is not null ? player.Renderer : null;
		if ( renderer is not null && !renderer.IsValid() ) renderer = null;

		// The renderer, its model, its being drawn or its children changed: which body is shown is worked out again
		if ( renderer != _renderer || (renderer is not null && (renderer.Model != _rendererModel || renderer.RenderOptions.Game != _rendererDrawn
			|| (!_rendererDrawn && renderer.GameObject.Children.Count != _rendererChildren))) )
			Resolve( renderer );

		var body = Body;
		if ( body is not null && (!body.IsValid() || body.Model is null) )
		{
			Resolve( renderer );
			body = Body;
		}
		if ( body is null || !body.IsValid() || body.Model is null )
		{
			Body = null;
			_bodyId = 0;
			_settled = false;
			_body.See( 0, "", false, now );
			return;
		}

		var model = body.Model;
		var rewritten = false;
		if ( model == _bodyModel && _settled ) rewritten = Rewritten( body );
		if ( model != _bodyModel )
		{
			_bodyModel = model;
			_settled = false;
		}

		_body.See( _bodyId, model.ResourcePath ?? "", rewritten, now );
	}

	// Works out the body shown for the controller's renderer; a new one gets a new number
	void Resolve( SkinnedModelRenderer renderer )
	{
		if ( renderer != _renderer )
		{
			_dresser = null;
			_dresserFound = false;
			_dressing = false;
		}

		_renderer = renderer;
		_rendererModel = renderer is not null ? renderer.Model : null;
		_rendererDrawn = renderer is not null && renderer.RenderOptions.Game;
		_rendererChildren = renderer is not null ? renderer.GameObject.Children.Count : -1;

		var shown = renderer is null ? null : _rendererDrawn ? renderer : StandInOf( renderer );
		if ( renderer is not null && shown is null ) shown = renderer;
		StandsIn = shown is not null && shown != renderer;
		if ( shown == Body && shown is not null ) return;

		Body = shown;
		_bodyId = shown is null ? 0 : ++_ids;
		_bodyModel = null;
		_settled = false;
	}

	// Whether anything but Picasso changed the body since the features finished last frame
	bool Rewritten( SkinnedModelRenderer body )
	{
		var dresser = OwnDresser();
		var dressing = dresser is not null && dresser.IsValid() && dresser.IsDressing;
		var dressed = _dressing && !dressing;
		_dressing = dressing;

		if ( dressed || body.BodyGroups != _groups || (body.MaterialGroup ?? "") != _skin || body.Tint != _tint || body.MaterialOverride != _override ) return true;
		var children = body.GameObject.Children.Count;
		return children != _children && ClothingOf( body ) != _clothing;
	}

	// The game's Dresser dressing your renderer: found once per renderer
	Dresser OwnDresser()
	{
		if ( _dresserFound ) return _dresser;
		_dresserFound = true;
		_dresser = DresserOf( _renderer );
		return _dresser;
	}

	/// <summary>
	/// The game's Dresser dressing <paramref name="renderer"/> (any player's controller renderer), or null. Looks
	/// through the player's objects: call it once per body.
	/// </summary>
	public static Dresser DresserOf( SkinnedModelRenderer renderer )
	{
		if ( renderer is null || !renderer.IsValid() ) return null;
		foreach ( var dresser in renderer.GameObject.Root.Components.GetAll<Dresser>( FindMode.EverythingInSelfAndDescendants ) )
			if ( dresser.BodyTarget == renderer ) return dresser;
		return null;
	}

	// Clothing on the body that isn't Picasso's
	static int ClothingOf( SkinnedModelRenderer body )
	{
		var count = 0;
		foreach ( var child in body.GameObject.Children )
			if ( child is not null && child.IsValid() && child.Tags.Has( ClothingTag ) && !child.Name.StartsWith( OwnPrefix ) ) count++;
		return count;
	}

	// ------------------------------------------------------------------ the view

	void CheckView( PlayerController player, float now )
	{
		var weapon = HeldBy( player );
		var view = weapon is not null ? weapon.ViewModel : null;
		if ( view is not null && !view.IsValid() ) view = null;

		var stale = weapon != Weapon || view != ViewObject
			|| (view is not null && view.Children.Count != _viewChildren)
			|| (ViewWeapon is not null && (!ViewWeapon.IsValid() || ViewWeapon.Model != _viewWeaponModel))
			|| (Arms is not null && (!Arms.IsValid() || Arms.Model != _armsModel));
		if ( stale ) ResolveView( weapon, view );

		if ( ViewObject is null || (ViewWeapon is null && Arms is null) )
		{
			_viewSettled = false;
			_view.See( 0, "", false, now );
			return;
		}

		var rewritten = !stale && _viewSettled && ViewRewritten();
		_view.See( _viewId, _armsModel is not null ? _armsModel.ResourcePath ?? "" : "", rewritten, now );
	}

	PlayerInventory InventoryOf( PlayerController player )
	{
		if ( player is null ) return null;
		if ( _inventoryOwner != player.GameObject || !_inventory.IsValid() )
		{
			_inventoryOwner = player.GameObject;
			_inventory = player.GameObject.Components.Get<PlayerInventory>( FindMode.EverythingInSelfAndDescendants );
		}
		return _inventory.IsValid() ? _inventory : null;
	}

	BaseCombatWeapon HeldBy( PlayerController player )
	{
		var inventory = InventoryOf( player );
		var weapon = inventory is not null ? inventory.ActiveWeapon : null;
		return weapon is not null && weapon.IsValid() ? weapon : null;
	}

	// The view model's weapon and arms renderers; a new view model, weapon model or arms object gets a new number
	void ResolveView( BaseCombatWeapon weapon, GameObject view )
	{
		var renewed = view != ViewObject;
		Weapon = weapon;
		ViewObject = view;
		_viewChildren = view is not null ? view.Children.Count : -1;

		SkinnedModelRenderer weaponRenderer = null;
		SkinnedModelRenderer arms = null;
		if ( view is not null )
		{
			var model = view.Components.Get<ViewModel>( FindMode.EverythingInSelfAndDescendants );
			weaponRenderer = model is not null ? model.Renderer : null;
			arms = ArmsIn( view, weaponRenderer );
			if ( weaponRenderer is null ) weaponRenderer = WeaponIn( view, arms );
		}

		var weaponModel = weaponRenderer is not null ? weaponRenderer.Model : null;
		var armsModel = arms is not null ? arms.Model : null;
		if ( renewed || weaponRenderer != ViewWeapon || arms != Arms || weaponModel != _viewWeaponModel )
			_viewId = view is null ? 0 : ++_ids;

		ViewWeapon = weaponRenderer;
		Arms = arms;
		_viewWeaponModel = weaponModel;
		_armsModel = armsModel;
		ViewWeaponModel = weaponModel is not null ? weaponModel.ResourcePath ?? "" : "";
		_viewSettled = false;
	}

	// The arms: a renderer in the view model with "arms" or "hands" in its model's path, else one bone-merged onto
	// the weapon; never Picasso's own copies
	static SkinnedModelRenderer ArmsIn( GameObject view, SkinnedModelRenderer weapon )
	{
		SkinnedModelRenderer merged = null;
		foreach ( var renderer in view.GetComponentsInChildren<SkinnedModelRenderer>( true ) )
		{
			if ( renderer == weapon || renderer.Model is null || renderer.GameObject.Name.StartsWith( OwnPrefix ) ) continue;
			var path = (renderer.Model.ResourcePath ?? "").ToLowerInvariant();
			if ( path.Contains( "arms" ) || path.Contains( "hands" ) ) return renderer;
			if ( merged is null && weapon is not null && renderer.BoneMergeTarget == weapon ) merged = renderer;
		}
		return merged;
	}

	// A view model without the game's ViewModel component (a mounted weapon): its first renderer that isn't the arms
	// and isn't bone-merged onto something
	static SkinnedModelRenderer WeaponIn( GameObject view, SkinnedModelRenderer arms )
	{
		foreach ( var renderer in view.GetComponentsInChildren<SkinnedModelRenderer>( true ) )
		{
			if ( renderer == arms || renderer.Model is null || renderer.BoneMergeTarget is not null || renderer.GameObject.Name.StartsWith( OwnPrefix ) ) continue;
			return renderer;
		}
		return null;
	}

	/// <summary>
	/// The weapon's own renderer in a view model object: the game's <c>ViewModel</c>'s, else (a mounted game's view
	/// model, its own kind of view model) its first renderer that isn't the arms; null for none.
	/// </summary>
	public static SkinnedModelRenderer ViewWeaponIn( GameObject view )
	{
		if ( view is null || !view.IsValid() ) return null;
		var model = view.Components.Get<ViewModel>( FindMode.EverythingInSelfAndDescendants );
		if ( model is not null && model.Renderer is not null ) return model.Renderer;
		return WeaponIn( view, ArmsIn( view, null ) );
	}

	bool ViewRewritten()
	{
		if ( Arms is not null && Arms.IsValid() && ((Arms.MaterialGroup ?? "") != _armsSkin || Arms.BodyGroups != _armsGroups || Arms.Tint != _armsTint || Arms.MaterialOverride != _armsOverride) ) return true;
		return ViewWeapon is not null && ViewWeapon.IsValid() && ((ViewWeapon.MaterialGroup ?? "") != _weaponSkin || ViewWeapon.Tint != _weaponTint || ViewWeapon.MaterialOverride != _weaponOverride);
	}

	// ------------------------------------------------------------------ after the features

	// What the body and the view show once every feature has put Picasso on this frame
	void Settle()
	{
		if ( !PicassoGameScene.Is( Scene ) ) return;

		var body = Body;
		if ( body is not null && body.IsValid() && body.Model is not null )
		{
			_groups = body.BodyGroups;
			_skin = body.MaterialGroup ?? "";
			_tint = body.Tint;
			_override = body.MaterialOverride;
			var children = body.GameObject.Children.Count;
			if ( children != _children || !_settled ) _clothing = ClothingOf( body );
			_children = children;
			_settled = true;
		}

		if ( Arms is not null && Arms.IsValid() )
		{
			_armsSkin = Arms.MaterialGroup ?? "";
			_armsGroups = Arms.BodyGroups;
			_armsTint = Arms.Tint;
			_armsOverride = Arms.MaterialOverride;
		}
		if ( ViewWeapon is not null && ViewWeapon.IsValid() )
		{
			_weaponSkin = ViewWeapon.MaterialGroup ?? "";
			_weaponTint = ViewWeapon.Tint;
			_weaponOverride = ViewWeapon.MaterialOverride;
		}
		_viewSettled = ViewObject is not null;
	}
}
