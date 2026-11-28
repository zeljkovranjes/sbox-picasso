/// <summary>
/// One model in the Models window's grid: its picture (the workshop package's thumbnail, or the game's own icon of a
/// mounted model), a live turntable once its model is kept here and the card is hovered or picked
/// (<see cref="PicassoModelsPage"/> keeps at most six turning), its kind's icon once read, a star when it is a
/// favourite, its title and game or author on one ellipsised line each. A model the server refuses is greyed with the
/// reason as its second line. Click picks it, double-click wears it.
/// </summary>
public sealed class PicassoModelsCard : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _picture;
	Sandbox.UI.Panel _kind;
	Sandbox.UI.Panel _star;
	Sandbox.UI.Label _note;
	string _kindShown = "-";
	string _noteShown = "";
	string _sub;

	/// <summary>The model it shows.</summary>
	public PicassoModelEntry Entry { get; private set; }

	/// <summary>The kind as last read ("" while unknown).</summary>
	public string Kind { get; private set; } = "";

	/// <summary>Why the server refuses it ("" when it doesn't).</summary>
	public string Refusal { get; private set; } = "";

	/// <summary>The turntable it holds (null: the picture).</summary>
	public PicassoTurntable Turntable { get; private set; }

	public PicassoModelsCard( PicassoModelEntry entry, System.Action<PicassoModelsCard> picked, System.Action<PicassoModelsCard> used )
	{
		Entry = entry;
		AddClass( "models-card" );
		_picture = AddChild<Sandbox.UI.Panel>( "mc-picture" );
		var thumb = entry.Thumb ?? "";
		if ( thumb != "" ) _picture.Style.SetBackgroundImage( thumb );
		else _picture.AddClass( "no-thumb" );
		// A game's card: its whole picture fitted in, never cropped
		_picture.SetClass( "game", thumb != "" && entry.Source == PicassoModelsCatalog.GameCard );
		_kind = _picture.AddChild<Sandbox.UI.Panel>( "mc-kind" );
		_star = _picture.AddChild<Sandbox.UI.Panel>( "mc-star" );
		_star.Style.SetBackgroundImage( PicassoIcons.Path( "star-filled" ) );
		var title = AddChild( new Sandbox.UI.Label( entry.Title == "" ? PicassoModelEntry.TitleOf( entry.Model ) : entry.Title ) );
		title.AddClass( "mc-title" );
		_sub = entry.Author ?? "";
		_note = AddChild( new Sandbox.UI.Label( _sub ) );
		_note.AddClass( "mc-sub" );
		_noteShown = _sub;
		Tooltip = title.Text;
		// A game installed here but not mounted yet: greyed; opening it mounts it the game's way
		if ( entry.Source == PicassoModelsCatalog.GameCard && entry.Author == PicassoModelsCatalog.NotMounted )
		{
			AddClass( "unmounted" );
			Tooltip = title.Text + ": not mounted. Double-click mounts and opens it";
		}
		System.Action click = () => picked( this );
		AddEventListener( "onclick", click );
		System.Action twice = () => used( this );
		AddEventListener( "ondoubleclick", twice );
	}

	/// <summary>Shows what is known now: its kind, favourite, whether you wear it, and the server's refusal.</summary>
	public void Show( string kind, bool favourite, bool worn, string refusal )
	{
		Kind = kind ?? "";
		Refusal = refusal ?? "";
		if ( Kind != _kindShown )
		{
			_kindShown = Kind;
			var icon = Kind == "Human" ? "model-human" : Kind == "Animal" ? "model-animal" : Kind == "Bird" ? "model-bird" : "";
			_kind.SetClass( "hidden", icon == "" );
			if ( icon != "" ) _kind.Style.SetBackgroundImage( PicassoIcons.Path( icon ) );
		}
		_star.SetClass( "hidden", !favourite );
		SetClass( "worn", worn );
		SetClass( "refused", Refusal != "" );
		var note = Refusal != "" ? Refusal : Kind == "NotBody" ? "Not a body" : _sub;
		if ( note != _noteShown )
		{
			_noteShown = note;
			_note.Text = note;
		}
	}

	/// <summary>Puts <paramref name="turntable"/> over the picture (null takes it out).</summary>
	public void Hold( PicassoTurntable turntable )
	{
		if ( Turntable == turntable ) return;
		if ( Turntable is not null && Turntable.IsValid() && Turntable.Parent == _picture ) Turntable.Parent = null;
		Turntable = turntable;
		if ( turntable is not null ) turntable.Parent = _picture;
		_kind.Parent = null;
		_kind.Parent = _picture;
		_star.Parent = null;
		_star.Parent = _picture;
	}
}
