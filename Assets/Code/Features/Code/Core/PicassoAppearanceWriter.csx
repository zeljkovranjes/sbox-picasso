/// <summary>
/// Writes an appearance (<see cref="PicassoAppearance"/>) as appearance code, the C#-style script
/// <see cref="PicassoAppearanceReader"/> reads back to exactly the same appearance. Always the same text for the same
/// appearance: the outfit's name and character, then the look (skin, body groups, morphs, part colours), the cosmetics
/// in the order worn, the paint, the effects and the weapons' skins, numbers culture-free. An effect from your library
/// is named (<c>Effects.Wear</c>), any other carries its script (<c>Effects.Code</c>).
/// </summary>
public sealed class PicassoAppearanceWriter
{
	// The longest piece of text written in one literal (the reader takes 256), and of a picture's lines
	const int MostPiece = 200;

	PicassoAppearanceNumbers _numbers = new PicassoAppearanceNumbers();
	System.Text.StringBuilder _out;
	PicassoAppearanceCatalog _catalog;
	// A paint as made: a cosmetic's whole colour left so isn't written
	PicassoPaint _plain = new PicassoPaint();

	/// <summary><paramref name="appearance"/> as code; names from <paramref name="catalog"/> (may be null) are written by name.</summary>
	public string Write( PicassoAppearance appearance, PicassoAppearanceCatalog catalog )
	{
		_out = new System.Text.StringBuilder();
		_catalog = catalog ?? new PicassoAppearanceCatalog();
		var outfit = appearance.Outfit ?? new PicassoOutfit();

		WriteOutfit( outfit );
		WriteLook( outfit.Look ?? new PicassoLook() );
		WriteCosmetics( outfit.Cosmetics ?? new List<PicassoCosmetic>() );
		WritePaint( appearance );
		WriteEffects( appearance.Effects ?? new List<PicassoEffectShare>() );
		WriteWeapons( appearance.Weapons ?? new List<PicassoAppearanceWeapon>() );

		var text = _out.ToString();
		_out = null;
		return text;
	}

	void WriteOutfit( PicassoOutfit outfit )
	{
		var name = outfit.Name ?? "";
		var model = outfit.Model ?? "";
		var title = name == "" ? "Appearance" : "Outfit " + Quote( name );
		Line( "// " + title + (model == "" ? "" : " for " + model.Replace( "\n", " " )) );
		if ( name != "" ) Line( "Outfit.Name( " + Text( name ) + " );" );
		if ( model != "" ) Line( "Outfit.Character( " + Text( model ) + " );" );
		if ( outfit.Created != 0 ) Line( "Outfit.Created( \"" + outfit.Created + "\" );" );
	}

	void WriteLook( PicassoLook look )
	{
		var bodyGroups = look.BodyGroups ?? new List<PicassoBodyChoice>();
		var morphs = look.Morphs ?? new List<PicassoMorphWeight>();
		var paints = look.Paints ?? new List<PicassoPaint>();
		var skin = look.Skin ?? "";
		if ( skin == "" && bodyGroups.Count == 0 && morphs.Count == 0 && paints.Count == 0 ) return;

		Section( "Look: skin, body groups, face morphs (0 to 1), part colours (part, finish, hue 0 to 1, tint 0 to 1; .Motion( motion, speed, palette ) moves them)" );
		if ( skin != "" ) Line( "Look.Skin( " + Text( skin ) + " );" );
		foreach ( var choice in bodyGroups ) Line( "Look.BodyGroup( " + Text( choice.Group ) + ", " + choice.Choice + " );" );
		foreach ( var morph in morphs ) Line( "Look.Morph( " + Text( morph.Morph ) + ", " + Number( morph.Weight ) + " );" );
		foreach ( var paint in paints ) Line( "Look.Colour( " + Text( paint.Part ) + ", " + Colour( paint ) + " )" + Motion( paint ) + ";" );
	}

	void WriteCosmetics( List<PicassoCosmetic> cosmetics )
	{
		if ( cosmetics.Count == 0 ) return;

		Section( "Cosmetics, in the order worn: moved (forward, left, up inches), turned (pitch, yaw, roll degrees), sized, coloured" );
		var names = new List<string>();
		foreach ( var cosmetic in cosmetics )
		{
			var name = VariableFor( cosmetic.Item ?? "", names );
			names.Add( name );
			Line( "var " + name + " = Wear( " + Text( cosmetic.Item ?? "" ) + " );" );
			if ( cosmetic.Forward != 0f || cosmetic.Left != 0f || cosmetic.Up != 0f )
				Line( name + ".Move( " + Number( cosmetic.Forward ) + ", " + Number( cosmetic.Left ) + ", " + Number( cosmetic.Up ) + " );" );
			if ( cosmetic.Pitch != 0f || cosmetic.Yaw != 0f || cosmetic.Roll != 0f )
				Line( name + ".Turn( " + Number( cosmetic.Pitch ) + ", " + Number( cosmetic.Yaw ) + ", " + Number( cosmetic.Roll ) + " );" );
			if ( cosmetic.Scale != 1f ) Line( name + ".Size( " + Number( cosmetic.Scale ) + " );" );

			var paint = cosmetic.Paint ?? _plain;
			if ( paint.Finish != _plain.Finish || paint.Tint != _plain.Tint || paint.Hue != _plain.Hue || Motion( paint ) != "" )
				Line( name + ".Colour( " + Colour( paint ) + " )" + Motion( paint ) + ";" );
			if ( cosmetic.Parts is null ) continue;
			foreach ( var part in cosmetic.Parts ) Line( name + ".Part( " + Text( part.Part ) + ", " + Colour( part ) + " )" + Motion( part ) + ";" );
		}
	}

	void WritePaint( PicassoAppearance appearance )
	{
		if ( !appearance.HasPaint() ) return;

		Section( "Paint: the body model painted on, and each painted layer's picture (PNG, base64)" );
		Line( "Paint.Model( " + Text( appearance.PaintModel ?? "" ) + " );" );
		foreach ( var picture in appearance.Pictures )
		{
			var png = picture.Png ?? "";
			if ( png.Length <= MostPiece )
			{
				Line( "Paint.Picture( " + Text( picture.Key ?? "" ) + ", new[] { " + Text( png ) + " } );" );
				continue;
			}

			Line( "Paint.Picture( " + Text( picture.Key ?? "" ) + ", new[] {" );
			for ( int at = 0; at < png.Length; at += MostPiece )
				Line( "\t" + Text( png.Substring( at, Math.Min( MostPiece, png.Length - at ) ) ) + "," );
			Line( "} );" );
		}
	}

	void WriteEffects( List<PicassoEffectShare> effects )
	{
		if ( effects.Count == 0 ) return;

		Section( "Effects, in the order put on: one of yours by name, or its whole script" );
		foreach ( var effect in effects )
		{
			var name = effect.Name ?? "";
			var source = effect.Source ?? "";
			var mine = _catalog.Effect( name );
			if ( mine is not null && mine.Source == source )
			{
				Line( "Effects.Wear( " + Text( name ) + " );" );
				continue;
			}

			Line( "Effects.Code( " + Text( name ) + "," + Long( source ) + " );" );
		}
	}

	void WriteWeapons( List<PicassoAppearanceWeapon> weapons )
	{
		if ( weapons.Count == 0 ) return;

		Section( "Weapons: the skin each wears, by its name or its code" );
		foreach ( var weapon in weapons )
		{
			var line = "Weapon( " + Text( weapon.Weapon ?? "" ) + " )";
			if ( (weapon.Skin ?? "") != "" ) line += ".Skin( " + Text( weapon.Skin ) + " )";
			if ( (weapon.Source ?? "") != "" || (weapon.Skin ?? "") == "" ) line += ".Code(" + Long( weapon.Source ?? "" ) + " )";
			Line( line + ";" );
		}
	}

	// finish, hue, tint
	string Colour( PicassoPaint paint ) => Finish( paint.Finish ?? "" ) + ", " + Number( paint.Hue ) + ", " + Number( paint.Tint );

	// .Motion( motion, speed, palette ) when the colour moves (or has any of those set); "" when still
	string Motion( PicassoPaint paint )
	{
		var motion = paint.Motion ?? "";
		var palette = paint.Palette ?? "";
		if ( motion == _plain.Motion && paint.Speed == _plain.Speed && palette == _plain.Palette ) return "";
		return ".Motion( " + Text( motion ) + ", " + Number( paint.Speed ) + ", " + Text( palette ) + " )";
	}

	string Finish( string name )
	{
		if ( name == "" ) return "Finish.None";
		if ( _catalog.Finishes is not null && !_catalog.Finishes.Contains( name ) ) return Text( name );
		var identifier = PicassoAppearanceReader.FinishIdentifier( name );
		return identifier == "" ? Text( name ) : "Finish." + identifier;
	}

	string Number( float value ) => _numbers.Write( value );

	// A cosmetic's variable: its file's name ("beanie"), numbered when taken
	static string VariableFor( string item, List<string> taken )
	{
		var file = item;
		var slash = file.LastIndexOf( '/' );
		if ( slash >= 0 ) file = file.Substring( slash + 1 );
		var dot = file.IndexOf( '.' );
		if ( dot >= 0 ) file = file.Substring( 0, dot );

		var name = new System.Text.StringBuilder();
		var gap = false;
		foreach ( var c in file.ToLowerInvariant() )
		{
			if ( (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') )
			{
				if ( gap && name.Length > 0 ) name.Append( '_' );
				name.Append( c );
				gap = false;
			}
			else gap = true;
		}

		var text = name.ToString().Trim( '_' );
		if ( text == "" || (text[0] >= '0' && text[0] <= '9') ) text = "item" + text;
		if ( text.Length > 24 ) text = text.Substring( 0, 24 ).TrimEnd( '_' );
		if ( PicassoAppearanceReader.IsReserved( text ) ) text += "_item";

		var unique = text;
		var count = 2;
		while ( taken.Contains( unique ) ) unique = text + count++;
		return unique;
	}

	// A text literal; a long or multi-line one as pieces joined with +
	static string Text( string value )
	{
		if ( value.Length <= MostPiece && value.IndexOf( '\n' ) < 0 ) return Quote( value );
		return Pieces( value, " + " );
	}

	// A script: on the lines below, a line of it per literal
	static string Long( string value )
	{
		if ( value.Length <= MostPiece && value.IndexOf( '\n' ) < 0 ) return " " + Quote( value );
		return "\n\t" + Pieces( value, " +\n\t" );
	}

	static string Pieces( string value, string joint )
	{
		var pieces = new System.Text.StringBuilder();
		var start = 0;
		while ( start < value.Length )
		{
			var end = value.IndexOf( '\n', start );
			end = end < 0 ? value.Length : end + 1;
			if ( end - start > MostPiece ) end = start + MostPiece;
			if ( pieces.Length > 0 ) pieces.Append( joint );
			pieces.Append( Quote( value.Substring( start, end - start ) ) );
			start = end;
		}

		return pieces.Length == 0 ? "\"\"" : pieces.ToString();
	}

	static string Quote( string value )
	{
		var quoted = new System.Text.StringBuilder();
		quoted.Append( '"' );
		foreach ( var c in value )
		{
			if ( c == '\\' ) quoted.Append( "\\\\" );
			else if ( c == '"' ) quoted.Append( "\\\"" );
			else if ( c == '\n' ) quoted.Append( "\\n" );
			else if ( c == '\t' ) quoted.Append( "\\t" );
			else quoted.Append( c );
		}

		quoted.Append( '"' );
		return quoted.ToString();
	}

	void Section( string title )
	{
		_out.Append( '\n' );
		Line( "// " + title );
	}

	void Line( string text )
	{
		_out.Append( text );
		_out.Append( '\n' );
	}
}
