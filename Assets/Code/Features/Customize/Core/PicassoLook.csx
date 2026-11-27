/// <summary>
/// The changes you made to your character's look. Anything not in here stays as your avatar has it.
/// Plain data, saved as JSON.
/// </summary>
public sealed class PicassoLook
{
	/// <summary>Body-group choices you picked, by body-group name.</summary>
	public List<PicassoBodyChoice> BodyGroups { get; set; } = new List<PicassoBodyChoice>();

	/// <summary>The skin (material group) you picked, or empty for your avatar's.</summary>
	public string Skin { get; set; } = "";

	/// <summary>Face morph weights you set, 0 to 1, by morph name.</summary>
	public List<PicassoMorphWeight> Morphs { get; set; } = new List<PicassoMorphWeight>();

	/// <summary>Each piece's own paint ("face", "chest", "legs", "hands", "feet"), over its skin only.</summary>
	public List<PicassoPaint> Paints { get; set; } = new List<PicassoPaint>();

	/// <summary>The paint of <paramref name="part"/>, made on first ask; null for no piece ("").</summary>
	public PicassoPaint Paint( string part )
	{
		if ( part == "" ) return null;

		var paint = FindPaint( part );
		if ( paint is not null ) return paint;

		paint = new PicassoPaint();
		paint.Part = part;
		Paints.Add( paint );
		return paint;
	}

	/// <summary>The paint of <paramref name="part"/>, or null when it has none yet.</summary>
	public PicassoPaint FindPaint( string part )
	{
		for ( int i = 0; i < Paints.Count; i++ )
			if ( Paints[i].Part == part ) return Paints[i];
		return null;
	}

	/// <summary>The choice picked for <paramref name="group"/>, or -1 when it is your avatar's.</summary>
	public int BodyGroup( string group )
	{
		for ( int i = 0; i < BodyGroups.Count; i++ )
			if ( BodyGroups[i].Group == group ) return BodyGroups[i].Choice;
		return -1;
	}

	/// <summary>Picks <paramref name="choice"/> for <paramref name="group"/>; -1 gives it back to your avatar.</summary>
	public void SetBodyGroup( string group, int choice )
	{
		for ( int i = 0; i < BodyGroups.Count; i++ )
		{
			if ( BodyGroups[i].Group != group ) continue;

			if ( choice < 0 ) BodyGroups.RemoveAt( i );
			else BodyGroups[i].Choice = choice;
			return;
		}

		if ( choice >= 0 ) BodyGroups.Add( new PicassoBodyChoice { Group = group, Choice = choice } );
	}

	/// <summary>The weight set for <paramref name="morph"/>, 0 when untouched.</summary>
	public float Morph( string morph )
	{
		for ( int i = 0; i < Morphs.Count; i++ )
			if ( Morphs[i].Morph == morph ) return Morphs[i].Weight;
		return 0f;
	}

	/// <summary>
	/// Sets <paramref name="morph"/> to <paramref name="weight"/>, clamped to 0..1. A morph set once stays in the
	/// list at 0 too, so it keeps holding the face still where the animation would move it.
	/// </summary>
	public void SetMorph( string morph, float weight )
	{
		weight = Math.Clamp( weight, 0f, 1f );
		for ( int i = 0; i < Morphs.Count; i++ )
		{
			if ( Morphs[i].Morph != morph ) continue;

			Morphs[i].Weight = weight;
			return;
		}

		Morphs.Add( new PicassoMorphWeight { Morph = morph, Weight = weight } );
	}

	/// <summary>Whether anything differs from your avatar.</summary>
	public bool IsChanged
	{
		get
		{
			if ( BodyGroups.Count > 0 || Skin != "" || Morphs.Count > 0 ) return true;
			for ( int i = 0; i < Paints.Count; i++ )
				if ( Paints[i].IsSet() ) return true;
			return false;
		}
	}

	/// <summary>Forgets every change, back to your avatar.</summary>
	public void Clear()
	{
		BodyGroups.Clear();
		Skin = "";
		Morphs.Clear();
		Paints.Clear();
	}
}
