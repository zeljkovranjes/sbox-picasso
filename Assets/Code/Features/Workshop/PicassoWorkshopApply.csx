/// <summary>
/// The workshop's one line to weapons and skins (Features/Weapons' <c>PicassoWeaponSystem</c>, whose skins are kept per
/// item key for weapons and cosmetics alike): the held weapon and worn cosmetics, your skins and finishes to publish,
/// and wearing, forking or applying ones from the workshop. Every weapon or skin call lives in this file and nowhere
/// else in the workshop. A skin is keyed by what it is for: a weapon's world model path, or a cosmetic's clothing path.
/// A skin travels as <c>ExportSkin</c>'s JSON: its code (the look, and the script that runs while it is held), the
/// effects it attaches and the sticker designs of the author's own its stickers name; trying on, wearing and forking
/// keep all of it. Each method that does something returns what to tell the player.
/// </summary>
public sealed class PicassoWorkshopApply
{
	/// <summary>A skin's mark in <see cref="SkinMarks"/>: it has a script.</summary>
	public const int ScriptMark = 1;
	/// <summary>A skin's mark in <see cref="SkinMarks"/>: it carries stickers.</summary>
	public const int StickersMark = 2;

	PicassoShareRules _rules = new PicassoShareRules();
	PicassoItemSkinSource _skinCode = new PicassoItemSkinSource();
	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();
	// SkinMarks by share id (a share's item never changes)
	Dictionary<string, int> _marks = new Dictionary<string, int>();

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

		var skin = ReadSkin( json );
		if ( skin is null ) return lines;
		var weapon = skin.Weapon ?? "";
		if ( weapon != "" ) lines.Add( (kind == PicassoShareRules.CosmeticSkinKind ? "Cosmetic: " : "Weapon: ") + TargetName( weapon ) );
		var look = _skinCode.Read( skin.Source ?? "" );
		if ( !look.Whole.IsEmpty ) lines.Add( "Whole: " + Describe( look.Whole ) );
		foreach ( var part in look.Parts )
			if ( !part.IsEmpty ) lines.Add( part.Name + ": " + Describe( part ) );
		foreach ( var effect in look.Effects ) lines.Add( "Effect: " + effect );
		var stickers = look.Stickers;
		if ( stickers is not null && stickers.Count > 0 ) lines.Add( "Stickers: " + stickers.Count + " (" + StickerNames( stickers ) + ")" );
		var designs = DesignNames( skin );
		if ( designs != "" ) lines.Add( "Sticker designs: " + designs );
		if ( look.HasScript ) lines.Add( "Script: " + ScriptLines( look.Script ) + (kind == PicassoShareRules.SkinKind ? " lines, runs while the weapon is held" : " lines") );
		if ( lines.Count <= 1 ) lines.Add( "Original" );
		return lines;
	}

	/// <summary>
	/// What skin share <paramref name="id"/> (its item <paramref name="json"/>) has beyond a plain look, for its card's
	/// chips: <see cref="ScriptMark"/> and <see cref="StickersMark"/>, 0 for neither. Read once a share.
	/// </summary>
	public int SkinMarks( string id, string json )
	{
		if ( _marks.ContainsKey( id ) ) return _marks[id];
		var marks = 0;
		var skin = ReadSkin( json );
		if ( skin is not null )
		{
			var look = _skinCode.Read( skin.Source ?? "" );
			if ( look.HasScript ) marks |= ScriptMark;
			if ( look.Stickers is not null && look.Stickers.Count > 0 ) marks |= StickersMark;
		}
		if ( _marks.Count >= 256 ) _marks.Clear();
		_marks[id] = marks;
		return marks;
	}

	// The distinct design names the stickers show
	static string StickerNames( List<PicassoStickerPlacement> stickers )
	{
		var names = new List<string>();
		foreach ( var sticker in stickers )
			if ( sticker is not null && sticker.Sticker != "" && !names.Contains( sticker.Sticker ) ) names.Add( sticker.Sticker );
		return string.Join( ", ", names );
	}

	// The author's own designs the skin carries, by name
	static string DesignNames( PicassoItemSkinShare skin )
	{
		var names = new List<string>();
		if ( skin.Designs is null ) return "";
		foreach ( var design in skin.Designs )
			if ( design is not null && !string.IsNullOrEmpty( design.Name ) && !names.Contains( design.Name ) ) names.Add( design.Name );
		return string.Join( ", ", names );
	}

	// The script's lines with something on them other than a comment
	static int ScriptLines( string script )
	{
		var count = 0;
		foreach ( var line in (script ?? "").Split( '\n' ) )
		{
			var text = line.Trim();
			if ( text != "" && !text.StartsWith( "//" ) ) count++;
		}
		return count;
	}

	static string Percent( float value ) => (int)MathF.Round( value * 100f ) + "%";

	static string Describe( PicassoItemPaint paint )
	{
		var text = "";
		if ( paint.Hidden ) text = "hidden";
		if ( paint.Colour != "" ) text += (text == "" ? "" : ", ") + paint.Colour;
		if ( paint.Finish != "" ) text += (text == "" ? "" : ", ") + paint.Finish;
		if ( paint.Metalness >= 0f ) text += (text == "" ? "" : ", ") + "metal " + Percent( paint.Metalness );
		if ( paint.Roughness >= 0f ) text += (text == "" ? "" : ", ") + "rough " + Percent( paint.Roughness );
		if ( paint.Glow >= 0f ) text += (text == "" ? "" : ", ") + "glow " + Percent( paint.Glow );
		if ( paint.Pattern != "" ) text += (text == "" ? "" : ", ") + paint.Pattern + " pattern";
		if ( paint.Motion != "" ) text += (text == "" ? "" : ", ") + paint.Motion + " motion";
		return text;
	}

	// A skin's JSON as it travels (code, effects, designs); null when it can't be read
	static PicassoItemSkinShare ReadSkin( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoItemSkinShare>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso workshop: couldn't read a skin ({json.Length} characters): {e.Message}" );
			return null;
		}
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

	/// <summary>
	/// Shows a skin or finish (<paramref name="kind"/>) on you without keeping it, until <see cref="EndTryOn"/>: a skin
	/// whole (<c>TryOnShare</c>: its look, stickers and the designs they need, and its script running while held).
	/// </summary>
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
			return weapons.TryOnShare( json ) == "" ? "This skin can't be read." : "";
		}
		if ( weapons.Held == "" ) return "Hold a weapon to try it on.";
		if ( payload.Weapon != weapons.Held ) return "Hold the " + TargetName( payload.Weapon ) + " to try it on.";
		return weapons.TryOnShare( json ) == "" ? "This skin can't be read." : "";
	}

	/// <summary>Takes off what <see cref="TryOn"/> showed: the look, its stickers' designs and its script.</summary>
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

	/// <summary>
	/// What a skin, cosmetic skin or finish share (<paramref name="kind"/>, its <paramref name="json"/>) looks like as a
	/// skin's code, for its live preview on the item page: a skin's own code, or a finish worn whole (the finish taken
	/// in as the one tried on); "" for other kinds or what can't be read. Nothing is kept or worn.
	/// </summary>
	public string LookSource( string kind, string json )
	{
		var weapons = Weapons;
		if ( weapons is null || string.IsNullOrEmpty( json ) ) return "";
		if ( kind == PicassoShareRules.FinishKind )
		{
			var name = weapons.TryOnFinish( json );
			return name == "" ? "" : "Skin.Finish = " + _skinCode.Code.Quote( name ) + ";";
		}
		if ( !_rules.IsSkin( kind ) ) return "";
		var skin = ReadSkin( json );
		return skin is null ? "" : skin.Source ?? "";
	}

	/// <summary>
	/// The weapon a finish's live preview shows: the one you hold, else the physgun, else the first weapon this game
	/// knows ("" for none); always one from the known list.
	/// </summary>
	public string FinishModel()
	{
		var weapons = Weapons;
		if ( weapons is null ) return "";
		var known = weapons.KnownWeapons();
		var held = weapons.Held ?? "";
		if ( held != "" && known.Contains( held ) ) return held;
		const string physgun = "weapons/physgun/w_physgun.vmdl";
		if ( known.Contains( physgun ) ) return physgun;
		return known.Count > 0 ? known[0] : "";
	}

	/// <summary>A dresser for a live preview (<see cref="PicassoWorkshopLiveLook"/>); null without the weapons feature.</summary>
	public PicassoItemSkinDresser NewDresser() => Weapons is null ? null : Weapons.NewDresser();

	/// <summary>Dresses <paramref name="renderer"/> with skin code <paramref name="source"/>; true once its parts and patterns are on.</summary>
	public bool Dress( PicassoItemSkinDresser dresser, ModelRenderer renderer, string source )
	{
		var weapons = Weapons;
		if ( weapons is null || dresser is null ) return true;
		var look = weapons.LookFor( source );
		dresser.Show( renderer, look, source, weapons.FinishesVersion );
		var shape = dresser.Shape;
		return (shape is null || shape.Ready || shape.Failed) && weapons.PatternsReady( look );
	}

	/// <summary>How many skins you have for weapon <paramref name="key"/>.</summary>
	public int SkinCount( string key ) => Weapons.SkinCount( key );

	/// <summary>The name of your skin <paramref name="index"/> for weapon <paramref name="key"/>.</summary>
	public string SkinName( string key, int index ) => Weapons.SkinName( key, index );

	/// <summary>Your skin <paramref name="index"/> for weapon <paramref name="key"/> as JSON to publish (code, effects, sticker designs); "" if none or too big.</summary>
	public string ExportSkin( string key, int index ) => Weapons.ExportSkin( key, index );

	/// <summary>The most characters a skin's JSON (<see cref="ExportSkin"/>) may come to; beyond it the export is "".</summary>
	public int MostSkin => PicassoWeaponSystem.MaxShareLength;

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

	/// <summary>Opens the skin code window on the skin in use on <paramref name="key"/> (a fork just picked); false when there is none, or no window here.</summary>
	public bool OpenSkinCode( string key )
	{
		var weapons = Weapons;
		var index = weapons is null || string.IsNullOrEmpty( key ) ? -1 : weapons.ActiveSkin( key );
		var code = Game.ActiveScene.GetSystem<PicassoSkinCodeSystem>();
		if ( index < 0 || code is null ) return false;
		code.Open( key, index );
		return true;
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
