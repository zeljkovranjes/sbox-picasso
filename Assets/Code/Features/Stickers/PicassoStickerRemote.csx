/// <summary>
/// Another player's stickers here: their set, and the stickers the skin on the weapon in their hands carries (as it
/// shows here, <see cref="PicassoWeaponSystem.RemoteSource"/>), shown together (<see cref="Worn"/>) by a wearer on their
/// body (the one drawn for their controller), cosmetics and held weapon's world model, and heard for reactions through
/// a weapon listener on their player object.
/// </summary>
public sealed class PicassoStickerRemote
{
	public string Id { get; private set; } = "";
	public PicassoStickerWearer Wearer { get; private set; }
	/// <summary>The set they sent.</summary>
	public PicassoStickerSet Set { get; private set; } = new PicassoStickerSet();
	/// <summary>What shows: <see cref="Set"/>, then their held skin's stickers.</summary>
	public PicassoStickerWorn Worn { get; private set; } = new PicassoStickerWorn();
	public GameObject Player { get; private set; }

	int _version;
	int _effectsBuilt = -1;
	PlayerController _controller;
	PlayerInventory _inventory;

	public PicassoStickerRemote( string id, PicassoStickerWearer wearer )
	{
		Id = id;
		Wearer = wearer;
	}

	public void Show( GameObject player, PicassoStickerSet set )
	{
		if ( Player != player )
		{
			Player = player;
			_controller = null;
			_inventory = null;
		}

		Set = set;
		_version++;
	}

	public void Tick( bool reactions, PicassoStickerReactions playing, PicassoStickerDesigns designs, PicassoStickerSystem system, PicassoWeaponSystem weapons )
	{
		if ( Player is null || !Player.IsValid() )
		{
			Wearer.Tick( null, null, null, reactions );
			return;
		}

		if ( _inventory is null || !_inventory.IsValid() ) _inventory = Player.Components.Get<PlayerInventory>( FindMode.EverythingInSelfAndDescendants );
		var weapon = _inventory is null ? null : _inventory.ActiveWeapon;
		var world = PicassoStickerSystem.WorldModelOf( weapon );
		var key = PicassoStickerSystem.KeyOf( world );
		var source = weapons is null || key == "" ? "" : weapons.RemoteSource( Player, key );
		Worn.Update( Set, _version, weapons, source, key, Player, designs );
		var shown = Worn.Set;
		Wearer.Wear( shown, Worn.Version );
		// Nothing to wear (no stickers of their own, a skin without any): only what was shown taken off
		if ( shown.Placements.Count == 0 ) Wearer.Tick( null, null, null, reactions );
		else
		{
			if ( _controller is null || !_controller.IsValid() ) _controller = Player.Components.Get<PlayerController>( FindMode.EverythingInSelfAndDescendants );
			var body = _controller is null ? null : PicassoCharacterWatch.ShownBodyOf( _controller.Renderer );
			system.ListenTo( Id, Player );
			Wearer.Tick( body, world, null, reactions );
			playing.Move( Id, _controller, shown, designs, Wearer );
			playing.HearActor( Id, shown, designs, Wearer );
			playing.Apply( Id, Wearer, shown, designs );
		}

		if ( _effectsBuilt != Wearer.Built )
		{
			_effectsBuilt = Wearer.Built;
			playing.Effects.Wear( Id, Wearer, shown, designs );
		}
	}

	public void Clear()
	{
		Wearer.Clear();
	}
}
