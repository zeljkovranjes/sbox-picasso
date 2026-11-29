/// <summary>
/// The stock effects users start from and change as code: every preset (<see cref="PicassoEffectPreset"/>), filled from
/// the category files (<c>PicassoPresets*</c>), with the categories in their order and a word search over them.
/// </summary>
public sealed class PicassoEffectPresets
{
	public List<PicassoEffectPreset> All { get; set; } = new List<PicassoEffectPreset>();

	public PicassoEffectPresets()
	{
		PicassoPresetsAuras.AddTo( All );
		PicassoPresetsHalos.AddTo( All );
		PicassoPresetsWings.AddTo( All );
		PicassoPresetsTrails.AddTo( All );
		PicassoPresetsElements.AddTo( All );
		PicassoPresetsSymbols.AddTo( All );
		PicassoPresetsWeather.AddTo( All );
		PicassoPresetsMoves.AddTo( All );
		PicassoPresetsBody.AddTo( All );
		PicassoPresetsWeapons.AddTo( All );
		PicassoPresetsHits.AddTo( All );
		PicassoPresetsShowpieces.AddTo( All );
		PicassoPresetsWorld.AddTo( All );
		PicassoPresetsLiving.AddTo( All );
		PicassoPresetsShowtime.AddTo( All );
		PicassoPresetsReactive.AddTo( All );
		PicassoPresetsGear.AddTo( All );
		PicassoPresetsSandbox.AddTo( All );
		PicassoPresetsCrafted.AddTo( All );
	}

	/// <summary>The categories the presets are in, in the order they first come.</summary>
	public List<string> Categories()
	{
		var found = new List<string>();
		foreach ( var preset in All )
		{
			if ( !found.Contains( preset.Category ) ) found.Add( preset.Category );
		}

		return found;
	}

	/// <summary>The families the categories are grouped in, in the order the page offers them (keys, lower case).</summary>
	public List<string> Families() => new List<string> { "body", "elements", "shapes", "motion", "world" };

	/// <summary>A family's words for the page.</summary>
	public static string FamilyWords( string family )
	{
		switch ( family )
		{
			case "body": return "Body";
			case "elements": return "Elements";
			case "shapes": return "Shapes";
			case "motion": return "Motion";
			default: return "World";
		}
	}

	/// <summary>The family <paramref name="category"/> belongs to; a category no family names goes to "world".</summary>
	public static string FamilyOf( string category )
	{
		switch ( category )
		{
			case "Auras":
			case "Halos":
			case "Wings":
			case "Hands":
			case "Head":
			case "Feet":
				return "body";
			case "Fire":
			case "Smoke":
			case "Electricity":
			case "Weather":
				return "elements";
			case "Hearts":
			case "Stars":
			case "Sparkles":
			case "Orbits":
				return "shapes";
			case "Trails":
			case "Moves":
			case "Reactive":
			case "Hits":
				return "motion";
			default:
				return "world";
		}
	}

	/// <summary>The categories of <paramref name="family"/>, in the order they first come.</summary>
	public List<string> CategoriesIn( string family )
	{
		var found = new List<string>();
		foreach ( var category in Categories() )
		{
			if ( FamilyOf( category ) == family ) found.Add( category );
		}

		return found;
	}

	/// <summary>
	/// <see cref="Search"/> kept to <paramref name="family"/> ("" for every family) and <paramref name="category"/>
	/// ("" for all in the family).
	/// </summary>
	public List<PicassoEffectPreset> SearchIn( string words, string family, string category )
	{
		var found = Search( words, category );
		if ( string.IsNullOrEmpty( family ) ) return found;
		var kept = new List<PicassoEffectPreset>();
		foreach ( var preset in found )
		{
			if ( FamilyOf( preset.Category ) == family ) kept.Add( preset );
		}

		return kept;
	}

	/// <summary>
	/// The presets in <paramref name="category"/> ("" for all) that have every word of <paramref name="words"/> in their
	/// name, category or summary, ignoring case.
	/// </summary>
	public List<PicassoEffectPreset> Search( string words, string category )
	{
		var wanted = new List<string>();
		foreach ( var word in (words ?? "").ToLowerInvariant().Split( ' ' ) )
		{
			if ( word != "" ) wanted.Add( word );
		}

		var found = new List<PicassoEffectPreset>();
		foreach ( var preset in All )
		{
			if ( !string.IsNullOrEmpty( category ) && preset.Category != category ) continue;

			var text = (preset.Name + " " + preset.Category + " " + preset.Summary).ToLowerInvariant();
			var all = true;
			foreach ( var word in wanted )
			{
				if ( !text.Contains( word ) )
				{
					all = false;
					break;
				}
			}

			if ( all ) found.Add( preset );
		}

		return found;
	}
}
