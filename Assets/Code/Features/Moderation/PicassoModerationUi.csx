/// <summary>
/// Small builders the moderation and inbox windows share: labels, boxes, chips, text fields, list states (loading,
/// empty, error) and toasts. Static helpers over the design system's controls; no state.
/// </summary>
public static class PicassoModerationUi
{
	/// <summary>A child box with these classes.</summary>
	public static Sandbox.UI.Panel Box( Sandbox.UI.Panel parent, string classes )
	{
		return parent.AddChild<Sandbox.UI.Panel>( classes );
	}

	/// <summary>A text label with these classes.</summary>
	public static Sandbox.UI.Label Text( Sandbox.UI.Panel parent, string text, string classes )
	{
		var label = parent.AddChild( new Sandbox.UI.Label( text ?? "" ) );
		if ( !string.IsNullOrEmpty( classes ) ) label.AddClass( classes );
		return label;
	}

	/// <summary>A small mono chip ("HELD"); <paramref name="tone"/> "", "red" or "dim"; roles "role-admin" / "role-mod" (a plain bold label, red or green, no frame).</summary>
	public static Sandbox.UI.Label Chip( Sandbox.UI.Panel parent, string text, string tone )
	{
		var chip = Text( parent, text, "mod-chip" );
		if ( !string.IsNullOrEmpty( tone ) ) chip.AddClass( tone );
		return chip;
	}

	/// <summary>A line icon from Assets/ui/actions (tinted by the theme).</summary>
	public static Sandbox.UI.Panel Icon( Sandbox.UI.Panel parent, string icon, string classes )
	{
		var panel = parent.AddChild<Sandbox.UI.Panel>( "mod-icon" );
		if ( !string.IsNullOrEmpty( classes ) ) panel.AddClass( classes );
		panel.Style.SetBackgroundImage( PicassoIcons.Path( icon ) );
		return panel;
	}

	/// <summary>A one-line text field with a placeholder.</summary>
	public static PicassoTextField Field( Sandbox.UI.Panel parent, string placeholder )
	{
		var field = parent.AddChild( new PicassoTextField() );
		field.AddClass( "picasso-field" );
		field.AddClass( "mod-field" );
		field.Placeholder = placeholder ?? "";
		return field;
	}

	/// <summary>Cuts a field's text to <paramref name="most"/> characters (call each frame while it is typed in).</summary>
	public static void Cap( Sandbox.UI.TextEntry field, int most )
	{
		if ( field is null || most <= 0 ) return;
		var text = field.Text ?? "";
		if ( text.Length > most ) field.Text = text.Substring( 0, most );
	}

	/// <summary>A list's state in place of its rows: "loading", "empty" or "error", with its words.</summary>
	public static Sandbox.UI.Label State( Sandbox.UI.Panel parent, string kind, string text )
	{
		var label = Text( parent, text, "mod-state" );
		label.AddClass( kind );
		return label;
	}

	/// <summary>A name with its role's colour: moderators green, the admin gold.</summary>
	public static Sandbox.UI.Label Name( Sandbox.UI.Panel parent, string name, string role, string classes )
	{
		var label = Text( parent, string.IsNullOrEmpty( name ) ? "Unknown" : name, classes );
		label.AddClass( "mod-name" );
		if ( role == PicassoModerationWords.Moderator ) label.AddClass( "mod" );
		if ( role == PicassoModerationWords.Admin ) label.AddClass( "admin" );
		return label;
	}

	/// <summary>A bar of <paramref name="percent"/> (0–100) with its number; "high" over 70.</summary>
	public static Sandbox.UI.Panel Meter( Sandbox.UI.Panel parent, string title, int percent )
	{
		var row = Box( parent, "mod-meter" );
		Text( row, title, "meter-title" );
		var track = Box( row, "meter-track" );
		var fill = Box( track, "meter-fill" );
		var clamped = Math.Clamp( percent, 0, 100 );
		fill.Style.Width = Sandbox.UI.Length.Percent( clamped );
		fill.SetClass( "high", clamped >= 70 );
		Text( row, clamped + "%", "meter-value" );
		return row;
	}

	/// <summary>Five star icons, filled up to <paramref name="stars"/>, with the rating in its tooltip.</summary>
	public static Sandbox.UI.Panel Stars( Sandbox.UI.Panel parent, int stars )
	{
		var row = Box( parent, "mod-stars" );
		for ( int i = 0; i < 5; i++ ) Icon( row, PicassoModerationWords.StarIcon( i, stars ), "mod-star" );
		row.Tooltip = PicassoModerationWords.Stars( stars );
		row.TooltipClass = "picasso-tooltip";
		return row;
	}

	/// <summary>The automated review's block: risk, confidence, each noul, the model and its verdict.</summary>
	public static void Jev( Sandbox.UI.Panel parent, PicassoModerationJev jev )
	{
		var section = Box( parent, "detail-section" );
		Text( section, "Automated review", "section-title" );
		// Scores only when the model gave some (a staff or word-list decision has none)
		if ( !string.IsNullOrEmpty( jev.Model ) )
		{
			Meter( section, "RISK", jev.Risk );
			Meter( section, "CONFIDENCE", jev.Confidence );
		}
		foreach ( var noul in jev.Nouls ) Meter( section, (noul.Name ?? "").ToUpperInvariant(), noul.Percent );
		Text( section, PicassoModerationWords.JevLine( jev ), "row-meta" );
	}

	/// <summary>A toast over the menu; <paramref name="undo"/> null for none.</summary>
	public static void Toast( Sandbox.UI.Panel anyPanel, string text, string kind, System.Action undo )
	{
		PicassoToasts.Show( anyPanel, text, kind, undo is null ? "" : "Undo", undo );
	}

	/// <summary>Removes every child.</summary>
	public static void Clear( Sandbox.UI.Panel panel )
	{
		if ( panel is not null && panel.IsValid() ) panel.DeleteChildren( true );
	}
}
