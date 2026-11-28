/// <summary>
/// Motion the stylesheet can't start by itself. Each call sets a class (or a delay) once; the stylesheet
/// (PicassoMotion.scss) animates it, so nothing runs per frame and nothing is rebuilt. One moving thing at a time,
/// every animation at most 300ms, easing out. The menu's "reduce-motion" class turns them into a short fade or off;
/// its "motion-slow" class (captures only) plays them ten times slower.
/// - <see cref="Stagger"/>: a list's first 8 rows fade up one after another, 20ms apart (250ms each), after the
///   frame's hairlines have drawn in.
/// - <see cref="Flicker"/>: a short flicker on a title whose words just changed.
/// - <see cref="Pick"/>: a picked card's soft pulse in the mood's colour, its corners settling in.
/// - <see cref="Sweep"/>: one sweep of light across a panel after saving, publishing or approving.
/// - <see cref="AddDisplay"/>: a section's huge thin title behind a header; <see cref="AddFrameEdges"/>: a frame's
///   hairlines drawing in as it opens (PicassoPageFrame and PicassoWindow do both).
/// - <see cref="Breathe"/>: a preview that breathes slowly (the Paint brush).
/// </summary>
public static class PicassoMotion
{
	const int MostStaggered = 8;
	const int StaggerMs = 20;
	// Rows start once the frame's hairlines are half drawn
	const int StaggerStartMs = 100;
	const int SlowFactor = 10;

	/// <summary>Staggers the entrance of <paramref name="list"/>'s first rows (y +6→0 with opacity, 250ms each).</summary>
	public static void Stagger( Sandbox.UI.Panel list )
	{
		var scale = Slowed( list ) ? SlowFactor : 1;
		var i = 0;
		foreach ( var row in list.Children )
		{
			if ( i >= MostStaggered ) break;
			row.AddClass( "stagger-in" );
			row.Style.Set( "animation-delay", ((StaggerStartMs + i * StaggerMs) * scale).ToString() + "ms" );
			i++;
		}
	}

	/// <summary>A short flicker on a title whose words just changed (never on values).</summary>
	public static void Flicker( Sandbox.UI.Panel title ) => Restart( title, "flicker-a", "flicker-b" );

	/// <summary>
	/// <paramref name="card"/> was just picked: a brief soft pulse of the mood's colour over it, and its corner marks
	/// (children with the class "corner" and one of tl/tr/bl/br) settle in from 3px out. Call it on the pick itself,
	/// not when a list is rebuilt with the card already picked.
	/// </summary>
	public static void Pick( Sandbox.UI.Panel card )
	{
		Overlay( card, "picasso-pick-glow" );
		Restart( card, "pick-a", "pick-b" );
	}

	/// <summary>
	/// One sweep of light across <paramref name="panel"/> (300ms, the mood's colour, clipped to it): after saving,
	/// publishing or approving. Pair it with the menu's confirm sound where there is one.
	/// </summary>
	public static void Sweep( Sandbox.UI.Panel panel )
	{
		var overlay = Overlay( panel, "picasso-sweep" );
		if ( !overlay.HasChildren ) overlay.AddChild<Sandbox.UI.Panel>( "sweep-band" );
		Restart( overlay, "sweep-a", "sweep-b" );
	}

	/// <summary>
	/// A section's name in huge thin capitals behind <paramref name="header"/>, low contrast and clipped to it (the
	/// header gets the class "with-display"). Returns the label, so a page can change its words.
	/// </summary>
	public static Sandbox.UI.Label AddDisplay( Sandbox.UI.Panel header, string words )
	{
		header.AddClass( "with-display" );
		var display = new Sandbox.UI.Label( words );
		display.AddClass( "picasso-display" );
		header.AddChild( display );
		// Behind everything else in the header
		header.SetChildIndex( display, 0 );
		return display;
	}

	/// <summary>
	/// The "switching on" of a frame (page, window): its top hairline draws in left to right and its left one top to
	/// bottom in the mood's light (200ms), then they fade into the frame. Two clear children made once, as the frame
	/// is built; the stylesheet plays them when they appear.
	/// </summary>
	public static void AddFrameEdges( Sandbox.UI.Panel frame )
	{
		frame.AddChild<Sandbox.UI.Panel>( "picasso-frame-edge across" );
		frame.AddChild<Sandbox.UI.Panel>( "picasso-frame-edge down" );
	}

	/// <summary>
	/// <paramref name="preview"/> breathes slowly (scale and light, 2.4s each way) while <paramref name="on"/>; its
	/// colour is its owner's.
	/// </summary>
	public static void Breathe( Sandbox.UI.Panel preview, bool on ) => preview.SetClass( "picasso-breathe", on );

	/// <summary>Whether the menu holding <paramref name="panel"/> plays motion ten times slower (frame captures).</summary>
	public static bool Slowed( Sandbox.UI.Panel panel ) => InClass( panel, "motion-slow" );

	/// <summary>Whether the menu holding <paramref name="panel"/> asks for reduced motion (no turning, no counting).</summary>
	public static bool Calm( Sandbox.UI.Panel panel ) => InClass( panel, "reduce-motion" );

	// The panel or one of its ancestors has the class (the menu's root carries the theme and motion classes). Walks
	// parents only, so it allocates nothing and can run every frame.
	static bool InClass( Sandbox.UI.Panel panel, string name )
	{
		for ( var at = panel; at is not null; at = at.Parent )
			if ( at.HasClass( name ) ) return true;
		return false;
	}

	// Two class names for the same animation, so a second call restarts it
	static void Restart( Sandbox.UI.Panel panel, string a, string b )
	{
		var first = panel.HasClass( a );
		panel.SetClass( a, !first );
		panel.SetClass( b, first );
	}

	// A clear layer over the whole of a panel (made once, kept)
	static Sandbox.UI.Panel Overlay( Sandbox.UI.Panel panel, string name )
	{
		foreach ( var child in panel.Children )
			if ( child.HasClass( name ) ) return child;
		return panel.AddChild<Sandbox.UI.Panel>( name );
	}
}
