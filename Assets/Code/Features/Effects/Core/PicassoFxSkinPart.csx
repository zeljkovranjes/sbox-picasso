/// <summary>
/// One part an effect recolours or refinishes (<c>Skin.Part( "head" )</c>): its colour (<c>.Color</c>) and finish
/// (<c>.Finish</c>, a finish's name such as "Gold"; "" for the part's own). See <see cref="PicassoFxSkin"/>.
/// </summary>
public sealed class PicassoFxSkinPart
{
	public const int MaxFinishLength = 32;

	public string Name { get; set; } = "";
	public bool HasColour { get; set; }
	public Color Colour { get; set; } = new Color( 1f, 1f, 1f, 1f );
	public string Finish { get; set; } = "";
	public PicassoFxSkin Skin { get; set; }

	public void SetColour( Color colour )
	{
		Colour = colour;
		HasColour = true;
		Changed();
	}

	public void SetFinish( string finish )
	{
		finish = (finish ?? "").Trim();
		Finish = finish.Length > MaxFinishLength ? finish.Substring( 0, MaxFinishLength ) : finish;
		Changed();
	}

	public bool IsSet() => HasColour || Finish != "";

	public void Clear()
	{
		HasColour = false;
		Finish = "";
	}

	// The skin's version moves, so the engine puts the change on
	void Changed()
	{
		if ( Skin is not null ) Skin.Version++;
	}
}
