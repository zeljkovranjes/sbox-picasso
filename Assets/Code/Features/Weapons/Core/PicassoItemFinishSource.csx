/// <summary>
/// A finish as code, and back (see <see cref="PicassoItemCode"/> for the syntax):
/// <code>
/// Finish.Base = "Shiny";                     // "Shiny", "Plain" or "Glass"
/// Finish.Color = Color.Parse( "#ff6a00" );
/// Finish.Metalness = 0.9;                    // 0 to 1
/// Finish.Roughness = 0.25;                   // 0 (mirror) to 1; left out keeps the base's own
/// Finish.Glow = 0.8;                         // 0 to 1: lit from within in its colour
/// </code>
/// and the effects of <see cref="PicassoFinishCode"/> (Iridescence, Holographic, Layer, Motion and their values).
/// The name isn't in the code, so the same finish has the same fingerprint whatever it is called.
/// </summary>
public sealed class PicassoItemFinishSource
{
	PicassoItemCode _code = new PicassoItemCode();

	public List<string> Errors => _code.Errors;

	/// <summary>Sets <paramref name="finish"/>'s fields from <paramref name="source"/> (and keeps the source).</summary>
	public void Read( PicassoItemFinish finish, string source )
	{
		finish.Source = source ?? "";
		finish.Base = PicassoItemFinish.Shiny;
		finish.Colour = "#ffffff";
		finish.Metalness = 1f;
		finish.Roughness = -1f;
		finish.Glow = 0f;
		finish.Extras.Clear();

		foreach ( var statement in _code.Read( finish.Source ) )
		{
			var line = statement.Line;
			if ( statement.Target != "Finish" || statement.IsCall )
			{
				_code.Fail( line, "a finish is written as Finish.Field = value;" );
				continue;
			}

			var field = statement.Field;
			if ( field == "Base" )
			{
				var text = _code.Text( statement.Value );
				if ( text != PicassoItemFinish.Shiny && text != PicassoItemFinish.Plain && text != PicassoItemFinish.Glass ) _code.Fail( line, "Base is \"Shiny\", \"Plain\" or \"Glass\"" );
				else finish.Base = text;
			}
			else if ( field == "Color" || field == "Colour" )
			{
				var colour = _code.Colour( statement.Value );
				if ( colour is null ) _code.Fail( line, "Color takes a colour, like Color.Parse( \"#ff6a00\" )" );
				else finish.Colour = colour;
			}
			else if ( field == "Metalness" || field == "Roughness" || field == "Glow" )
			{
				var number = _code.Number( statement.Value );
				if ( float.IsNaN( number ) )
				{
					_code.Fail( line, field + " takes a number from 0 to 1" );
					continue;
				}
				if ( field == "Metalness" ) finish.Metalness = Math.Clamp( number, 0f, 1f );
				else if ( field == "Glow" ) finish.Glow = Math.Clamp( number, 0f, 1f );
				else finish.Roughness = number < 0f ? -1f : Math.Min( number, 1f );
			}
			else if ( PicassoFinishCode.Reads( field ) ) PicassoFinishCode.Read( finish.Extras, statement, _code );
			else _code.Fail( line, "unknown field '" + field + "': use Base, Color, Metalness, Roughness, Glow or an effect (Iridescence, Holographic, Layer, Motion)" );
		}
	}

	/// <summary>The code for <paramref name="finish"/>'s fields (also stored as its <see cref="PicassoItemFinish.Source"/>).</summary>
	public string Write( PicassoItemFinish finish )
	{
		var code = "Finish.Base = " + _code.Quote( finish.Base ) + ";\n";
		code += "Finish.Color = " + _code.WriteColour( finish.Colour ) + ";\n";
		code += "Finish.Metalness = " + _code.Write( finish.Metalness ) + ";\n";
		if ( finish.Roughness >= 0f ) code += "Finish.Roughness = " + _code.Write( finish.Roughness ) + ";\n";
		if ( finish.Glow > 0f ) code += "Finish.Glow = " + _code.Write( finish.Glow ) + ";\n";
		code += PicassoFinishCode.Write( finish.Extras, _code );
		finish.Source = code;
		return code;
	}
}
