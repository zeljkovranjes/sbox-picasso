/// <summary>
/// What an effect changes on its wearer's skin (<c>Skin.Part( "head" ).Color = Color.Blue;</c>): a colour and/or a finish
/// per part (and for items every field of a skin, see <see cref="PicassoFxSkinPart"/>), until <c>Skin.Revert( seconds )</c>
/// takes them off (none: they stay while the effect is worn). Parts are the body's ("head", "face", "torso", "arms",
/// "hands", "legs", "feet"); any other name is a cosmetic's or the weapon's part, handed to the item skins when they can
/// take it: <c>Skin.Color</c> is the part <see cref="WholeWeapon"/> (the whole held weapon) and <c>Part( "Front" )</c> the
/// part <see cref="WeaponPrefix"/> + "front" (that part of the held weapon). <see cref="Version"/> goes up with every change, so
/// the engine puts it on the body only when something changed.
/// </summary>
public sealed class PicassoFxSkin
{
	public const int MaxParts = 8;
	public const int MaxNameLength = 32;
	/// <summary>The part name of the whole held weapon (<c>Skin.Color = …</c>).</summary>
	public const string WholeWeapon = "weapon";
	/// <summary>What a held weapon's part's name starts with (<c>Part( "Front" )</c> is "weapon/front").</summary>
	public const string WeaponPrefix = "weapon/";

	public List<PicassoFxSkinPart> Parts { get; set; } = new List<PicassoFxSkinPart>();

	/// <summary>Bumped by every change.</summary>
	public int Version { get; set; }

	/// <summary>When (the effect's <c>t</c>) every change goes back; -1 for never.</summary>
	public float RevertAt { get; set; } = -1f;

	/// <summary>The part called <paramref name="name"/> (made on first ask); null past <see cref="MaxParts"/> or for no name.</summary>
	public PicassoFxSkinPart Part( string name )
	{
		name = (name ?? "").Trim().ToLowerInvariant();
		if ( name == "" ) return null;
		if ( name.Length > MaxNameLength ) name = name.Substring( 0, MaxNameLength );
		for ( int i = 0; i < Parts.Count; i++ )
			if ( Parts[i].Name == name ) return Parts[i];
		if ( Parts.Count >= MaxParts ) return null;

		var part = new PicassoFxSkinPart();
		part.Name = name;
		part.Skin = this;
		Parts.Add( part );
		return part;
	}

	/// <summary>Whether any part is changed now.</summary>
	public bool IsSet()
	{
		for ( int i = 0; i < Parts.Count; i++ )
			if ( Parts[i].IsSet() ) return true;
		return false;
	}

	/// <summary>Takes every change off.</summary>
	public void Clear()
	{
		var had = IsSet();
		for ( int i = 0; i < Parts.Count; i++ ) Parts[i].Clear();
		RevertAt = -1f;
		if ( had ) Version++;
	}

	/// <summary>Takes the changes off when their time (<see cref="RevertAt"/>) has come at <paramref name="t"/>.</summary>
	public void Step( float t )
	{
		if ( RevertAt >= 0f && t >= RevertAt ) Clear();
	}

	/// <summary>"head" → "face", "torso"/"chest"/"arms" → "chest", "legs", "hands", "feet": the look's paint pieces; "" for a part that isn't the body's.</summary>
	public static string PaintOf( string part )
	{
		switch ( part )
		{
			case "head":
			case "face": return "face";
			case "torso":
			case "chest":
			case "arms": return "chest";
			case "legs": return "legs";
			case "hands": return "hands";
			case "feet": return "feet";
		}
		return "";
	}
}
