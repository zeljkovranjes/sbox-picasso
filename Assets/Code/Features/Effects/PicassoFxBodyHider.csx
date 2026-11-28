/// <summary>
/// Hides the wearer's own body for <c>Body.Dissolve</c>: the body's renderer and the renderers under it (bone-merged
/// clothes and hair, paint), never the body overlay that draws the glowing silhouette. It only turns their scene
/// objects' drawing off and on (<c>SceneObject.RenderingEnabled</c>), so nothing else about them changes, and gives
/// back exactly what it hid. New cosmetics are picked up twice a second while hidden.
/// </summary>
public sealed class PicassoFxBodyHider
{
	// The object the body overlay draws on (PicassoFxBodyOverlay): never hidden
	const string OverlayName = "Picasso body overlay";
	const float RescanSeconds = 0.5f;

	List<ModelRenderer> _hidden = new List<ModelRenderer>();
	SkinnedModelRenderer _body;
	float _scannedAt = -100f;

	/// <summary>Hides <paramref name="body"/> and what is under it (<paramref name="hide"/>), or gives it all back.</summary>
	public void Hide( SkinnedModelRenderer body, bool hide )
	{
		if ( !hide || !body.IsValid() || (_body.IsValid() && _body != body) )
		{
			Restore();
			if ( !hide || !body.IsValid() ) return;
		}
		var now = RealTime.Now;
		if ( _body.IsValid() && now - _scannedAt < RescanSeconds && now >= _scannedAt ) return;
		_body = body;
		_scannedAt = now;
		foreach ( var renderer in body.GameObject.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( !renderer.IsValid() || UnderOverlay( renderer.GameObject, body.GameObject ) ) continue;
			var drawn = renderer.SceneObject;
			if ( drawn is null || !drawn.RenderingEnabled ) continue;
			drawn.RenderingEnabled = false;
			_hidden.Add( renderer );
		}
	}

	// Whether the object is the body overlay's (or under it), looking up to the body
	static bool UnderOverlay( GameObject o, GameObject body )
	{
		for ( var at = o; at is not null && at != body; at = at.Parent )
			if ( at.Name == OverlayName ) return true;
		return false;
	}

	void Restore()
	{
		for ( int i = 0; i < _hidden.Count; i++ )
		{
			var renderer = _hidden[i];
			if ( renderer.IsValid() && renderer.SceneObject is not null ) renderer.SceneObject.RenderingEnabled = true;
		}
		_hidden.Clear();
		_body = null;
	}
}
