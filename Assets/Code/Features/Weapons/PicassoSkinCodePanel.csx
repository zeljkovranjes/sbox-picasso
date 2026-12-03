/// <summary>
/// A weapon skin in the menu's code window: the IDE (<see cref="PicassoCodeEditor"/> in document mode, docked) inside
/// the one window template (<see cref="PicassoWindow"/>, "Skin code", kept in <c>picasso/code-window.json</c>) over the
/// 3D view, on one skin of one item, hosted like appearance code. The document's title is "Skin: name", the weapon's
/// name under the toolbar. What you type shows on the item 0.4 s after the last key (a try-on, script included while it
/// compiles); the footer says the first mistake by line, from the look's reader (<see cref="PicassoItemSkinSource"/>)
/// and the effects compiler on the script. Save (Ctrl+S) keeps it in the skin and stays open; Go back or Escape puts
/// the skin back as last saved. F1 opens the reference on "Weapon skins" (<see cref="PicassoItemSkinDocs"/>), and the
/// names texts take complete inside quotes. Open it with <see cref="PicassoSkinCodeSystem"/>.
/// </summary>
public sealed class PicassoSkinCodePanel : PicassoCodeWindowPanel
{
	const string StyleSheetPath = "/Code/Features/Code/PicassoAppearanceCodePanel.scss";

	PicassoWeaponSystem _weapons;
	PicassoEffectsSystem _effects;
	PicassoItemSkinSource _source = new PicassoItemSkinSource();
	PicassoCodeEditor _editor;
	PicassoWindow _window;
	string _key;
	int _skin;
	string _name;
	bool _done;

	/// <summary>The item whose skin it edits (a weapon's world model, or a cosmetic's clothing path).</summary>
	public string Key => _key;

	/// <summary>The skin's index among the item's skins.</summary>
	public int SkinIndex => _skin;

	/// <summary>The IDE (probes type into it).</summary>
	public PicassoCodeEditor Editor => _editor;

	/// <summary>The window holding the IDE (probes move and size it).</summary>
	public PicassoWindow Window => _window;

	public PicassoSkinCodePanel( Scene scene, string key, int skin )
	{
		_weapons = scene.GetSystem<PicassoWeaponSystem>();
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_key = key ?? "";
		_skin = skin;
		_name = _weapons.SkinName( _key, skin );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-appearance-code" );

		_window = AddChild( new PicassoWindow( "Skin code", "picasso/code-window.json", 520f, 340f, 880f, 640f, true ) );
		_window.AddClass( "code-window-host" );
		_window.Body.AddClass( "flush" );
		System.Action close = GoBack;
		_window.AddClose( close );
		_editor = _window.Body.AddChild( new PicassoCodeEditor( _effects ) );
		_editor.Dock();
		var stickers = scene.GetSystem<PicassoStickerSystem>();
		var designs = stickers is null ? new List<string>() : stickers.DesignNames();
		var weapon = _weapons.WeaponName( _key );
		var docs = new PicassoItemSkinDocs( weapon, _weapons.PartNames( _key ), _weapons.FinishNames(), _weapons.PatternNames(), _weapons.MotionNames(), designs, _weapons.LibraryEffects() );
		docs.PutValues( _editor.Values );

		var source = _weapons.SkinSource( _key, skin );
		var document = new PicassoCodeDocument();
		document.Title = WindowTitle;
		document.Source = source;
		System.Func<string, PicassoFxError> check = Check;
		document.Check = check;
		System.Action<string> changed = Preview;
		document.Changed = changed;
		System.Action<string> keep = SaveAndStay;
		document.Save = keep;
		System.Action closed = EditorClosed;
		document.Closed = closed;
		// Try on me: the example on the item (script included while it compiles) until the next change or Go back
		System.Action<string> tryExample = Preview;
		document.TryExample = tryExample;
		document.Docs = docs.Entries;
		document.MostLength = PicassoItemCode.MaxSource;
		_editor.OpenDocument( document );
		_editor.Describe( WindowTitle, weapon, PicassoItemSkinDocs.Home );
		Preview( source );
	}

	string WindowTitle => "Skin: " + _name;

	public override bool Hovered => _window.HasHovered;

	public override Sandbox.UI.Panel MouseOwner => _window;

	public override float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Escape: closes the reference, else goes back (the skin as last saved). Always true.</summary>
	public override bool Back()
	{
		if ( _editor.Reference.IsOpen )
		{
			_editor.Reference.Hide();
			return true;
		}

		GoBack();
		return true;
	}

	/// <summary>Goes back: the try-on ends, so the skin shows as last saved.</summary>
	public override void GoBack()
	{
		if ( _editor.IsOpen ) _editor.Close();
		else EditorClosed();
	}

	// Ctrl+S or Save: into the skin, staying open; refused (the reason in the footer) on mistakes
	void SaveAndStay( string text )
	{
		var mistake = Mistake( text );
		if ( mistake is not null )
		{
			_editor.ShowNote( "Fix the mistakes first. " + Wording( mistake ), true );
			return;
		}
		if ( !Find() )
		{
			_editor.ShowNote( "This skin was deleted: copy your code into a new skin to keep it.", true );
			return;
		}

		_weapons.SetSkinSource( _key, _skin, text );
		_editor.MarkSaved();
		PicassoMotion.Sweep( _editor );
		PicassoUiSound.Confirm();
		System.Action none = null;
		PicassoToasts.Show( this, "Saved " + _name, "ok", "", none );
	}

	// The skin opened, found again by its name when the item's skins moved under it; false when it is gone
	bool Find()
	{
		if ( _skin >= 0 && _skin < _weapons.SkinCount( _key ) && _weapons.SkinName( _key, _skin ) == _name ) return true;
		for ( int i = 0; i < _weapons.SkinCount( _key ); i++ )
		{
			if ( _weapons.SkinName( _key, i ) != _name ) continue;
			_skin = i;
			return true;
		}
		return false;
	}

	PicassoFxError Check( string text )
	{
		var mistake = Mistake( text );
		Show( mistake );
		return mistake;
	}

	// Shows the text on the item: the look, and the script while it compiles
	void Preview( string text )
	{
		var script = _source.ScriptOf( text );
		var runs = script == "" || _effects.Compile( script ).IsGood;
		_weapons.TryOn( _key, runs ? text : _source.WithoutScript( text ) );
	}

	// How many mistakes the last Mistake found
	int _mistakes;

	// The first mistake by line: the look's (as the reader words them, "Line 3: …") and the script's first (the
	// effects compiler stops at its first); null for none
	PicassoFxError Mistake( string text )
	{
		var look = _source.Read( text );
		PicassoFxError first = null;
		_mistakes = 0;
		foreach ( var error in _source.Errors )
		{
			var read = ErrorOf( error );
			_mistakes++;
			if ( first is null || read.Line < first.Line ) first = read;
		}

		var script = look.Script ?? "";
		if ( script == "" ) return first;
		var program = _effects.Compile( script );
		if ( program.IsGood ) return first;
		_mistakes++;
		var wrong = program.Errors[0];
		return first is null || wrong.Line < first.Line ? wrong : first;
	}

	// A reader's mistake ("Line 3: unknown field …") as the IDE's: whole line underlined
	static PicassoFxError ErrorOf( string text )
	{
		var error = new PicassoFxError();
		error.Line = 1;
		error.Column = 0;
		error.Message = text ?? "";
		if ( text is null || !text.StartsWith( "Line " ) ) return error;
		var at = 5;
		var line = 0;
		while ( at < text.Length && line < 100000 )
		{
			int digit = "0123456789".IndexOf( text[at] );
			if ( digit < 0 ) break;
			line = line * 10 + digit;
			at++;
		}
		if ( line <= 0 || at >= text.Length || text[at] != ':' ) return error;
		var message = text.Substring( at + 1 ).Trim();
		error.Line = line;
		error.Message = message.Length == 0 ? message : char.ToUpperInvariant( message[0] ) + message.Substring( 1 );
		return error;
	}

	string Wording( PicassoFxError mistake )
	{
		var more = _mistakes - 1;
		return "Line " + mistake.Line + ": " + mistake.Message + (more > 0 ? " (" + more + " more)" : "");
	}

	// The footer's note: the first mistake in plain words, else how it works; Save only without mistakes
	void Show( PicassoFxError mistake )
	{
		var good = mistake is null;
		var seen = _key == _weapons.Held || _key.EndsWith( ".clothing" ) || _key.Contains( "clothes" );
		var how = seen ? "Shows as you type. Save keeps it; Go back puts the skin back."
			: "Hold the " + _weapons.WeaponName( _key ) + " to see it as you type. Save keeps it; Go back puts the skin back.";
		_editor.ShowNote( good ? how : Wording( mistake ), !good );
		_editor.SetSaveEnabled( good, good ? "" : "Fix the mistakes first" );
	}

	void EditorClosed()
	{
		if ( _done ) return;
		_done = true;
		_weapons.StopTryOn();
		Delete( true );
		var finished = Finished;
		if ( finished is not null ) finished();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		// Taken away with the menu (closing it, a reload): the skin shows as last saved
		if ( _done ) return;
		_done = true;
		_weapons.StopTryOn();
	}
}
