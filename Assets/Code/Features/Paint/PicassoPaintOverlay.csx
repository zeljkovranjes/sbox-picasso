/// <summary>
/// Shows paint on a character (yours, or another player's from their paint heard over the network): every renderer
/// that draws the body's skin (the body; Customize's piece copies, which share its model; clothing that brings its own
/// skin, like the citizen's underpants with the legs) gets a copy of itself, bone-merged onto it, whose "skin" and
/// "face" materials are the paint layers' translucent ones. The copy lies exactly on what it copies, so the paint shows
/// over whatever colour or finish Customize gave the skin, and keeps showing however Customize changes it. The copies
/// are local objects (not networked), with no shadows.
/// </summary>
public sealed class PicassoPaintOverlay
{
	/// <summary>The copies' object name (every name starting "Picasso paint" is never copied itself).</summary>
	public string CopyName { get; set; } = "Picasso paint layer";
	const string ClothingTag = "clothing";
	const string SkinTarget = "skin";
	const string FaceTarget = "face";
	// How often, in frames, it looks again for renderers to copy (a re-dress, a respawn, a Customize piece)
	const int RescanFrames = 20;

	List<SkinnedModelRenderer> _targets = new List<SkinnedModelRenderer>();
	List<SkinnedModelRenderer> _copies = new List<SkinnedModelRenderer>();
	// What each copy wears, by layer key ("" for nothing yet), so a material is set only when it changes
	List<string> _skinShown = new List<string>();
	List<string> _faceShown = new List<string>();
	// The shaders' level of detail on each copy (-1 not set yet), so the combo is written only when it changes
	List<int> _levels = new List<int>();
	int _sinceScan = RescanFrames;
	Material _clear;
	PicassoBodyChoices _choices = new PicassoBodyChoices();

	/// <summary>
	/// Keeps a copy on each renderer drawing <paramref name="body"/>'s skin, every frame, wearing the paint layers given
	/// for the skin and the face: each a layer's key and its material, "" and null for nothing painted there. A key
	/// is put on only when it changes; the shaders' level of detail is set on each copy every frame.
	/// <paramref name="faceShapes"/> copies the body's face shapes onto its copy, so face paint moves with them.
	/// </summary>
	public void Show( SkinnedModelRenderer body, string skinKey, Material skinLook, string faceKey, Material faceLook, bool faceShapes )
	{
		if ( ++_sinceScan >= RescanFrames )
		{
			_sinceScan = 0;
			Rescan( body );
		}

		var lod = body.Scene.GetSystem<PicassoShaderLodSystem>();
		for ( int i = 0; i < _targets.Count; i++ )
		{
			var target = _targets[i];
			var copy = _copies[i];
			if ( !target.IsValid() || !copy.IsValid() )
			{
				_sinceScan = RescanFrames;
				continue;
			}

			if ( copy.BodyGroups != target.BodyGroups ) copy.BodyGroups = target.BodyGroups;
			if ( copy.MaterialGroup != target.MaterialGroup ) copy.MaterialGroup = target.MaterialGroup;
			if ( lod is not null ) _levels[i] = lod.Keep( copy, _levels[i] );

			if ( _skinShown[i] != skinKey )
			{
				_skinShown[i] = skinKey;
				copy.SetMaterialOverride( skinLook is null ? Clear() : skinLook, SkinTarget );
			}

			if ( _faceShown[i] != faceKey )
			{
				_faceShown[i] = faceKey;
				copy.SetMaterialOverride( faceLook is null ? Clear() : faceLook, FaceTarget );
			}

			if ( faceShapes && target == body ) CopyFaceShapes( body, copy );
		}
	}

	/// <summary>The body groups shown by the body and the renderers sharing its model (Customize's piece copies).</summary>
	public ulong ShownGroups( SkinnedModelRenderer body )
	{
		var shown = body.BodyGroups;
		var path = body.Model?.ResourcePath ?? "";
		for ( int i = 0; i < _targets.Count; i++ )
		{
			var target = _targets[i];
			if ( target.IsValid() && target.Enabled && (target.Model?.ResourcePath ?? "") == path ) shown |= target.BodyGroups;
		}
		return shown;
	}

	/// <summary>
	/// The body groups showing on <paramref name="body"/>: its own and its piece copies', plus, for a group nothing of
	/// the body's model shows (clothing brings it, like the citizen's underpants with the legs), its first real choice.
	/// </summary>
	public ulong Showing( SkinnedModelRenderer body )
	{
		var shown = ShownGroups( body );
		foreach ( var group in body.Model.BodyParts )
		{
			var showing = false;
			ulong first = 0UL;
			foreach ( var choice in group.Choices )
			{
				if ( choice.Mask == 0UL ) continue;
				if ( (choice.Mask & shown) != 0UL ) showing = true;
				if ( first == 0UL && _choices.Shows( choice.Name ) ) first = choice.Mask;
			}
			if ( !showing ) shown |= first;
		}
		return shown;
	}

	/// <summary>Takes every copy away.</summary>
	public void Hide()
	{
		foreach ( var copy in _copies )
			if ( copy.IsValid() ) copy.GameObject.Destroy();
		_targets.Clear();
		_copies.Clear();
		_skinShown.Clear();
		_faceShown.Clear();
		_levels.Clear();
		_sinceScan = RescanFrames;
	}

	// Drops copies whose renderer is gone, and copies every renderer drawing the body's skin not copied yet
	void Rescan( SkinnedModelRenderer body )
	{
		for ( int i = _targets.Count - 1; i >= 0; i-- )
		{
			if ( _targets[i].IsValid() && _copies[i].IsValid() ) continue;
			if ( _copies[i].IsValid() ) _copies[i].GameObject.Destroy();
			_targets.RemoveAt( i );
			_copies.RemoveAt( i );
			_skinShown.RemoveAt( i );
			_faceShown.RemoveAt( i );
			_levels.RemoveAt( i );
		}

		var path = body.Model?.ResourcePath ?? "";
		foreach ( var renderer in body.GameObject.GetComponentsInChildren<SkinnedModelRenderer>( true ) )
		{
			// Its own copies, the Paint section's outlines and shades ("Picasso paint focus") and the switch's glitch
			// copies (the body's own model, gone in under a second) aren't skin to copy
			var name = renderer.GameObject.Name;
			if ( name.StartsWith( "Picasso paint" ) || name == PicassoGlitchSwap.CopyName || _targets.Contains( renderer ) ) continue;

			var sameModel = (renderer.Model?.ResourcePath ?? "") == path;
			var skinClothing = renderer.GameObject.Tags.Has( ClothingTag ) && HasSkin( renderer.Model );
			if ( sameModel || skinClothing ) Copy( renderer );
		}
	}

	// A copy under the renderer, so it goes when the renderer does and hides with it (clothing tags carry down)
	void Copy( SkinnedModelRenderer target )
	{
		var holder = new GameObject( target.GameObject, true, CopyName );
		holder.NetworkMode = NetworkMode.Never;
		var copy = holder.Components.Create<SkinnedModelRenderer>();
		copy.Model = target.Model;
		copy.BoneMergeTarget = target;
		copy.RenderType = ModelRenderer.ShadowRenderType.Off;
		copy.BodyGroups = target.BodyGroups;
		copy.MaterialGroup = target.MaterialGroup;

		_targets.Add( target );
		_copies.Add( copy );
		// Unset, so the first Show puts both materials on
		_skinShown.Add( "-" );
		_faceShown.Add( "-" );
		_levels.Add( -1 );
	}

	static void CopyFaceShapes( SkinnedModelRenderer body, SkinnedModelRenderer copy )
	{
		foreach ( var name in body.Morphs.Names ) copy.Morphs.Set( name, body.Morphs.Get( name ) );
	}

	/// <summary>Whether a model brings body skin: one of its materials is a body's (as Customize tells it).</summary>
	public static bool HasSkin( Model model )
	{
		if ( model is null ) return false;
		foreach ( var material in model.Materials )
		{
			var name = material.Name.ToLowerInvariant();
			if ( name.Contains( "/bodies/" ) || name.Contains( "skin" ) ) return true;
		}
		return false;
	}

	// What a copy wears where nothing is painted: fully transparent, so the skin under it shows as it is
	Material Clear()
	{
		if ( _clear is null ) _clear = PicassoPaintLayer.Translucent( Texture.Transparent );
		return _clear;
	}
}
