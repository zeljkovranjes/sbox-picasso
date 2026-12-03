/// <summary>
/// Changes to entities' own effects, on every machine (owned by <see cref="PicassoEffectsSystem"/>, called through its
/// <see cref="PicassoEffectsSystem.ShowEntityFx"/>): per group (<see cref="PicassoEffectsEntity"/>) a colour (particle
/// effects take it as their colour, lights keep their brightness in it), off (its parts disabled), or a Picasso effect
/// in its place, run as object effects on the group's object so it plays where the effect was and only while the
/// entity has it on (a thruster enables its flame only while firing). The originals are captured before the first
/// change and every change starts from them, so "" (Back to original) puts the entity's own effects back exactly.
/// </summary>
public sealed class PicassoEffectsEntityFx
{
	/// <summary>Entities changed at once on this machine.</summary>
	public const int MostEntities = 64;

	PicassoEffectsSystem _system;
	List<PicassoFxEntityState> _states = new List<PicassoFxEntityState>();

	public PicassoEffectsEntityFx( PicassoEffectsSystem system )
	{
		_system = system;
	}

	/// <summary>How many entities have changed effects here (for checks).</summary>
	public int Count => _states.Count;

	/// <summary>The design shown on <paramref name="key"/>, "" for none.</summary>
	public string DesignOf( string key )
	{
		var state = Find( key ?? "" );
		return state is null ? "" : state.Design;
	}

	public void Show( GameObject thing, string key, string design )
	{
		key = key ?? "";
		design = PicassoFxEntityDesign.Safe( design );
		Prune();
		var state = Find( key );
		if ( state is not null && state.Thing == thing && state.Design == design ) return;
		if ( state is not null )
		{
			Restore( state );
			if ( state.Thing != thing || design == "" )
			{
				_states.Remove( state );
				state = null;
			}
		}
		if ( design == "" || key == "" || thing is null || !thing.IsValid() ) return;
		if ( state is null )
		{
			if ( _states.Count >= MostEntities ) return;
			state = Capture( thing, key );
			_states.Add( state );
		}
		state.Design = design;
		Apply( state, PicassoFxEntityDesign.Read( design ) );
		Runtime( state );
	}

	/// <summary>
	/// What <paramref name="key"/>'s script or rules ask of <paramref name="thing"/>'s own effects now: every effect in
	/// <paramref name="hex"/> ("" as the design has it) and shown or not (<paramref name="on"/>), over its design.
	/// </summary>
	public void Ask( GameObject thing, string key, string hex, bool on )
	{
		key = key ?? "";
		hex = PicassoFxEntityDesign.CleanColour( hex ) ?? "";
		var state = Find( key );
		if ( state is not null && state.Thing != thing ) return;
		if ( state is null )
		{
			if ( hex == "" && on ) return;
			if ( key == "" || thing is null || !thing.IsValid() || _states.Count >= MostEntities ) return;
			state = Capture( thing, key );
			_states.Add( state );
		}
		if ( state.RuntimeColour == hex && state.RuntimeOn == on ) return;
		state.RuntimeColour = hex;
		state.RuntimeOn = on;
		// From the originals: the design's colours and offs, then what is asked (swaps carry on as they are)
		Reset( state );
		Apply( state, PicassoFxEntityDesign.Read( state.Design ) );
		Runtime( state );
	}

	/// <summary>Puts <paramref name="key"/>'s entity back as made (if it is still there) and forgets it.</summary>
	public void Forget( string key )
	{
		var state = Find( key ?? "" );
		if ( state is null ) return;
		Restore( state );
		_states.Remove( state );
	}

	PicassoFxEntityState Capture( GameObject thing, string key )
	{
		var s = new PicassoFxEntityState();
		s.Key = key;
		s.Thing = thing;
		s.Groups = PicassoEffectsEntity.Groups( thing );
		for ( int g = 0; g < s.Groups.Count; g++ )
		{
			var group = s.Groups[g];
			// The thing itself as a group holds only the parts on it, not its children's
			var mode = group == thing ? FindMode.EverythingInSelf : FindMode.EverythingInSelfAndDescendants;
			foreach ( var p in group.Components.GetAll<ParticleEffect>( mode ) )
			{
				s.Particles.Add( p );
				s.ParticleGroup.Add( g );
				s.ParticleApplyColor.Add( p.ApplyColor );
				s.ParticleGradients.Add( p.Gradient );
				s.ParticleTint.Add( p.Tint );
				Part( s, p, g );
			}
			foreach ( var l in group.Components.GetAll<Light>( mode ) )
			{
				s.Lights.Add( l );
				s.LightGroup.Add( g );
				s.LightColour.Add( l.LightColor );
				Part( s, l, g );
			}
			foreach ( var c in group.Components.GetAll<ParticleEmitter>( mode ) ) Part( s, c, g );
			foreach ( var c in group.Components.GetAll<ParticleRenderer>( mode ) ) Part( s, c, g );
			foreach ( var c in group.Components.GetAll<LegacyParticleSystem>( mode ) ) Part( s, c, g );
		}
		return s;
	}

	static void Part( PicassoFxEntityState s, Component c, int group )
	{
		s.Parts.Add( c );
		s.PartGroup.Add( group );
		s.PartEnabled.Add( c.Enabled );
	}

	void Apply( PicassoFxEntityState s, List<PicassoFxEntityEdit> edits )
	{
		foreach ( var edit in edits )
		{
			if ( edit.Group >= s.Groups.Count ) continue;
			if ( edit.Colour != "" )
			{
				var parsed = Color.Parse( edit.Colour );
				var colour = parsed.HasValue ? parsed.Value : Color.White;
				for ( int i = 0; i < s.Particles.Count; i++ )
				{
					var p = s.Particles[i];
					if ( s.ParticleGroup[i] != edit.Group || !p.IsValid() ) continue;
					p.ApplyColor = true;
					p.Gradient = colour;
					p.Tint = Color.White;
				}
				for ( int i = 0; i < s.Lights.Count; i++ )
				{
					var l = s.Lights[i];
					if ( s.LightGroup[i] != edit.Group || !l.IsValid() ) continue;
					// The new colour at the light's own brightness
					var was = s.LightColour[i];
					var bright = MathF.Max( was.r, MathF.Max( was.g, was.b ) );
					l.LightColor = new Color( colour.r * bright, colour.g * bright, colour.b * bright, was.a );
				}
			}
			var swap = edit.Swap != "" && _system.ScriptRefusal( edit.Swap ) == "";
			if ( !edit.On || swap )
			{
				for ( int i = 0; i < s.Parts.Count; i++ )
				{
					if ( s.PartGroup[i] == edit.Group && s.Parts[i].IsValid() ) s.Parts[i].Enabled = false;
				}
			}
			if ( swap )
			{
				_system.ShowOnObject( s.SwapId( edit.Group ), s.Groups[edit.Group], "", edit.Swap );
				if ( !s.Swapped.Contains( edit.Group ) ) s.Swapped.Add( edit.Group );
			}
		}
	}

	// What the script or rules ask, over the design: every effect's colour, every part off
	void Runtime( PicassoFxEntityState s )
	{
		if ( s.RuntimeColour != "" )
		{
			var parsed = Color.Parse( s.RuntimeColour );
			var colour = parsed.HasValue ? parsed.Value : Color.White;
			for ( int i = 0; i < s.Particles.Count; i++ )
			{
				var p = s.Particles[i];
				if ( !p.IsValid() ) continue;
				p.ApplyColor = true;
				p.Gradient = colour;
				p.Tint = Color.White;
			}
			for ( int i = 0; i < s.Lights.Count; i++ )
			{
				var l = s.Lights[i];
				if ( !l.IsValid() ) continue;
				var was = s.LightColour[i];
				var bright = MathF.Max( was.r, MathF.Max( was.g, was.b ) );
				l.LightColor = new Color( colour.r * bright, colour.g * bright, colour.b * bright, was.a );
			}
		}
		if ( !s.RuntimeOn )
		{
			for ( int i = 0; i < s.Parts.Count; i++ )
			{
				if ( s.Parts[i].IsValid() ) s.Parts[i].Enabled = false;
			}
		}
	}

	// Everything as captured, and no Picasso effect in any group's place
	void Restore( PicassoFxEntityState s )
	{
		foreach ( var g in s.Swapped ) _system.StopOnObject( s.SwapId( g ) );
		s.Swapped.Clear();
		Reset( s );
		s.Design = "";
	}

	// Every part as captured (swaps untouched)
	void Reset( PicassoFxEntityState s )
	{
		for ( int i = 0; i < s.Particles.Count; i++ )
		{
			var p = s.Particles[i];
			if ( !p.IsValid() ) continue;
			p.ApplyColor = s.ParticleApplyColor[i];
			p.Gradient = s.ParticleGradients[i];
			p.Tint = s.ParticleTint[i];
		}
		for ( int i = 0; i < s.Lights.Count; i++ )
		{
			if ( s.Lights[i].IsValid() ) s.Lights[i].LightColor = s.LightColour[i];
		}
		for ( int i = 0; i < s.Parts.Count; i++ )
		{
			if ( s.Parts[i].IsValid() ) s.Parts[i].Enabled = s.PartEnabled[i];
		}
	}

	// Entities gone: their swaps stop with their objects (StepObjects drops them), the state goes
	void Prune()
	{
		for ( int i = _states.Count - 1; i >= 0; i-- )
		{
			var s = _states[i];
			if ( s.Thing is not null && s.Thing.IsValid() ) continue;
			foreach ( var g in s.Swapped ) _system.StopOnObject( s.SwapId( g ) );
			_states.RemoveAt( i );
		}
	}

	PicassoFxEntityState Find( string key )
	{
		foreach ( var s in _states )
		{
			if ( s.Key == key ) return s;
		}
		return null;
	}
}
