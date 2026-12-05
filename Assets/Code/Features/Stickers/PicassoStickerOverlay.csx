/// <summary>
/// The stickers on one drawn model: a copy of it under it ("Picasso stickers"), drawn with the sticker shader over it
/// (bone-merged when it bends, so the stickers follow every animation; in the item's own pass in first person; casting
/// no shadow). Up to <see cref="Slots"/> stickers a copy; more make more copies. Each copy has its own material (the
/// sticker shader) and carries the stickers' values in its render attributes (the shader reads them as
/// <c>Attribute( … )</c>s; <c>Material.Set</c> never reaches those), written only when what it shows changes (and each
/// frame only the reactions playing). A skin-only overlay (clothing bringing body skin, for body stickers) puts the
/// sticker shader on the copy's skin material alone (its "skin" target); the rest of the copy draws the garment again
/// exactly as it is drawn (its override and tint), as Paint's garment copies do, so the two never differ.
/// </summary>
public sealed class PicassoStickerOverlay
{
	public const int Slots = 8;
	public const string HolderName = "Picasso stickers";
	public const string ShaderPath = "shaders/picasso/picasso_sticker.shader";

	public ModelRenderer Target { get; private set; }
	/// <summary>Whether the stickers show on the target's skin material alone (see the summary).</summary>
	public bool SkinOnly { get; private set; }
	public List<PicassoStickerSlot> Shown { get; private set; } = new List<PicassoStickerSlot>();

	GameObject _holder;
	List<ModelRenderer> _copies = new List<ModelRenderer>();
	// The shaders' level of detail on each copy (-1 not set yet), so the combo is written only when it changes
	List<int> _levels = new List<int>();
	// Which pictures each slot has been given (texture ids, 0 none), so a picture drawn later is put on once
	List<int> _given = new List<int>();
	Model _model;

	public PicassoStickerOverlay( ModelRenderer target, bool skinOnly )
	{
		Target = target;
		SkinOnly = skinOnly;
	}

	const string SkinTarget = "skin";

	public bool Alive => Target is not null && Target.IsValid();

	/// <summary>
	/// Shows these stickers (an empty list takes the copies away). Without the sticker shader here (a game lacking the
	/// addon's files) nothing is drawn: a copy would show the error material.
	/// </summary>
	public void Show( List<PicassoStickerSlot> slots )
	{
		Shown = slots;
		if ( !Alive ) return;
		var copies = PicassoShipped.Has( ShaderPath ) ? ( slots.Count + Slots - 1 ) / Slots : 0;
		if ( Target.Model != _model ) Remove();
		_model = Target.Model;
		while ( _copies.Count > copies )
		{
			var last = _copies.Count - 1;
			if ( _copies[last].IsValid() ) _copies[last].Destroy();
			_copies.RemoveAt( last );
			_levels.RemoveAt( last );
		}

		while ( _copies.Count < copies ) Add();
		_given.Clear();
		for ( var i = 0; i < copies * Slots; i++ ) _given.Add( -1 );
		for ( var c = 0; c < copies; c++ ) Write( c );
	}

	/// <summary>Each frame: puts pictures on as they are drawn, keeps the copies drawn like the model (and at its level of detail), plays reactions.</summary>
	public void Tick( bool reactions )
	{
		if ( !Alive || _copies.Count == 0 ) return;
		var lod = Target.Scene.GetSystem<PicassoShaderLodSystem>();
		for ( var c = 0; c < _copies.Count; c++ )
		{
			var copy = _copies[c];
			if ( !copy.IsValid() )
			{
				Show( Shown );
				return;
			}

			Keep( copy );
			if ( lod is not null ) _levels[c] = lod.Keep( copy, _levels[c] );
			for ( var s = 0; s < Slots; s++ )
			{
				var at = c * Slots + s;
				if ( at >= Shown.Count ) break;
				var slot = Shown[at];
				var pictures = slot.Pictures;
				var id = pictures is not null && pictures.Ready ? pictures.Id : 0;
				if ( _given[at] != id )
				{
					_given[at] = id;
					Pictures( copy, s, pictures );
				}

				if ( reactions ) copy.Attributes.Set( "StickerFx" + s, slot.Fx );
			}
		}
	}

	/// <summary>Takes every copy away.</summary>
	public void Remove()
	{
		if ( _holder is not null && _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_copies.Clear();
		_levels.Clear();
		_given.Clear();
	}

	void Add()
	{
		var holder = Holder();
		ModelRenderer copy;
		var skinned = Target as SkinnedModelRenderer;
		if ( skinned is not null )
		{
			var bent = holder.Components.Create<SkinnedModelRenderer>( false );
			bent.Model = skinned.Model;
			bent.UseAnimGraph = false;
			bent.BoneMergeTarget = skinned;
			copy = bent;
		}
		else
		{
			copy = holder.Components.Create<ModelRenderer>( false );
			copy.Model = Target.Model;
		}

		var material = Material.Create( "picasso sticker " + System.Guid.NewGuid().ToString( "N" ), ShaderPath );
		// A whole override wins over a target's: a skin-only copy has the garment's own, if any
		if ( SkinOnly ) copy.SetMaterialOverride( material, SkinTarget );
		else copy.MaterialOverride = material;
		copy.RenderType = ModelRenderer.ShadowRenderType.Off;
		Keep( copy );
		_copies.Add( copy );
		_levels.Add( -1 );
	}

	// Drawn the way the model is: shown with it (the Dresser turns a garment's renderer off), its pass (a first-person
	// model's overlay), its body groups and material group
	void Keep( ModelRenderer copy )
	{
		var target = Target;
		if ( copy.Enabled != target.Enabled ) copy.Enabled = target.Enabled;
		if ( copy.RenderOptions.Game != target.RenderOptions.Game ) copy.RenderOptions.Game = target.RenderOptions.Game;
		if ( copy.RenderOptions.Overlay != target.RenderOptions.Overlay ) copy.RenderOptions.Overlay = target.RenderOptions.Overlay;
		if ( copy.RenderOptions.Bloom != target.RenderOptions.Bloom ) copy.RenderOptions.Bloom = target.RenderOptions.Bloom;
		if ( copy.RenderOptions.AfterUI != target.RenderOptions.AfterUI ) copy.RenderOptions.AfterUI = target.RenderOptions.AfterUI;
		var skinned = target as SkinnedModelRenderer;
		var bent = copy as SkinnedModelRenderer;
		if ( skinned is not null && bent is not null )
		{
			ulong groups = skinned.BodyGroups;
			if ( bent.BodyGroups != groups ) bent.BodyGroups = groups;
		}

		if ( copy.MaterialGroup != target.MaterialGroup ) copy.MaterialGroup = target.MaterialGroup;
		if ( !SkinOnly ) return;
		if ( copy.MaterialOverride != target.MaterialOverride ) copy.MaterialOverride = target.MaterialOverride;
		if ( copy.Tint != target.Tint ) copy.Tint = target.Tint;
	}

	GameObject Holder()
	{
		if ( _holder is not null && _holder.IsValid() ) return _holder;
		var parent = Target.GameObject;
		_holder = new GameObject( parent, true, HolderName );
		_holder.NetworkMode = NetworkMode.Never;
		_holder.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		if ( parent.Tags.Has( "viewmodel" ) ) _holder.Tags.Add( "viewmodel" );
		if ( parent.Tags.Has( "firstperson" ) ) _holder.Tags.Add( "firstperson" );
		return _holder;
	}

	void Write( int copy )
	{
		var renderer = _copies[copy];
		var values = renderer.Attributes;
		var count = 0;
		for ( var s = 0; s < Slots; s++ )
		{
			var at = copy * Slots + s;
			if ( at >= Shown.Count ) break;
			var slot = Shown[at];
			var r = slot.Rows;
			values.Set( "StickerX" + s, new Vector4( r[0], r[1], r[2], r[3] ) );
			values.Set( "StickerY" + s, new Vector4( r[4], r[5], r[6], r[7] ) );
			values.Set( "StickerZ" + s, new Vector4( r[8], r[9], r[10], r[11] ) );
			values.Set( "StickerLook" + s, slot.Look );
			values.Set( "StickerTint" + s, slot.Tint );
			values.Set( "StickerParams" + s, slot.Params );
			values.Set( "StickerBorder" + s, slot.Border );
			values.Set( "StickerFx" + s, slot.Fx );
			var ready = slot.Pictures is not null && slot.Pictures.Ready;
			_given[at] = ready ? slot.Pictures.Id : 0;
			Pictures( renderer, s, ready ? slot.Pictures : null );
			count++;
		}

		values.Set( "StickerCount", (float)count );
	}

	// A slot whose pictures aren't drawn yet shows nothing (fully clear pictures)
	static void Pictures( ModelRenderer copy, int slot, PicassoStickerTexture pictures )
	{
		var ready = pictures is not null && pictures.Ready;
		var values = copy.Attributes;
		values.Set( "StickerColour" + slot, ready ? pictures.Colour : Texture.Transparent );
		values.Set( "StickerInfo" + slot, ready ? pictures.Info : Texture.Transparent );
	}
}
