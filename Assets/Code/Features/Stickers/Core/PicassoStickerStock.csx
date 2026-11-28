/// <summary>
/// The stock stickers everyone has, CS:GO style: the Picasso mark and cubist shards, stars, skulls, hearts, flames,
/// crowns and text stickers, each in paper, glossy, holo, glitter, glitter holo, foil, gold foil or lenticular. Each is
/// sticker code (<see cref="PicassoStickerCode"/>), read when first asked for.
/// </summary>
public sealed class PicassoStickerStock
{
	// Designs one after another, each starting with its Sticker.Name line
	const string Source = """
		Sticker.Name( "Picasso" );
		Sticker.Border( 0.07, "#f8ebd4" );
		Sticker.Layer( Shape.Stock( "Picasso" ).Outline( 0.05 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Shard1" ), "#fab103" );
		Sticker.Layer( Shape.Stock( "Shard2" ), "#f8ebd4" );
		Sticker.Layer( Shape.Stock( "Shard3" ), "#295fc4" );
		Sticker.Layer( Shape.Stock( "Shard4" ), "#eedab6" );
		Sticker.Layer( Shape.Stock( "Shard5" ), "#295fc4" );
		Sticker.Layer( Shape.Stock( "Shard6" ), "#e11103" );
		Sticker.Layer( Shape.Stock( "Shard7" ), "#fab103" );
		Sticker.Layer( Shape.Stock( "Picasso" ).Stroke( 0.035 ), "#0a0706" );
		Sticker.Name( "Picasso holo" );
		Sticker.Material( Material.Holo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Picasso" ).Outline( 0.05 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Picasso" ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Stock( "Picasso" ).Stroke( 0.03 ), "#0a0706" );
		Sticker.Name( "Picasso gold" );
		Sticker.Material( Material.Gold );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Picasso" ).Outline( 0.04 ), "#1a1208" );
		Sticker.Layer( Shape.Stock( "Picasso" ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Stock( "Picasso" ).Stroke( 0.03 ), "#1a1208" );
		Sticker.Name( "Picasso foil" );
		Sticker.Material( Material.Foil );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Circle( 1 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Picasso" ).Scale( 0.8 ), "#ffffff" ).Foil();
		Sticker.Name( "Shards" );
		Sticker.Material( Material.GlitterHolo );
		Sticker.Flakes( 0.7 );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Shards" ).Outline( 0.04 ), "#1d1033" );
		Sticker.Layer( Shape.Stock( "Shards" ), "#ffffff" ).Foil();
		Sticker.Name( "Cubist" );
		Sticker.Material( Material.Glossy );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.RoundRect( 1.9, 1.9, 0.12 ), "#f8ebd4" );
		Sticker.Layer( Shape.Path( "M -0.95 0.95 L 0.2 0.95 L -0.3 0 Z" ), "#e11103" );
		Sticker.Layer( Shape.Path( "M 0.95 0.95 L 0.95 -0.2 L 0.05 0.3 Z" ), "#295fc4" );
		Sticker.Layer( Shape.Path( "M -0.95 -0.95 L -0.95 0.25 L 0.1 -0.35 Z" ), "#fab103" );
		Sticker.Layer( Shape.Path( "M 0.95 -0.95 L -0.2 -0.95 L 0.35 0.05 Z" ), "#0a0706" );
		Sticker.Layer( Shape.Circle( 0.32 ), "#0a0706" );
		Sticker.Layer( Shape.Circle( 0.2 ), "#fab103" );
		Sticker.Name( "Lucky star" );
		Sticker.Material( Material.Holo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.97 ), "#141a3c" );
		Sticker.Layer( Shape.Star( 5, 0.88, 0.37 ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Star( 5, 0.88, 0.37 ).Stroke( 0.035 ), "#141a3c" );
		Sticker.Name( "Star burst" );
		Sticker.Material( Material.Glitter );
		Sticker.Flakes( 0.65 );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Burst" ), "#e11103" ).Foil();
		Sticker.Layer( Shape.Star( 5, 0.6, 0.25 ), "#fab103" ).Foil();
		Sticker.Name( "North star" );
		Sticker.Material( Material.Foil );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Star( 4, 0.98, 0.22 ).Outline( 0.03 ), "#0e1520" );
		Sticker.Layer( Shape.Star( 4, 0.98, 0.22 ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Star( 4, 0.5, 0.12 ).Turn( 45 ), "#9fc3ff" ).Foil();
		Sticker.Name( "Starry" );
		Sticker.Material( Material.Glossy );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.RoundRect( 1.9, 1.3, 0.25 ), "#1b2a6b" );
		Sticker.Layer( Shape.Group( Shape.Star( 5, 0.3, 0.12 ).Move( -0.55, 0.15 ), Shape.Star( 5, 0.18, 0.07 ).Move( 0.1, 0.35 ), Shape.Star( 5, 0.24, 0.1 ).Move( 0.6, -0.1 ), Shape.Star( 5, 0.13, 0.05 ).Move( -0.1, -0.3 ) ), "#ffe58a" );
		Sticker.Name( "Skull" );
		Sticker.Border( 0.07, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Skull" ).Outline( 0.05 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Skull" ), "#f2ece0" );
		Sticker.Name( "Skull holo" );
		Sticker.Material( Material.Holo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Skull" ).Outline( 0.05 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Skull" ), "#ffffff" ).Foil();
		Sticker.Name( "Gold skull" );
		Sticker.Material( Material.Gold );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Skull" ).Outline( 0.05 ), "#140e06" );
		Sticker.Layer( Shape.Stock( "Skull" ), "#ffffff" ).Foil();
		Sticker.Name( "Glitter skull" );
		Sticker.Material( Material.Glitter );
		Sticker.Flakes( 0.75 );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.98 ), "#5b1a8a" ).Foil();
		Sticker.Layer( Shape.Stock( "Skull" ).Scale( 0.78 ), "#0a0706" );
		Sticker.Name( "Heart" );
		Sticker.Material( Material.Glossy );
		Sticker.Border( 0.07, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Heart" ), "#e11103" );
		Sticker.Layer( Shape.Ellipse( 0.18, 0.1 ).Turn( 35 ).Move( -0.5, 0.55 ), "#ff9b8f" );
		Sticker.Name( "Heart holo" );
		Sticker.Material( Material.Holo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Heart" ), "#ff8fb0" ).Foil();
		Sticker.Layer( Shape.Stock( "Heart" ).Stroke( 0.04 ), "#6b0a2a" );
		Sticker.Name( "Glitter heart" );
		Sticker.Material( Material.GlitterHolo );
		Sticker.Flakes( 0.8 );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Heart" ), "#ffd1e8" ).Foil();
		Sticker.Name( "Gold heart" );
		Sticker.Material( Material.Gold );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Heart" ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Stock( "Heart" ).Scale( 0.7 ).Stroke( 0.03 ), "#7a4d0b" );
		Sticker.Name( "Flame" );
		Sticker.Border( 0.07, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Flame" ).Outline( 0.04 ), "#2a0700" );
		Sticker.Layer( Shape.Stock( "Flame" ), "#e11103" );
		Sticker.Layer( Shape.Stock( "FlameCore" ), "#fab103" );
		Sticker.Name( "Flame holo" );
		Sticker.Material( Material.Holo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Flame" ), "#ff6a3d" ).Foil();
		Sticker.Layer( Shape.Stock( "FlameCore" ), "#ffe08a" ).Foil();
		Sticker.Layer( Shape.Stock( "Flame" ).Stroke( 0.035 ), "#2a0700" );
		Sticker.Name( "Inferno" );
		Sticker.Material( Material.Foil );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.98 ), "#1a0905" );
		Sticker.Layer( Shape.Stock( "Flame" ).Scale( 0.85 ), "#ff7b3a" ).Foil();
		Sticker.Layer( Shape.Stock( "FlameCore" ).Scale( 0.85 ), "#ffffff" ).Foil();
		Sticker.Name( "Blue flame" );
		Sticker.Material( Material.GlitterHolo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Flame" ), "#3a7bff" ).Foil();
		Sticker.Layer( Shape.Stock( "FlameCore" ), "#bfe4ff" ).Foil();
		Sticker.Name( "Crown" );
		Sticker.Material( Material.Gold );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Crown" ).Outline( 0.04 ), "#1a1208" );
		Sticker.Layer( Shape.Stock( "Crown" ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Group( Shape.Circle( 0.08 ).Move( -0.45, -0.66 ), Shape.Circle( 0.08 ).Move( 0, -0.66 ), Shape.Circle( 0.08 ).Move( 0.45, -0.66 ) ), "#e11103" );
		Sticker.Name( "Crown holo" );
		Sticker.Material( Material.Holo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Crown" ).Outline( 0.04 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Crown" ), "#ffffff" ).Foil();
		Sticker.Name( "King" );
		Sticker.Material( Material.Glossy );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.RoundRect( 1.9, 1.9, 0.3 ), "#4a1a8a" );
		Sticker.Layer( Shape.Stock( "Crown" ).Scale( 0.55 ).Move( 0, 0.3 ), "#fab103" );
		Sticker.Layer( Shape.Text( "KING", Font.Bold ).Scale( 0.8 ).Move( 0, -0.55 ), "#ffffff" );
		Sticker.Name( "GG" );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Banner" ).Scale( 1, 1.6 ), "#e11103" );
		Sticker.Layer( Shape.Text( "GG", Font.Bold ).Scale( 0.62 ), "#ffffff" );
		Sticker.Name( "GG holo" );
		Sticker.Material( Material.Holo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Banner" ).Scale( 1, 1.6 ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Text( "GG", Font.Bold ).Scale( 0.62 ), "#10131c" );
		Sticker.Name( "Ace" );
		Sticker.Material( Material.Gold );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Shield" ), "#10131c" );
		Sticker.Layer( Shape.Stock( "Shield" ).Stroke( 0.06 ), "#ffffff" ).Foil();
		Sticker.Layer( Shape.Text( "ACE", Font.Bold ).Scale( 0.7 ), "#ffffff" ).Foil();
		Sticker.Name( "Wordmark" );
		Sticker.Material( Material.Foil );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.RoundRect( 2, 0.62, 0.08 ), "#0a0706" );
		Sticker.Layer( Shape.Text( "PICASSO", Font.Sans ).Scale( 0.9 ), "#ffffff" ).Foil();
		Sticker.Name( "No scope" );
		Sticker.Material( Material.Glossy );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.97 ), "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.97 ).Stroke( 0.1 ).Union( Shape.Rect( 1.9, 0.06 ) ).Union( Shape.Rect( 0.06, 1.9 ) ), "#0a0706" );
		Sticker.Layer( Shape.Text( "NO SCOPE", Font.Bold ).Scale( 0.62 ).Move( 0, -0.42 ), "#e11103" );
		Sticker.Name( "Clutch" );
		Sticker.Material( Material.Glitter );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.RoundRect( 2, 0.9, 0.45 ), "#0c7a54" ).Foil();
		Sticker.Layer( Shape.Text( "CLUTCH", Font.Bold ).Scale( 0.85 ), "#ffffff" );
		Sticker.Name( "Flip skull" );
		Sticker.Material( Material.Lenticular );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.97 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Skull" ).Scale( 0.75 ), "#f2ece0" );
		Sticker.Layer( Shape.Circle( 0.97 ), "#e11103" ).Back();
		Sticker.Layer( Shape.Stock( "Heart" ).Scale( 0.7 ), "#ffffff" ).Back();
		Sticker.Name( "Day and night" );
		Sticker.Material( Material.Lenticular );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.97 ), "#3aa0ff" );
		Sticker.Layer( Shape.Star( 12, 0.62, 0.45 ), "#fab103" );
		Sticker.Layer( Shape.Circle( 0.38 ), "#ffe08a" );
		Sticker.Layer( Shape.Circle( 0.97 ), "#0b1030" ).Back();
		Sticker.Layer( Shape.Stock( "Moon" ).Scale( 0.6 ), "#f8ebd4" ).Back();
		Sticker.Name( "EZ" );
		Sticker.Material( Material.Lenticular );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.RoundRect( 1.9, 1.2, 0.2 ), "#fab103" );
		Sticker.Layer( Shape.Text( "GG", Font.Bold ).Scale( 0.6 ), "#0a0706" );
		Sticker.Layer( Shape.RoundRect( 1.9, 1.2, 0.2 ), "#0a0706" ).Back();
		Sticker.Layer( Shape.Text( "EZ", Font.Bold ).Scale( 0.6 ), "#fab103" ).Back();
		Sticker.Name( "Lightning" );
		Sticker.Material( Material.Foil );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Lightning" ).Outline( 0.04 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Lightning" ), "#ffe14a" ).Foil();
		Sticker.Name( "Shield" );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Shield" ), "#295fc4" );
		Sticker.Layer( Shape.Stock( "Shield" ).Scale( 0.8 ).Stroke( 0.05 ), "#f8ebd4" );
		Sticker.Layer( Shape.Star( 5, 0.4, 0.16 ), "#f8ebd4" );
		Sticker.Name( "Splat" );
		Sticker.Material( Material.Glossy );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Splat" ), "#00b37a" );
		Sticker.Layer( Shape.Circle( 0.12 ).Move( 0.35, 0.3 ), "#7dffcf" );
		Sticker.Name( "Gem" );
		Sticker.Material( Material.Holo );
		Sticker.Pattern( 1.6 );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Gem" ).Outline( 0.04 ), "#0a0706" );
		Sticker.Layer( Shape.Stock( "Gem" ), "#bde8ff" ).Foil();
		Sticker.Name( "Drop" );
		Sticker.Material( Material.GlitterHolo );
		Sticker.Border( 0.06, "#ffffff" );
		Sticker.Layer( Shape.Stock( "Drop" ), "#8fd8ff" ).Foil();
		Sticker.Name( "Moon" );
		Sticker.Material( Material.Foil );
		Sticker.Border( 0.05, "#ffffff" );
		Sticker.Layer( Shape.Circle( 0.97 ), "#0b1030" );
		Sticker.Layer( Shape.Stock( "Moon" ).Scale( 0.75 ), "#ffffff" ).Foil();
		Sticker.Name( "Paper star" );
		Sticker.Border( 0.08, "#ffffff" );
		Sticker.Layer( Shape.Star( 5, 0.95, 0.42 ), "#fab103" );
		Sticker.Layer( Shape.Star( 5, 0.95, 0.42 ).Stroke( 0.05 ), "#0a0706" );
		Sticker.Layer( Shape.Group( Shape.Circle( 0.06 ).Move( -0.15, 0.08 ), Shape.Circle( 0.06 ).Move( 0.15, 0.08 ), Shape.Line( "M -0.15 -0.12 Q 0 -0.24 0.15 -0.12", 0.04 ) ), "#0a0706" );
		""";

	List<string> _codes;
	List<string> _names;
	Dictionary<string, PicassoStickerDesign> _read = new Dictionary<string, PicassoStickerDesign>();
	PicassoStickerCode _code = new PicassoStickerCode();

	/// <summary>The stock stickers' names, in the library's order.</summary>
	public List<string> Names()
	{
		Split();
		return _names;
	}

	/// <summary>A stock sticker's code ("" for a name that isn't one).</summary>
	public string CodeOf( string name )
	{
		Split();
		var at = _names.IndexOf( name ?? "" );
		return at < 0 ? "" : _codes[at];
	}

	/// <summary>A stock sticker (read once), or null.</summary>
	public PicassoStickerDesign DesignOf( string name )
	{
		name = name ?? "";
		if ( _read.ContainsKey( name ) ) return _read[name];
		var code = CodeOf( name );
		if ( code == "" ) return null;
		var design = _code.Read( code ).Sanitized();
		_read[name] = design;
		return design;
	}

	void Split()
	{
		if ( _codes is not null ) return;
		_codes = new List<string>();
		_names = new List<string>();
		var lines = Source.Split( '\n' );
		var current = "";
		foreach ( var raw in lines )
		{
			var line = raw.Trim();
			if ( line == "" ) continue;
			if ( line.StartsWith( "Sticker.Name(" ) && current != "" )
			{
				Add( current );
				current = "";
			}

			current += line + "\n";
		}

		if ( current != "" ) Add( current );
	}

	void Add( string code )
	{
		var first = code.Substring( 0, code.IndexOf( '\n' ) );
		var open = first.IndexOf( '"' );
		var close = first.LastIndexOf( '"' );
		_names.Add( open >= 0 && close > open ? first.Substring( open + 1, close - open - 1 ) : "" );
		_codes.Add( code );
	}
}
