/// <summary>
/// The editor's own studio light on what you edit in Scenes: a soft key light in front, to the left and above, a weak
/// cooler fill from the other side, a rim light behind for the silhouette, and a reflection probe around the object so
/// metal and chrome finishes show something to reflect. Sized and aimed from the picked object's bounds and your view,
/// fading in and out over 300ms as you pick and let go. Local to this machine only (never networked or saved, so other
/// players never see it), tagged <see cref="Tag"/> so cameras that take stills can leave it out. Off with the
/// inspector's "Studio light" switch (remembered); taken away when the editor closes.
/// </summary>
public sealed class PicassoScenesStudio
{
	public const string Tag = "picasso-edit-light";
	const string Memory = "scenes/studio";
	const float FadeSeconds = 0.3f;

	GameObject _root;
	SpotLight _key;
	SpotLight _rim;
	PointLight _fill;
	EnvmapProbe _probe;
	float _fade;
	GameObject _subject;
	GameObject _probed;
	Vector3 _probedAt;

	/// <summary>Whether the studio light is on (the inspector's switch; remembered).</summary>
	public bool On
	{
		get => PicassoUiMemory.GetFlag( Memory, true );
		set => PicassoUiMemory.SetFlag( Memory, value );
	}

	/// <summary>Whether its lights stand in the world now (for checks).</summary>
	public bool Lit => _root is not null && _root.IsValid() && _fade > 0f;

	/// <summary>Lights <paramref name="subject"/> (null: none) for <paramref name="camera"/>; every frame while the editor is open.</summary>
	public void Follow( GameObject subject, CameraComponent camera )
	{
		var wanted = On && subject is not null && subject.IsValid() && camera is not null && camera.IsValid();
		if ( wanted ) _subject = subject;
		_fade = Math.Clamp( _fade + (wanted ? 1f : -1f) * Time.Delta / FadeSeconds, 0f, 1f );
		if ( _fade <= 0f || _subject is null || !_subject.IsValid() || camera is null || !camera.IsValid() )
		{
			if ( _root is not null && _root.IsValid() && _root.Enabled ) _root.Enabled = false;
			return;
		}
		Make();
		if ( !_root.Enabled ) _root.Enabled = true;

		// The subject's size and middle: its renderers' bounds, or a small box at its origin
		var mins = _subject.WorldPosition - new Vector3( 12f, 12f, 0f );
		var maxs = _subject.WorldPosition + new Vector3( 12f, 12f, 24f );
		var first = true;
		foreach ( var r in _subject.Components.GetAll<ModelRenderer>( FindMode.EnabledInSelfAndDescendants ) )
		{
			var b = r.Bounds;
			if ( b.Size.Length <= 0.01f ) continue;
			mins = first ? b.Mins : new Vector3( MathF.Min( mins.x, b.Mins.x ), MathF.Min( mins.y, b.Mins.y ), MathF.Min( mins.z, b.Mins.z ) );
			maxs = first ? b.Maxs : new Vector3( MathF.Max( maxs.x, b.Maxs.x ), MathF.Max( maxs.y, b.Maxs.y ), MathF.Max( maxs.z, b.Maxs.z ) );
			first = false;
		}
		var aim = (mins + maxs) * 0.5f;
		var size = MathF.Max( (maxs - mins).Length * 0.5f, 12f );
		var flat = Rotation.FromYaw( camera.WorldRotation.Yaw() );
		var toCamera = -flat.Forward;
		var left = flat.Left;
		var reach = size * 3f;

		// Key: 40 degrees left of the camera, above; fill: 60 degrees the other way, lower; rim: behind and above
		Place( _key.GameObject, aim + (toCamera * 0.77f + left * 0.64f) * reach + Vector3.Up * size * 2f, aim );
		Place( _rim.GameObject, aim - toCamera * reach + Vector3.Up * size * 1.5f - left * size * 0.5f, aim );
		_fill.GameObject.WorldPosition = aim + (toCamera * 0.5f - left * 0.87f) * reach + Vector3.Up * size * 0.3f;

		var radius = size * 10f;
		var cone = MathF.Atan( size * 1.6f / reach ) * 180f / MathF.PI;
		// The key keeps light surfaces' texture (a white crate face stays wood); the soft cone edge is its falloff
		_key.LightColor = new Color( 1f, 0.95f, 0.88f ) * (2.6f * _fade);
		_key.Radius = radius;
		_key.ConeInner = cone * 0.3f;
		_key.ConeOuter = cone * 1.6f;
		_rim.LightColor = new Color( 0.92f, 0.96f, 1f ) * (2.2f * _fade);
		_rim.Radius = radius;
		_rim.ConeInner = cone * 0.6f;
		_rim.ConeOuter = cone * 1.4f;
		_fill.LightColor = new Color( 0.78f, 0.86f, 1f ) * (0.9f * _fade);
		_fill.Radius = radius;

		// The reflection probe: placed round the subject and rendered again when another object is picked or it moved
		var moved = (_probedAt - aim).Length > size * 0.5f;
		if ( _probed != _subject || moved )
		{
			_probed = _subject;
			_probedAt = aim;
			_probe.GameObject.WorldPosition = aim;
			_probe.Bounds = new BBox( new Vector3( -size * 2f, -size * 2f, -size * 2f ), new Vector3( size * 2f, size * 2f, size * 2f ) );
			_probe.Enabled = false;
			_probe.Enabled = true;
		}
	}

	void Make()
	{
		if ( _root is not null && _root.IsValid() ) return;
		_root = new GameObject( true, "Picasso studio light" );
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_root.Tags.Add( Tag );
		_key = Child( "Key" ).Components.Create<SpotLight>();
		_key.Shadows = true;
		_rim = Child( "Rim" ).Components.Create<SpotLight>();
		_rim.Shadows = false;
		_fill = Child( "Fill" ).Components.Create<PointLight>();
		_fill.Shadows = false;
		_probe = Child( "Reflections" ).Components.Create<EnvmapProbe>();
		_probe.Mode = EnvmapProbe.EnvmapProbeMode.Realtime;
		_probe.UpdateStrategy = EnvmapProbe.CubemapDynamicUpdate.OnEnabled;
		_probe.Resolution = EnvmapProbe.CubemapResolution.Small;
		_probe.Priority = 100;
		_probed = null;
	}

	GameObject Child( string name )
	{
		var go = new GameObject( _root, true, name );
		go.NetworkMode = NetworkMode.Never;
		go.Tags.Add( Tag );
		return go;
	}

	static void Place( GameObject light, Vector3 at, Vector3 target )
	{
		light.WorldPosition = at;
		light.WorldRotation = Rotation.LookAt( target - at );
	}

	/// <summary>Takes every light away (the editor closed).</summary>
	public void Remove()
	{
		if ( _root is not null && _root.IsValid() ) _root.Destroy();
		_root = null;
		_subject = null;
		_probed = null;
		_fade = 0f;
	}
}
