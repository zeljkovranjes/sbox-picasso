/// <summary>One effect in your library: its script, its name, and the part of the body it is on (worked out by building it).</summary>
public sealed class PicassoEffect
{
	/// <summary>Short, unique in the library; what the worn list holds.</summary>
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public string Source { get; set; } = "";
	/// <summary>The body part its layers come from ("head", ..., see <see cref="PicassoFxJoints.Parts"/> lower case), "" for several or none.</summary>
	public string Part { get; set; } = "";
	/// <summary>The wearer's overrides of its knobs (<see cref="PicassoFxParams"/>' text), "" for none.</summary>
	public string Params { get; set; } = "";
}

/// <summary>An effect as it travels in an outfit or a published share: its name, its script and the wearer's overrides of its knobs.</summary>
public sealed class PicassoEffectShare
{
	public string Name { get; set; } = "";
	public string Source { get; set; } = "";
	/// <summary>The wearer's overrides (<see cref="PicassoFxParams"/>' text), "" for none; cleaned when read in.</summary>
	public string Params { get; set; } = "";
}

/// <summary>The effects an outfit carries (<see cref="PicassoEffectsSystem.Export"/>).</summary>
public sealed class PicassoEffectsOutfit
{
	public List<PicassoEffectShare> Effects { get; set; } = new List<PicassoEffectShare>();
}

/// <summary>
/// Your effect library and what you wear from it, shared by every character: what <c>picasso/effects.json</c> holds.
/// Wearing is held to <see cref="MaxWorn"/> effects and <see cref="MaxWornSource"/> characters of script, so an outfit
/// carrying them stays under its 64 KB.
/// </summary>
public sealed class PicassoEffectLibrary
{
	public const int MaxWorn = 8;
	public const int MaxEffects = 200;
	public const int MaxWornSource = 48000;

	public List<PicassoEffect> Effects { get; set; } = new List<PicassoEffect>();
	/// <summary>The ids of the effects worn, in the order put on.</summary>
	public List<string> Worn { get; set; } = new List<string>();

	public int IndexOf( string id )
	{
		for ( int i = 0; i < Effects.Count; i++ )
		{
			if ( Effects[i].Id == id ) return i;
		}

		return -1;
	}

	/// <summary>
	/// The effect with the same script as <paramref name="source"/> once spacing is set aside (see
	/// <see cref="PicassoFingerprint.Normalise"/>; an old-syntax script is compared as its upgrade), whatever its name; or
	/// -1. <paramref name="name"/> doesn't count: a script is in the library once.
	/// </summary>
	public int IndexOfSame( string name, string source ) => IndexOfSource( source );

	/// <summary>The effect with the same script as <paramref name="source"/> (spacing set aside), or -1.</summary>
	public int IndexOfSource( string source )
	{
		source = source ?? "";
		var wanted = Normalised( source );
		var upgraded = PicassoFxMigration.IsOld( source ) ? Normalised( Upgrade( source ) ) : wanted;
		for ( int i = 0; i < Effects.Count; i++ )
		{
			var have = Normalised( Effects[i].Source );
			if ( have == wanted || have == upgraded ) return i;
		}

		return -1;
	}

	// Each script's normalised text, worked out once (a script is matched against every effect on each import)
	Dictionary<string, string> _normalised = new Dictionary<string, string>();
	PicassoFxMigration _migration = new PicassoFxMigration();

	string Normalised( string source )
	{
		source = source ?? "";
		if ( _normalised.ContainsKey( source ) ) return _normalised[source];
		if ( _normalised.Count >= MaxEffects * 2 ) _normalised.Clear();
		var normalised = PicassoFingerprint.Normalise( source );
		_normalised[source] = normalised;
		return normalised;
	}

	/// <summary><paramref name="source"/> in the C#-style syntax: upgraded when it is an old script that reads, else as it is.</summary>
	public string Upgrade( string source )
	{
		source = source ?? "";
		if ( !PicassoFxMigration.IsOld( source ) ) return source;
		return _migration.Upgrade( source ) ?? source;
	}

	public bool IsWorn( int index ) => index >= 0 && index < Effects.Count && Worn.Contains( Effects[index].Id );

	/// <summary>
	/// Adds an effect (a fresh id, its script upgraded from the old syntax if it is in it); returns its index: the
	/// existing one when the library has the same script already (see <see cref="IndexOfSource"/>), -1 when it is full.
	/// </summary>
	public int Add( string name, string source, string id )
	{
		source = Upgrade( source );
		var existing = IndexOfSource( source );
		if ( existing >= 0 ) return existing;
		if ( Effects.Count >= MaxEffects ) return -1;
		var effect = new PicassoEffect();
		effect.Id = id;
		effect.Name = CleanName( name );
		effect.Source = source;
		Effects.Add( effect );
		return Effects.Count - 1;
	}

	/// <summary>Removes effect <paramref name="index"/>, and takes it off.</summary>
	public void Remove( int index )
	{
		if ( index < 0 || index >= Effects.Count ) return;
		Worn.Remove( Effects[index].Id );
		Effects.RemoveAt( index );
	}

	/// <summary>Why effect <paramref name="index"/> can't be put on now, or null when it can.</summary>
	public string CantWear( int index )
	{
		if ( index < 0 || index >= Effects.Count ) return "No such effect";
		if ( IsWorn( index ) ) return null;
		if ( Worn.Count >= MaxWorn ) return $"You wear {MaxWorn} effects already";
		if ( WornSource() + Effects[index].Source.Length > MaxWornSource ) return "The effects you wear have too much script together";
		return null;
	}

	public bool Wear( int index )
	{
		if ( CantWear( index ) is not null ) return false;
		if ( !IsWorn( index ) ) Worn.Add( Effects[index].Id );
		return true;
	}

	public void TakeOff( int index )
	{
		if ( index >= 0 && index < Effects.Count ) Worn.Remove( Effects[index].Id );
	}

	// Old scripts upgraded per load at most, in characters: upgrading costs about 300 Breen instructions a token, and
	// loading runs in one entry (10M); the rest are upgraded on later loads (they compile as their upgrade meanwhile)
	const int MostUpgradedPerLoad = 32000;

	/// <summary>Upgrades old-syntax scripts (see <see cref="MostUpgradedPerLoad"/>), drops worn ids that no longer name an effect, and anything past the caps.</summary>
	public void Tidy()
	{
		var upgraded = 0;
		foreach ( var effect in Effects )
		{
			if ( effect is null || effect.Source is null || upgraded >= MostUpgradedPerLoad ) continue;
			if ( !PicassoFxMigration.IsOld( effect.Source ) ) continue;
			upgraded += effect.Source.Length;
			effect.Source = Upgrade( effect.Source );
		}

		for ( int i = Effects.Count - 1; i >= 0; i-- )
		{
			if ( Effects[i] is null || Effects[i].Source is null ) Effects.RemoveAt( i );
			else Effects[i].Params = PicassoFxParams.Clean( Effects[i].Params );
		}

		for ( int i = Worn.Count - 1; i >= 0; i-- )
		{
			if ( IndexOf( Worn[i] ) < 0 || Worn.IndexOf( Worn[i] ) != i ) Worn.RemoveAt( i );
		}

		while ( Worn.Count > MaxWorn ) Worn.RemoveAt( Worn.Count - 1 );
		while ( Effects.Count > MaxEffects ) Effects.RemoveAt( Effects.Count - 1 );
	}

	int WornSource()
	{
		var total = 0;
		foreach ( var id in Worn )
		{
			var i = IndexOf( id );
			if ( i >= 0 ) total += Effects[i].Source.Length;
		}

		return total;
	}

	public static string CleanName( string name )
	{
		var clean = (name ?? "").Trim();
		if ( clean.Length > PicassoFxEffect.MaxNameLength ) clean = clean.Substring( 0, PicassoFxEffect.MaxNameLength );
		return clean == "" ? "Effect" : clean;
	}
}
