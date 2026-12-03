/// <summary>
/// One model in the Models window's grid: its picture (the workshop package's thumbnail, a game's header art, or a
/// still made here of a mounted or local model: <see cref="PicassoModelsPictures"/>; a plain fill while it comes, the
/// placeholder only when the model won't load), a live turntable once its model is kept here and the card is hovered or picked
/// (<see cref="PicassoModelsPage"/> keeps at most six turning), its kind's icon once read, a star when it is a
/// favourite, its title and game or author on one ellipsised line each. A model the server refuses is greyed with the
/// reason as its second line. For the host (who can set the server's rules) a ban icon sits at its top right, shown on
/// hover and always while the model is banned here; pressing it asks <see cref="BanPressed"/>, never picking the card.
/// Click picks it, double-click wears it.
/// </summary>
public sealed class PicassoModelsCard : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _picture;
	Sandbox.UI.Panel _kind;
	Sandbox.UI.Panel _star;
	Sandbox.UI.Panel _ban;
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

	/// <summary>Its picture: "thumb" (sbox.game's or the game's), "still" (made here), "waiting" (for either) or "none" (the placeholder).</summary>
	public string Picture { get; private set; } = "";

	/// <summary>The turntable it holds (null: the picture).</summary>
	public PicassoTurntable Turntable { get; private set; }

	/// <summary>Whether the server bans exactly this model (shown only to the host).</summary>
	public bool Banned { get; private set; }

	/// <summary>Told when the host presses the ban icon.</summary>
	public System.Action<PicassoModelsCard> BanPressed { get; set; }

	public PicassoModelsCard( PicassoModelEntry entry, System.Action<PicassoModelsCard> picked, System.Action<PicassoModelsCard> used )
	{
		Entry = entry;
		AddClass( "models-card" );
		_picture = AddChild<Sandbox.UI.Panel>( "mc-picture" );
		var thumb = entry.Thumb ?? "";
		var still = (entry.Source == PicassoModelChoice.Mount || entry.Source == PicassoModelChoice.Local) && (entry.Model ?? "") != "";
		if ( still || (entry.Source == PicassoModelChoice.Workshop && thumb == "") )
		{
			Picture = "waiting";
			_picture.AddClass( "waiting" );
		}
		else if ( thumb != "" )
		{
			Picture = "thumb";
			_picture.Style.SetBackgroundImage( thumb );
		}
		else ShowNone();
		// A game's card: its whole picture fitted in, never cropped
		_picture.SetClass( "game", thumb != "" && entry.Source == PicassoModelsCatalog.GameCard );
		_kind = _picture.AddChild<Sandbox.UI.Panel>( "mc-kind" );
		_star = _picture.AddChild<Sandbox.UI.Panel>( "mc-star" );
		_star.Style.SetBackgroundImage( PicassoIcons.Path( "star-filled" ) );
		// The host's ban: its own clicks, never the card's
		_ban = _picture.AddChild<Sandbox.UI.Panel>( "mc-ban" );
		_ban.AddClass( "hidden" );
		PicassoIcons.Add( _ban, "ban" ).AddClass( "mc-ban-icon" );
		_ban.TooltipClass = "picasso-tooltip";
		System.Action<Sandbox.UI.PanelEvent> press = e =>
		{
			e.StopPropagation();
			var told = BanPressed;
			if ( told is not null ) told( this );
		};
		_ban.AddEventListener( "onclick", press );
		System.Action<Sandbox.UI.PanelEvent> twice = e => e.StopPropagation();
		_ban.AddEventListener( "ondoubleclick", twice );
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
		System.Action wear = () => used( this );
		AddEventListener( "ondoubleclick", wear );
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
		var note = Refusal != "" ? Refusal : Banned ? "Banned on this server" : Kind == "NotBody" ? "Not a body" : _sub;
		if ( note != _noteShown )
		{
			_noteShown = note;
			_note.Text = note;
		}
	}

	/// <summary>The host's ban icon: shown when <paramref name="can"/> (the host, a model a rule can name), marked while <paramref name="banned"/>.</summary>
	public void ShowBan( bool can, bool banned )
	{
		Banned = can && banned;
		_ban.SetClass( "hidden", !can );
		_ban.SetClass( "on", Banned );
		SetClass( "banned", Banned );
		SetClass( "can-ban", can );
		_ban.Tooltip = Banned ? "Allow on this server" : "Ban on this server";
		var note = Refusal != "" ? Refusal : Banned ? "Banned on this server" : Kind == "NotBody" ? "Not a body" : _sub;
		if ( note == _noteShown ) return;
		_noteShown = note;
		_note.Text = note;
	}

	/// <summary>Shows a still made of its model.</summary>
	public void ShowStill( Texture texture )
	{
		_picture.RemoveClass( "waiting" );
		_picture.AddClass( "still" );
		_picture.Style.SetBackgroundImage( texture );
		Picture = "still";
	}

	/// <summary>Shows its package's thumbnail (an old recent saved without one).</summary>
	public void ShowThumb( string url )
	{
		_picture.RemoveClass( "waiting" );
		_picture.Style.SetBackgroundImage( url );
		Picture = "thumb";
	}

	/// <summary>Shows the placeholder: its model won't load, or it has no picture.</summary>
	public void ShowNone()
	{
		_picture.RemoveClass( "waiting" );
		_picture.AddClass( "no-thumb" );
		Picture = "none";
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
		_ban.Parent = null;
		_ban.Parent = _picture;
	}
}
