/// <summary>
/// Your items' skins for other players and theirs for you: the payload you send (the skin in use on each item, the
/// held weapon first, and your finishes they use, at most <see cref="MaxPayloadLength"/> characters), and each other
/// player's received payload, dressed on the weapon in their hands (<see cref="PicassoWeaponRemotes"/>) under the
/// server's rules. Weapon effects aren't in it: they travel with the effects (<see cref="PicassoEffectsSystem"/>).
/// </summary>
public sealed class PicassoWeaponSharing
{
	/// <summary>The most characters a payload may be (items beyond it are left out).</summary>
	public const int MaxPayloadLength = 48000;

	Scene _scene;
	PicassoWeaponStore _store;
	PicassoWeaponSkins _skins;
	PicassoWeaponRemotes _remotes;
	int _payloadLength;

	public PicassoWeaponSharing( Scene scene, PicassoWeaponStore store, PicassoWeaponSkins skins, PicassoWeaponRemotes remotes )
	{
		_scene = scene;
		_store = store;
		_skins = skins;
		_remotes = remotes;
	}

	public PicassoWeaponRemotes Remotes => _remotes;

	public string ExportAll( string held )
	{
		var payload = new PicassoItemSkinPayload();
		var used = new List<string>();
		_payloadLength = 0;
		AddToPayload( payload, held, used );
		foreach ( var set in _store.Library.Items )
			if ( set.Item != held ) AddToPayload( payload, set.Item, used );

		foreach ( var name in used )
		{
			var index = _store.Library.FindFinish( name );
			if ( index < 0 ) continue;
			var share = new PicassoItemFinishShare();
			share.Name = name;
			share.Source = _store.Library.Finishes[index].Source;
			payload.Finishes.Add( share );
		}
		return Json.Serialize( payload );
	}

	// Adds the skin in use on key, while the payload has room (half the cap for skins, the rest for finishes and JSON)
	void AddToPayload( PicassoItemSkinPayload payload, string key, List<string> used )
	{
		var source = _skins.ActiveSource( key );
		if ( source == "" ) return;
		var cost = source.Length + key.Length + 64;
		if ( _payloadLength + cost > MaxPayloadLength / 2 ) return;
		_payloadLength += cost;

		var share = new PicassoItemSkinShare();
		share.Weapon = key;
		share.Source = source;
		payload.Items.Add( share );

		var look = _skins.LookOf( source );
		if ( look.Whole.Finish != "" && !used.Contains( look.Whole.Finish ) ) used.Add( look.Whole.Finish );
		foreach ( var part in look.Parts )
			if ( part.Finish != "" && !used.Contains( part.Finish ) ) used.Add( part.Finish );
	}

	public void ShowOn( GameObject player, string json )
	{
		if ( !player.IsValid() ) return;
		PicassoItemSkinPayload payload = null;
		if ( !string.IsNullOrWhiteSpace( json ) && json.Length <= MaxPayloadLength )
		{
			try
			{
				payload = Json.Deserialize<PicassoItemSkinPayload>( json );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso weapons: couldn't read a player's skins: {e.Message}" );
			}
		}
		_remotes.Receive( player, payload );
	}

	public string Refusal( string key )
	{
		var rules = _scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null || string.IsNullOrEmpty( key ) ) return "";
		var cosmetic = key.EndsWith( ".clothing" );
		var why = rules.WhyHidden( cosmetic ? PicassoAdminCapability.CosmeticSkins : PicassoAdminCapability.WeaponSkins );
		if ( why == "" ) why = rules.WhyHidden( PicassoAdminCapability.Finishes );
		if ( why == "" ) why = rules.WhyHidden( PicassoAdminCapability.WeaponEffects );
		if ( why == "" ) why = rules.ItemRefusal( cosmetic ? PicassoAdminItemKind.Cosmetic : PicassoAdminItemKind.Weapon, key, Connection.Local );
		return why;
	}
}
