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
