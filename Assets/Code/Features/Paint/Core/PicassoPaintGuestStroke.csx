/// <summary>
/// A stroke a guest painted on the owner's body while editing together (CoEdit, see Features/CoEdit/CLAUDE.md): the
/// paint layer it lies on (the material's key, as the body's layers are kept) and the stroke as recorded. Sent as JSON
/// from the guest to the owner, whose machine checks it (<see cref="Problem"/>) as strictly as its own UI input and
/// keeps it on its own active paint layer as its own step. Engine-free.
/// </summary>
public sealed class PicassoPaintGuestStroke
{
	/// <summary>The most points a guest's stroke may carry.</summary>
	public const int MostPoints = 4096;

	public string Layer { get; set; } = "";
	public PicassoItemPaintStroke Stroke { get; set; }

	/// <summary>
	/// Why the stroke can't be kept ("" when it can): no layer or stroke, a tool <paramref name="tools"/> doesn't have,
	/// a colour that isn't "#rrggbb", a part out of range, unreadable or too many points, a dab too wide.
	/// </summary>
	public string Problem( PicassoPaintTools tools, float mostRadius )
	{
		var stroke = Stroke;
		if ( stroke is null || (Layer ?? "") == "" ) return "an empty stroke";
		var tool = tools.Find( stroke.Tool ?? "" );
		if ( tool is null || tool.Name != stroke.Tool ) return "a brush Paint doesn't have";
		if ( !Hex( stroke.Colour ?? "" ) ) return "a colour Paint can't read";
		if ( stroke.Part <= PicassoPaintParts.None || stroke.Part >= PicassoPaintParts.Count ) return "a body part Paint doesn't have";
		if ( !(stroke.Opacity > 0f && stroke.Opacity <= 1f) ) return "an opacity out of range";
		if ( !(stroke.Softness >= 0f && stroke.Softness <= 1f) ) return "a softness out of range";
		if ( !(stroke.Scale >= 0.25f && stroke.Scale <= 4f) ) return "a width out of range";
		if ( PicassoPaintFinishes.Canonical( stroke.Finish ?? "" ) != (stroke.Finish ?? "") ) return "a finish Paint doesn't have";
		var scale = PicassoItemPaintPlayer.Scale( stroke );
		var points = stroke.Points ?? "";
		var count = PicassoItemPaintPoints.Count( points );
		if ( points != "" && !PicassoItemPaintPoints.Valid( points ) ) return "points Paint can't read";
		if ( count > MostPoints ) return "a stroke too long";
		if ( count == 0 && !tool.Fills ) return "a stroke with no points";
		for ( int i = 0; i < count; i++ )
		{
			var u = PicassoItemPaintPoints.Read( points, i, 0 );
			var v = PicassoItemPaintPoints.Read( points, i, 1 );
			var r = PicassoItemPaintPoints.Read( points, i, 2 );
			if ( u < 0 || v < 0 || r < 0 ) return "points Paint can't read";
			if ( PicassoItemPaintPoints.RadiusOf( r ) * scale > mostRadius ) return "a brush too wide";
		}
		return "";
	}

	static bool Hex( string colour )
	{
		if ( colour.Length != 7 || colour[0] != '#' ) return false;
		for ( int i = 1; i < 7; i++ )
		{
			var c = char.ToLowerInvariant( colour[i] );
			if ( !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')) ) return false;
		}
		return true;
	}
}
