/// <summary>
/// Motion the stylesheet can't start by itself: list stagger (the first 8 rows, 20ms apart) and the title flicker.
/// Both are classes the stylesheet animates (PicassoControls.scss); the menu's "reduce-motion" class turns them off.
/// Delays are made once per row, at build time.
/// </summary>
public static class PicassoMotion
{
	const int MostStaggered = 8;
	const int StaggerMs = 20;

	/// <summary>Staggers the entrance of <paramref name="list"/>'s first rows (y −8→0 with opacity, 250ms each).</summary>
	public static void Stagger( Sandbox.UI.Panel list )
	{
		var i = 0;
		foreach ( var row in list.Children )
		{
			if ( i >= MostStaggered ) break;
			row.AddClass( "stagger-in" );
			row.Style.Set( "animation-delay", (i * StaggerMs).ToString() + "ms" );
			i++;
		}
	}

	/// <summary>A short flicker on a title whose words just changed (never on values).</summary>
	public static void Flicker( Sandbox.UI.Panel title )
	{
		// Two names for the same animation, so a second change restarts it
		var a = title.HasClass( "flicker-a" );
		title.SetClass( "flicker-a", !a );
		title.SetClass( "flicker-b", a );
	}
}
