/// <summary>
/// What you see, on your screen alone, kept on your machine: how much of everyone's effects (yours too, never more than
/// the host allows), and players whose effects or skins you hid.
/// </summary>
public sealed class PicassoAdminView
{
	public const string High = "high";
	public const string Normal = "normal";
	public const string Low = "low";
	public const string Off = "off";

	public const int MostHidden = 200;

	/// <summary>Effects quality: High (as much as the host allows), Normal, Low or Off.</summary>
	public string Quality { get; set; } = High;

	public List<PicassoAdminViewHide> Hidden { get; set; } = new List<PicassoAdminViewHide>();

	/// <summary>Whether you hid <paramref name="what"/> (a capability) of <paramref name="player"/> for yourself.</summary>
	public bool Hides( string player, string what )
	{
		var hide = Find( player );
		if ( hide is null ) return false;
		if ( what == PicassoAdminCapability.Effects || what == PicassoAdminCapability.WeaponEffects || what == PicassoAdminCapability.Scripts || what == PicassoAdminCapability.WorkshopEffects ) return hide.Effects;
		if ( what == PicassoAdminCapability.WeaponSkins || what == PicassoAdminCapability.Finishes || what == PicassoAdminCapability.CosmeticSkins ) return hide.Skins;
		return false;
	}

	public PicassoAdminViewHide Find( string player )
	{
		foreach ( var hide in Hidden )
			if ( hide is not null && hide.Player == player ) return hide;
		return null;
	}

	/// <summary>Hides or shows <paramref name="player"/>'s effects (<paramref name="effects"/>) or skins for you.</summary>
	public void Set( string player, string name, bool effects, bool hidden )
	{
		if ( string.IsNullOrEmpty( player ) ) return;
		var hide = Find( player );
		if ( hide is null )
		{
			if ( !hidden || Hidden.Count >= MostHidden ) return;
			hide = new PicassoAdminViewHide();
			hide.Player = player;
			Hidden.Add( hide );
		}
		if ( !string.IsNullOrEmpty( name ) ) hide.PlayerName = name;
		if ( effects ) hide.Effects = hidden;
		else hide.Skins = hidden;
		if ( !hide.Effects && !hide.Skins ) Hidden.Remove( hide );
	}

	/// <summary>Keeps what was read from disk within bounds.</summary>
	public void Tidy()
	{
		if ( Quality != High && Quality != Normal && Quality != Low && Quality != Off ) Quality = High;
		if ( Hidden is null ) Hidden = new List<PicassoAdminViewHide>();
		for ( int i = Hidden.Count - 1; i >= 0; i-- )
		{
			var hide = Hidden[i];
			if ( hide is null || string.IsNullOrEmpty( hide.Player ) || (!hide.Effects && !hide.Skins) ) Hidden.RemoveAt( i );
		}
		while ( Hidden.Count > MostHidden ) Hidden.RemoveAt( Hidden.Count - 1 );
	}
}
