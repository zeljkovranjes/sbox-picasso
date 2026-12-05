/// <summary>
/// One of the Paint workspace's glass panels down the right side (Colour, Layers, History): a head that folds it (a
/// chevron and the title; whether it is open is remembered by its title, "open/&lt;title&gt;", as sections are), a count
/// and the panel's tools at the head's right (shown while it is open), then its body.
/// </summary>
public sealed class PicassoPaintPanel : Sandbox.UI.Panel
{
	public string Title { get; private set; }

	/// <summary>The title in the head (a tooltip on it can say what the panel is for).</summary>
	public Sandbox.UI.Label Heading { get; private set; }

	/// <summary>Grey mono figures after the title ("" shows nothing).</summary>
	public Sandbox.UI.Label Count { get; private set; }

	/// <summary>The head's icon buttons, at its right end.</summary>
	public Sandbox.UI.Panel Tools { get; private set; }

	/// <summary>What the panel holds (unseen while folded).</summary>
	public Sandbox.UI.Panel Body { get; private set; }

	public bool IsOpen => HasClass( "open" );

	public PicassoPaintPanel( string title, bool open )
	{
		Title = title;
		AddClass( "paint-panel" );
		SetClass( "open", PicassoUiMemory.GetFlag( MemoryKey(), open ) );

		var head = AddChild<Sandbox.UI.Panel>( "paint-panel-head" );
		PicassoIcons.Add( head, "chevron-right" ).AddClass( "paint-panel-chevron" );
		Heading = head.AddChild( new Sandbox.UI.Label( title ) );
		Heading.AddClass( "paint-panel-title" );
		Count = head.AddChild( new Sandbox.UI.Label( "" ) );
		Count.AddClass( "paint-panel-count" );
		Tools = head.AddChild<Sandbox.UI.Panel>( "paint-panel-tools" );
		Body = AddChild<Sandbox.UI.Panel>( "paint-panel-body" );

		// The tools' clicks stay theirs (icon buttons stop them), so only the head itself folds
		System.Action toggle = () =>
		{
			SetClass( "open", !IsOpen );
			PicassoUiMemory.SetFlag( MemoryKey(), IsOpen );
		};
		head.AddEventListener( "onclick", toggle );
	}

	string MemoryKey() => "open/" + Title;
}
