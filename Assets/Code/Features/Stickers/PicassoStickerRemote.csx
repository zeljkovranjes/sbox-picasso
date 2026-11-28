/// <summary>
/// Another player's stickers here: their set, shown by a wearer on their body (the one drawn for their controller),
/// cosmetics and held weapon's world model, and heard for reactions through a weapon listener on their player object.
/// </summary>
public sealed class PicassoStickerRemote
{
	public string Id { get; private set; } = "";
	public PicassoStickerWearer Wearer { get; private set; }
	public PicassoStickerSet Set { get; private set; } = new PicassoStickerSet();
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
		Wearer.Wear( set, _version );
	}

	public void Tick( bool reactions, PicassoStickerReactions playing, PicassoStickerDesigns designs, PicassoStickerSystem system )
	{
		if ( Player is null || !Player.IsValid() )
		{
			Wearer.Tick( null, null, null, reactions );
			return;
		}

		if ( _controller is null || !_controller.IsValid() ) _controller = Player.Components.Get<PlayerController>( FindMode.EverythingInSelfAndDescendants );
		if ( _inventory is null || !_inventory.IsValid() ) _inventory = Player.Components.Get<PlayerInventory>( FindMode.EverythingInSelfAndDescendants );
		var body = _controller is null ? null : PicassoCharacterWatch.ShownBodyOf( _controller.Renderer );
		var weapon = _inventory is null ? null : _inventory.ActiveWeapon;
		system.ListenTo( Id, Player );
		Wearer.Tick( body, PicassoStickerSystem.WorldModelOf( weapon ), null, reactions );
		playing.Move( Id, _controller, Set, designs, Wearer );
		playing.HearActor( Id, Set, designs, Wearer );
		playing.Apply( Id, Wearer, Set, designs );
		if ( _effectsBuilt != Wearer.Built )
		{
			_effectsBuilt = Wearer.Built;
			playing.Effects.Wear( Id, Wearer, Set, designs );
		}
	}

	public void Clear()
	{
		Wearer.Clear();
	}
}
