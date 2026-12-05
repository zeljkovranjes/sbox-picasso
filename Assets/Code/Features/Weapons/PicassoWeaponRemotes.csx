/// <summary>
/// Other players' items, dressed in the skins their payloads carry (<see cref="PicassoWeaponSystem.ExportAll"/> on
/// their side, <see cref="Receive"/> here): one finish list per player and a dresser on the weapon in their hands, the
/// weapon looked up only when it changes. What shows is filtered by the server's rules
/// (<see cref="PicassoServerRulesSystem"/>) and your own choices, again whenever they change:
/// - a weapon's skin shows when weapon skins, that weapon and that skin (by fingerprint) show; a cosmetic's (keyed by
///   its <c>.clothing</c> path) when cosmetic skins, that cosmetic and that skin show; otherwise the item is as made;
/// - their own finishes resolve only while finishes show (a part naming one keeps its colour);
/// - attached effects stay only while weapon effects show, each unless blocked (by the fingerprint of its name); the
///   skin's script goes with them when weapon effects don't show;
/// - brush strokes stay only while paint shows.
/// Their sticker designs (as sent) resolve their skins' stickers (<see cref="DesignOf"/>).
/// </summary>
public sealed class PicassoWeaponRemotes
{
	const string CosmeticSuffix = ".clothing";

	Scene _scene;
	PicassoItemShapes _shapes;
	PicassoItemPatterns _patterns;
	PicassoItemSurfaces _surfaces;
	PicassoItemPresets _presets;
	PicassoItemCanvases _canvases;
	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();
	PicassoItemSkinSource _skinCode = new PicassoItemSkinSource();
	List<PicassoWeaponRemote> _remotes = new List<PicassoWeaponRemote>();

	public PicassoWeaponRemotes( Scene scene, PicassoItemShapes shapes, PicassoItemPatterns patterns, PicassoItemSurfaces surfaces, PicassoItemPresets presets, PicassoItemCanvases canvases )
	{
		_scene = scene;
		_shapes = shapes;
		_patterns = patterns;
		_surfaces = surfaces;
		_presets = presets;
		_canvases = canvases;
	}

	/// <summary>Takes <paramref name="player"/>'s payload (<paramref name="payload"/>, null for nothing), replacing any earlier one.</summary>
	public void Receive( GameObject player, PicassoItemSkinPayload payload )
	{
		var remote = Ensure( player );
		remote.Sent.Clear();
		remote.SentFinishes = new List<PicassoItemFinish>();
		remote.Designs.Clear();
		if ( payload is not null )
		{
			foreach ( var item in payload.Items )
			{
				if ( item is null || string.IsNullOrEmpty( item.Weapon ) || (item.Source ?? "").Length > PicassoItemCode.MaxSource ) continue;
				remote.Sent[item.Weapon] = item.Source ?? "";
			}
			foreach ( var share in payload.Finishes )
			{
				if ( share is null || string.IsNullOrEmpty( share.Name ) || remote.SentFinishes.Count >= PicassoItemSkinLibrary.MaxFinishes ) continue;
				var finish = new PicassoItemFinish();
				finish.Name = share.Name;
				_finishCode.Read( finish, share.Source ?? "" );
				remote.SentFinishes.Add( finish );
			}
			if ( payload.Designs is not null )
			{
				foreach ( var design in payload.Designs )
				{
					if ( remote.Designs.Count >= PicassoWeaponSharing.MaxDesigns ) break;
					if ( !PicassoWeaponSkins.DesignFits( design ) ) continue;
					remote.Designs[design.Name] = design.Code;
				}
			}
		}
		Filter( remote, Rules() );
	}

	/// <summary>Takes <paramref name="player"/>'s skins off their weapon and forgets them.</summary>
	public void Forget( GameObject player )
	{
		var remote = Of( player );
		if ( remote is null ) return;
		remote.Dresser.Clear();
		_remotes.Remove( remote );
	}

	/// <summary>
	/// The skin code <paramref name="player"/> has in use on <paramref name="key"/> that shows here, with what their effects
	/// lay over it; "" for none.
	/// </summary>
	public string SourceOf( GameObject player, string key )
	{
		var remote = Of( player );
		if ( remote is null || string.IsNullOrEmpty( key ) ) return "";
		return Shown( remote, key );
	}

	/// <summary>The skin code shown on the weapon <paramref name="player"/> holds now (as <see cref="SourceOf"/>); "" for none.</summary>
	public string HeldSourceOf( GameObject player )
	{
		var remote = Of( player );
		return remote is null ? "" : SourceOf( player, remote.Held );
	}

	/// <summary>The finish called <paramref name="name"/> as <paramref name="player"/>'s items resolve it here (their own only while finishes show), or null.</summary>
	public PicassoItemFinish FinishOf( GameObject player, string name )
	{
		var remote = Of( player );
		return remote is null ? null : remote.Finishes.Find( name );
	}

	/// <summary>The code of the sticker design called <paramref name="name"/> that <paramref name="player"/>'s payload carries, "" for none.</summary>
	public string DesignOf( GameObject player, string name )
	{
		var remote = Of( player );
		if ( remote is null || string.IsNullOrEmpty( name ) || !remote.Designs.ContainsKey( name ) ) return "";
		return remote.Designs[name];
	}

	/// <summary>Lays <paramref name="lines"/> ("key\tstatement") over <paramref name="player"/>'s skins; true when that changed anything.</summary>
	public bool Overlay( GameObject player, List<string> lines )
	{
		var remote = Ensure( player );
		if ( !remote.Overlay.Set( lines ) ) return false;
		remote.Version++;
		return true;
	}

	// The code shown on remote's key: their skin as filtered, and their effects' overlay where skins of its kind show
	static string Shown( PicassoWeaponRemote remote, string key )
	{
		var source = remote.Sources.ContainsKey( key ) ? remote.Sources[key] : "";
		if ( !remote.Overlay.Any ) return source;
		var allowed = key.EndsWith( CosmeticSuffix ) ? remote.CosmeticSkinsShow : remote.WeaponSkinsShow;
		return allowed ? remote.Overlay.Apply( key, remote.Held, source ) : source;
	}

	/// <summary>A dresser for one of <paramref name="player"/>'s items (a worn cosmetic): their finishes resolve in it.</summary>
	public PicassoItemSkinDresser NewDresser( GameObject player )
	{
		var remote = Ensure( player );
		return new PicassoItemSkinDresser( _shapes, remote.Finishes, _patterns, _surfaces, _canvases );
	}

	/// <summary>
	/// Every frame: each player's held weapon in its skin (<paramref name="skins"/> reads code into a look). True when
	/// the rules changed what shows of anyone (the caller bumps the finishes' version so other dressers show it again).
	/// No delegate is kept or passed: the kept GameMenu objects can't hotload-upgrade a stored lambda.
	/// </summary>
	public bool Show( PicassoWeaponSkins skins )
	{
		var rules = Rules();
		var version = rules is null ? 0 : rules.Version;
		var changed = false;
		for ( int i = _remotes.Count - 1; i >= 0; i-- )
		{
			var remote = _remotes[i];
			if ( !remote.Player.IsValid() )
			{
				remote.Dresser.Clear();
				_remotes.RemoveAt( i );
				continue;
			}

			if ( remote.RulesVersion != version )
			{
				Filter( remote, rules );
				changed = true;
			}

			if ( !remote.Inventory.IsValid() ) remote.Inventory = remote.Player.Components.Get<PlayerInventory>( FindMode.EverythingInSelfAndDescendants );
			var weapon = remote.Inventory.IsValid() ? remote.Inventory.ActiveWeapon : null;
			var world = weapon.IsValid() ? weapon.WorldModel : null;
			// A mounted game's weapon gets its model a moment after its world model is made: looked for until it has one
			if ( world != remote.World || (remote.Renderer is not null && !remote.Renderer.IsValid()) || (remote.Renderer is null && world.IsValid()) )
			{
				remote.World = world;
				remote.Renderer = PicassoWeaponHands.RendererOf( world );
			}

			var renderer = remote.Renderer;
			var key = renderer is not null && renderer.IsValid() && renderer.Model is not null ? renderer.Model.ResourcePath ?? "" : "";
			remote.Held = key;
			var source = key != "" ? Shown( remote, key ) : "";
			remote.Dresser.Show( renderer, skins.LookOf( source ), source, remote.Version );
		}
		return changed;
	}

	// ---- What shows

	PicassoServerRulesSystem Rules() => _scene is null ? null : _scene.GetSystem<PicassoServerRulesSystem>();

	// Works out what of remote's payload shows under rules (null: no rules, everything shows)
	void Filter( PicassoWeaponRemote remote, PicassoServerRulesSystem rules )
	{
		remote.RulesVersion = rules is null ? 0 : rules.Version;
		remote.Version++;
		remote.Sources.Clear();
		var who = rules is null || remote.Player.Network is null ? null : remote.Player.Network.Owner;

		remote.Finishes.Custom = rules is null || rules.Shows( PicassoAdminCapability.Finishes, who ) ? remote.SentFinishes : new List<PicassoItemFinish>();
		var effects = rules is null || rules.Shows( PicassoAdminCapability.WeaponEffects, who );
		var paint = rules is null || rules.Shows( PicassoAdminCapability.Paint, who );
		remote.WeaponSkinsShow = rules is null || rules.Shows( PicassoAdminCapability.WeaponSkins, who );
		remote.CosmeticSkinsShow = rules is null || rules.Shows( PicassoAdminCapability.CosmeticSkins, who );

		foreach ( var key in remote.Sent.Keys )
		{
			var source = remote.Sent[key];
			if ( rules is not null && !Shows( rules, key, source, who ) ) continue;
			var shown = rules is null ? source : WithoutHeldEffects( rules, source, effects, who );
			// The skin's script runs as a weapon effect: held back with them
			if ( !effects ) shown = _skinCode.WithoutScript( shown );
			remote.Sources[key] = paint ? shown : WithoutPaint( shown );
		}
	}

	// The skin's code without its brush strokes (the server hides this player's paint), its script kept; the code as it
	// is when it has none
	string WithoutPaint( string source )
	{
		if ( !source.Contains( ".Paint(" ) ) return source;
		var look = _skinCode.Read( source );
		foreach ( var part in look.Parts ) part.Strokes.Clear();
		look.Tidy();
		return _skinCode.Rewrite( source, look );
	}

	static bool Shows( PicassoServerRulesSystem rules, string key, string source, Connection who )
	{
		var fingerprint = PicassoFingerprint.Of( source );
		if ( key.EndsWith( CosmeticSuffix ) )
		{
			return rules.Shows( PicassoAdminCapability.CosmeticSkins, who )
				&& rules.ShowsItem( PicassoAdminItemKind.CosmeticSkin, fingerprint, who )
				&& rules.ShowsItem( PicassoAdminItemKind.Cosmetic, key, who );
		}
		return rules.Shows( PicassoAdminCapability.WeaponSkins, who )
			&& rules.ShowsItem( PicassoAdminItemKind.Weapon, key, who )
			&& rules.ShowsItem( PicassoAdminItemKind.WeaponSkin, fingerprint, who );
	}

	// The skin's code without the effects held back (all of them when effects don't show), its script kept; the code as
	// sent when none are
	string WithoutHeldEffects( PicassoServerRulesSystem rules, string source, bool effects, Connection who )
	{
		if ( !source.Contains( "Effects" ) ) return source;
		var look = _skinCode.Read( source );
		var removed = false;
		for ( int i = look.Effects.Count - 1; i >= 0; i-- )
		{
			if ( effects && rules.ShowsItem( PicassoAdminItemKind.WeaponEffect, PicassoFingerprint.Of( look.Effects[i] ), who ) ) continue;
			look.Effects.RemoveAt( i );
			removed = true;
		}
		return removed ? _skinCode.Rewrite( source, look ) : source;
	}

	PicassoWeaponRemote Ensure( GameObject player )
	{
		var remote = Of( player );
		if ( remote is not null ) return remote;
		remote = new PicassoWeaponRemote();
		remote.Player = player;
		remote.Finishes = new PicassoItemFinishCatalog( _presets );
		remote.Dresser = new PicassoItemSkinDresser( _shapes, remote.Finishes, _patterns, _surfaces, _canvases );
		// Their weapon's world model, part by part even when it has bones (as yours)
		remote.Dresser.Rigid = true;
		_remotes.Add( remote );
		return remote;
	}

	PicassoWeaponRemote Of( GameObject player )
	{
		foreach ( var remote in _remotes )
			if ( remote.Player == player ) return remote;
		return null;
	}
}
