/// <summary>
/// The Effects workspace's history (kept in <c>picasso/effect-history.json</c> on this machine): for each library
/// effect, the versions you saved (newest last, at most <see cref="MostVersions"/>, a save the same as the last one
/// kept once) and the draft you left unsaved. All of it together stays under <see cref="MostCharacters"/>: past that
/// the oldest versions go first (an effect's newest version and every draft stay). Engine-free.
/// </summary>
public sealed class PicassoEffectHistory
{
	public const int MostVersions = 20;
	public const int MostCharacters = 1000000;

	public List<PicassoEffectVersions> Effects { get; set; } = new List<PicassoEffectVersions>();

	/// <summary>Effect <paramref name="id"/>'s entry, or null.</summary>
	public PicassoEffectVersions Of( string id )
	{
		foreach ( var e in Effects ) if ( e.Id == id ) return e;
		return null;
	}

	/// <summary>Effect <paramref name="id"/>'s versions, oldest first (empty for none).</summary>
	public List<PicassoEffectVersion> VersionsOf( string id )
	{
		var e = Of( id );
		return e is null ? new List<PicassoEffectVersion>() : e.Versions;
	}

	/// <summary>Keeps a saved version; false when it is the same as the last one kept (nothing added).</summary>
	public bool Keep( string id, string name, string source, string when )
	{
		if ( string.IsNullOrEmpty( id ) ) return false;
		var e = Entry( id );
		var versions = e.Versions;
		if ( versions.Count > 0 && versions[versions.Count - 1].Source == (source ?? "") && versions[versions.Count - 1].Name == (name ?? "") ) return false;
		var version = new PicassoEffectVersion();
		version.Name = name ?? "";
		version.Source = source ?? "";
		version.When = when ?? "";
		versions.Add( version );
		while ( versions.Count > MostVersions ) versions.RemoveAt( 0 );
		Fit();
		return true;
	}

	/// <summary>Keeps <paramref name="source"/> as effect <paramref name="id"/>'s unsaved draft (one an effect).</summary>
	public void SetDraft( string id, string name, string source )
	{
		if ( string.IsNullOrEmpty( id ) ) return;
		var e = Entry( id );
		e.DraftName = name ?? "";
		e.DraftSource = source ?? "";
		Fit();
	}

	/// <summary>Effect <paramref name="id"/>'s unsaved draft, "" for none.</summary>
	public string DraftOf( string id )
	{
		var e = Of( id );
		return e is null ? "" : e.DraftSource;
	}

	/// <summary>The draft's name, "" for none.</summary>
	public string DraftNameOf( string id )
	{
		var e = Of( id );
		return e is null ? "" : e.DraftName;
	}

	/// <summary>Forgets effect <paramref name="id"/>'s draft (saved, or thrown away).</summary>
	public void ClearDraft( string id )
	{
		var e = Of( id );
		if ( e is null ) return;
		e.DraftName = "";
		e.DraftSource = "";
		if ( e.Versions.Count == 0 ) Effects.Remove( e );
	}

	/// <summary>Forgets every effect not in <paramref name="ids"/> (deleted from the library for good).</summary>
	public void KeepOnly( List<string> ids )
	{
		for ( int i = Effects.Count - 1; i >= 0; i-- )
			if ( !ids.Contains( Effects[i].Id ) ) Effects.RemoveAt( i );
	}

	/// <summary>How many characters it holds.</summary>
	public int Characters()
	{
		var total = 0;
		foreach ( var e in Effects )
		{
			total += e.DraftSource.Length + e.DraftName.Length;
			foreach ( var v in e.Versions ) total += v.Source.Length + v.Name.Length;
		}
		return total;
	}

	PicassoEffectVersions Entry( string id )
	{
		var e = Of( id );
		if ( e is not null ) return e;
		e = new PicassoEffectVersions();
		e.Id = id;
		Effects.Add( e );
		return e;
	}

	// Over the cap: the oldest version of the effect with the most versions goes, until it fits (each keeps its newest)
	void Fit()
	{
		var total = Characters();
		while ( total > MostCharacters )
		{
			PicassoEffectVersions most = null;
			foreach ( var e in Effects ) if ( e.Versions.Count > 1 && (most is null || e.Versions.Count > most.Versions.Count) ) most = e;
			if ( most is null ) return;
			total -= most.Versions[0].Source.Length + most.Versions[0].Name.Length;
			most.Versions.RemoveAt( 0 );
		}
	}
}
