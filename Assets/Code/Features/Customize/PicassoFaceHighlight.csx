/// <summary>
/// Briefly rings a face region on your character, so you can see what a section edits: a thin white outline
/// facing the camera, drawn over the head, that fades in and out within about a second.
/// Call <see cref="Pulse"/> when a section is hovered and <see cref="Draw"/> every frame.
/// </summary>
public sealed class PicassoFaceHighlight
{
	const float Seconds = 1.1f;
	const float FadeInSeconds = 0.12f;
	const string EyesAttachment = "eyes";

	// An octagon round the region: corners on a -1..1 square
	float[] _cornersX = new float[] { -1f, -0.55f, 0.6f, 1f, 1f, 0.5f, -0.6f, -1f };
	float[] _cornersY = new float[] { 0.45f, 1f, 1f, 0.35f, -0.55f, -1f, -1f, -0.5f };
	Color _line = new Color( 1f, 1f, 1f );

	PicassoFaceRegion _region;
	float _startedAt;

	/// <summary>Starts a ring round <paramref name="region"/>; a ring already showing it carries on.</summary>
	public void Pulse( PicassoFaceRegion region )
	{
		if ( region is null ) return;
		// Scripts can't compare objects by reference; regions have unique names
		if ( _region is not null && region.Name == _region.Name && RealTime.Now - _startedAt < Seconds ) return;

		_region = region;
		_startedAt = RealTime.Now;
	}

	public void Draw( SkinnedModelRenderer body )
	{
		if ( _region is null || !body.IsValid() ) return;

		var age = RealTime.Now - _startedAt;
		if ( age > Seconds )
		{
			_region = null;
			return;
		}

		var camera = body.Scene.Camera;
		var eyes = body.GetAttachment( EyesAttachment );
		if ( !camera.IsValid() || !eyes.HasValue ) return;

		var alpha = age < FadeInSeconds ? age / FadeInSeconds : 1f - (age - FadeInSeconds) / (Seconds - FadeInSeconds);
		// The eyes attachment turns with the head, which often looks away from where the body faces
		var head = eyes.Value.Rotation;
		// The attachment is worked out before your proportions: carried onto the head as drawn, the ring grown with it
		var looks = body.Scene.GetSystem<PicassoLookSystem>();
		var grown = looks is null ? 1f : looks.GrowthAt( body, eyes.Value.Position );
		var at = looks is null ? eyes.Value.Position : looks.Posed( body, eyes.Value.Position );
		var centre = at + (head.Forward * _region.Forward + head.Up * _region.Up) * grown;
		var right = camera.WorldRotation.Right;
		var up = camera.WorldRotation.Up;

		// Two outlines a little apart read as one bold line
		Outline( body.Scene, centre, right, up, grown, _line.WithAlpha( alpha ) );
		Outline( body.Scene, centre, right, up, 1.05f * grown, _line.WithAlpha( alpha * 0.5f ) );
	}

	void Outline( Scene scene, Vector3 centre, Vector3 right, Vector3 up, float scale, Color color )
	{
		var width = _region.HalfWidth * scale;
		var height = _region.HalfHeight * scale;
		var last = _cornersX.Length - 1;
		var from = centre + right * (_cornersX[last] * width) + up * (_cornersY[last] * height);

		for ( int i = 0; i < _cornersX.Length; i++ )
		{
			var to = centre + right * (_cornersX[i] * width) + up * (_cornersY[i] * height);
			scene.DebugOverlay.Line( from, to, color, overlay: true );
			from = to;
		}
	}
}
