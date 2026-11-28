/// <summary>
/// One world label over a body part. <see cref="PicassoCallouts"/> works out where each goes; <see cref="Place"/> puts
/// it there:
/// - a reticle (10px ring) on the part;
/// - a 1px leader line from just outside the reticle out to the label's column, then a short flat tail;
/// - the label: a type line in monospace capitals ("01 BODY") over the part's name;
/// - tracker corners (four 8px brackets) round the part while it's open.
/// The stylesheet animates it in and out by class: "in" (reticle grows, the line draws out from the part, the label
/// lands as the line arrives), "hidden" (retracts towards the label), "focused" (reticle and label go, the corners
/// come in, the line runs to the part's panel), "hover", "dimmed" (another overlay is open).
/// The reticle and the label are both buttons; an inert callout (nothing to adjust on this model) is dimmed and says so.
/// </summary>
public sealed class PicassoCallout : Sandbox.UI.Panel
{
	// The reticle's radius and the gap the line leaves round it, in UI units
	const float ReticleClear = 8f;

	Sandbox.UI.Panel _reticle;
	Sandbox.UI.Panel _leg;
	Sandbox.UI.Panel _tail;
	Sandbox.UI.Panel _tag;
	Sandbox.UI.Panel _tracker;
	// What code moves every frame: plain holders round the reticle, the label and the corners. Those three have CSS
	// transitions, and a panel with transitions whose style changes starts them again (two copies of its whole style
	// each time): moved directly, eight callouts made some 175 KB of garbage a frame
	Sandbox.UI.Panel _reticleAt;
	Sandbox.UI.Panel _tagAt;
	Sandbox.UI.Panel _trackerAt;
	int _rotationShown = -1;
	bool _wasShown;

	/// <summary>Called when the label or reticle is clicked, unless the callout is inert.</summary>
	public System.Action Clicked { get; set; }

	public bool IsInert => HasClass( "inert" );

	/// <param name="number">Its place in the list, shown on the type line.</param>
	/// <param name="kind">What the part is, in a word ("body", "face", "paint").</param>
	public PicassoCallout( PicassoCalloutPart part, int number, string kind )
	{
		AddClass( "picasso-callout" );

		// Lines first, so the reticle and label sit over their ends
		_leg = Leader();
		_tail = Leader();
		_trackerAt = AddChild<Sandbox.UI.Panel>( "tracker-at" );
		_tracker = _trackerAt.AddChild<Sandbox.UI.Panel>( "tracker" );
		_tracker.AddChild<Sandbox.UI.Panel>( "corner top-left" );
		_tracker.AddChild<Sandbox.UI.Panel>( "corner top-right" );
		_tracker.AddChild<Sandbox.UI.Panel>( "corner bottom-left" );
		_tracker.AddChild<Sandbox.UI.Panel>( "corner bottom-right" );
		_reticleAt = AddChild<Sandbox.UI.Panel>( "reticle-at" );
		_reticle = _reticleAt.AddChild<Sandbox.UI.Panel>( "reticle" );
		// "tag", not "label": the engine's Label matches .label itself
		_tagAt = AddChild<Sandbox.UI.Panel>( "tag-at" );
		_tag = _tagAt.AddChild<Sandbox.UI.Panel>( "tag" );
		_tag.AddChild( new Sandbox.UI.Label( number.ToString( "00" ) + " " + kind ) ).AddClass( "type" );
		_tag.AddChild( new Sandbox.UI.Label( part.Name ) ).AddClass( "name" );
		_tag.AddChild( new Sandbox.UI.Label( "Nothing to adjust yet" ) ).AddClass( "hint" );

		System.Action click = () => { if ( !IsInert && Clicked is not null ) Clicked(); };
		_tag.AddEventListener( "onclick", click );
		_reticle.AddEventListener( "onclick", click );
	}

	// A line is a turned holder with the drawn stroke inside it: the holder takes the angle from code, the stroke
	// draws on and retracts in the stylesheet
	Sandbox.UI.Panel Leader()
	{
		var holder = AddChild<Sandbox.UI.Panel>( "leader" );
		holder.AddChild<Sandbox.UI.Panel>( "stroke" );
		return holder;
	}

	/// <summary>The label's size in this panel's units (zero until it has been laid out once).</summary>
	public Vector2 TagSize => _tag.Box.Rect.Size * ScaleFromScreen;

	/// <summary>Where the label is on screen, in screen pixels.</summary>
	public Rect TagRect => _tag.Box.Rect;

	/// <summary>Shows or hides it with its in/out animation.</summary>
	public void Show( bool shown )
	{
		SetClass( "hidden", !shown );
		// "in" stays once it has been on screen, so the entrance plays once per appearance
		if ( shown && !_wasShown ) AddClass( "in" );
		_wasShown = shown;
	}

	/// <summary>
	/// Puts the callout together, in this panel's units: the reticle on the anchor, the leader from just outside it to
	/// the elbow, the label's top left corner (for a focused callout, the near edge of its panel), and the tracker's
	/// half size round the anchor; the tail runs flat from the elbow to the label's near edge.
	/// <paramref name="rotations"/> holds the "rotate( Ndeg )" style for every whole degree, made once.
	/// </summary>
	public void Place( Vector2 anchor, Vector2 elbow, Vector2 tagCorner, float thickness, float trackerHalf, string[] rotations )
	{
		SetClass( "hover", _tag.HasHovered || _reticle.HasHovered );
		// The label reads away from the body
		SetClass( "on-left", tagCorner.x < elbow.x );

		_reticleAt.Style.Left = Sandbox.UI.Length.Pixels( anchor.x );
		_reticleAt.Style.Top = Sandbox.UI.Length.Pixels( anchor.y );

		_trackerAt.Style.Left = Sandbox.UI.Length.Pixels( anchor.x - trackerHalf );
		_trackerAt.Style.Top = Sandbox.UI.Length.Pixels( anchor.y - trackerHalf );
		_trackerAt.Style.Width = Sandbox.UI.Length.Pixels( trackerHalf * 2f );
		_trackerAt.Style.Height = Sandbox.UI.Length.Pixels( trackerHalf * 2f );

		// The leg: from just outside the reticle, turned towards the elbow
		var run = elbow - anchor;
		var length = run.Length;
		var direction = length > 0.01f ? run / length : new Vector2( 1f, 0f );
		var start = anchor + direction * ReticleClear;
		_leg.Style.Left = Sandbox.UI.Length.Pixels( start.x );
		_leg.Style.Top = Sandbox.UI.Length.Pixels( start.y - thickness * 0.5f );
		_leg.Style.Width = Sandbox.UI.Length.Pixels( MathF.Max( 0f, length - ReticleClear ) );
		_leg.Style.Height = Sandbox.UI.Length.Pixels( thickness );

		var degrees = MathF.Atan2( run.y, run.x ) * 180f / MathF.PI;
		if ( degrees < 0f ) degrees += 360f;
		var rotation = (int)MathF.Round( degrees ) % rotations.Length;
		if ( rotation != _rotationShown )
		{
			_rotationShown = rotation;
			_leg.Style.Set( "transform", rotations[rotation] );
		}

		// The tail: flat from the elbow to whichever edge of the label faces it
		var size = TagSize;
		var right = tagCorner.x >= elbow.x;
		var edge = right ? tagCorner.x : tagCorner.x + size.x;
		_tail.SetClass( "towards-left", !right );
		_tail.Style.Left = Sandbox.UI.Length.Pixels( MathF.Min( elbow.x, edge ) );
		_tail.Style.Top = Sandbox.UI.Length.Pixels( elbow.y - thickness * 0.5f );
		_tail.Style.Width = Sandbox.UI.Length.Pixels( MathF.Abs( edge - elbow.x ) );
		_tail.Style.Height = Sandbox.UI.Length.Pixels( thickness );

		_tagAt.Style.Left = Sandbox.UI.Length.Pixels( tagCorner.x );
		_tagAt.Style.Top = Sandbox.UI.Length.Pixels( tagCorner.y );
	}
}
