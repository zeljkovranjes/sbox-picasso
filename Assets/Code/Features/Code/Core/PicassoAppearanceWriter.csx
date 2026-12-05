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
	// Item brush strokes are kept as item code (the weapons' skin code)
	PicassoItemSkinSource _itemCode = new PicassoItemSkinSource();
	// The view model's own code
	PicassoViewModelCode _viewModelCode = new PicassoViewModelCode();

	/// <summary><paramref name="appearance"/> as code; names from <paramref name="catalog"/> (may be null) are written by name.</summary>
	public string Write( PicassoAppearance appearance, PicassoAppearanceCatalog catalog )
	{
		_out = new System.Text.StringBuilder();
		_catalog = catalog ?? new PicassoAppearanceCatalog();
		var outfit = appearance.Outfit ?? new PicassoOutfit();

		WriteOutfit( outfit );
		WriteLook( outfit.Look ?? new PicassoLook() );
		WriteCosmetics( outfit.Cosmetics ?? new List<PicassoCosmetic>(), appearance.AvatarRemoved ?? new List<string>() );
		WritePaint( appearance );
		WriteEffects( appearance.Effects ?? new List<PicassoEffectShare>() );
		WriteWeapons( appearance.Weapons ?? new List<PicassoAppearanceWeapon>() );
		WriteViewModel( appearance.ViewModel ?? "" );
		WriteStickers( appearance.Stickers ?? new List<PicassoStickerPlacement>() );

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
		var body = look.Body ?? new List<PicassoBodyAmount>();
		var eyes = look.Eyes;
		var eyesSet = eyes is not null && eyes.IsSet();
		if ( skin == "" && bodyGroups.Count == 0 && morphs.Count == 0 && paints.Count == 0 && body.Count == 0 && !eyesSet ) return;

		Section( "Look: skin, body groups, face morphs (0 to 1), part colours (part, finish, hue 0 to 1, tint 0 to 1; .Motion( motion, speed, palette ) moves them), body proportions (-1 to 1), eyes" );
		if ( skin != "" ) Line( "Look.Skin( " + Text( skin ) + " );" );
		foreach ( var choice in bodyGroups ) Line( "Look.BodyGroup( " + Text( choice.Group ) + ", " + choice.Choice + " );" );
		foreach ( var morph in morphs ) Line( "Look.Morph( " + Text( morph.Morph ) + ", " + Number( morph.Weight ) + " );" );
		foreach ( var paint in paints ) Line( "Look.Colour( " + Text( paint.Part ) + ", " + Colour( paint ) + " )" + Motion( paint ) + ";" );
		foreach ( var amount in body )
			if ( amount is not null ) Line( "Look.Body( " + Text( amount.Dial ?? "" ) + ", " + Number( amount.Amount ) + " );" );
		if ( eyesSet ) WriteEyes( eyes );
	}

	// The eyes: colour and sizes on one line, the white, glow and pattern only when set
	void WriteEyes( PicassoEyes eyes )
	{
		Line( "Look.Eyes( " + Text( eyes.ColourRgb() is null ? "" : eyes.Colour ) + ", " + Number( eyes.Iris() ) + ", " + Number( eyes.Pupil() ) + " );" );
		if ( eyes.RightRgb() is not null ) Line( "Look.EyeRight( " + Text( eyes.RightColour ) + " );" );
		if ( eyes.ScleraRgb() is not null ) Line( "Look.EyeWhite( " + Text( eyes.Sclera ) + " );" );
		if ( eyes.GlowRgb() is not null ) Line( "Look.EyeGlow( " + Text( eyes.Glow ) + ", " + Number( eyes.Strength() ) + " );" );
		if ( eyes.PatternSeed() >= 0f ) Line( "Look.EyePattern( " + Number( eyes.PatternSeed() ) + " );" );
		if ( eyes.Design is not null ) WriteEyeLook( eyes.Design, false );
		if ( eyes.Right is not null && eyes.Right.IsSet() )
		{
			Line( "Look.EyeSide( \"right\" );" );
			WriteEyeLook( eyes.Right, true );
			Line( "Look.EyeSide( \"both\" );" );
		}
		var anim = eyes.Anim;
		if ( eyes.Animated() )
			Line( "Look.EyeAnim( " + Text( anim.Target ) + ", " + Number( anim.HoldNow() ) + ", " + Number( anim.BlendNow() ) + (anim.Loop ? ", \"loop\"" : "") + " );" );
	}

	// One eye's drawing as Look.Eye… lines, each only when it differs from the plain eye
	void WriteEyeLook( PicassoEyeLook look, bool right )
	{
		var inner = PicassoEyes.Rgb( look.Inner ) is null ? "" : look.Inner;
		var outer = PicassoEyes.Rgb( look.Outer ) is null ? "" : look.Outer;
		if ( inner != "" || outer != "" || look.FromNow() != 0f || look.ToNow() != 1f || look.TextureNow() != 1f )
			Line( "Look.EyeIris( " + Text( inner ) + ", " + Text( outer ) + ", " + Number( look.FromNow() ) + ", " + Number( look.ToNow() ) + ", " + Number( look.TextureNow() ) + " );" );
		if ( look.StopCount() > 0 )
		{
			var gradient = "Look.EyeGradient( " + Text( PicassoEyeLook.GradientNameOf( look.GradientIndex() ) ) + ", " + Number( look.GradientAngleNow() );
			var stops = 0;
			for ( int i = 0; i < look.StopCount(); i++ )
			{
				var stop = look.Stops[i];
				if ( stop is null || PicassoEyes.Rgb( stop.Colour ) is null ) continue;
				gradient += ", " + Text( stop.Colour.ToLowerInvariant() ) + ", " + Number( stop.PositionNow() );
				stops++;
			}
			// A gradient is 2 colours or more (one alone reads as a mistake)
			if ( stops >= 2 ) Line( gradient + " );" );
		}
		if ( look.StreaksNow() != 0f ) Line( "Look.EyeStreaks( " + Number( look.StreaksNow() ) + ", " + Number( look.StreakScaleNow() ) + " );" );
		var limbal = PicassoEyes.Rgb( look.Limbal ) is null ? "" : look.Limbal;
		if ( limbal != "" || look.LimbalWidthNow() != 0.09f || look.LimbalSoftnessNow() != 0.5f )
			Line( "Look.EyeLimbal( " + Text( limbal ) + ", " + Number( look.LimbalWidthNow() ) + ", " + Number( look.LimbalSoftnessNow() ) + " );" );
		var pupil = PicassoEyes.Rgb( look.PupilColour ) is null ? "" : look.PupilColour;
		if ( look.PupilIndex() != 0 || look.PupilSizeNow() != 1f || pupil != "" || look.PupilTurnNow() != 0f )
			Line( "Look.EyePupil( " + Text( PicassoEyeShapes.PupilNameOf( look.PupilIndex() ) ) + ", " + Number( look.PupilSizeNow() ) + ", " + Text( pupil ) + ", " + Number( look.PupilTurnNow() ) + " );" );
		if ( PicassoEyes.Rgb( look.White ) is not null )
			Line( "Look.EyeWhite( " + Text( look.White ) + ", " + Text( look.WhitePaint ? "paint" : "tint" )
				+ (PicassoEyes.Rgb( look.White2 ) is null ? "" : ", " + Text( look.White2 )) + " );" );
		if ( look.Cover ) Line( "Look.EyeCover( true );" );
		var veins = PicassoEyes.Rgb( look.Veins ) is null ? "" : look.Veins;
		if ( veins != "" || look.VeinAmountNow() != 0f ) Line( "Look.EyeVeins( " + Text( veins ) + ", " + Number( look.VeinAmountNow() ) + " );" );
		if ( look.ShineSizeNow() != 0f || look.ShineStrengthNow() != 1f || look.ShineAngleNow() != 45f )
			Line( "Look.EyeShine( " + Number( look.ShineSizeNow() ) + ", " + Number( look.ShineStrengthNow() ) + ", " + Number( look.ShineAngleNow() ) + " );" );
		if ( look.Shine2SizeNow() != 0f )
			Line( "Look.EyeShine2( " + Number( look.Shine2SizeNow() ) + ", " + Number( look.Shine2StrengthNow() ) + ", " + Number( look.Shine2AngleNow() ) + " );" );
		if ( look.GlossNow() != 1f ) Line( "Look.EyeGloss( " + Number( look.GlossNow() ) + " );" );
		if ( right && PicassoEyes.Rgb( look.GlowColour ) is not null )
			Line( "Look.EyeGlow( " + Text( look.GlowColour ) + ", " + Number( look.GlowStrengthNow() ) + " );" );
		if ( look.TurnNow() != 0f ) Line( "Look.EyeTurn( " + Number( look.TurnNow() ) + " );" );
		for ( int i = 0; i < look.LayerCount(); i++ )
		{
			var layer = look.Layers[i];
			if ( layer is null ) continue;
			var clean = layer.Clean();
			if ( clean.Points != "" )
				Line( "Look.EyePath( " + Text( clean.Colour ) + ", " + clean.Count + ", " + Number( clean.Angle ) + ", " + Number( clean.Thickness ) + ", " + Text( clean.Points ) + " );" );
			else
				Line( "Look.EyeLayer( " + Text( clean.Shape ) + ", " + clean.Count + ", " + Number( clean.Radius ) + ", " + Number( clean.Size ) + ", " + Text( clean.Colour )
				+ ", " + Number( clean.Thickness ) + ", " + Number( clean.Turn ) + ", " + Number( clean.Bend ) + ", " + Number( clean.Detail ) + ", " + Number( clean.Angle ) + " );" );
			if ( clean.Spin != 0f || clean.Pulse != 0f || clean.Hue != 0f )
				Line( "Look.EyeMotion( " + Number( clean.Spin ) + ", " + Number( clean.Pulse ) + ", " + Number( clean.PulseRate ) + ", " + Number( clean.Hue ) + " );" );
			if ( clean.MorphShape != "" ) Line( "Look.EyeMorph( " + Text( clean.MorphShape ) + ", " + Number( clean.Morph ) + " );" );
			if ( clean.Mirror ) Line( "Look.EyeMirror();" );
			if ( clean.OutlineEach ) Line( "Look.EyeOutlineEach();" );
			if ( clean.Colour2 != "" )
				Line( "Look.EyeLayerGradient( " + Text( clean.Colour2 ) + (clean.Colour3 != "" ? ", " + Text( clean.Colour3 ) : "") + (clean.Along != "along" ? ", " + Text( clean.Along ) : "") + " );" );
		}
	}

	// Your s&box avatar's own items are worn with .Avatar(), and those taken off are written Avatar.TakeOff( item )
	void WriteCosmetics( List<PicassoCosmetic> cosmetics, List<string> removed )
	{
		if ( cosmetics.Count == 0 && removed.Count == 0 ) return;

		Section( "Cosmetics, in the order worn: moved (forward, left, up inches), turned (pitch, yaw, roll degrees), sized, coloured, parts shown or hidden (.Shown( part, false ) hides one, true shows it again), painted (part, brush, colour, softness, seed, points); .Avatar() marks your avatar's own, .Free() one placed freely (no auto-fit)" );
		var names = new List<string>();
		foreach ( var path in removed ) Line( "Avatar.TakeOff( " + Text( path ?? "" ) + " );" );
		foreach ( var cosmetic in cosmetics )
		{
			var name = VariableFor( cosmetic.Item ?? "", names );
			names.Add( name );
			Line( "var " + name + " = Wear( " + Text( cosmetic.Item ?? "" ) + " )" + (cosmetic.Avatar ? ".Avatar()" : "") + (cosmetic.Free ? ".Free()" : "") + ";" );
			if ( cosmetic.Forward != 0f || cosmetic.Left != 0f || cosmetic.Up != 0f )
				Line( name + ".Move( " + Number( cosmetic.Forward ) + ", " + Number( cosmetic.Left ) + ", " + Number( cosmetic.Up ) + " );" );
			if ( cosmetic.Pitch != 0f || cosmetic.Yaw != 0f || cosmetic.Roll != 0f )
				Line( name + ".Turn( " + Number( cosmetic.Pitch ) + ", " + Number( cosmetic.Yaw ) + ", " + Number( cosmetic.Roll ) + " );" );
			if ( cosmetic.Scale != 1f ) Line( name + ".Size( " + Number( cosmetic.Scale ) + " );" );

			var paint = cosmetic.Paint ?? _plain;
			if ( paint.Finish != _plain.Finish || paint.Tint != _plain.Tint || paint.Hue != _plain.Hue || Motion( paint ) != "" )
				Line( name + ".Colour( " + Colour( paint ) + " )" + Motion( paint ) + ";" );
			if ( cosmetic.Parts is not null )
				foreach ( var part in cosmetic.Parts ) Line( name + ".Part( " + Text( part.Part ) + ", " + Colour( part ) + " )" + Motion( part ) + ";" );
			if ( cosmetic.HiddenParts is not null )
			{
				var count = Math.Min( cosmetic.HiddenParts.Count, PicassoCosmetic.MostHidden );
				for ( int i = 0; i < count; i++ )
				{
					var hidden = cosmetic.HiddenParts[i] ?? "";
					if ( hidden == "" || hidden.Length > PicassoCosmetic.MostPartName || cosmetic.HiddenParts.IndexOf( hidden ) != i ) continue;
					Line( name + ".Shown( " + Text( hidden ) + ", false );" );
				}
			}
			WriteStrokes( name, cosmetic.PaintCode ?? "" );
		}
	}

	// Each brush stroke of item code <paramref name="code"/> as a .Paint( … ) on <paramref name="target"/>, a line each
	void WriteStrokes( string target, string code )
	{
		if ( code == "" ) return;
		var look = _itemCode.Read( code );
		foreach ( var part in look.Parts )
			foreach ( var stroke in part.Strokes ) Line( target + Stroke( part.Name, stroke ) + ";" );
	}

	// .Paint( part, Brush.…, colour[, softness, seed, points] )
	string Stroke( string part, PicassoItemPaintStroke stroke )
	{
		var head = ".Paint( " + Text( part ) + ", " + PicassoItemSkinSource.ToolCode( stroke.Tool ) + ", Color.Parse( " + Quote( stroke.Colour ) + " )";
		return head + StrokeTail( stroke ) + " )";
	}

	// After the colour: softness, seed and points (not for a fill), then the finish, opacity and size when edited
	string StrokeTail( PicassoItemPaintStroke stroke )
	{
		var edits = stroke.Edited ? ", " + Text( PicassoPaintFinishes.Title( stroke.Finish ) ) + ", " + Number( stroke.Opacity ) : "";
		if ( stroke.Fills ) return edits;
		if ( stroke.Edited ) edits += ", " + Number( stroke.Scale );
		return ", " + Number( stroke.Softness ) + ", " + stroke.Seed + ", " + Text( stroke.Points ?? "" ) + edits;
	}

	void WritePaint( PicassoAppearance appearance )
	{
		if ( !appearance.HasPaint() ) return;

		Section( "Paint: the body model painted on; your layers, bottom first (id, name, opacity 0 to 1, hidden, locked); each painted skin's picture and finish (PNG, base64), and, kept to edit, its base and strokes (layer: names a stroke's layer, the bottom one when left out)" );
		Line( "Paint.Model( " + Text( appearance.PaintModel ?? "" ) + " );" );
		// The layers as the Paint page keeps them (ids different, at most as many as it takes); none before layers
		PicassoPaintSheets sheets = null;
		if ( appearance.PaintSheets is not null && appearance.PaintSheets.Count > 0 )
		{
			sheets = new PicassoPaintSheets();
			sheets.Load( appearance.PaintSheets, 0 );
			foreach ( var sheet in sheets.All )
			{
				var name = sheet.Name.Length > PicassoPaintSheets.MostName ? sheet.Name.Substring( 0, PicassoPaintSheets.MostName ).TrimEnd() : sheet.Name;
				Line( "Paint.Layer( " + sheet.Id + ", " + Text( name ) + ", " + Number( sheet.Opacity ) + ", " + Flag( !sheet.Visible ) + ", " + Flag( sheet.Locked ) + " );" );
			}
		}
		foreach ( var picture in appearance.Pictures )
		{
			var key = picture.Key ?? "";
			Chunks( "Picture", key, picture.Png ?? "" );
			if ( picture.Channels is not null && picture.Channels != "" ) Chunks( "Finish", key, picture.Channels );
			if ( picture.Strokes is null ) continue;
			if ( picture.Base is not null && picture.Base != "" ) Chunks( "Base", key, picture.Base );
			if ( picture.BaseChannels is not null && picture.BaseChannels != "" ) Chunks( "BaseFinish", key, picture.BaseChannels );
			foreach ( var stroke in sheets is null ? picture.Strokes : sheets.Sorted( picture.Strokes ) )
			{
				var head = "Paint.Stroke( " + Text( key ) + ", " + Text( _bodyParts.Name( stroke.Part ) ) + ", " + PicassoItemSkinSource.ToolCode( stroke.Tool ) + ", Color.Parse( " + Quote( stroke.Colour ) + " )";
				Line( head + StrokeTail( stroke ) + StrokeLayer( sheets, stroke ) + " );" );
			}
		}
	}

	// ", layer: id" for a stroke on any layer but the bottom one (where a stroke without it goes)
	static string StrokeLayer( PicassoPaintSheets sheets, PicassoItemPaintStroke stroke )
	{
		if ( sheets is null ) return "";
		var id = sheets.Of( stroke.Layer ).Id;
		return id == sheets.All[0].Id ? "" : ", layer: " + id;
	}

	static string Flag( bool value ) => value ? "true" : "false";

	PicassoPaintParts _bodyParts = new PicassoPaintParts();

	// Paint.<call>( key, new[] { … } ) with the base64 text in pieces of a line each
	void Chunks( string call, string key, string data )
	{
		if ( data.Length <= MostPiece )
		{
			Line( "Paint." + call + "( " + Text( key ) + ", new[] { " + Text( data ) + " } );" );
			return;
		}
		Line( "Paint." + call + "( " + Text( key ) + ", new[] {" );
		for ( int at = 0; at < data.Length; at += MostPiece )
			Line( "\t" + Text( data.Substring( at, Math.Min( MostPiece, data.Length - at ) ) ) + "," );
		Line( "} );" );
	}

	void WriteEffects( List<PicassoEffectShare> effects )
	{
		if ( effects.Count == 0 ) return;

		Section( "Effects, in the order put on: one of yours by name, or its whole script" );
		foreach ( var effect in effects )
		{
			var name = effect.Name ?? "";
			var source = effect.Source ?? "";
			var knobs = effect.Params ?? "";
			var mine = _catalog.Effect( name );
			// Wear takes your library's knobs, so only the same script with the same knobs is written by name
			if ( mine is not null && mine.Source == source && (mine.Params ?? "") == knobs )
			{
				Line( "Effects.Wear( " + Text( name ) + " );" );
				continue;
			}

			Line( "Effects.Code( " + Text( name ) + "," + Long( source ) + (knobs == "" ? "" : ", " + Text( knobs )) + " );" );
		}
	}

	// Your first-person view model, as its own code writes it (read and written again: always the same text)
	void WriteViewModel( string code )
	{
		if ( code.Trim() == "" ) return;
		var read = _viewModelCode.Read( code );
		var text = read.IsGood ? _viewModelCode.Write( read.Look ) : code;
		if ( text == "" ) return;
		Section( "View model: your first-person arms and weapon (yours alone). Fov in degrees (0 the weapon's own), Offset in inches (forward, left, up), Tilt in degrees, Scale, Bob and Sway (1 the game's own), Lag (0 to 1)" );
		_out.Append( text );
		if ( !text.EndsWith( "\n" ) ) _out.Append( '\n' );
	}

	void WriteStickers( List<PicassoStickerPlacement> stickers )
	{
		if ( stickers.Count == 0 ) return;
		Section( "Stickers, bottom first: the design by name, what it is on (Body, Cosmetic or Weapon and its model), where in the model's own space (.At: point then facing), Size in inches, Turn in degrees, Wear 0 to 1, Mirror, and a Material other than the design's" );
		foreach ( var p in stickers )
		{
			if ( p is null ) continue;
			var target = p.Target == PicassoStickerPlacement.TargetWeapon ? "Weapon" : p.Target == PicassoStickerPlacement.TargetCosmetic ? "Cosmetic" : "Body";
			var line = "Sticker( " + Text( p.Sticker ?? "" ) + " ).On( " + Text( target ) + ( p.Target == PicassoStickerPlacement.TargetBody ? "" : ", " + Text( p.Key ?? "" ) ) + " )";
			line += ".At( " + Number( p.Px ) + ", " + Number( p.Py ) + ", " + Number( p.Pz ) + ", " + Number( p.Nx ) + ", " + Number( p.Ny ) + ", " + Number( p.Nz ) + " )";
			line += ".Size( " + Number( p.Size ) + " )";
			if ( p.Turn != 0f ) line += ".Turn( " + Number( p.Turn ) + " )";
			if ( p.Wear > 0f ) line += ".Wear( " + Number( p.Wear ) + " )";
			if ( p.Mirror ) line += ".Mirror()";
			if ( p.Material >= 0 ) line += ".Material( " + Text( PicassoStickerMaterials.NameOf( p.Material ) ) + " )";
			if ( p.Seed != 0 ) line += ".Seed( " + p.Seed + " )";
			Line( line + ";" );
		}
	}

	void WriteWeapons( List<PicassoAppearanceWeapon> weapons )
	{
		if ( weapons.Count == 0 ) return;

		Section( "Weapons: the skin each wears, by its name or its code, and the brush strokes on its parts (.Paint)" );
		foreach ( var weapon in weapons )
		{
			var source = weapon.Source ?? "";
			var named = (weapon.Skin ?? "") != "";
			// The strokes come out of the skin's code onto lines of their own; a named skin's from its saved code
			var painted = source != "" ? source : named ? _catalog.WeaponSkinSource( weapon.Weapon ?? "", weapon.Skin ) : "";
			var look = painted == "" ? null : _itemCode.Read( painted );
			var strokes = look is not null && look.HasPaint;
			if ( strokes && source != "" )
			{
				var bare = _itemCode.Read( painted );
				foreach ( var part in bare.Parts ) part.Strokes.Clear();
				bare.Tidy();
				source = _itemCode.Write( bare );
			}

			var line = "Weapon( " + Text( weapon.Weapon ?? "" ) + " )";
			if ( weapon.Original || weapon.Plain )
			{
				Line( line + (weapon.Plain && named ? ".Skin( " + Text( weapon.Skin ) + " )" : "") + ".Original();" );
				continue;
			}
			if ( named ) line += ".Skin( " + Text( weapon.Skin ) + " )";
			if ( (weapon.Source ?? "") != "" || !named ) line += ".Code(" + Long( source ) + " )";
			if ( !strokes )
			{
				Line( line + ";" );
				continue;
			}
			Line( line );
			// Parts with a look of their own first (as the code above lists them), then the rest: read back, the strokes
			// go onto the same parts in the same order
			var total = 0;
			foreach ( var part in look.Parts ) total += part.Strokes.Count;
			var count = 0;
			for ( int pass = 0; pass < 2; pass++ )
			{
				foreach ( var part in look.Parts )
				{
					if ( part.HasLook != (pass == 0) ) continue;
					foreach ( var stroke in part.Strokes )
					{
						count++;
						Line( "\t" + Stroke( part.Name, stroke ) + (count == total ? ";" : "") );
					}
				}
			}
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
		// Most texts (a picture's base64 above all) need no escapes: copied whole, never a character at a time, which cost
		// too many script instructions on a painted skin's pictures
		if ( value.IndexOf( '\\' ) < 0 && value.IndexOf( '"' ) < 0 && value.IndexOf( '\n' ) < 0 && value.IndexOf( '\t' ) < 0 ) return "\"" + value + "\"";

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
