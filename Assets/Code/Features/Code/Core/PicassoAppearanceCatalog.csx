/// <summary>
/// What appearance code may name, for <see cref="PicassoAppearanceReader"/> to check against and
/// <see cref="PicassoAppearanceWriter"/> to refer to: the character's skins, body groups and morphs, the cosmetics on
/// offer, the finishes, your effects and weapon skins, the weapons. A list left null isn't checked (anything goes);
/// an empty one allows nothing. Filled from the game by <see cref="PicassoAppearanceCodeSystem"/>, by hand in tests.
/// </summary>
public sealed class PicassoAppearanceCatalog
{
	/// <summary>
	/// The character the skins, body groups and morphs below are of. A look written for another character
	/// (<c>Outfit.Character</c> before it) isn't checked against them: it isn't worn here. Null: always checked.
	/// </summary>
	public string Character { get; set; }

	/// <summary>The character's skins (material groups).</summary>
	public List<string> Skins { get; set; }

	/// <summary>The character's body groups, and how many choices each has (same order).</summary>
	public List<string> BodyGroups { get; set; }
	public List<int> BodyGroupChoices { get; set; }

	/// <summary>The character's face morphs.</summary>
	public List<string> Morphs { get; set; }

	/// <summary>The pieces a look paints (<see cref="PicassoPaint.Part"/>).</summary>
	public List<string> LookParts { get; set; } = new List<string> { "face", "chest", "legs", "hands", "feet" };

	/// <summary>The cosmetics that can be worn (clothing paths).</summary>
	public List<string> Items { get; set; }

	/// <summary>The most cosmetics worn at once; 0 for no limit.</summary>
	public int MostCosmetics { get; set; }

	/// <summary>The finishes a look or cosmetic can be given (<see cref="PicassoFinishes"/>'s names).</summary>
	public List<string> Finishes { get; set; }

	/// <summary>The motions a colour can move with (<see cref="PicassoSkinAnimator.Motions"/>).</summary>
	public List<string> Motions { get; set; }

	/// <summary>Your effects library: <c>Effects.Wear( name )</c> takes the first effect called so.</summary>
	public List<PicassoEffectShare> Effects { get; set; } = new List<PicassoEffectShare>();

	/// <summary>The weapons that can be skinned (their keys).</summary>
	public List<string> Weapons { get; set; }

	/// <summary>Your saved weapon skins (<see cref="PicassoItemSkinShare.Weapon"/> is the weapon's key).</summary>
	public List<PicassoItemSkinShare> WeaponSkins { get; set; }

	public PicassoAppearanceCatalog()
	{
		Finishes = new List<string>();
		foreach ( var finish in new PicassoFinishes().All ) Finishes.Add( finish.Name );
		Motions = new List<string>( new PicassoSkinAnimator().Motions );
	}

	/// <summary>Whether <paramref name="name"/> is in <paramref name="list"/>, or the list isn't checked.</summary>
	public static bool Allows( List<string> list, string name ) => list is null || list.Contains( name );

	/// <summary>The first effect in your library called <paramref name="name"/>, or null.</summary>
	public PicassoEffectShare Effect( string name )
	{
		if ( Effects is null ) return null;
		foreach ( var effect in Effects )
			if ( effect.Name == name ) return effect;
		return null;
	}

	/// <summary>Whether you have a skin called <paramref name="skin"/> for <paramref name="weapon"/> (always, when skins aren't checked).</summary>
	public bool HasWeaponSkin( string weapon, string skin )
	{
		if ( WeaponSkins is null ) return true;
		foreach ( var share in WeaponSkins )
			if ( share.Weapon == weapon && share.Name == skin ) return true;
		return false;
	}

	/// <summary>The code of your skin called <paramref name="skin"/> for <paramref name="weapon"/>, "" when unknown (or skins aren't listed).</summary>
	public string WeaponSkinSource( string weapon, string skin )
	{
		if ( WeaponSkins is null ) return "";
		foreach ( var share in WeaponSkins )
			if ( share.Weapon == weapon && share.Name == skin ) return share.Source ?? "";
		return "";
	}

	/// <summary>How many choices body group <paramref name="group"/> has; -1 when unknown or unchecked.</summary>
	public int ChoicesOf( string group )
	{
		if ( BodyGroups is null || BodyGroupChoices is null ) return -1;
		var index = BodyGroups.IndexOf( group );
		return index >= 0 && index < BodyGroupChoices.Count ? BodyGroupChoices[index] : -1;
	}
}
