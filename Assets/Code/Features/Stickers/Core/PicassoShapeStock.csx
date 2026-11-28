/// <summary>
/// The stock outlines a shape can name (<c>Shape.Stock( "Skull" )</c>), each written as shape code
/// (<see cref="PicassoShapeCode"/>) on the sticker's square: the Picasso mark's seven shards and the mark itself, hearts,
/// flames, crowns, a skull, lightning, a drop, a moon, a gem, a shield, a banner, a burst and scattered cubist shards.
/// </summary>
public sealed class PicassoShapeStock
{
	public const string Names = "Picasso, Shard1 to Shard7, Heart, Flame, FlameCore, Crown, Skull, Lightning, Drop, Moon, Gem, Shield, Banner, Burst, Shards, Splat";

	/// <summary>The code of a stock outline; "" for a name that isn't one.</summary>
	public static string CodeOf( string name )
	{
		string key = name ?? "";
		switch ( key )
		{
			case "Shard1": return "Shape.Path( \"M -0.692 0.885 L 0.058 0.962 L -0.019 0.558 L -0.423 0.462 Z\" )";
			case "Shard2": return "Shape.Path( \"M 0.058 0.962 L 0.692 0.692 L 0.827 0.25 L 0.423 0.346 L -0.019 0.558 Z\" )";
			case "Shard3": return "Shape.Path( \"M 0.423 0.346 L 0.827 0.25 L 0.577 -0.173 L 0.135 -0.327 L 0.115 0.058 Z\" )";
			case "Shard4": return "Shape.Path( \"M -0.423 0.462 L -0.192 0.327 L -0.288 0 L 0.115 0.058 L 0.135 -0.327 L -0.423 -0.231 Z\" )";
			case "Shard5": return "Shape.Path( \"M -0.692 0.885 L -0.423 0.462 L -0.423 -0.231 L -0.827 -0.135 Z\" )";
			case "Shard6": return "Shape.Path( \"M -0.827 -0.135 L -0.423 -0.231 L -0.808 -0.962 Z\" )";
			case "Shard7": return "Shape.Path( \"M -0.423 -0.231 L -0.385 -0.827 L -0.808 -0.962 Z\" )";
			case "Picasso":
				return "Shape.Group( Shape.Stock( \"Shard1\" ), Shape.Stock( \"Shard2\" ), Shape.Stock( \"Shard3\" ), Shape.Stock( \"Shard4\" ), "
					+ "Shape.Stock( \"Shard5\" ), Shape.Stock( \"Shard6\" ), Shape.Stock( \"Shard7\" ) )";
			case "Heart":
				return "Shape.Path( \"M 0 -0.85 C -0.35 -0.55 -0.95 -0.2 -0.95 0.3 C -0.95 0.7 -0.6 0.9 -0.3 0.9 C -0.1 0.9 0 0.75 0 0.6 "
					+ "C 0 0.75 0.1 0.9 0.3 0.9 C 0.6 0.9 0.95 0.7 0.95 0.3 C 0.95 -0.2 0.35 -0.55 0 -0.85 Z\" )";
			case "Flame":
				return "Shape.Path( \"M 0 -0.95 C -0.55 -0.95 -0.8 -0.55 -0.75 -0.15 C -0.7 0.25 -0.4 0.4 -0.38 0.78 C -0.18 0.58 -0.14 0.36 -0.1 0.2 "
					+ "C 0.08 0.48 0.28 0.7 0.18 0.98 C 0.52 0.72 0.76 0.3 0.7 -0.15 C 0.66 -0.6 0.45 -0.95 0 -0.95 Z\" )";
			case "FlameCore":
				return "Shape.Path( \"M 0 -0.9 C -0.32 -0.9 -0.45 -0.62 -0.4 -0.36 C -0.36 -0.1 -0.18 0.02 -0.14 0.3 C 0 0.16 0.04 0 0.06 -0.1 "
					+ "C 0.16 0.08 0.3 0.22 0.26 0.42 C 0.46 0.2 0.5 -0.1 0.42 -0.42 C 0.36 -0.72 0.22 -0.9 0 -0.9 Z\" )";
			case "Crown":
				return "Shape.Path( \"M -0.85 -0.45 L -0.95 0.5 L -0.5 0.05 L 0 0.72 L 0.5 0.05 L 0.95 0.5 L 0.85 -0.45 Z\" )"
					+ ".Union( Shape.RoundRect( 1.8, 0.28, 0.06 ).Move( 0, -0.66 ) )"
					+ ".Union( Shape.Circle( 0.1 ).Move( -0.95, 0.55 ) ).Union( Shape.Circle( 0.1 ).Move( 0, 0.8 ) ).Union( Shape.Circle( 0.1 ).Move( 0.95, 0.55 ) )";
			case "Skull":
				return "Shape.Ellipse( 0.74, 0.68 ).Move( 0, 0.2 ).Union( Shape.RoundRect( 0.84, 0.56, 0.14 ).Move( 0, -0.46 ) )"
					+ ".Subtract( Shape.Ellipse( 0.21, 0.25 ).Move( -0.3, 0.1 ) ).Subtract( Shape.Ellipse( 0.21, 0.25 ).Move( 0.3, 0.1 ) )"
					+ ".Subtract( Shape.Path( \"M 0 -0.08 L 0.11 -0.3 L -0.11 -0.3 Z\" ) )"
					+ ".Subtract( Shape.Group( Shape.Rect( 0.05, 0.24 ).Move( -0.2, -0.64 ), Shape.Rect( 0.05, 0.24 ).Move( 0, -0.64 ), Shape.Rect( 0.05, 0.24 ).Move( 0.2, -0.64 ) ) )";
			case "Lightning": return "Shape.Path( \"M 0.25 1 L -0.55 -0.05 L -0.05 -0.05 L -0.3 -1 L 0.58 0.15 L 0.06 0.15 Z\" )";
			case "Drop":
				return "Shape.Path( \"M 0 1 C 0.15 0.6 0.65 0.1 0.65 -0.3 C 0.65 -0.72 0.35 -0.95 0 -0.95 C -0.35 -0.95 -0.65 -0.72 -0.65 -0.3 "
					+ "C -0.65 0.1 -0.15 0.6 0 1 Z\" )";
			case "Moon": return "Shape.Circle( 0.9 ).Subtract( Shape.Circle( 0.78 ).Move( 0.42, 0.22 ) )";
			case "Gem":
				return "Shape.Path( \"M -0.9 0.3 L -0.5 0.75 L 0.5 0.75 L 0.9 0.3 L 0 -0.9 Z\" )"
					+ ".Subtract( Shape.Line( \"M -0.9 0.3 L 0.9 0.3 M -0.25 0.75 L -0.4 0.3 L 0 -0.9 L 0.4 0.3 L 0.25 0.75\", 0.04 ) )";
			case "Shield":
				return "Shape.Path( \"M 0 -1 C 0.5 -0.75 0.85 -0.4 0.85 0.2 L 0.85 0.75 L 0 1 L -0.85 0.75 L -0.85 0.2 C -0.85 -0.4 -0.5 -0.75 0 -1 Z\" )";
			case "Banner": return "Shape.Path( \"M -1 0.32 L 1 0.32 L 0.84 0 L 1 -0.32 L -1 -0.32 L -0.84 0 Z\" )";
			case "Burst": return "Shape.Star( 16, 0.98, 0.72 )";
			case "Shards":
				return "Shape.Group( Shape.Path( \"M -0.95 0.55 L -0.2 0.95 L -0.4 0.1 Z\" ), Shape.Path( \"M 0.1 0.9 L 0.95 0.6 L 0.45 0.05 Z\" ), "
					+ "Shape.Path( \"M -0.85 -0.15 L -0.1 -0.05 L -0.55 -0.9 Z\" ), Shape.Path( \"M 0.05 -0.2 L 0.9 -0.1 L 0.5 -0.95 L 0.15 -0.7 Z\" ), "
					+ "Shape.Path( \"M -0.3 0.35 L 0.3 0.4 L 0.05 -0.1 Z\" ) )";
			case "Splat":
				return "Shape.Path( \"M 0 0.9 Q 0.2 0.55 0.45 0.82 Q 0.5 0.45 0.92 0.4 Q 0.6 0.1 0.85 -0.3 Q 0.45 -0.3 0.5 -0.85 "
					+ "Q 0.15 -0.55 -0.1 -0.95 Q -0.25 -0.5 -0.7 -0.75 Q -0.6 -0.3 -0.95 -0.05 Q -0.55 0.15 -0.8 0.6 Q -0.35 0.5 0 0.9 Z\" )";
		}

		return "";
	}

	PicassoShapeCode _code = new PicassoShapeCode();
	Dictionary<string, PicassoShape> _read = new Dictionary<string, PicassoShape>();

	/// <summary>A stock outline as a shape (read once per name), or an empty shape.</summary>
	public PicassoShape ShapeOf( string name )
	{
		if ( _read.ContainsKey( name ) ) return _read[name];
		var code = CodeOf( name );
		var shape = code == "" ? null : _code.Parse( code );
		if ( shape is null ) shape = new PicassoShape();
		_read[name] = shape;
		return shape;
	}
}
