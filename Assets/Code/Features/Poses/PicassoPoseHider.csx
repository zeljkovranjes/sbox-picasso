/// <summary>
/// Hides what one character holds or wears while posing, for this machine's views only: the held weapon's world model
/// (and what rides on it: its models, and its lights and particles, such as the physgun's glow) and chosen cosmetics, by
/// switching their drawing off. Looked for again every half second (a weapon drawn later), kept off every frame, and put
/// back on <see cref="Show"/>.
/// </summary>
public sealed class PicassoPoseHider
{
	const float LookSeconds = 0.5f;

	List<ModelRenderer> _hidden = new List<ModelRenderer>();
	// The weapon's lights and particle renderers switched off (they have no scene object to stop drawing), kept until
	// Show so the half-second look doesn't switch them on and off again
	List<Component> _off = new List<Component>();
	float _lookedAt = -1000f;

	public int Count => _hidden.Count + _off.Count;

	/// <summary>
	/// Keeps hidden: the weapons under <paramref name="root"/> when <paramref name="weapon"/>, and the renderers of
	/// <paramref name="cosmetics"/> (null for none). Call every frame while anything is hidden.
	/// </summary>
	public void Hide( GameObject root, bool weapon, List<GameObject> cosmetics )
	{
		var now = RealTime.Now;
		if ( now - _lookedAt >= LookSeconds )
		{
			_lookedAt = now;
			ShowModels();
			if ( weapon && root.IsValid() )
			{
				foreach ( var renderer in root.GetComponentsInChildren<ModelRenderer>( false ) )
				{
					var path = renderer.Model is null ? "" : renderer.Model.ResourcePath ?? "";
					if ( !path.Contains( "weapons/" ) || renderer.GameObject.Tags.Has( "viewmodel" ) ) continue;
					_hidden.Add( renderer );
					// What rides on the weapon (its glow, an effect's models) goes too
					var holder = renderer.GameObject.Parent is not null && renderer.GameObject.Parent.Name.EndsWith( "_wm" ) ? renderer.GameObject.Parent : renderer.GameObject;
					foreach ( var rider in holder.GetComponentsInChildren<ModelRenderer>( false ) )
						if ( rider.GameObject.Id != renderer.GameObject.Id ) _hidden.Add( rider );
					foreach ( var light in holder.GetComponentsInChildren<Light>( false ) )
						if ( !_off.Contains( light ) ) _off.Add( light );
					foreach ( var particles in holder.GetComponentsInChildren<ParticleRenderer>( false ) )
						if ( !_off.Contains( particles ) ) _off.Add( particles );
				}
			}
			if ( cosmetics is not null )
				foreach ( var cosmetic in cosmetics )
					if ( cosmetic.IsValid() )
						foreach ( var renderer in cosmetic.GetComponentsInChildren<ModelRenderer>( false ) ) _hidden.Add( renderer );
		}

		for ( int i = 0; i < _hidden.Count; i++ )
		{
			var renderer = _hidden[i];
			if ( renderer.IsValid() && renderer.SceneObject is not null && renderer.SceneObject.RenderingEnabled ) renderer.SceneObject.RenderingEnabled = false;
		}
		// The weapon's own code may switch its glow back on: off again
		for ( int i = 0; i < _off.Count; i++ )
		{
			var component = _off[i];
			if ( component.IsValid() && component.Enabled ) component.Enabled = false;
		}
	}

	/// <summary>Draws everything hidden again.</summary>
	public void Show()
	{
		ShowModels();
		foreach ( var component in _off )
			if ( component.IsValid() ) component.Enabled = true;
		_off.Clear();
	}

	// Draws the hidden models again (the lights and particles stay off until Show)
	void ShowModels()
	{
		foreach ( var renderer in _hidden )
			if ( renderer.IsValid() && renderer.SceneObject is not null && renderer.Enabled ) renderer.SceneObject.RenderingEnabled = true;
		_hidden.Clear();
	}

	/// <summary>Shows everything now and looks again on the next <see cref="Hide"/>.</summary>
	public void Reset()
	{
		Show();
		_lookedAt = -1000f;
	}
}
