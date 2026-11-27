/// <summary>
/// Another player's paint as this client shows it: whose (their connection id), the body it is on, their paint
/// (<see cref="Record"/>, and its content hash), each painted layer's material by key (pictures from
/// <see cref="PicassoPaintPictures"/>, nothing kept to paint with), the copies showing it
/// (<see cref="PicassoPaintOverlay"/>), and which layers the body shows on its skin and face, worked out again only
/// when <see cref="Stale"/> or what the body shows changes. Let go (<see cref="Unload"/>) while the player is far away.
/// </summary>
public sealed class PicassoPaintRemote
{
	public string Id { get; set; } = "";
	public SkinnedModelRenderer Body { get; set; }
	public PicassoAppearanceSight Sight { get; set; }
	public PicassoPaintSave Record { get; set; }
	public string Hash { get; set; } = "";
	public Dictionary<string, Material> Looks { get; set; } = new Dictionary<string, Material>();
	public PicassoPaintOverlay Overlay { get; set; } = new PicassoPaintOverlay();

	/// <summary>Whether its materials were let go (far away): <see cref="Take"/> makes them again.</summary>
	public bool Unloaded { get; set; } = true;

	/// <summary>Whether the layers shown must be worked out again (new paint came).</summary>
	public bool Stale { get; set; } = true;

	/// <summary>The body groups shown when they were last worked out.</summary>
	public ulong Groups { get; set; }

	public string SkinKey { get; set; } = "";
	public Material SkinLook { get; set; }
	public string FaceKey { get; set; } = "";
	public Material FaceLook { get; set; }

	/// <summary><paramref name="key"/> when one of the layers has it, else "" (nothing painted there).</summary>
	public string Known( string key ) => key != "" && Looks.ContainsKey( key ) ? key : "";

	/// <summary>The material of layer <paramref name="key"/>, or null.</summary>
	public Material LookOf( string key ) => key != "" && Looks.ContainsKey( key ) ? Looks[key] : null;

	/// <summary>
	/// Makes the materials of <see cref="Record"/>'s layers (at most <paramref name="most"/>), pictures shared through
	/// <paramref name="pictures"/>: a layer already shown gets its new picture in place, so the copies keep their
	/// material; a layer no longer painted goes.
	/// </summary>
	public void Take( int most, PicassoPaintPictures pictures )
	{
		var kept = new List<string>();
		if ( Record is not null && Record.Layers is not null )
		{
			foreach ( var saved in Record.Layers )
			{
				if ( kept.Count >= most ) break;
				if ( saved is null || saved.Key is null || saved.Key == "" || kept.Contains( saved.Key ) ) continue;

				var texture = pictures.Of( Hash + "/" + saved.Key, saved.Png );
				if ( texture is null ) continue;
				if ( Looks.ContainsKey( saved.Key ) ) Looks[saved.Key].Set( "g_tColor", texture );
				else Looks[saved.Key] = PicassoPaintLayer.Translucent( texture );
				kept.Add( saved.Key );
			}
		}

		var gone = new List<string>();
		foreach ( var key in Looks.Keys )
			if ( !kept.Contains( key ) ) gone.Add( key );
		foreach ( var key in gone ) Looks.Remove( key );
		Unloaded = false;
		Stale = true;
	}

	/// <summary>Takes the paint off the body and lets its materials go, keeping the record to make them again.</summary>
	public void Unload()
	{
		Overlay.Hide();
		Looks.Clear();
		Unloaded = true;
		Stale = true;
	}
}
