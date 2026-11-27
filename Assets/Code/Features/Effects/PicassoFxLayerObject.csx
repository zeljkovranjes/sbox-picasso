/// <summary>
/// The object one layer of a worn effect shows on, local only (never networked or saved), under its effect's root:
/// sprites (<see cref="PicassoFxSpriteDrawer"/>), a shadowless light, a trail, or a drawn shape
/// (<see cref="PicassoFxShapeDrawer"/>). Placed each frame where its layer says. On your own body in first person, a
/// layer on a joint that view can't see is hidden from your camera the way Sandbox hides your body (<see cref="HideFromViewer"/>).
/// </summary>
public sealed class PicassoFxLayerObject
{
	// Sandbox's tag for your own body in first person: your camera leaves out everything carrying it (and its children)
	const string ViewerTag = "viewer";

	GameObject _object;
	int _kind;
	PicassoFxSpriteDrawer _sprites;
	PicassoFxShapeDrawer _shape;
	PointLight _light;
	TrailRenderer _trail;

	// The trail's colour as set last, so its gradient is only rebuilt when the colour changes
	Color _trailColour;
	Color _trailEnd;
	float _trailWidth = -1f;
	bool _hiddenFromViewer;

	public PicassoFxLayerObject( GameObject root, PicassoFxLayer layer )
	{
		_kind = layer.Kind;
		_object = new GameObject( root, true, "Picasso effect " + layer.KindName.ToLowerInvariant() );
		_object.NetworkMode = NetworkMode.Never;
		_object.Flags = _object.Flags | GameObjectFlags.NotSaved;

		if ( _kind == PicassoFxLayer.KindSprite ) _sprites = new PicassoFxSpriteDrawer( _object );
		else if ( _kind == PicassoFxLayer.KindDraw ) _shape = new PicassoFxShapeDrawer( _object );
		else if ( _kind == PicassoFxLayer.KindLight )
		{
			_light = _object.Components.Create<PointLight>();
			_light.Shadows = false;
		}
		else
		{
			_trail = _object.Components.Create<TrailRenderer>();
			_trail.MaxPoints = 32;
			_trail.PointDistance = 2f;
		}
	}

	/// <summary>Hides it from your own first-person camera (<paramref name="hide"/>) or shows it to it again; others and the menu's camera always see it.</summary>
	public void HideFromViewer( bool hide )
	{
		if ( hide == _hiddenFromViewer ) return;
		_hiddenFromViewer = hide;
		if ( hide ) _object.Tags.Add( ViewerTag );
		else _object.Tags.Remove( ViewerTag );
	}

	/// <summary>
	/// Shows <paramref name="layer"/> at <paramref name="place"/>: <paramref name="facing"/> is its facing's frame,
	/// <paramref name="turn"/> that with its rotation and spin (a drawn shape's), <paramref name="scale"/> the body's size.
	/// <paramref name="allowed"/> false hides it (a hidden effect, or past the budget); a sprite layer draws its first
	/// <paramref name="sprites"/> at most.
	/// </summary>
	public void Show( PicassoFxLayer layer, Vector3 place, Rotation facing, Rotation turn, float scale, bool allowed, int sprites )
	{
		if ( _kind == PicassoFxLayer.KindSprite )
		{
			_sprites.Draw( layer, place, facing, allowed ? sprites : 0 );
			return;
		}

		var shown = !layer.Off && allowed;
		if ( _object.Enabled != shown ) _object.Enabled = shown;
		if ( !shown ) return;

		_object.WorldPosition = place;
		if ( _kind == PicassoFxLayer.KindDraw ) _shape.Draw( layer, place, turn, layer.Scale * scale, scale );
		else if ( _kind == PicassoFxLayer.KindLight ) Light( layer, scale );
		else Trail( layer, scale );
	}

	void Light( PicassoFxLayer layer, float scale )
	{
		var c = layer.Colour;
		_light.LightColor = new Color( c.r * layer.Amount, c.g * layer.Amount, c.b * layer.Amount, 1f );
		_light.Radius = layer.Size * scale;
	}

	void Trail( PicassoFxLayer layer, float scale )
	{
		_trail.LifeTime = layer.Lifetime;
		_trail.Emitting = true;

		var width = layer.Size * scale;
		if ( width != _trailWidth )
		{
			_trailWidth = width;
			_trail.Width = width;
		}

		var c = layer.Colour;
		var end = layer.HasColourEnd ? layer.ColourEnd : c;
		if ( c.r == _trailColour.r && c.g == _trailColour.g && c.b == _trailColour.b && c.a == _trailColour.a
			&& end.r == _trailEnd.r && end.g == _trailEnd.g && end.b == _trailEnd.b ) return;

		_trailColour = c;
		_trailEnd = end;
		var gradient = new Gradient();
		gradient.AddColor( 0f, new Color( c.r, c.g, c.b, 1f ) );
		gradient.AddColor( 1f, new Color( end.r, end.g, end.b, 1f ) );
		gradient.AddAlpha( 0f, c.a );
		gradient.AddAlpha( 1f, 0f );
		_trail.Color = gradient;
	}
}
