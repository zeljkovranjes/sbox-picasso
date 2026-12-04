/// <summary>
/// The host's line to the server's rules (<see cref="PicassoServerRulesSystem"/>): asked before the host takes a
/// player's section, so a section turned off, a muted player or an over-long section costs nobody else anything.
/// Receivers check the rules again on their side (what shows to them), so this is the first gate, not the only one.
/// </summary>
public sealed class PicassoAppearanceAdmin
{
	/// <summary>
	/// Whether the host takes <paramref name="text"/> as section <paramref name="section"/> (see
	/// <see cref="PicassoAppearanceSystem.Sections"/>) from <paramref name="caller"/>, the object's owner. Taking a
	/// section off ("") always is; otherwise its capability must be on for them (not turned off on the server, not
	/// muted for them; the host's own always is), and the effects section must hold at most
	/// <see cref="PicassoEffectsNetLimits.MostWorn"/> worn and <see cref="PicassoEffectsNetLimits.MostWeapon"/> weapon
	/// effects, each within the script, name and knob override limits; the body section must read as a valid
	/// <see cref="PicassoModelsBodySection"/> (strict model names, fallbacks within their caps). The caller already
	/// checked the section's length against its cap.
	/// </summary>
	public bool Allows( Scene scene, Connection caller, int section, string text )
	{
		if ( text == "" ) return true;
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		if ( !CapabilityOn( rules, section, caller ) ) return false;
		// The model a body shows is never turned off; what it names must pass the strict checks
		if ( section == PicassoAppearanceSystem.BodySection ) return PicassoModelsSystem.ReadBody( text ) is not null;
		if ( section == PicassoAppearanceSystem.CosmeticsSection ) return CosmeticsFit( text );
		if ( section != PicassoAppearanceSystem.EffectsSection ) return true;

		// Bounded: the section is already within its cap
		PicassoAppearanceEffects shown;
		try
		{
			shown = Json.Deserialize<PicassoAppearanceEffects>( text );
		}
		catch ( Exception )
		{
			return false;
		}
		if ( !EffectsFit( shown ) ) return false;
		// A part the rules turn off for them isn't taken (their client leaves it out, see EffectsAllowed)
		if ( rules is null ) return true;
		if ( Any( shown.Effects ) && !rules.Allows( PicassoAdminCapability.Effects, caller ) ) return false;
		return !Any( shown.Weapon ) || rules.Allows( PicassoAdminCapability.WeaponEffects, caller );
	}

	static bool Any( List<PicassoEffectShare> shares ) => shares is not null && shares.Count > 0;

	/// <summary>
	/// Your effects section <paramref name="text"/> as <paramref name="who"/> may send it: worn and weapon effects share
	/// it, so a part the rules turn off for them is left out and the other still goes; "" when neither may.
	/// </summary>
	public static string EffectsAllowed( PicassoServerRulesSystem rules, string text, Connection who )
	{
		if ( rules is null || text == "" ) return text;
		var worn = rules.Allows( PicassoAdminCapability.Effects, who );
		var weapon = rules.Allows( PicassoAdminCapability.WeaponEffects, who );
		if ( worn && weapon ) return text;
		if ( !worn && !weapon ) return "";
		PicassoAppearanceEffects shown;
		try
		{
			shown = Json.Deserialize<PicassoAppearanceEffects>( text );
		}
		catch ( Exception )
		{
			return "";
		}
		if ( shown is null ) return "";
		if ( !worn ) shown.Effects = new List<PicassoEffectShare>();
		if ( !weapon ) shown.Weapon = new List<PicassoEffectShare>();
		if ( !Any( shown.Effects ) && !Any( shown.Weapon ) ) return "";
		return PicassoNetJson.Compact( Json.Serialize( shown ) );
	}

	// The cosmetics section's stickers: within their own cap, no links, readable as a sticker set
	static bool CosmeticsFit( string text )
	{
		try
		{
			var cosmetics = Json.Deserialize<PicassoAppearanceCosmetics>( text );
			return cosmetics is not null && PicassoStickerSystem.NetFits( cosmetics.Stickers ?? "" );
		}
		catch ( Exception )
		{
			return false;
		}
	}

	/// <summary>
	/// Whether a read effects section is within the remote limits (null: unreadable, so no): entries, scripts, names and
	/// each share's knob overrides (<see cref="PicassoEffectsNetLimits.ParamsFit"/>, inside SharesFit).
	/// </summary>
	public static bool EffectsFit( PicassoAppearanceEffects shown ) =>
		shown is not null
		&& PicassoEffectsNetLimits.SharesFit( shown.Effects, PicassoEffectsNetLimits.MostWorn )
		&& PicassoEffectsNetLimits.SharesFit( shown.Weapon, PicassoEffectsNetLimits.MostWeapon );

	/// <summary>
	/// On the host: the text it writes as section <paramref name="section"/> of <paramref name="owner"/>'s object when
	/// they sent <paramref name="own"/>: theirs, unless the host set that part of their character
	/// (<see cref="PicassoServerRulesSystem.ForcedText"/>: look, cosmetics, paint, effects).
	/// </summary>
	public string Written( Scene scene, Connection owner, int section, string own )
	{
		if ( owner is null || section < 0 || section > PicassoAppearanceSystem.BodySection ) return own;
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return own;
		if ( section == PicassoAppearanceSystem.BodySection ) return BodyWritten( rules, owner, own );
		if ( section > PicassoAppearanceSystem.EffectsSection ) return own;
		var forced = rules.ForcedText( owner, section );
		return forced ?? own;
	}

	// The Body section: the forced model, or Original (their citizen fallbacks kept) when this server refuses theirs
	static string BodyWritten( PicassoServerRulesSystem rules, Connection owner, string own )
	{
		var force = rules.ForceOn( owner );
		var forced = force is not null && (force.ModelSource ?? "") != "";
		var body = PicassoModelsSystem.ReadBody( own );
		if ( !forced && (body is null || body.Choice is null || body.Choice.IsOriginal) ) return own;
		if ( body is null ) body = new PicassoModelsBodySection();
		if ( forced )
		{
			var choice = new PicassoModelChoice();
			choice.Source = force.ModelSource;
			choice.Ident = force.ModelIdent ?? "";
			choice.Model = force.ModelPath ?? "";
			choice.Kind = force.ModelKind ?? "";
			choice.Title = force.ModelTitle ?? "";
			body.Choice = choice;
		}
		else
		{
			var c = body.Choice;
			if ( (rules.ModelRefusal( c.Source, c.Ident, c.Model, c.Kind ?? "", "", owner ) ?? "") == "" ) return own;
			body.Choice = PicassoModelChoice.Original();
		}
		return PicassoNetJson.Compact( Json.Serialize( body ) );
	}

	/// <summary>
	/// Whether <paramref name="who"/> may show section <paramref name="section"/> on this server (no rules: yes). The
	/// weapons section carries weapon and cosmetic skins, so either one being on is enough (the weapons feature drops
	/// the other per item).
	/// </summary>
	public static bool CapabilityOn( PicassoServerRulesSystem rules, int section, Connection who )
	{
		if ( rules is null ) return true;
		switch ( section )
		{
			case 0: return rules.Allows( PicassoAdminCapability.Look, who );
			case 1: return rules.Allows( PicassoAdminCapability.Cosmetics, who );
			case 2: return rules.Allows( PicassoAdminCapability.Paint, who );
			// Worn and weapon effects share the section: either one being on sends it (EffectsAllowed leaves out the other)
			case 3: return rules.Allows( PicassoAdminCapability.Effects, who ) || rules.Allows( PicassoAdminCapability.WeaponEffects, who );
			// The body (the model shown) is always on: hiding it would show nothing at all
			case 5: return true;
		}
		return rules.Allows( PicassoAdminCapability.WeaponSkins, who ) || rules.Allows( PicassoAdminCapability.CosmeticSkins, who );
	}
}
