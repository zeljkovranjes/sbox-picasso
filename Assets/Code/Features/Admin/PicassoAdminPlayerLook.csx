/// <summary>
/// What the admin screens read of a player here: their appearance object (the sections as the host holds them),
/// their body and the model it shows (the model selector's description when it is here, else the body's model path).
/// Looked up when a screen asks, never per frame.
/// </summary>
public sealed class PicassoAdminPlayerLook
{
	/// <summary>The appearance object of the connection with id <paramref name="connection"/>, or null.</summary>
	public static PicassoAppearanceNet NetOf( Scene scene, string connection )
	{
		if ( string.IsNullOrEmpty( connection ) ) return null;
		foreach ( var net in scene.GetAllComponents<PicassoAppearanceNet>() )
			if ( net.IsValid() && net.Owner == connection ) return net;
		return null;
	}

	/// <summary>The player object of the connection with id <paramref name="connection"/>, or null.</summary>
	public static PlayerController PlayerOf( Scene scene, string connection )
	{
		if ( string.IsNullOrEmpty( connection ) ) return null;
		foreach ( var player in scene.GetAllComponents<PlayerController>() )
			if ( player.IsValid() && player.Network.OwnerId.ToString() == connection ) return player;
		return null;
	}

	/// <summary>The body the player's character shows (a selector's body in place of the citizen too), or null.</summary>
	public static SkinnedModelRenderer BodyOf( Scene scene, string connection )
	{
		var player = PlayerOf( scene, connection );
		if ( player is null || !player.Renderer.IsValid() ) return null;
		return PicassoCharacterWatch.ShownBodyOf( player.Renderer ) ?? player.Renderer;
	}

	/// <summary>The model the player's body shows: the model selector's description, else its path; null when unseen.</summary>
	public static PicassoAdminModelPick ModelOf( PicassoServerRulesSystem rules, Scene scene, Connection connection )
	{
		if ( connection is null ) return null;
		var describe = rules is null ? null : rules.ModelOf;
		if ( describe is not null )
		{
			var described = describe( connection );
			if ( described is not null ) return described;
		}
		var body = BodyOf( scene, connection.Id.ToString() );
		if ( body is null || body.Model is null ) return null;
		var pick = new PicassoAdminModelPick();
		pick.Model = body.Model.ResourcePath ?? "";
		pick.Source = pick.Model.StartsWith( "mount://" ) ? PicassoAdminModelRules.SourceMount : PicassoAdminModelRules.SourceModel;
		pick.Title = PicassoCharacterName.Of( pick.Model );
		return pick;
	}
}
