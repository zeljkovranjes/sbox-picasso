/// <summary>
/// Reads what a share holds (its item: an outfit's JSON, or the owning system's <c>{"Name","Weapon","Source"}</c>),
/// without wearing or running it:
/// - for the host: the text its fingerprint is taken from, and the search metadata a listing carries (words, the
///   effects, finishes and cosmetics in it, whether it has code);
/// - for the item page: a list of everything inside, in words, and its code.
/// </summary>
public sealed class PicassoWorkshopContents
{
	// Characters of a script read for search words
	const int ScannedForWords = 4096;

	PicassoShareRules _rules = new PicassoShareRules();
	PicassoShareContents _words = new PicassoShareContents();

	/// <summary>
	/// What <paramref name="share"/>'s fingerprint is taken from: an outfit without its name and time, else the script
	/// in its JSON; null when it can't be read. A skin's key (weapon or cosmetic) is taken from its JSON here too.
	/// </summary>
	public string Printable( PicassoShare share )
	{
		// A view model share and a sticker are their code as text; an animation is too, its name line aside (the same
		// motion renamed is the same animation, as on the cloud server)
		if ( _rules.IsViewModel( share.Kind ) || share.Kind == PicassoShareRules.StickerKind ) return string.IsNullOrWhiteSpace( share.Item ) ? null : share.Item;
		if ( share.Kind == PicassoShareRules.AnimationKind ) return _rules.IsAnimationCode( share.Item ) ? AnimationBody( share.Item ) : null;
		if ( share.Kind == PicassoShareRules.OutfitKind )
		{
			var outfit = ReadOutfit( share.Item );
			if ( outfit is null ) return null;
			outfit.Name = "";
			outfit.Created = 0;
			return Json.Serialize( outfit );
		}

		var payload = ReadPayload( share.Item );
		if ( payload is null || string.IsNullOrWhiteSpace( payload.Source ) ) return null;
		if ( _rules.IsSkin( share.Kind ) && !string.IsNullOrEmpty( payload.Weapon ) ) share.Target = _rules.Tidy( payload.Weapon, 256 );
		return payload.Source;
	}

	/// <summary>Fills <paramref name="share"/>'s search metadata from its item (the host's, on publish and when converting).</summary>
	public void Describe( PicassoShare share )
	{
		var most = _rules.WordsLength;
		var words = _words.AddWords( "", share.Name, most );
		share.Effects = "";
		share.Finishes = "";
		share.Items = "";
		share.HasCode = false;

		if ( share.Kind == PicassoShareRules.OutfitKind )
		{
			var outfit = ReadOutfit( share.Item );
			if ( outfit is not null )
			{
				words = _words.AddWords( words, _rules.NameOfPath( outfit.Model ), most );
				foreach ( var cosmetic in outfit.Cosmetics )
				{
					if ( cosmetic is null ) continue;
					share.Items = Join( share.Items, cosmetic.Item );
					words = _words.AddWords( words, _rules.NameOfPath( cosmetic.Item ), most );
					if ( cosmetic.Paint is not null ) share.Finishes = Join( share.Finishes, cosmetic.Paint.Finish );
				}
				if ( outfit.Look is not null )
					foreach ( var paint in outfit.Look.Paints )
						if ( paint is not null ) share.Finishes = Join( share.Finishes, paint.Finish );
				var effects = ReadEffects( outfit.Effects );
				if ( effects is not null )
					foreach ( var effect in effects.Effects )
					{
						if ( effect is null ) continue;
						share.Effects = Join( share.Effects, effect.Name );
						share.HasCode = true;
						words = _words.AddWords( words, effect.Name, most );
					}
			}
		}
		else if ( share.Kind == PicassoShareRules.PoseKind )
		{
			// A pose: the games it needs go in Items (the card's logos), its model's and props' names in the words
			var pose = ReadPose( share.Item );
			if ( pose is not null )
			{
				share.Items = string.Join( "|", pose.Mounts );
				words = _words.AddWords( words, "pose", most );
				words = _words.AddWords( words, _rules.NameOfPath( pose.Model ), most );
				foreach ( var prop in pose.Props ) words = _words.AddWords( words, _rules.NameOfPath( prop.Model ), most );
			}
		}
		else if ( share.Kind == PicassoShareRules.StickerKind )
		{
			// A sticker's code: its name and material as words; the server does the same (rules.ts describe)
			share.HasCode = true;
			words = _words.AddWords( words, "sticker", most );
			var design = PicassoWorkshopStickers.Read( share.Item );
			if ( design is not null )
			{
				var material = PicassoStickerMaterials.NameOf( design.Material );
				words = _words.AddWords( words, design.Name, most );
				words = _words.AddWords( words, material, most );
				if ( material == "GlitterHolo" ) words = _words.AddWords( words, "glitter holo", most );
			}
		}
		else if ( share.Kind == PicassoShareRules.AnimationKind )
		{
			// Its name line ("Animation \"Wave\"") and the character it was made on as words; the server does the same
			share.HasCode = true;
			words = _words.AddWords( words, "animation", most );
			var code = share.Item ?? "";
			var line = code.IndexOf( '\n' );
			words = _words.AddWords( words, (line < 0 ? code : code.Substring( 0, line )).Replace( "Animation", "" ).Replace( "\"", "" ), most );
			words = _words.AddWords( words, _rules.NameOfPath( share.Model ), most );
		}
		else if ( _rules.IsViewModel( share.Kind ) )
		{
			// Appearance code as text, read like a script; the server does the same (rules.ts describe)
			share.HasCode = true;
			if ( share.Kind == PicassoShareRules.ViewModelEffectKind ) share.Effects = Join( "", share.Name );
			words = _words.AddWords( words, "viewmodel", most );
			words = _words.AddWords( words, _rules.NameOfPath( share.Target ), most );
			var code = share.Item ?? "";
			words = _words.AddWords( words, code.Length > ScannedForWords ? code.Substring( 0, ScannedForWords ) : code, most );
		}
		else
		{
			var payload = ReadPayload( share.Item );
			if ( payload is not null )
			{
				share.HasCode = !string.IsNullOrWhiteSpace( payload.Source );
				if ( _rules.IsEffect( share.Kind ) ) share.Effects = Join( "", payload.Name == "" ? share.Name : payload.Name );
				if ( share.Kind == PicassoShareRules.FinishKind ) share.Finishes = Join( "", payload.Name == "" ? share.Name : payload.Name );
				words = _words.AddWords( words, _rules.NameOfPath( share.Target ), most );
				// The words come from the script's start only: reading all 32 KB costs millions of script instructions
				var source = payload.Source ?? "";
				words = _words.AddWords( words, source.Length > ScannedForWords ? source.Substring( 0, ScannedForWords ) : source, most );
			}
		}
		share.Words = words;
	}

	/// <summary>Everything inside <paramref name="share"/>'s <paramref name="item"/>, a line each, for its page.</summary>
	public List<string> Details( PicassoShare share, string item, PicassoWorkshopApply apply )
	{
		var lines = new List<string>();
		if ( share.Kind == PicassoShareRules.OutfitKind )
		{
			OutfitDetails( ReadOutfit( item ), lines );
			return lines;
		}

		if ( share.Kind == PicassoShareRules.PoseKind )
		{
			PoseDetails( ReadPose( item ), lines );
			return lines;
		}
		if ( share.Kind == PicassoShareRules.StickerKind ) return PicassoWorkshopStickers.Details( item );
		if ( share.Kind == PicassoShareRules.AnimationKind )
		{
			lines.Add( "Made for: " + (share.Model == "" ? "any character" : PicassoCharacterName.Of( share.Model )) );
			lines.Add( "Code: " + Lines( item ) + " lines" );
			return lines;
		}

		var payload = ReadPayload( item );
		if ( payload is null )
		{
			lines.Add( "Its contents couldn't be read." );
			return lines;
		}
		if ( _rules.IsEffect( share.Kind ) )
		{
			lines.Add( "Body part: " + (share.Part == "" ? "several" : share.Part) );
			lines.Add( "Layers: " + Layers( payload.Source ) );
			if ( share.Target != "" ) lines.Add( "Made for: " + (apply is null ? _rules.NameOfPath( share.Target ) : apply.TargetName( share.Target )) );
		}
		else
		{
			lines.AddRange( apply.Details( share.Kind, item ) );
		}
		lines.Add( "Code: " + Lines( payload.Source ) + " lines" );
		return lines;
	}

	/// <summary>
	/// The text of an item the link check reads: a pose's (it is one, by its limits) without its picture's base64 and
	/// with its props' "mount://&lt;game&gt;/" taken off (strictly checked paths, not addresses); any other item as it is.
	/// </summary>
	public static string LinkText( string item )
	{
		var pose = item is not null && item.Contains( "\"Bones\"" ) ? ReadPose( item ) : null;
		if ( pose is null ) return item ?? "";
		pose.Picture = null;
		return Json.Serialize( pose ).Replace( "mount://", "" );
	}

	/// <summary>A pose item read, or null when it isn't one (or breaks the pose limits).</summary>
	public static PicassoPoseFile ReadPose( string item )
	{
		if ( string.IsNullOrEmpty( item ) ) return null;
		try
		{
			var pose = Json.Deserialize<PicassoPoseFile>( item );
			return pose is not null && PicassoPoseLimits.Refusal( pose, false ) == "" ? pose : null;
		}
		catch ( Exception )
		{
			return null;
		}
	}

	void PoseDetails( PicassoPoseFile pose, List<string> lines )
	{
		if ( pose is null )
		{
			lines.Add( "Its contents couldn't be read." );
			return;
		}
		lines.Add( "Made on: " + (pose.Model == "" ? "any character" : _rules.NameOfPath( pose.Model )) );
		lines.Add( "Joints set: " + pose.Bones.Count );
		if ( pose.Face.Count > 0 ) lines.Add( "Face: " + pose.Face.Count + " expressions" );
		if ( pose.Props.Count > 0 )
		{
			var names = new List<string>();
			foreach ( var prop in pose.Props ) names.Add( PicassoPoseScene.PropName( prop ) );
			lines.Add( "Props: " + string.Join( ", ", names ) );
		}
		if ( pose.Mounts.Count > 0 )
		{
			var games = new List<string>();
			foreach ( var mount in pose.Mounts ) games.Add( PicassoPoseMounts.Title( mount ) );
			lines.Add( "Needs: " + string.Join( ", ", games ) );
		}
	}

	void OutfitDetails( PicassoOutfit outfit, List<string> lines )
	{
		if ( outfit is null )
		{
			lines.Add( "Its contents couldn't be read." );
			return;
		}

		lines.Add( "Character: " + _rules.NameOfPath( outfit.Model ) );
		var look = outfit.Look;
		if ( look is not null )
		{
			var paints = 0;
			foreach ( var paint in look.Paints )
				if ( paint is not null && paint.IsSet() ) paints++;
			lines.Add( "Look: " + look.BodyGroups.Count + " body parts picked, skin " + (look.Skin == "" ? "as the avatar's" : look.Skin) + ", " + look.Morphs.Count + " face shapes, " + paints + " skin paints" );
		}
		if ( outfit.Cosmetics.Count == 0 ) lines.Add( "Cosmetics: none" );
		foreach ( var cosmetic in outfit.Cosmetics )
		{
			if ( cosmetic is null ) continue;
			var paint = cosmetic.Paint;
			var finish = paint is null || !paint.IsSet() ? "" : " (" + (paint.Finish == "" ? "tinted" : paint.Finish + " finish") + ")";
			lines.Add( "Cosmetic: " + _rules.NameOfPath( cosmetic.Item ) + finish );
		}
		var effects = ReadEffects( outfit.Effects );
		var names = "";
		if ( effects is not null )
			foreach ( var effect in effects.Effects )
				if ( effect is not null ) names = names == "" ? effect.Name : names + ", " + effect.Name;
		lines.Add( "Effects: " + (names == "" ? "none" : names) );
		lines.Add( "Paint: " + (string.IsNullOrEmpty( outfit.Paint ) ? "no" : "yes") );
	}

	// An animation's code without its first line (its name), as its fingerprint reads it
	static string AnimationBody( string code )
	{
		var line = code.IndexOf( '\n' );
		return line < 0 ? "" : code.Substring( line + 1 );
	}

	/// <summary>
	/// <paramref name="share"/>'s code, to read: an effect's script; a skin's code (look and script), then the effects
	/// and sticker designs it carries; an outfit's effects', one after another.
	/// </summary>
	public string Code( PicassoShare share, string item )
	{
		if ( share.Kind == PicassoShareRules.StickerKind || share.Kind == PicassoShareRules.AnimationKind ) return item ?? "";
		if ( _rules.IsSkin( share.Kind ) ) return SkinCode( item );
		if ( share.Kind != PicassoShareRules.OutfitKind )
		{
			var payload = ReadPayload( item );
			return payload is null ? "" : payload.Source;
		}

		var outfit = ReadOutfit( item );
		var effects = outfit is null ? null : ReadEffects( outfit.Effects );
		if ( effects is null ) return "";
		var code = "";
		foreach ( var effect in effects.Effects )
			if ( effect is not null ) code += "// " + effect.Name + "\n" + effect.Source + "\n\n";
		return code;
	}

	// A skin's code, then each carried effect's and sticker design's under a comment naming it
	static string SkinCode( string item )
	{
		if ( string.IsNullOrWhiteSpace( item ) ) return "";
		PicassoItemSkinShare skin = null;
		try
		{
			skin = Json.Deserialize<PicassoItemSkinShare>( item );
		}
		catch ( Exception )
		{
			return "";
		}
		if ( skin is null ) return "";
		var code = skin.Source ?? "";
		if ( skin.Effects is not null )
			foreach ( var effect in skin.Effects )
				if ( effect is not null && !string.IsNullOrWhiteSpace( effect.Source ) ) code += "\n\n// Effect: " + effect.Name + "\n" + effect.Source;
		if ( skin.Designs is not null )
			foreach ( var design in skin.Designs )
				if ( design is not null && !string.IsNullOrWhiteSpace( design.Code ) ) code += "\n\n// Sticker design: " + design.Name + "\n" + design.Code;
		return code;
	}

	/// <summary>The effects an outfit's item holds, each as its own <c>{"Name","Source"}</c> JSON (to try one on, or fork).</summary>
	public List<string> OutfitEffects( string item )
	{
		var found = new List<string>();
		var outfit = ReadOutfit( item );
		var effects = outfit is null ? null : ReadEffects( outfit.Effects );
		if ( effects is null ) return found;
		foreach ( var effect in effects.Effects )
			if ( effect is not null ) found.Add( Json.Serialize( effect ) );
		return found;
	}

	/// <summary>The script in an effect's, skin's or finish's item; "" if none.</summary>
	public string Source( string item )
	{
		var payload = ReadPayload( item );
		return payload is null ? "" : payload.Source ?? "";
	}

	/// <summary>The wearer's knobs an effect's item was published with (<see cref="PicassoFxParams"/>' text); "" if none.</summary>
	public string Params( string item )
	{
		var payload = ReadPayload( item );
		return payload is null ? "" : payload.Params ?? "";
	}

	string Layers( string source )
	{
		var sprites = _words.Calls( source, "Sprite" );
		var lights = _words.Calls( source, "Light" );
		var trails = _words.Calls( source, "Trail" );
		var drawn = _words.Calls( source, "Draw" );
		if ( sprites + lights + trails + drawn == 0 ) return "none found";
		return sprites + " sprites, " + lights + " lights, " + trails + " trails, " + drawn + " drawn shapes";
	}

	static int Lines( string source )
	{
		if ( string.IsNullOrEmpty( source ) ) return 0;
		var lines = 1;
		for ( int i = 0; i < source.Length; i++ )
			if ( source[i] == '\n' ) lines++;
		return lines;
	}

	// <paramref name="names"/> with <paramref name="name"/> added ('|' between), once; empty names left out
	static string Join( string names, string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return names;
		name = name.Replace( "|", "/" );
		if ( names == "" ) return name;
		foreach ( var known in names.Split( '|' ) )
			if ( known == name ) return names;
		return names + "|" + name;
	}

	// Scripts can't declare generic methods, so one reader per shape of JSON
	static PicassoOutfit ReadOutfit( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoOutfit>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso workshop: couldn't read an outfit ({json.Length} characters): {e.Message}" );
			return null;
		}
	}

	static PicassoSharePayload ReadPayload( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoSharePayload>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso workshop: couldn't read a share's script ({json.Length} characters): {e.Message}" );
			return null;
		}
	}

	static PicassoEffectsOutfit ReadEffects( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoEffectsOutfit>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso workshop: couldn't read an outfit's effects ({json.Length} characters): {e.Message}" );
			return null;
		}
	}
}
