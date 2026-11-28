/// <summary>
/// Where the live previews (<see cref="PicassoTurntable"/>) of one screen share their slots: a hidden panel on the UI's
/// root, made by the first preview there and found once by each (kept in a field after that). A reload makes a new one
/// with a new <see cref="PicassoTurntableSlots.Session"/>, so previews ask for new ids.
/// </summary>
public sealed class PicassoTurntableRegistry : Sandbox.UI.Panel
{
	/// <summary>The most previews that turn at once.</summary>
	public const int LiveCap = 6;
	/// <summary>The most previews that play the glitch swap at once (the rest change at once).</summary>
	public const int GlitchCap = 3;

	/// <summary>Which previews turn.</summary>
	public PicassoTurntableSlots Slots { get; private set; }

	/// <summary>How many previews play the glitch swap now (kept by the previews).</summary>
	public int Glitching { get; set; }

	public PicassoTurntableRegistry()
	{
		AddClass( "picasso-turntable-registry" );
		Style.Set( "display", "none" );
		Slots = new PicassoTurntableSlots( LiveCap, Game.Random.Int( 1, 1000000000 ) );
	}

	/// <summary>The registry on <paramref name="panel"/>'s root, made there when it has none; null off any root.</summary>
	public static PicassoTurntableRegistry Of( Sandbox.UI.Panel panel )
	{
		var root = panel.FindRootPanel();
		if ( root is null ) return null;
		foreach ( var child in root.Children )
			if ( child is PicassoTurntableRegistry found ) return found;
		return root.AddChild( new PicassoTurntableRegistry() );
	}
}
