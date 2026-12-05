/// <summary>
/// Shows paint on a character (yours, or another player's from their paint heard over the network): every renderer
/// that draws the body's skin (the body; Customize's piece copies, which share its model; clothing that brings its own
/// skin, like the citizen's underpants with the legs) gets copies of itself, bone-merged onto it, wearing the paint
/// layers' translucent materials. A copy lies exactly on what it copies, so the paint shows over whatever colour or
/// finish Customize gave the skin, and keeps showing however Customize changes it. The copies are local objects (not
/// networked), with no shadows.
/// - The body's own model: overrides by material tag ("skin", "face") don't take on a second renderer of it, so each
///   of its renderers gets two copies that wear a layer as their whole material: one showing every body group but the
///   head (the skin's paint), one showing only the head (the face's). A body with no Head group (an animal, most
///   workshop and mounted characters) gets the first only, over all of it, wearing the skin's paint (or the face's).
/// - Clothing that brings skin: one copy, its "skin" and "face" materials overridden by tag. Its cloth still draws
///   (an override can't clear one material while another wears paint), so the copy follows the garment's model,
///   override and tint every frame and draws the cloth exactly as the garment does.
/// </summary>
public sealed class PicassoPaintOverlay
{
	/// <summary>The copies' object name (every name starting "Picasso paint" is never copied itself).</summary>
	public string CopyName { get; set; } = "Picasso paint layer";
	const string ClothingTag = "clothing";
	// Item paint's copies of a garment (PicassoItemPaintOverlay): its canvases, not skin
	const string ItemPaintName = "Picasso item paint";
	const string SkinTarget = "skin";
	const string FaceTarget = "face";
	const string HeadGroup = "head";
	// How often, in frames, it looks again for renderers to copy (a re-dress, a respawn, a Customize piece)
	const int RescanFrames = 20;
	// What a copy shows: both tagged layers (clothing), the skin's layer over all but the head, the face's on the head
	const int Tagged = 0;
	const int Skin = 1;
	const int Face = 2;

	List<SkinnedModelRenderer> _targets = new List<SkinnedModelRenderer>();
	List<SkinnedModelRenderer> _copies = new List<SkinnedModelRenderer>();
	List<int> _roles = new List<int>();
	// Each copy's target's head body groups (0 for none)
	List<ulong> _heads = new List<ulong>();
	// What each copy wears, by layer key ("-" for nothing put on yet), so a material is set only when it changes
	List<string> _skinShown = new List<string>();
	List<string> _faceShown = new List<string>();
	// The shaders' level of detail on each copy (-1 not set yet), so the combo is written only when it changes
	List<int> _levels = new List<int>();
	int _sinceScan = RescanFrames;
	Material _clear;
	PicassoBodyChoices _choices = new PicassoBodyChoices();

	/// <summary>
	/// Keeps copies on each renderer drawing <paramref name="body"/>'s skin, every frame, wearing the paint layers
	/// given for the skin and the face: each a layer's key and its material, "" and null for nothing painted there. A
	/// key is put on only when it changes; the shaders' level of detail is set on each copy every frame.
	/// <paramref name="faceShapes"/> copies the body's face shapes onto its copies, so face paint moves with them.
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

			var role = _roles[i];
			var head = _heads[i];
			var groups = role == Face ? target.BodyGroups & head : role == Skin ? target.BodyGroups & ~head : target.BodyGroups;
			if ( copy.BodyGroups != groups ) copy.BodyGroups = groups;
			// A head copy with no head choice showing would draw every group's empty choice: nothing, but kept off. A copy
			// of a hidden renderer (underwear the Dresser hides under trousers) hides with it, or it draws the garment
			var shows = target.Enabled && (role != Face || groups != 0UL);
			if ( copy.Enabled != shows ) copy.Enabled = shows;
			if ( copy.MaterialGroup != target.MaterialGroup ) copy.MaterialGroup = target.MaterialGroup;
			if ( lod is not null ) _levels[i] = lod.Keep( copy, _levels[i] );
			if ( faceShapes && target == body && role != Skin ) CopyFaceShapes( body, copy );

			if ( role == Face )
			{
				if ( _faceShown[i] == faceKey ) continue;
				_faceShown[i] = faceKey;
				copy.MaterialOverride = faceLook is null ? Clear() : faceLook;
				continue;
			}

			if ( role == Skin )
			{
				// Without a head of its own the copy covers all of the body: the skin's paint, else the face's
				var key = head != 0UL || skinKey != "" ? skinKey : "face:" + faceKey;
				if ( _skinShown[i] == key ) continue;
				_skinShown[i] = key;
				copy.MaterialOverride = skinLook is not null ? skinLook : head == 0UL && faceLook is not null ? faceLook : Clear();
				continue;
			}

			// A garment's copy draws its cloth too, at the very depth of the garment's own (an override can't clear one
			// material while another wears paint): it draws it exactly as the garment does now (a recolour's tint, a
			// finish's override, a model swapped), or the two would fight pixel by pixel
			if ( copy.Model != target.Model ) copy.Model = target.Model;
			if ( copy.MaterialOverride != target.MaterialOverride ) copy.MaterialOverride = target.MaterialOverride;
			if ( copy.Tint != target.Tint ) copy.Tint = target.Tint;
			if ( _skinShown[i] == skinKey && _faceShown[i] == faceKey ) continue;
			_skinShown[i] = skinKey;
			_faceShown[i] = faceKey;
			copy.SetMaterialOverride( skinLook ?? Clear(), SkinTarget );
			copy.SetMaterialOverride( faceLook ?? Clear(), FaceTarget );
		}
	}

	/// <summary>The body groups of <paramref name="model"/>'s Head group (every choice of it), or 0 for a model without one.</summary>
	public static ulong HeadOf( Model model )
	{
		if ( model is null ) return 0UL;
		ulong head = 0UL;
		foreach ( var group in model.BodyParts )
		{
			if ( (group.Name ?? "").ToLowerInvariant() != HeadGroup ) continue;
			foreach ( var choice in group.Choices ) head |= choice.Mask;
		}
		return head;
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
		_roles.Clear();
		_heads.Clear();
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
			_roles.RemoveAt( i );
			_heads.RemoveAt( i );
			_skinShown.RemoveAt( i );
			_faceShown.RemoveAt( i );
			_levels.RemoveAt( i );
		}

		var path = body.Model?.ResourcePath ?? "";
		foreach ( var renderer in body.GameObject.GetComponentsInChildren<SkinnedModelRenderer>( true ) )
		{
			// Its own copies, the Paint section's outlines and shades ("Picasso paint focus"), item paint's copies of a
			// garment, stickers' copies and the switch's glitch copies (the body's own model, gone in under a second)
			// aren't skin to copy. Customize's piece copies ("Picasso paint: hands") are: the piece shows on them only
			var name = renderer.GameObject.Name;
			if ( (name.StartsWith( "Picasso paint" ) && !name.StartsWith( PicassoPiecePaint.CopyPrefix )) || name == ItemPaintName
				|| name == PicassoStickerOverlay.HolderName || name == PicassoGlitchSwap.CopyName || _targets.Contains( renderer ) ) continue;

			if ( (renderer.Model?.ResourcePath ?? "") == path )
			{
				var head = HeadOf( renderer.Model );
				Copy( renderer, Skin, head );
				if ( head != 0UL ) Copy( renderer, Face, head );
			}
			else if ( renderer.GameObject.Tags.Has( ClothingTag ) && HasSkin( renderer.Model ) ) Copy( renderer, Tagged, 0UL );
		}
	}

	// A copy under the renderer, so it goes when the renderer does and hides with it (clothing tags carry down)
	void Copy( SkinnedModelRenderer target, int role, ulong head )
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
		_roles.Add( role );
		_heads.Add( head );
		// Unset, so the first Show puts its materials on
		_skinShown.Add( "-" );
		_faceShown.Add( "-" );
		_levels.Add( -1 );
	}

	static void CopyFaceShapes( SkinnedModelRenderer body, SkinnedModelRenderer copy )
	{
		foreach ( var name in body.Morphs.Names ) copy.Morphs.Set( name, body.Morphs.Get( name ) );
	}

	/// <summary>Whether a model brings body skin: one of its materials is a body's (<see cref="IsSkin"/>).</summary>
	public static bool HasSkin( Model model )
	{
		if ( model is null ) return false;
		foreach ( var material in model.Materials )
			if ( IsSkin( material ) ) return true;
		return false;
	}

	/// <summary>Whether a material is body skin, as Customize tells it: under a bodies folder, or named for skin.</summary>
	public static bool IsSkin( Material material )
	{
		if ( material is null ) return false;
		var name = (material.Name ?? "").ToLowerInvariant();
		return name.Contains( "/bodies/" ) || name.Contains( "skin" );
	}

	// What a copy wears where nothing is painted: fully transparent, so the skin under it shows as it is
	Material Clear()
	{
		if ( _clear is null ) _clear = PicassoPaintLayer.Translucent( Texture.Transparent );
		return _clear;
	}
}
