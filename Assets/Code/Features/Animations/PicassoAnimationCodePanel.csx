/// <summary>
/// The animation code window: the IDE (<see cref="PicassoCodeEditor"/> in document mode, docked) in the menu's window
/// template (<see cref="PicassoWindow"/>, its place shared with every code window) over the 3D view, so your
/// character stays in sight beside it and plays the code as you type (<see cref="PicassoAnimationSystem.Preview"/>,
/// 0.4 s after the last key; no one else sees a preview).
/// - Title "Animation code", the animation's name as the chip; the title bar's tools: your animations (a list to
///   open another, disabled with the reason while something isn't saved), New and Delete (with Undo in its toast).
/// - Over the code (the IDE's owner bar): Play/Pause, the time line (drag to scrub: the frame holds) and Import mocap
///   (a popover with a plain paste field: a whole BVH or glTF, an MMD motion as base64, or a file's name in the game's
///   data folder; it is read
///   and retargeted a slice a frame with its progress shown, then "Use animation" puts the code in the editor as one
///   undo step). The pasted text never reaches the IDE, which can't read texts that long in a frame.
/// - Pasting a whole BVH, glTF or MMD motion straight over the code works the same way (the IDE shows it plain while it converts).
/// - Save (the IDE's, or Ctrl+S) keeps it among your animations (mistakes and the 50 cap said in the footer);
///   "Publish animation" (the footer, once saved) opens the workshop's publish form. Close or Escape: the preview ends;
///   what isn't saved is let go.
/// F1 opens the reference on the animation entries (<see cref="PicassoAnimationDocs"/>).
/// </summary>
public sealed class PicassoAnimationCodePanel : PicassoCodeWindowPanel
{
	const string StyleSheetPath = "/Code/Features/Animations/PicassoAnimationCodePanel.scss";
	const string WindowPath = "picasso/code-window.json";
	const float LeastWidth = 520f;
	const float LeastHeight = 340f;
	const float StartWidth = 880f;
	const float StartHeight = 640f;
	// Import slices a frame, and how often the time line follows the preview (seconds)
	const int ImportStepsPerFrame = 1;
	const float ClockSeconds = 0.1f;
	// Code longer than this is checked only once it was read on a change
	const int QuickCheck = 8000;

	Scene _scene;
	PicassoAnimationSystem _system;
	PicassoWindow _window;
	PicassoCodeEditor _editor;
	PicassoDropdown _library;
	PicassoIconButton _delete;
	PicassoIconButton _play;
	PicassoSlider _time;
	Sandbox.UI.Label _length;
	PicassoButton _publish;
	PicassoAnimationDocs _docs = new PicassoAnimationDocs();
	PicassoAnimationImport _import;
	// The import popover: its paste field, its progress or result line, its button, the text last read, the code made
	PicassoPopover _mocap;
	Sandbox.UI.TextEntry _mocapField;
	Sandbox.UI.Label _mocapLine;
	PicassoButton _mocapUse;
	string _mocapSeen = "";
	string _mocapCode = "";
	bool _importFromPopover;
	// Long code the IDE handed over, read in this window's next tick
	string _readLater;
	string _id = "";
	// The converted paste's note stays through the change its text makes
	bool _keepNote;
	bool _done;
	int _changesShown = -1;
	bool _dirtyShown;
	float _clockAt;
	bool _pausedShown;
	float _lengthShown = -1f;

	/// <summary>The IDE (probes type into it).</summary>
	public PicassoCodeEditor Editor => _editor;

	/// <summary>The window holding the IDE.</summary>
	public PicassoWindow Window => _window;

	/// <summary>The saved animation it edits ("" for one not kept yet).</summary>
	public string Id => _id;

	/// <summary>A paste being converted, or null.</summary>
	public PicassoAnimationImport Import => _import;

	/// <summary>The import popover's line now (probes read it), and the code it made ("" until done).</summary>
	public string MocapLine => _mocapLine is not null && _mocapLine.IsValid() ? _mocapLine.Text : "";
	public string MocapCode => _mocapCode;

	/// <summary>The footer's note now (probes read it), and whether it says something is wrong.</summary>
	public string NoteText { get; private set; } = "";
	public bool NoteIsError { get; private set; }

	public PicassoAnimationCodePanel( Scene scene, string id )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoAnimationSystem>();
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-animation-code" );

		_window = AddChild( new PicassoWindow( "Animation code", WindowPath, LeastWidth, LeastHeight, StartWidth, StartHeight, true ) );
		_window.AddClass( "code-window-host" );
		_window.Body.AddClass( "flush" );
		System.Action close = GoBack;
		_window.AddClose( close );

		// Title bar tools: your animations, New, Delete
		_library = _window.Tools.AddChild( new PicassoDropdown() );
		_library.AddClass( "animation-library" );
		System.Action<string> pick = Pick;
		_library.Changed = pick;
		System.Action add = New;
		_window.Tools.AddChild( new PicassoIconButton( "add", "New animation", "", add ) );
		System.Action remove = DeleteThis;
		_delete = _window.Tools.AddChild( new PicassoIconButton( "delete", "Delete animation", "", remove ) );

		_editor = _window.Body.AddChild( new PicassoCodeEditor( scene.GetSystem<PicassoEffectsSystem>() ) );
		_editor.Dock();

		System.Action publish = Publish;
		_publish = _window.Footer.AddChild( new PicassoButton( "Publish animation", "primary", publish ) );

		OpenId( id ?? "" );
	}

	public override bool Hovered => _window.HasHovered;

	public override Sandbox.UI.Panel MouseOwner => _window;

	public override float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Escape: closes the reference, else goes back. Always true.</summary>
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

	/// <summary>Goes back: the preview ends; what isn't saved is let go.</summary>
	public override void GoBack()
	{
		if ( _editor.IsOpen ) _editor.Close();
		else EditorClosed();
	}

	// ------------------------------------------------------------------ opening

	// Opens your animation id ("" or unknown: a new one, starting as a wave)
	void OpenId( string id )
	{
		if ( _done ) return;
		var entry = _system.Find( id );
		_id = entry is null ? "" : entry.Id;
		_import = null;
		var source = entry is null ? PicassoAnimationDocs.Starter( NewName() ) : entry.Code;

		var document = new PicassoCodeDocument();
		document.Title = PicassoAnimationCode.NameOf( source );
		document.Source = source;
		System.Func<string, PicassoFxError> check = Check;
		document.Check = check;
		System.Action<string> changed = Changed;
		document.Changed = changed;
		System.Action<string> keep = Save;
		document.Save = keep;
		System.Action closed = EditorClosed;
		document.Closed = closed;
		System.Action<string> tryExample = Changed;
		document.TryExample = tryExample;
		document.Docs = _docs.Entries;
		document.MostLength = PicassoAnimationLimits.MostCode;
		// A paste over the most code: motion data goes to Import mocap, never into the IDE
		System.Action<string> tooLong = PastedTooLong;
		document.TooLong = tooLong;
		document.TooLongNote = "Use Import mocap for motion data";
		// Opening another closes this document first: that isn't leaving
		_switching = true;
		_editor.OpenDocument( document );
		_switching = false;
		_editor.Describe( "Animation code", "", PicassoAnimationDocs.Home );
		// The reference open from another code window shows its own home: here, the animation entries
		if ( _editor.Reference.IsOpen ) _editor.Reference.Open( PicassoAnimationDocs.Home );
		Transport();
		_changesShown = -1;
		Changed( source );
	}

	bool _switching;

	// The owner bar over the code: Play/Pause, the time line, the length (made again on each opening: the IDE clears it)
	void Transport()
	{
		var bar = _editor.OwnerBar;
		System.Action toggle = PlayPause;
		_play = bar.AddChild( new PicassoIconButton( "pause", "Pause", "", toggle ) );
		_time = bar.AddChild( new PicassoSlider() );
		_time.AddClass( "animation-time" );
		_time.Decimals = 2;
		_time.Unit = " s";
		_time.Step = 1f / PicassoAnimationLimits.MostKeysPerSecond;
		System.Action<float> scrub = Scrub;
		_time.Changed = scrub;
		_length = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_length.AddClass( "animation-length" );
		System.Action import = OpenImport;
		var mocap = bar.AddChild( new PicassoIconButton( "import", "Import mocap", "", import ) );
		mocap.AddClass( "animation-import" );
		_pausedShown = false;
		_lengthShown = -1f;
	}

	// ------------------------------------------------------------------ import mocap

	/// <summary>Opens the import popover under its button (probes call it as the button does).</summary>
	public void OpenImport()
	{
		if ( _mocap is not null && _mocap.IsOpen ) return;
		var anchor = _editor.OwnerBar.Children.OfType<PicassoIconButton>().LastOrDefault();
		_mocap = PicassoPopover.Below( anchor is null ? _editor.OwnerBar : anchor );
		_mocap.AddClass( "animation-mocap" );
		// It lives in the menu's layer, outside this window: it takes the rules itself
		_mocap.StyleSheet.Load( StyleSheetPath );
		var hint = _mocap.AddChild( new Sandbox.UI.Label( "Paste a whole BVH or .gltf (Mixamo, ActorCore, Unreal, CMU) or an MMD motion (.vmd) as base64, or the name of one in the game's data folder" ) );
		hint.AddClass( "mocap-hint" );
		_mocapField = _mocap.AddChild( new Sandbox.UI.TextEntry() );
		_mocapField.AddClass( "picasso-field" );
		_mocapField.AddClass( "mocap-field" );
		_mocapField.Multiline = true;
		_mocapField.Placeholder = "HIERARCHY ... or { \"asset\": ... }";
		_mocapLine = _mocap.AddChild( new Sandbox.UI.Label( "" ) );
		_mocapLine.AddClass( "mocap-line" );
		PicassoText.Clamp( _mocapLine, 2, 20f );
		var actions = _mocap.AddChild<Sandbox.UI.Panel>( "mocap-actions" );
		System.Action use = UseMocap;
		_mocapUse = actions.AddChild( new PicassoButton( "Use animation", "primary", use ) );
		_mocapUse.SetEnabled( false, "Paste a BVH, glTF or MMD motion first" );
		_mocapSeen = "";
		_mocapCode = "";
		_mocapField.Focus();
	}

	/// <summary>Reads <paramref name="text"/> as the import popover's paste (probes; the field does it as you paste).</summary>
	public void ImportMocap( string text )
	{
		if ( _mocap is null || !_mocap.IsOpen ) OpenImport();
		_mocapField.Text = text ?? "";
		FollowMocap();
	}

	// A new paste in the popover's field: a file's name is read from the data folder; mocap starts converting
	void FollowMocap()
	{
		if ( _mocap is null || !_mocap.IsOpen || _mocapField is null ) return;
		var text = _mocapField.Text ?? "";
		if ( text == _mocapSeen ) return;
		_mocapSeen = text;
		_mocapCode = "";
		_mocapUse.SetEnabled( false, "Paste a BVH, glTF or MMD motion first" );
		var trimmed = text.Trim();
		if ( trimmed == "" )
		{
			MocapSay( "", false );
			return;
		}
		var file = FileOf( trimmed );
		if ( file is null )
		{
			MocapSay( "There's no such file in the game's data folder (it reads only from there)", true );
			return;
		}
		if ( file != "" ) text = file;
		var format = PicassoAnimationImport.Detect( text );
		if ( format == "" )
		{
			MocapSay( "This isn't a BVH, a glTF or an MMD motion: paste the whole file, from its first line", true );
			return;
		}
		var entry = _system.Find( _id );
		_import = new PicassoAnimationImport( text, _system.Citizen, entry is null ? "" : entry.Name );
		_importFromPopover = true;
		MocapSay( "Reading the " + format, false );
	}

	// A file named on one line (".bvh", ".gltf", or ".txt" holding an MMD motion as base64): its text from the data folder, null when it isn't there; "" when
	// the text isn't a file's name
	static string FileOf( string text )
	{
		if ( text.Length > 200 || text.Contains( "\n" ) ) return "";
		var lower = text.ToLowerInvariant();
		if ( !lower.EndsWith( ".bvh" ) && !lower.EndsWith( ".gltf" ) && !lower.EndsWith( ".txt" ) ) return "";
		var path = text.Replace( '\\', '/' ).TrimStart( '/' );
		if ( path.Contains( ".." ) || path.Contains( ":" ) ) return null;
		if ( !FileSystem.Data.FileExists( path ) ) path = "picasso/animations/import/" + path;
		if ( !FileSystem.Data.FileExists( path ) ) return null;
		return FileSystem.Data.ReadAllText( path ) ?? "";
	}

	void MocapSay( string text, bool error )
	{
		if ( _mocapLine is null || !_mocapLine.IsValid() ) return;
		_mocapLine.Text = text;
		_mocapLine.SetClass( "error", error );
	}

	/// <summary>The converted code into the editor (one undo step); the popover closes. "Use animation" does it.</summary>
	public void UseMocap()
	{
		if ( _mocapCode == "" ) return;
		var code = _mocapCode;
		_mocapCode = "";
		if ( _mocap is not null ) _mocap.Close();
		_editor.ReplaceText( code );
		var clip = _system.ClipOf( code );
		Note( "Imported: " + Summary( clip ), false );
		_keepNote = true;
	}

	string NewName()
	{
		var saved = _system.Saved;
		for ( int n = saved.Count + 1; n < saved.Count + 100; n++ )
		{
			var name = "Animation " + n;
			var taken = false;
			foreach ( var entry in saved )
				if ( entry.Name == name ) taken = true;
			if ( !taken ) return name;
		}
		return "Animation";
	}

	// ------------------------------------------------------------------ the document

	// Long code is read once, when it changes (Changed): the IDE's check doesn't read it in the same call as its own
	// work on the text (together they ran past Breen's instruction limit)
	PicassoFxError Check( string text )
	{
		if ( PicassoAnimationImport.Detect( text ) != "" ) return null;
		if ( text.Length > QuickCheck && !_system.IsRead( text ) ) return null;
		return _system.ClipOf( text ).FirstError();
	}

	// The text 0.4 s after the last key: pasted mocap starts converting; code shows on you. Long code not read yet is
	// read in this window's own tick (Read), never inside the IDE's call: together they ran past Breen's limit
	void Changed( string text )
	{
		var format = PicassoAnimationImport.Detect( text );
		if ( format != "" )
		{
			var entry = _system.Find( _id );
			_import = new PicassoAnimationImport( text, _system.Citizen, entry is null ? "" : entry.Name );
			_importFromPopover = false;
			Note( "Reading the " + format, false );
			return;
		}
		if ( !_importFromPopover ) _import = null;
		if ( text.Length > QuickCheck && !_system.IsRead( text ) )
		{
			_readLater = text;
			return;
		}
		var clip = _system.ClipOf( text );
		if ( !clip.IsGood )
		{
			Note( PicassoAnimationCode.Why( clip ), true );
			return;
		}
		var why = _system.Preview( text );
		_window.SetChip( clip.Name, false, "" );
		if ( why != "" ) Note( why, true );
		else if ( _keepNote ) _keepNote = false;
		else Note( Summary( clip ), false );
	}

	static string Summary( PicassoAnimationClip clip )
	{
		return PicassoAnimationNumbers.Write( clip.Seconds, 2 ) + " s, " + clip.BoneCount + " bones, " + clip.KeyCount + " keys" + (clip.Loop ? ", loops" : ", plays once") + ". Plays on you as you type; Save keeps it.";
	}

	void Save( string text )
	{
		if ( _import is not null )
		{
			Note( "Wait for the paste to convert, then save", true );
			return;
		}
		var why = _system.Keep( _id, text );
		if ( why != "" )
		{
			Note( why, true );
			return;
		}
		_id = _system.LastKept;
		_editor.MarkSaved();
		PicassoMotion.Sweep( _window );
		PicassoUiSound.Confirm();
		System.Action none = null;
		PicassoToasts.Show( this, "Saved to your animations", "info", "", none );
	}

	void New()
	{
		if ( _editor.HasUnsavedChanges )
		{
			Note( "Save this animation first (Ctrl+S), or undo your changes", true );
			return;
		}
		OpenId( "" );
	}

	// Another of your animations from the list (not while this one has changes: the list says so)
	void Pick( string id )
	{
		if ( id == _id ) return;
		if ( _editor.HasUnsavedChanges )
		{
			_library.Set( _id, false );
			Note( "Save this animation first (Ctrl+S), or undo your changes", true );
			return;
		}
		OpenId( id );
	}

	// Deletes the open animation; Undo in the toast keeps it again
	void DeleteThis()
	{
		var entry = _system.Find( _id );
		if ( entry is null ) return;
		var code = entry.Code;
		_system.Delete( _id );
		var scene = _scene;
		System.Action undo = () =>
		{
			var system = scene.GetSystem<PicassoAnimationSystem>();
			if ( system.Keep( "", code ) == "" ) system.OpenEditor( system.LastKept );
		};
		PicassoToasts.Show( _window, "Deleted " + entry.Name, "info", "Undo", undo );
		OpenId( "" );
	}

	void Publish()
	{
		if ( _id == "" || _editor.HasUnsavedChanges ) return;
		_system.Publish( _id );
	}

	void Note( string text, bool error )
	{
		_keepNote = false;
		NoteText = text ?? "";
		NoteIsError = error;
		_editor.ShowNote( NoteText, error );
	}

	// A paste over the most code (the IDE refused it): motion data goes to Import mocap and converts there; anything
	// else is refused in the footer
	void PastedTooLong( string text )
	{
		if ( PicassoAnimationImport.Detect( text ) != "" )
		{
			ImportMocap( text );
			Note( "Pasted motion data goes to Import mocap: it converts there, then Use animation puts it in the code", false );
			return;
		}
		Note( "Too long to paste: the most is " + PicassoAnimationCode.Thousands( PicassoAnimationLimits.MostCode ) + " characters", true );
	}

	// ------------------------------------------------------------------ the transport

	void PlayPause()
	{
		var player = _system.Mine;
		if ( !_system.Previewing || !player.Active ) return;
		player.SetPaused( !player.Paused );
	}

	void Scrub( float seconds )
	{
		var player = _system.Mine;
		if ( _system.Previewing && player.Active ) player.Seek( seconds );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _done ) return;
		if ( _readLater is not null )
		{
			var text = _readLater;
			_readLater = null;
			_system.ClipOf( text );
			if ( text == _editor.Text ) Changed( text );
		}
		StepImport();
		Follow();
	}

	void StepImport()
	{
		FollowMocap();
		if ( _import is null ) return;
		// The popover closed while it converted: the paste is let go
		if ( _importFromPopover && (_mocap is null || !_mocap.IsOpen) )
		{
			_import = null;
			return;
		}
		for ( int i = 0; i < ImportStepsPerFrame && !_import.Done; i++ ) _import.Step();
		var progress = _import.Done ? "" : "Converting the " + _import.Format + ": " + (int)(_import.Progress * 100f) + "%";
		if ( !_import.Done )
		{
			if ( _importFromPopover ) MocapSay( progress, false );
			else Note( progress, false );
			return;
		}
		var import = _import;
		_import = null;
		var made = "Converted from " + PicassoAnimationImport.Article( (import.Skeleton == "" ? "" : import.Skeleton + " ") + import.Format );
		if ( _importFromPopover )
		{
			if ( import.Error != "" )
			{
				MocapSay( import.Error, true );
				return;
			}
			_mocapCode = import.Code;
			_system.Remember( import.Code, import.Clip );
			_mocapUse.SetEnabled( true, "" );
			MocapSay( made + ": " + Summary( import.Clip ), false );
			return;
		}
		if ( import.Error != "" )
		{
			Note( import.Error + ". Ctrl+Z gives your code back", true );
			return;
		}
		_system.Remember( import.Code, import.Clip );
		_editor.ReplaceText( import.Code );
		Note( made + ": " + Summary( import.Clip ), false );
		_keepNote = true;
	}

	// The buttons and the time line as things are
	void Follow()
	{
		var dirty = _editor.HasUnsavedChanges;
		if ( _changesShown != _system.Changes || dirty != _dirtyShown )
		{
			_changesShown = _system.Changes;
			_dirtyShown = dirty;
			FillLibrary();
			_library.SetClass( "disabled", dirty );
			_library.Tooltip = dirty ? "Save or undo your changes to open another" : "Your animations";
			_delete.SetEnabled( _id != "", "It isn't saved yet" );
			_publish.SetEnabled( _id != "" && !dirty, _id == "" ? "Save it first (Ctrl+S)" : "Save your changes first (Ctrl+S)" );
		}

		var player = _system.Mine;
		if ( !_system.Previewing || !player.Active || _time is null ) return;
		var paused = player.Paused;
		if ( paused != _pausedShown )
		{
			_pausedShown = paused;
			_play.SetIcon( paused ? "play" : "pause" );
			_play.Rename( paused ? "Play" : "Pause" );
		}
		var seconds = player.Seconds;
		if ( seconds != _lengthShown )
		{
			_lengthShown = seconds;
			_time.Max = MathF.Max( seconds, 0.01f );
			_length.Text = "of " + PicassoAnimationNumbers.Write( seconds, 2 ) + " s";
		}
		if ( RealTime.Now - _clockAt < ClockSeconds || _time.HasHovered ) return;
		_clockAt = RealTime.Now;
		_time.Set( player.Time, false );
	}

	void FillLibrary()
	{
		_library.ClearChoices();
		var saved = _system.Saved;
		if ( _id == "" ) _library.Add( "", "New animation" );
		foreach ( var entry in saved ) _library.Add( entry.Id, entry.Name );
		_library.Set( _id, false );
	}

	// ------------------------------------------------------------------ leaving

	void EditorClosed()
	{
		if ( _switching || _done ) return;
		_done = true;
		_system.StopPreview();
		Delete( true );
		var finished = Finished;
		if ( finished is not null ) finished();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _done ) return;
		_done = true;
		_system.StopPreview();
	}
}
