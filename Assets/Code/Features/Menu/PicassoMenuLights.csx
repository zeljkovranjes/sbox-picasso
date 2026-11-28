/// <summary>
/// The studio's three lights on your character (<see cref="PicassoMenuLightSettings"/>), placed round the camera's view
/// every frame so the light stays put as you orbit, and scaled to your character's height: a warm key spot from the
/// camera's left and above (it casts your shadow and makes the floor's light pool), a cool rim spot from behind on the
/// right that draws the silhouette's edge, and a soft fill from low in front. Colours come from the mood
/// (<see cref="PicassoMoodSystem"/>); each light breathes ±2% on its own slow phase.
/// </summary>
public sealed class PicassoMenuLights
{
	PointLight _fill;
	SpotLight _key;
	SpotLight _rim;

	/// <summary>Where the key light is now (the dust catches its beam).</summary>
	public Vector3 KeyPosition { get; private set; }

	/// <summary>The point the lights aim at: your character's middle.</summary>
	public Vector3 Aim { get; private set; }

	/// <summary>Makes the lights under <paramref name="root"/>.</summary>
	public void Create( GameObject root )
	{
		_key = new GameObject( root, true, "Picasso Studio Key" ).Components.Create<SpotLight>();
		_rim = new GameObject( root, true, "Picasso Studio Rim" ).Components.Create<SpotLight>();
		_fill = new GameObject( root, true, "Picasso Studio Fill" ).Components.Create<PointLight>();
		_key.Shadows = true;
		_rim.Shadows = false;
		_fill.Shadows = false;
	}

	/// <summary>
	/// Places and colours the lights round <paramref name="feet"/> for a character <paramref name="scale"/> times 72"
	/// tall, seen from <paramref name="camera"/>.
	/// </summary>
	public void Follow( CameraComponent camera, Vector3 feet, float scale, PicassoMenuLightSettings settings, PicassoMoodSystem mood )
	{
		if ( !_key.IsValid() || !camera.IsValid() ) return;

		var flat = Rotation.FromYaw( camera.WorldRotation.Yaw() );
		var forward = flat.Forward;
		var left = flat.Left;
		var toCamera = -forward;
		var up = Vector3.Up;
		var reach = settings.Distance * scale;
		Aim = feet + up * (72f * scale * settings.AimHeight);

		var keyAngle = settings.KeyAngle * MathF.PI / 180f;
		KeyPosition = Aim + (toCamera * MathF.Cos( keyAngle ) + left * MathF.Sin( keyAngle )) * reach + up * (settings.KeyUp * scale);
		Place( _key.GameObject, KeyPosition, Aim );

		var rimAngle = settings.RimAngle * MathF.PI / 180f;
		var rimAt = Aim + (forward * MathF.Cos( rimAngle ) - left * MathF.Sin( rimAngle )) * reach + up * (settings.RimUp * scale);
		Place( _rim.GameObject, rimAt, Aim );

		var fillAt = feet + toCamera * (settings.FillDistance * scale) - left * (settings.FillDistance * 0.3f * scale) + up * (settings.FillHeight * scale);
		_fill.GameObject.WorldPosition = fillAt;

		var now = RealTime.Now;
		var keyBreath = PicassoMenuEase.Breath( now, settings.BreathSeconds, settings.Breath, 0f );
		var rimBreath = PicassoMenuEase.Breath( now, settings.BreathSeconds * 1.27f, settings.Breath, 0.33f );
		var fillBreath = PicassoMenuEase.Breath( now, settings.BreathSeconds * 0.83f, settings.Breath, 0.67f );
		var radius = settings.Radius * scale;

		_key.LightColor = mood.Light * (settings.KeyBrightness * keyBreath);
		_key.Radius = radius;
		_key.ConeInner = MathF.Min( settings.KeyInnerCone, settings.KeyOuterCone );
		_key.ConeOuter = settings.KeyOuterCone;

		_rim.LightColor = mood.Rim * (settings.RimBrightness * rimBreath);
		_rim.Radius = radius;
		_rim.ConeInner = settings.RimCone * 0.5f;
		_rim.ConeOuter = settings.RimCone;

		_fill.LightColor = mood.Fill * (settings.FillBrightness * fillBreath);
		_fill.Radius = radius;

		// Where the key comes from on screen, for the UI's lit edges
		var aimOnScreen = camera.PointToScreenPixels( Aim );
		var keyOnScreen = camera.PointToScreenPixels( KeyPosition );
		mood.SetKeyDirection( keyOnScreen - aimOnScreen );
	}

	static void Place( GameObject light, Vector3 at, Vector3 target )
	{
		light.WorldPosition = at;
		light.WorldRotation = Rotation.LookAt( target - at );
	}
}
