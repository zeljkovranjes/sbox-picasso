/// <summary>
/// The workshop's one line to weapons and skins (Features/Weapons' <c>PicassoWeaponSystem</c>, whose skins are kept per
/// item key for weapons and cosmetics alike): the held weapon and worn cosmetics, your skins and finishes to publish,
/// and wearing, forking or applying ones from the workshop. Every weapon or skin call lives in this file and nowhere
/// else in the workshop. A skin is keyed by what it is for: a weapon's world model path, or a cosmetic's clothing path.
/// Each method that does something returns what to tell the player.
/// </summary>
public sealed class PicassoWorkshopApply
{
	PicassoShareRules _rules = new PicassoShareRules();
	PicassoItemSkinSource _skinCode = new PicassoItemSkinSource();
	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();

	PicassoWeaponSystem Weapons => Game.ActiveScene.GetSystem<PicassoWeaponSystem>();

	/// <summary>The display name of weapon or cosmetic <paramref name="key"/>: the weapon's own name ("Physgun"), a cosmetic's from its path.</summary>
	public string TargetName( string key ) => IsCosmetic( key ) || Weapons is null ? _rules.NameOfPath( key ) : Weapons.WeaponName( key );

	/// <summary>The cosmetics you're wearing (their clothing paths).</summary>
	public List<string> WornCosmetics()
	{
		var worn = new List<string>();
		var dresser = Game.ActiveScene.GetSystem<PicassoDresserSystem>();
		foreach ( var cosmetic in dresser.Cosmetics.Worn )
			if ( cosmetic.Item != "" && !worn.Contains( cosmetic.Item ) ) worn.Add( cosmetic.Item );
		return worn;
	}

	/// <summary>Everything inside a skin's or finish's JSON (<paramref name="kind"/> says which), a line each, for its page.</summary>
	public List<string> Details( string kind, string json )
	{
		var lines = new List<string>();
		var payload = Read( json );
		if ( payload is null ) return lines;
		if ( kind == PicassoShareRules.FinishKind )
		{
			var finish = new PicassoItemFinish();
			_finishCode.Read( finish, payload.Source );
			lines.Add( "Made from: " + finish.Base );
			lines.Add( "Colour: " + finish.Colour );
			lines.Add( "Metal: " + Percent( finish.Metalness ) + "   Rough: " + (finish.Roughness < 0f ? "original" : Percent( finish.Roughness )) );
			if ( finish.Glow > 0f ) lines.Add( "Glow: " + Percent( finish.Glow ) );
			return lines;
		}

		if ( payload.Weapon != "" ) lines.Add( (kind == PicassoShareRules.CosmeticSkinKind ? "Cosmetic: " : "Weapon: ") + TargetName( payload.Weapon ) );
		var look = _skinCode.Read( payload.Source );
		if ( !look.Whole.IsEmpty ) lines.Add( "Whole: " + Describe( look.Whole ) );
		foreach ( var part in look.Parts )
			if ( !part.IsEmpty ) lines.Add( part.Name + ": " + Describe( part ) );
		foreach ( var effect in look.Effects ) lines.Add( "Effect: " + effect );
		if ( lines.Count <= 1 ) lines.Add( "Original" );
		return lines;
	}

	static string Percent( float value ) => (int)MathF.Round( value * 100f ) + "%";

	static string Describe( PicassoItemPaint paint )
	{
		var text = "";
		if ( paint.Colour != "" ) text += paint.Colour;
		if ( paint.Finish != "" ) text += (text == "" ? "" : ", ") + paint.Finish;
		if ( paint.Pattern != "" ) text += (text == "" ? "" : ", ") + paint.Pattern + " pattern";
		if ( paint.Motion != "" ) text += (text == "" ? "" : ", ") + paint.Motion + " motion";
		return text;
	}

	static PicassoSharePayload Read( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoSharePayload>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso workshop: couldn't read a skin or finish ({json.Length} characters): {e.Message}" );
			return null;
		}
	}

	/// <summary>Shows a skin or finish (<paramref name="kind"/>) on you without keeping it, until <see cref="EndTryOn"/>.</summary>
	public string TryOn( string kind, string json )
	{
		var payload = Read( json );
		if ( payload is null ) return "This one can't be read.";
		var weapons = Weapons;
		if ( kind == PicassoShareRules.FinishKind )
		{
			if ( weapons.Held == "" ) return "Hold a weapon to try it on.";
			var name = weapons.TryOnFinish( json );
			if ( name == "" ) return "This finish can't be read.";
			weapons.TryOn( weapons.Held, "Skin.Finish = " + _skinCode.Code.Quote( name ) + ";" );
			return "";
		}
		if ( kind == PicassoShareRules.CosmeticSkinKind )
		{
			if ( !WornCosmetics().Contains( payload.Weapon ) ) return "Wear the " + TargetName( payload.Weapon ) + " to try it on.";
			weapons.TryOn( payload.Weapon, payload.Source );
			return "";
		}
		if ( weapons.Held == "" ) return "Hold a weapon to try it on.";
		if ( payload.Weapon != weapons.Held ) return "Hold the " + TargetName( payload.Weapon ) + " to try it on.";
		weapons.TryOn( payload.Weapon, payload.Source );
		return "";
	}

	/// <summary>Takes off what <see cref="TryOn"/> showed.</summary>
	public void EndTryOn() => Weapons.StopTryOn();

	/// <summary>Takes off a skin <see cref="WearSkin"/> or <see cref="WearCosmeticSkin"/> put on (your copy stays in your skins).</summary>
	public string TakeOff( string kind, string json )
	{
		if ( kind == PicassoShareRules.FinishKind ) return "A finish isn't worn: it stays in your finishes.";
		var payload = Read( json );
		if ( payload is null || payload.Weapon == "" ) return "This one can't be read.";
		var weapons = Weapons;
		weapons.UseSkin( payload.Weapon, -1 );
		return "Your " + TargetName( payload.Weapon ) + " is the original again; the skin stays in your skins.";
	}

	// ---- Weapons

	/// <summary>Whether there are weapons to dress (the Weapons system is there).</summary>
	public bool HasWeapons => Weapons is not null;

	/// <summary>What to say where weapon things would show while there are none.</summary>
	public string WeaponsUnavailable => "Make a skin in Weapons first.";

	/// <summary>The held weapon's key (its world model path); "" for none.</summary>
	public string HeldWeapon() => Weapons.Held;

	/// <summary>The weapons you have skins for.</summary>
	public List<string> SkinnedWeapons() => Skinned( false );

	// The items with at least one skin: cosmetics (clothing paths) or weapons (everything else)
	List<string> Skinned( bool cosmetics )
	{
		var keys = new List<string>();
		foreach ( var set in Weapons.Library.Items )
			if ( set.Skins.Count > 0 && IsCosmetic( set.Item ) == cosmetics ) keys.Add( set.Item );
		return keys;
	}

	static bool IsCosmetic( string key ) => key.EndsWith( ".clothing", StringComparison.OrdinalIgnoreCase );

	// The weapons this game knows (held, carried, skinned), asked again at most once a second
	List<string> _knownWeapons;
	float _knownAt = -10f;

	/// <summary>
	/// The model a share's card turns in 3D (<see cref="PicassoTurntable"/>): a skin's or weapon effect's weapon when this
	/// game knows that weapon, a cosmetic skin's cosmetic from the mounted catalog; "" for every other share. A path
	/// from a share is only ever used when it is in one of those lists (no shared string reaches <c>Model.Load</c>).
	/// </summary>
	public string PreviewModel( PicassoShare share )
	{
		var target = share.Target ?? "";
		if ( target == "" ) return "";
		var kind = share.Kind;
		if ( kind == PicassoShareRules.SkinKind || kind == PicassoShareRules.WeaponEffectKind )
		{
			var weapons = Weapons;
			if ( weapons is null || !target.EndsWith( ".vmdl", StringComparison.OrdinalIgnoreCase ) ) return "";
			if ( _knownWeapons is null || RealTime.Now - _knownAt > 1f )
			{
				_knownWeapons = weapons.KnownWeapons();
				_knownAt = RealTime.Now;
			}
			return _knownWeapons.Contains( target ) ? target : "";
		}
		if ( kind != PicassoShareRules.CosmeticSkinKind ) return "";
		var dresser = Game.ActiveScene.GetSystem<PicassoDresserSystem>();
		var item = dresser is null || dresser.Catalog is null ? null : dresser.Catalog.Find( target );
		return item is null ? "" : item.Model ?? "";
	}

	/// <summary>How many skins you have for weapon <paramref name="key"/>.</summary>
	public int SkinCount( string key ) => Weapons.SkinCount( key );

	/// <summary>The name of your skin <paramref name="index"/> for weapon <paramref name="key"/>.</summary>
	public string SkinName( string key, int index ) => Weapons.SkinName( key, index );

	/// <summary>Your skin <paramref name="index"/> for weapon <paramref name="key"/> as JSON to publish; "" if none.</summary>
	public string ExportSkin( string key, int index ) => Weapons.ExportSkin( key, index );

	/// <summary>Adds a published weapon skin to its weapon's skins (or finds it there) and puts it on that weapon.</summary>
	public string WearSkin( string json ) => Wear( json );

	/// <summary>Adds a published weapon or cosmetic skin to its item's skins (or finds it there) and picks it, to edit; returns the item's key, "" when it couldn't.</summary>
	public string ForkSkin( string json )
	{
		var payload = Read( json );
		var weapons = Weapons;
		var index = weapons.ImportSkin( json );
		if ( payload is null || index < 0 ) return "";
		weapons.UseSkin( payload.Weapon, index );
		return payload.Weapon;
	}

	string Wear( string json )
	{
		var payload = Read( json );
		var weapons = Weapons;
		var index = weapons.ImportSkin( json );
		if ( payload is null || index < 0 ) return "That skin can't be added: it's unreadable or that item has the most skins.";
		weapons.UseSkin( payload.Weapon, index );
		return "Wearing “" + weapons.SkinName( payload.Weapon, index ) + "” on your " + TargetName( payload.Weapon ) + ".";
	}

	/// <summary>What to say where finishes would show while there are none.</summary>
	public string FinishesUnavailable => "Make a finish in Weapons first.";

	/// <summary>How many finishes you made.</summary>
	public int FinishCount() => Weapons.FinishCount;

	/// <summary>The name of your finish <paramref name="index"/>.</summary>
	public string FinishName( int index ) => Weapons.FinishName( index );

	/// <summary>Your finish <paramref name="index"/> as JSON to publish; "" if none.</summary>
	public string ExportFinish( int index ) => Weapons.ExportFinish( index );

	/// <summary>Adds a published finish to yours (or finds it there).</summary>
	public string ApplyFinish( string json )
	{
		var weapons = Weapons;
		var index = weapons.ImportFinish( json );
		if ( index < 0 ) return "That finish can't be added: it's unreadable or you have the most finishes.";
		return "“" + weapons.FinishName( index ) + "” is in your finishes: pick it for any weapon or cosmetic.";
	}

	/// <summary>Adds a published finish to yours (or finds it there), to edit; returns its name, "" when it couldn't.</summary>
	public string ForkFinish( string json )
	{
		var weapons = Weapons;
		var index = weapons.ImportFinish( json );
		return index < 0 ? "" : weapons.FinishName( index );
	}

	/// <summary>Puts effect <paramref name="effect"/> (an index in your effects) on the held weapon's skin.</summary>
	public string AttachEffect( int effect )
	{
		var weapons = Weapons;
		var key = weapons.Held;
		if ( key == "" ) return "It's in your effects: hold a weapon to put it on.";
		var names = weapons.LibraryEffects();
		if ( effect < 0 || effect >= names.Count ) return "It's in your effects.";
		var skin = weapons.ActiveSkin( key );
		if ( skin < 0 )
		{
			skin = weapons.CreateSkin( key, "Skin " + (weapons.SkinCount( key ) + 1) );
			if ( skin < 0 ) return "It's in your effects: this weapon has the most skins.";
			weapons.UseSkin( key, skin );
		}
		if ( !weapons.SkinEffects( key, skin ).Contains( names[effect] ) ) weapons.AttachEffect( key, skin, names[effect] );
		return "“" + names[effect] + "” is on your " + weapons.WeaponName( key ) + ".";
	}

	/// <summary>Takes effect <paramref name="effect"/> (an index in your effects) off the held weapon's skin; it stays in your effects.</summary>
	public string DetachEffect( int effect )
	{
		var weapons = Weapons;
		var key = weapons.Held;
		var names = weapons.LibraryEffects();
		if ( effect < 0 || effect >= names.Count ) return "It isn't on your weapon.";
		var skin = key == "" ? -1 : weapons.ActiveSkin( key );
		if ( skin < 0 || !weapons.SkinEffects( key, skin ).Contains( names[effect] ) ) return "“" + names[effect] + "” isn't on the weapon you hold.";
		weapons.DetachEffect( key, skin, names[effect] );
		return "Took off “" + names[effect] + "” from your " + weapons.WeaponName( key ) + "; it stays in your effects.";
	}

	// ---- Cosmetic skins (the same skins, keyed by a cosmetic's clothing path)

	/// <summary>Whether cosmetics have skins.</summary>
	public bool HasCosmeticSkins => Weapons is not null;

	/// <summary>What to say where cosmetic skins would show while there are none.</summary>
	public string CosmeticsUnavailable => "Make a skin for a cosmetic in Dresser first.";

	/// <summary>The cosmetics you have skins for (clothing paths).</summary>
	public List<string> SkinnedCosmetics() => Skinned( true );

	/// <summary>How many skins you have for cosmetic <paramref name="key"/>.</summary>
	public int CosmeticSkinCount( string key ) => Weapons.SkinCount( key );

	/// <summary>The name of your skin <paramref name="index"/> for cosmetic <paramref name="key"/>.</summary>
	public string CosmeticSkinName( string key, int index ) => Weapons.SkinName( key, index );

	/// <summary>Your skin <paramref name="index"/> for cosmetic <paramref name="key"/> as JSON to publish; "" if none.</summary>
	public string ExportCosmeticSkin( string key, int index ) => Weapons.ExportSkin( key, index );

	/// <summary>Adds a published cosmetic skin to its cosmetic's skins (or finds it there) and puts it on that cosmetic.</summary>
	public string WearCosmeticSkin( string json ) => Wear( json );
}
