/// <summary>
/// The live courtesy check under a text field a player posts for others (<see cref="PicassoProfanity"/> for words,
/// <see cref="PicassoLinks"/> for addresses): a quarter of a second after the text last changed it reads it once; while
/// it holds a word that isn't allowed or a link the field gets the <c>flagged</c> class (a muted red line) and this label
/// says why plainly (<see cref="Why"/>). Its owner keeps Post off while <see cref="Flagged"/>, with <see cref="Why"/> as
/// the reason. Nothing is read while the text stays the same.
/// </summary>
public sealed class PicassoTextCheck : Sandbox.UI.Label
{
	public const string Message = "Change this before posting: it contains a word that isn't allowed.";
	const float Settle = 0.25f;

	Sandbox.UI.TextEntry _field;
	PicassoProfanity _check;
	PicassoLinks _links = new PicassoLinks( new PicassoLinkWords() );
	string _read = "";
	string _seen = "";
	float _changedAt;

	/// <summary>Whether the text, as last read, holds a word that isn't allowed or a link.</summary>
	public bool Flagged { get; private set; }

	/// <summary>Why it is flagged (<see cref="Message"/> or <see cref="PicassoLinks.Message"/>); "" when it isn't.</summary>
	public string Why { get; private set; } = "";

	/// <summary>Goes up each time <see cref="Flagged"/> or <see cref="Why"/> changes.</summary>
	public int Changes { get; private set; }

	/// <summary>Told when <see cref="Flagged"/> or <see cref="Why"/> changes (the new flag), for an owner that doesn't tick.</summary>
	public System.Action<bool> FlagChanged { get; set; }

	public PicassoTextCheck( Sandbox.UI.TextEntry field, PicassoProfanity check )
	{
		_field = field;
		_check = check;
		AddClass( "picasso-text-check" );
		AddClass( "hidden" );
		Text = Message;
		Read( field.Text ?? "" );
	}

	/// <summary>Reads <paramref name="text"/> now (before posting it).</summary>
	public bool Read( string text )
	{
		_read = text;
		_seen = text;
		var why = _check.Flags( text ) ? Message : _links.Flags( text ) ? PicassoLinks.Message : "";
		var flagged = why != "";
		if ( why != Why )
		{
			Flagged = flagged;
			Why = why;
			Changes++;
			if ( flagged ) Text = why;
			var told = FlagChanged;
			if ( told is not null ) told.Invoke( flagged );
		}
		SetClass( "hidden", !flagged );
		if ( _field.IsValid() ) _field.SetClass( "flagged", flagged );
		return flagged;
	}

	public override void Tick()
	{
		base.Tick();
		if ( !_field.IsValid() ) return;
		var text = _field.Text ?? "";
		if ( text != _seen )
		{
			_seen = text;
			_changedAt = RealTime.Now;
		}
		if ( _seen != _read && RealTime.Now - _changedAt >= Settle ) Read( _seen );
	}
}
