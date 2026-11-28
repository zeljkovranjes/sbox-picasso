/// <summary>
/// Draws the glitch swap (<c>shaders/picasso/picasso_model_transition.shader</c>, timing in
/// <see cref="PicassoGlitchTimeline"/>) over renderers, in any scene (the game's, or a live preview's own), as an
/// overlay: each renderer gets two copies of itself (bone-merged onto it when skinned, else at its place) wearing one
/// material, <see cref="MaterialPath"/>, which draws only the glitch, from the picture already on screen. The
/// renderers themselves are never touched: they keep their own materials, overrides, paint and tints the whole time.
/// <see cref="Show"/> writes the moment's values on the copies' attributes; <see cref="Unwear"/> takes the copies away.
/// - The two copies (shader attribute <c>Tear</c>): one stays exactly over what it copies and draws the glitch there
///   (holes, kept blocks, the bands' picture read from where they came from), so nothing of the body is ever left
///   uncovered; the other has its slice bands moved and draws only where they moved (the tear reaching out past the
///   silhouette). One copy doing both left a limb whole on screen wherever its band moved off it (a shin, 2026-11-28).
/// - The body's frame (<see cref="Frame"/>): its bottom, height and centre in world space, measured once from the old
///   body and kept for the new one, so the pattern carries over the swap.
/// - The copies follow what they copy each frame (its model, body groups, material group, whether it is drawn), so a
///   preview that changes its model under them keeps them; a copy something else destroyed is made again; they are local objects (never saved or networked) with no
///   shadows, under what they copy, so they hide with it (first person, a hidden part).
/// - Overlays drawn after the copies (<see cref="Hold"/>: paint, stickers) stop drawing while the cover is whole,
///   through their scene object only, so the features that keep them on are never fought.
/// - Without the shader here (a game lacking the addon's files) nothing is drawn: the swap happens plainly.
/// - The frame buffer copy costs: at most <see cref="PicassoGlitchBudget.Most"/> swaps in a scene draw from it at once
///   (a place taken when the copies go on, given back when they come off); the rest, and every <see cref="Plain"/>
///   one (previews), wear <see cref="PlainPath"/>, the variant that reads nothing from the screen.
/// - <see cref="SetLevel"/> writes the shader's level of detail on each copy when it changes.
/// Nothing is allocated per frame.
/// </summary>
public sealed class PicassoGlitchSwap
{
	public const string MaterialPath = "materials/models/picasso_model_transition.vmat";
	public const string PlainPath = "materials/models/picasso_model_transition_plain.vmat";
	/// <summary>The copies' object name.</summary>
	public const string CopyName = "Picasso glitch";
	const string LevelCombo = "D_PICASSO_LOD";

	Material _screen;
	Material _plain;
	bool _looked;
	// What this pass's copies wear, and the budget whose place it holds (null: none)
	Material _wearing;
	PicassoGlitchBudget _budget;
	// Per copy: what it copies, the copy, whether it is the tear copy (made on first use: the system owning this
	// lives across script reloads), the level of detail written on it (-1 not yet)
	List<ModelRenderer> _targets = new List<ModelRenderer>();
	List<ModelRenderer> _copies = new List<ModelRenderer>();
	List<bool> _tears;
	List<int> _levels = new List<int>();
	// Overlays drawn after the copies (paint layers, item paint, stickers, body effects), kept from drawing while the
	// copies cover the whole body; the ones kept from drawing now
	List<ModelRenderer> _held = new List<ModelRenderer>();
	List<ModelRenderer> _heldOff = new List<ModelRenderer>();
	bool _covered;
	float _bottom;
	float _height = 72f;
	Vector3 _centre;

	/// <summary>Whether anything wears it now.</summary>
	public bool Worn => _copies.Count > 0;

	/// <summary>Always the plain variant (no frame buffer copy): previews.</summary>
	public bool Plain { get; set; }

	/// <summary>Whether this pass draws from the frame buffer copy (for probes).</summary>
	public bool UsesScreen => _wearing is not null && _wearing == _screen;

	/// <summary>Sets the body's frame: its bounds' bottom, height and centre (world).</summary>
	public void Frame( float bottom, float height, Vector3 centre )
	{
		_bottom = bottom;
		_height = MathF.Max( height, 1f );
		_centre = centre;
	}

	/// <summary>Moves the frame with the body (it walks on), keeping its height.</summary>
	public void Follow( Vector3 centre )
	{
		_bottom += centre.z - _centre.z;
		_centre = centre;
	}

	/// <summary>Puts the glitch copies over <paramref name="renderer"/> (once); its own materials stay as they are.</summary>
	public void Wear( ModelRenderer renderer )
	{
		if ( renderer is null || !renderer.IsValid() || renderer.Model is null || _targets.Contains( renderer ) ) return;
		if ( renderer.GameObject.Name == CopyName ) return;
		if ( !_looked )
		{
			_looked = true;
			_screen = PicassoShipped.Copy( MaterialPath );
			_plain = PicassoShipped.Copy( PlainPath );
		}
		if ( _wearing is null ) _wearing = Choose( renderer.Scene );
		if ( _wearing is null ) return;
		if ( _tears is null ) _tears = new List<bool>();

		// In the renderer's own scene (a live preview's is not the active one): the copy in place, then the tear
		for ( int k = 0; k < 2; k++ )
		{
			ModelRenderer copy;
			using ( renderer.Scene.Push() ) copy = CopyOf( renderer );
			_targets.Add( renderer );
			_copies.Add( copy );
			_tears.Add( k == 1 );
			_levels.Add( -1 );
		}
	}

	// A copy of `renderer` under it, wearing the glitch: bone-merged onto it when skinned, else at its place. Made off
	// and switched on once merged and dressed, so it never draws a frame in its bind pose
	ModelRenderer CopyOf( ModelRenderer renderer )
	{
		var holder = new GameObject( renderer.GameObject, true, CopyName );
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		ModelRenderer copy;
		if ( renderer is SkinnedModelRenderer skinned )
		{
			var merged = holder.Components.Create<SkinnedModelRenderer>( false );
			merged.BoneMergeTarget = skinned;
			merged.Model = renderer.Model;
			copy = merged;
		}
		else
		{
			copy = holder.Components.Create<ModelRenderer>( false );
			copy.Model = renderer.Model;
		}
		copy.RenderType = ModelRenderer.ShadowRenderType.Off;
		copy.BodyGroups = renderer.BodyGroups;
		copy.MaterialGroup = renderer.MaterialGroup;
		copy.MaterialOverride = _wearing;
		copy.Enabled = Drawn( renderer );
		return copy;
	}

	/// <summary>
	/// Keeps <paramref name="overlay"/> (paint, stickers or an effect drawn over the body, after the copies) from
	/// drawing while the copies cover the whole body, so nothing of the old body shows over them; it draws again as
	/// the cover clears.
	/// </summary>
	public void Hold( ModelRenderer overlay )
	{
		if ( overlay is null || !overlay.IsValid() || _held.Contains( overlay ) ) return;
		_held.Add( overlay );
		if ( _covered ) HoldOff( overlay );
	}

	/// <summary>Takes every copy away (what they copied was never changed).</summary>
	public void Unwear()
	{
		// Shadows and held overlays back first, while the targets are known
		Uncover();
		for ( int i = 0; i < _copies.Count; i++ )
		{
			var copy = _copies[i];
			if ( copy is not null && copy.IsValid() ) copy.GameObject.Destroy();
		}
		_targets.Clear();
		_copies.Clear();
		if ( _tears is not null ) _tears.Clear();
		_levels.Clear();
		_held.Clear();
		if ( _budget is not null ) _budget.Give( this );
		_budget = null;
		_wearing = null;
	}

	/// <summary>Writes the moment's values (and the frame and mood colour) on every copy, keeping each like what it copies.</summary>
	public void Show( PicassoGlitchTimeline timeline, Color mood )
	{
		var colour = new Vector3( mood.r, mood.g, mood.b );
		var covered = timeline.Cover >= 0.999f;
		if ( !covered && _covered ) Uncover();
		_covered = covered;
		// Each frame while covered: a feature may have switched an overlay on again, or made it anew
		if ( covered )
			for ( int i = 0; i < _held.Count; i++ ) HoldOff( _held[i] );
		for ( int i = 0; i < _copies.Count; i++ )
		{
			var copy = _copies[i];
			var target = _targets[i];
			if ( target is null || !target.IsValid() ) continue;
			// A copy taken away by something else (a re-dress clearing the body's children) is made again
			if ( copy is null || !copy.IsValid() )
			{
				using ( target.Scene.Push() ) copy = CopyOf( target );
				_copies[i] = copy;
				_levels[i] = -1;
			}
			// While covered, what it copies casts no shadow: the holes rebuild the floor beside the body, and its
			// shadow there drew the body's silhouette back in dark (scene object only, set again each frame since any
			// property set on the renderer restores it)
			if ( covered && target.SceneObject is not null && target.SceneObject.Flags.CastShadows ) target.SceneObject.Flags.CastShadows = false;
			var drawn = Drawn( target );
			if ( copy.Enabled != drawn ) copy.Enabled = drawn;
			if ( copy.Model != target.Model ) copy.Model = target.Model;
			if ( copy.BodyGroups != target.BodyGroups ) copy.BodyGroups = target.BodyGroups;
			if ( copy.MaterialGroup != target.MaterialGroup ) copy.MaterialGroup = target.MaterialGroup;
			var a = copy.Attributes;
			a.Set( "FrameBottom", _bottom );
			a.Set( "FrameHeight", _height );
			a.Set( "FrameCentre", _centre );
			a.Set( "Slice", timeline.Slice );
			a.Set( "Sort", timeline.Sort );
			a.Set( "Seed", timeline.Seed );
			a.Set( "Cover", timeline.Cover );
			a.Set( "Drop", timeline.Drop );
			a.Set( "Swapped", timeline.Swapped ? 1f : 0f );
			a.Set( "Mosh", timeline.Mosh );
			a.Set( "Split", timeline.Split );
			a.Set( "Scan", timeline.Scan );
			a.Set( "Edge", timeline.Edge );
			a.Set( "Veil", timeline.Veil );
			a.Set( "Tear", _tears is not null && _tears[i] ? 1f : 0f );
			a.Set( "Calm", timeline.Calm ? 1f : 0f );
			a.Set( "MoodColour", colour );
		}
	}

	/// <summary>Writes level of detail <paramref name="level"/> (0 to 2) on every copy, when it changed.</summary>
	public void SetLevel( int level )
	{
		for ( int i = 0; i < _copies.Count; i++ )
		{
			var copy = _copies[i];
			if ( _levels[i] == level || copy is null || !copy.IsValid() ) continue;
			copy.Attributes.SetCombo( LevelCombo, level );
			_levels[i] = level;
		}
	}

	// This pass's material: the screen variant when a place in the scene's budget is free, else the plain one
	Material Choose( Scene scene )
	{
		if ( !Plain && _screen is not null && scene is not null )
		{
			var budget = scene.GetSystem<PicassoGlitchBudget>();
			if ( budget is not null && budget.Take( this ) )
			{
				_budget = budget;
				return _screen;
			}
		}
		return _plain;
	}

	// An overlay kept from drawing (its scene object only: its feature keeps its Enabled as it wants)
	void HoldOff( ModelRenderer overlay )
	{
		if ( overlay is null || !overlay.IsValid() ) return;
		var drawn = overlay.SceneObject;
		if ( drawn is null || !drawn.RenderingEnabled ) return;
		drawn.RenderingEnabled = false;
		if ( !_heldOff.Contains( overlay ) ) _heldOff.Add( overlay );
	}

	// Every overlay held back draws again, and what the copies cover casts its shadow again
	void Uncover()
	{
		for ( int i = 0; i < _heldOff.Count; i++ )
		{
			var overlay = _heldOff[i];
			if ( overlay is not null && overlay.IsValid() && overlay.SceneObject is not null ) overlay.SceneObject.RenderingEnabled = true;
		}
		_heldOff.Clear();
		if ( _covered )
		{
			for ( int i = 0; i < _targets.Count; i++ )
			{
				var target = _targets[i];
				if ( target is null || !target.IsValid() || target.SceneObject is null ) continue;
				target.SceneObject.Flags.CastShadows = target.RenderType == ModelRenderer.ShadowRenderType.On || target.RenderType == ModelRenderer.ShadowRenderType.ShadowsOnly;
			}
		}
		_covered = false;
	}

	// Whether the renderer is drawn (on, shown to the game's view, not a shadow alone)
	static bool Drawn( ModelRenderer renderer )
	{
		return renderer.Enabled && renderer.RenderOptions.Game && renderer.RenderType != ModelRenderer.ShadowRenderType.ShadowsOnly;
	}
}
