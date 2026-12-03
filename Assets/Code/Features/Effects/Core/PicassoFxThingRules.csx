/// <summary>
/// A thing's no-code rules ("When ... then ...", <see cref="PicassoFxThingRule"/>) as an effects script, run like any
/// script on a thing (its limits, every machine): states (always, while active, speed or height above or below,
/// stopped, moving, alive for) are looked at every frame, their colours, glow, own-effect colour and on/off and shown
/// effects hold while they do and go back when they stop; moments (used, touched, shot, spawned) stick; a sound or an
/// action happens once as a state starts or at a moment. Later rules win over earlier ones. Engine-free.
/// </summary>
public sealed class PicassoFxThingRules
{
	public const int MostRules = 8;
	/// <summary>Below this speed (in/s) a thing counts as stopped.</summary>
	public const float StillSpeed = 10f;
	public const float MostSpeed = 5000f;
	public const float MostHeight = 20000f;
	public const float MostSeconds = 3600f;

	/// <summary><paramref name="rule"/> with every value held to what it may be (unknown kinds become Always / Colour; unknown words and sounds become none).</summary>
	public static PicassoFxThingRule Clean( PicassoFxThingRule rule )
	{
		var r = new PicassoFxThingRule();
		if ( rule is null ) return r;
		r.When = rule.When >= 0 && rule.When < PicassoFxThingRule.WhenKinds ? rule.When : PicassoFxThingRule.WhenAlways;
		r.Then = rule.Then >= 0 && rule.Then < PicassoFxThingRule.ThenKinds ? rule.Then : PicassoFxThingRule.ThenColour;
		var most = r.When == PicassoFxThingRule.WhenAliveFor ? MostSeconds : r.When == PicassoFxThingRule.WhenHeightAbove || r.When == PicassoFxThingRule.WhenHeightBelow ? MostHeight : MostSpeed;
		r.Value = Held( rule.Value, 0f, most, 0f );
		var first = PicassoFxEntityDesign.CleanColour( rule.Colour ) ?? "";
		var second = PicassoFxEntityDesign.CleanColour( rule.Colour2 ) ?? "";
		r.Colour = first != "" ? first : "#ffffff";
		r.Colour2 = second != "" ? second : "#000000";
		var text = rule.Text ?? "";
		if ( r.Then == PicassoFxThingRule.ThenGlow ) r.A = Held( rule.A, 0f, 1f, 1f );
		else if ( r.Then == PicassoFxThingRule.ThenColourShift ) r.A = Held( rule.A, 0.05f, 10f, 1f );
		else r.A = Held( rule.A, 0f, MostSpeed, 0f );
		r.B = Held( rule.B, r.A + 1f, MostSpeed + 1f, r.A + 400f );
		if ( r.Then == PicassoFxThingRule.ThenColourShift ) r.Text = PicassoFxThingRule.ShiftWays().Contains( text ) ? text : "pulse";
		else if ( r.Then == PicassoFxThingRule.ThenPlaySound ) r.Text = PicassoFxSounds.NameOf( PicassoFxSounds.Find( text ) );
		else if ( r.Then == PicassoFxThingRule.ThenAction ) r.Text = PicassoFxThing.ActionWords().Contains( text ) ? text : "";
		else if ( r.Then == PicassoFxThingRule.ThenPlayEffect ) r.Text = text.Length <= PicassoFxCompiler.MaxSourceLength ? text : "";
		else r.Text = "";
		return r;
	}

	/// <summary>The effects scripts of the rules that play one, in order: <c>Thing.Play( index, ... )</c> shows the index-th.</summary>
	public static List<string> Effects( List<PicassoFxThingRule> rules )
	{
		var sources = new List<string>();
		foreach ( var rule in rules )
		{
			if ( rule.Then == PicassoFxThingRule.ThenPlayEffect && sources.Count < PicassoFxThing.MostPlaying ) sources.Add( rule.Text );
		}
		return sources;
	}

	/// <summary>The script that runs <paramref name="rules"/> (cleaned first), "" for none.</summary>
	public static string Script( List<PicassoFxThingRule> rules )
	{
		if ( rules is null || rules.Count == 0 ) return "";
		var clean = new List<PicassoFxThingRule>();
		foreach ( var rule in rules )
		{
			if ( clean.Count < MostRules ) clean.Add( Clean( rule ) );
		}

		var top = "// The thing's rules, made by Picasso\nvar tinted = false;\nvar glowed = false;\nvar recoloured = false;\n";
		var update = "\tvar colour = Color.White;\n\tvar tint = false;\n\tvar glow = 0.0;\n\tvar lit = false;\n\tvar effectColour = Color.White;\n\tvar recolour = false;\n\tvar effectOn = true;\n";
		var used = "";
		var touched = "";
		var shot = "";
		var spawned = "";
		var played = 0;
		for ( int i = 0; i < clean.Count; i++ )
		{
			var r = clean[i];
			var moment = PicassoFxThingRule.WhenIsMoment( r.When );
			top = top + $"var was{i} = false;\n";
			if ( moment ) top = top + $"var hit{i} = false;\n";
			var once = PicassoFxThingRule.ThenIsOnce( r.Then );
			var play = r.Then == PicassoFxThingRule.ThenPlayEffect && r.Text != "" ? played++ : -1;

			// A moment sets its flag (and does a once-then there and then); a state is looked at each frame
			if ( moment )
			{
				var body = $"\thit{i} = true;\n" + (once ? "\t" + Once( r ) + "\n" : "");
				if ( r.When == PicassoFxThingRule.WhenUsed ) used = used + body;
				else if ( r.When == PicassoFxThingRule.WhenTouched ) touched = touched + body;
				else if ( r.When == PicassoFxThingRule.WhenShot ) shot = shot + body;
				else spawned = spawned + body.Replace( "\t", "" );
			}
			update = update + $"\tvar c{i} = {(moment ? "hit" + i : Condition( r ))};\n";
			if ( once )
			{
				if ( !moment ) update = update + $"\tif ( c{i} && !was{i} ) {Once( r )}\n";
			}
			else update = update + Hold( r, i, play );
			update = update + $"\twas{i} = c{i};\n";
		}

		update = update + "\tif ( tint || tinted ) Prop.Color = colour;\n\ttinted = tint;\n";
		update = update + "\tif ( lit || glowed ) Prop.Glow = glow;\n\tglowed = lit;\n";
		update = update + "\tif ( recolour ) Thing.EffectColor( effectColour );\n\telse if ( recoloured ) Thing.EffectColor( \"\" );\n\trecoloured = recolour;\n";
		update = update + "\tThing.EffectOn( effectOn );\n";

		var script = top + spawned + "\nvoid OnUpdate( float dt )\n{\n" + update + "}\n";
		if ( used != "" ) script = script + "\nvoid OnUse( string who )\n{\n" + used + "}\n";
		if ( touched != "" ) script = script + "\nvoid OnTouch( string who )\n{\n" + touched + "}\n";
		if ( shot != "" ) script = script + "\nvoid OnShot( string who )\n{\n" + shot + "}\n";
		return script;
	}

	static string Condition( PicassoFxThingRule r )
	{
		var v = Number( r.Value );
		switch ( r.When )
		{
			case PicassoFxThingRule.WhenActive: return "Thing.Active";
			case PicassoFxThingRule.WhenSpeedAbove: return "Thing.Speed > " + v;
			case PicassoFxThingRule.WhenSpeedBelow: return "Thing.Speed < " + v;
			case PicassoFxThingRule.WhenHeightAbove: return "Thing.Ground > " + v;
			case PicassoFxThingRule.WhenHeightBelow: return "Thing.Ground < " + v;
			case PicassoFxThingRule.WhenStopped: return "Thing.Speed < " + Number( StillSpeed );
			case PicassoFxThingRule.WhenMoving: return "Thing.Speed >= " + Number( StillSpeed );
			case PicassoFxThingRule.WhenAliveFor: return "Thing.Alive > " + v;
		}
		return "true";
	}

	// A then that holds while its when does (and goes back when it stops)
	static string Hold( PicassoFxThingRule r, int i, int play )
	{
		var when = "\tif ( c" + i + " ) ";
		var c = "Color.Parse( \"" + r.Colour + "\" )";
		var c2 = "Color.Parse( \"" + r.Colour2 + "\" )";
		switch ( r.Then )
		{
			case PicassoFxThingRule.ThenColour: return when + "{ colour = " + c + "; tint = true; }\n";
			case PicassoFxThingRule.ThenGlow: return when + "{ glow = " + Number( r.A ) + "; lit = true; }\n";
			case PicassoFxThingRule.ThenEffectColour: return when + "{ effectColour = " + c + "; recolour = true; }\n";
			case PicassoFxThingRule.ThenColourShift:
			{
				var speed = Number( r.A );
				var shifted = r.Text == "rainbow" ? "Color.FromHsv( Math.Frac( t * " + speed + " ) * 360, 1, 1 )"
					: r.Text == "shift" ? "Color.Lerp( " + c + ", " + c2 + ", Math.Frac( t * " + speed + " ) )"
					: "Color.Lerp( " + c + ", " + c2 + ", (Math.Sin( t * " + speed + " * 6.2832 ) + 1) / 2 )";
				return when + "{ colour = " + shifted + "; tint = true; }\n";
			}
			case PicassoFxThingRule.ThenColourBySpeed:
				return when + "{ colour = Color.Lerp( " + c + ", " + c2 + ", Math.Clamp( (Thing.Speed - " + Number( r.A ) + ") / " + Number( r.B - r.A ) + ", 0, 1 ) ); tint = true; }\n";
			case PicassoFxThingRule.ThenPlayEffect: return play >= 0 ? "\tThing.Play( " + play + ", c" + i + " );\n" : "";
			case PicassoFxThingRule.ThenEffectOn: return when + "effectOn = true;\n";
			case PicassoFxThingRule.ThenEffectOff: return when + "effectOn = false;\n";
		}
		return "";
	}

	// A then that happens once: a sound or an action (names already cleaned to known ones)
	static string Once( PicassoFxThingRule r )
	{
		if ( r.Text == "" ) return "{ }";
		return r.Then == PicassoFxThingRule.ThenPlaySound ? "Sound.Play( \"" + r.Text + "\" );" : "Thing.Do( \"" + r.Text + "\" );";
	}

	static float Held( float v, float least, float most, float fallback ) => float.IsFinite( v ) ? Math.Clamp( v, least, most ) : fallback;

	/// <summary>A number as the script writes it, in any culture: digits, a point and up to three decimals.</summary>
	public static string Number( float v )
	{
		if ( !float.IsFinite( v ) ) return "0";
		var thousandths = (long)Math.Round( (double)v * 1000.0 );
		var sign = thousandths < 0 ? "-" : "";
		if ( thousandths < 0 ) thousandths = -thousandths;
		var whole = thousandths / 1000;
		var part = thousandths % 1000;
		if ( part == 0 ) return sign + whole;
		var digits = part.ToString( "000" ).TrimEnd( '0' );
		return sign + whole + "." + digits;
	}
}
