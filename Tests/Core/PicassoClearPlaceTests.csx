/// <summary>
/// Engine-free checks of where a popup goes when something must stay visible: with nothing to avoid it opens below
/// its control; a part under the control's "below" pushes it beside the part on the control's side, clear of the part
/// and the control; a dock control at the bottom puts it beside the body above the dock; it keeps its place while that
/// stays clear; and it never leaves the screen. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoClearPlaceTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var place = new PicassoClearPlace();
		var screen = new float[] { 0f, 0f, 1920f, 1080f };
		var none = new float[] { 0f, 0f, 0f, 0f };

		// Nothing to avoid: below the control
		var anchor = new float[] { 1000f, 300f, 1040f, 340f };
		var at = place.Place( screen, anchor, none, 600f, 520f, 8f, -1 );
		if ( at[0] != 1000f || at[1] != 348f ) failures.Add( "Without anything to avoid it didn't open below its control: " + at[0] + ", " + at[1] );

		// A head right under the control (a cycler's paint row over the head): beside it, on the control's side
		var head = new float[] { 760f, 360f, 1060f, 700f };
		at = place.Place( screen, anchor, head, 600f, 520f, 8f, -1 );
		if ( place.Overlap( at[0], at[1], 600f, 520f, head ) > 0f ) failures.Add( "The picker covers the head: " + at[0] + ", " + at[1] );
		if ( place.Overlap( at[0], at[1], 600f, 520f, anchor ) > 0f ) failures.Add( "The picker covers its own control" );
		if ( at[0] < 1060f ) failures.Add( "The picker didn't go beside the head on the control's side: " + at[0] );
		var kept = (int)at[2];

		// The camera moves a little: the place is kept while it is clear
		var moved = new float[] { 770f, 365f, 1070f, 705f };
		var again = place.Place( screen, anchor, moved, 600f, 520f, 8f, kept );
		if ( (int)again[2] != kept ) failures.Add( "The picker hopped to another place while its own stayed clear" );

		// The paint dock (the whole dock is the control) along the bottom, the body in the middle: beside the body,
		// above the dock
		var dockControl = new float[] { 360f, 960f, 1560f, 1048f };
		var body = new float[] { 760f, 80f, 1160f, 960f };
		at = place.Place( screen, dockControl, body, 600f, 520f, 8f, -1 );
		if ( place.Overlap( at[0], at[1], 600f, 520f, body ) > 0f ) failures.Add( "The paint picker covers the body: " + at[0] + ", " + at[1] );
		if ( at[1] + 520f > 960f ) failures.Add( "The paint picker covers the dock: " + at[1] );

		// A small screen with no clear place: on screen, covering the least it can
		var small = new float[] { 0f, 0f, 1280f, 720f };
		var wide = new float[] { 200f, 40f, 1080f, 700f };
		at = place.Place( small, new float[] { 600f, 100f, 640f, 140f }, wide, 600f, 520f, 8f, -1 );
		if ( at[0] < 8f || at[1] < 8f || at[0] + 600f > 1272f || at[1] + 520f > 712f ) failures.Add( "The picker left the screen: " + at[0] + ", " + at[1] );
		var least = place.Overlap( at[0], at[1], 600f, 520f, wide );
		var centred = place.Overlap( 340f, 100f, 600f, 520f, wide );
		if ( least >= centred ) failures.Add( "On a small screen it didn't take the place covering least" );
		return failures;
	}
}
