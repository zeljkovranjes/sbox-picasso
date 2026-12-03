/// <summary>
/// One world sticker as a local decal (<see cref="PicassoWorldStickerSystem"/>): an object off the surface along its
/// normal, facing into it and turned round it, with a <see cref="Decal"/> of the design's print (its picture from
/// <see cref="PicassoStickerTextures"/>, drawn over a few frames: the decal waits for it), as wide as the sticker and
/// tinted. Never networked or saved.
/// </summary>
public sealed class PicassoWorldStickerDecal
{
	GameObject _object;
	Decal _decal;
	PicassoStickerTexture _pictures;
	Texture _given;
	Color _tint = Color.White;

	/// <summary>Whether its picture is drawn and on the decal.</summary>
	public bool Ready => _decal is not null && _decal.IsValid() && _given is not null && _object.Enabled;

	/// <summary>Puts it at <paramref name="p"/> (world space) showing <paramref name="design"/>, at <paramref name="opacity"/>.</summary>
	public void Show( GameObject root, PicassoStickerPlacement p, PicassoStickerDesign design, PicassoStickerTextures textures, float opacity )
	{
		if ( design is null )
		{
			Hide();
			return;
		}
		if ( _object is null || !_object.IsValid() )
		{
			_object = new GameObject( root, false, "Picasso world sticker" );
			_object.NetworkMode = NetworkMode.Never;
			_object.Flags = _object.Flags | GameObjectFlags.NotSaved;
			_decal = _object.Components.Create<Decal>();
			_decal.LifeTime = 0f;
			_given = null;
		}

		var pictures = textures.Of( PicassoStickerDesigns.Pictured( design ) );
		if ( _pictures is null || _pictures.Id != pictures.Id )
		{
			textures.Release( _pictures );
			textures.Use( pictures );
			_pictures = pictures;
			_given = null;
		}

		var normal = new Vector3( p.Nx, p.Ny, p.Nz ).Normal;
		_object.WorldPosition = new Vector3( p.Px, p.Py, p.Pz ) + normal * 1f;
		_object.WorldRotation = Rotation.LookAt( -normal ) * Rotation.FromRoll( p.Turn );
		_decal.Size = new Vector2( p.Size, p.Size );
		_decal.Depth = 8f;
		var tint = PicassoStickerMaterials.IsColour( p.Tint ) ? p.Tint : design.Tint;
		_tint = new Color( PicassoStickerMaterials.Channel( tint, 0 ), PicassoStickerMaterials.Channel( tint, 1 ), PicassoStickerMaterials.Channel( tint, 2 ), Math.Clamp( opacity, 0f, 1f ) );
		_decal.ColorTint = _tint;
		Settle();
	}

	/// <summary>Gives the decal its picture once it is drawn (every frame until then; nothing after).</summary>
	public void Settle()
	{
		if ( _given is not null || _pictures is null || !_pictures.Ready || _pictures.Colour is null ) return;
		if ( _decal is null || !_decal.IsValid() ) return;
		var definition = new DecalDefinition();
		definition.ColorTexture = _pictures.Colour;
		definition.Width = 1f;
		definition.Height = 1f;
		_decal.Decals = new List<DecalDefinition> { definition };
		_given = _pictures.Colour;
		if ( !_object.Enabled ) _object.Enabled = true;
	}

	public void Hide()
	{
		if ( _object is not null && _object.IsValid() ) _object.Enabled = false;
		_given = null;
	}

	/// <summary>Removes its object and lets its picture go.</summary>
	public void Destroy( PicassoStickerTextures textures )
	{
		textures.Release( _pictures );
		_pictures = null;
		_given = null;
		if ( _object is not null && _object.IsValid() ) _object.Destroy();
		_object = null;
		_decal = null;
	}
}
