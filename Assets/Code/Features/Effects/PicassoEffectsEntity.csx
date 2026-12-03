/// <summary>
/// An entity's own effects (a thruster's flame, a hoverball's glow: the game's <c>ParticleEffect</c>s, lights and
/// legacy particle systems under it), in groups: each effect sits in the group of the entity's child it is under (the
/// entity itself for one on it), so a thruster's flame, embers and light are one "effect", first found first. The
/// order is the prefab's, the same on every machine, so a design's group numbers mean the same thing everywhere.
/// </summary>
public sealed class PicassoEffectsEntity
{
	/// <summary>Whether <paramref name="thing"/> has any effect of its own to change.</summary>
	public static bool Has( GameObject thing ) => thing is not null && thing.IsValid() && Groups( thing ).Count > 0;

	/// <summary><paramref name="thing"/>'s own effect groups (at most <see cref="PicassoFxEntityDesign.MostGroups"/>).</summary>
	public static List<GameObject> Groups( GameObject thing )
	{
		var groups = new List<GameObject>();
		if ( thing is null || !thing.IsValid() ) return groups;
		foreach ( var c in thing.Components.GetAll<ParticleEffect>( FindMode.EverythingInSelfAndDescendants ) ) Add( groups, thing, c.GameObject );
		foreach ( var c in thing.Components.GetAll<Light>( FindMode.EverythingInSelfAndDescendants ) ) Add( groups, thing, c.GameObject );
		foreach ( var c in thing.Components.GetAll<LegacyParticleSystem>( FindMode.EverythingInSelfAndDescendants ) ) Add( groups, thing, c.GameObject );
		return groups;
	}

	/// <summary>The group <paramref name="at"/> (under <paramref name="thing"/>) belongs to: the thing's child it is under, or the thing.</summary>
	public static GameObject GroupOf( GameObject thing, GameObject at )
	{
		var g = at;
		while ( g is not null && g != thing && g.Parent is not null && g.Parent != thing ) g = g.Parent;
		return g ?? thing;
	}

	/// <summary>What a player calls group <paramref name="index"/> of <paramref name="thing"/>: its object's name in words ("Effect", "Flame").</summary>
	public static string NameOf( GameObject group, int index )
	{
		var name = group is null || !group.IsValid() ? "" : group.Name ?? "";
		name = name.Replace( "_", " " ).Replace( "-", " " ).Trim();
		if ( name == "" || name == "?" ) return "Effect " + (index + 1);
		return name.Substring( 0, 1 ).ToUpperInvariant() + name.Substring( 1 );
	}

	static void Add( List<GameObject> groups, GameObject thing, GameObject at )
	{
		if ( groups.Count >= PicassoFxEntityDesign.MostGroups ) return;
		var g = GroupOf( thing, at );
		if ( !groups.Contains( g ) ) groups.Add( g );
	}
}
