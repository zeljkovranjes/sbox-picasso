/// <summary>
/// A prop's code in the menu's IDE window: the weapon skin language on any object (colour, finish, pattern, motions
/// such as Cycle, glow, part props, effects and a script with OnUpdate and timers), as weapon skins use it. What you
/// type shows on the prop 0.4 s after the last key (only here; the script while it compiles); Save (Ctrl+S) sends it
/// to the host, so everyone sees it and it is kept with the scene; Go back puts the prop back as it was. F1 opens the
/// reference on skins.
/// </summary>
public sealed class PicassoSceneCodePanel : PicassoCodeWindowPanel
{
	const string StyleSheetPath = "/Code/Features/Code/PicassoAppearanceCodePanel.scss";

	PicassoScenesSystem _system;
	PicassoScenesEditor _editor;
	PicassoWeaponSystem _weapons;
	PicassoEffectsSystem _effects;
	PicassoItemSkinSource _source = new PicassoItemSkinSource();
	PicassoCodeEditor _code;
	string _key;
	string _name;
	bool _done;

	public PicassoSceneCodePanel( Scene scene, string key, PicassoScenesEditor editor )
	{
		_system = scene.GetSystem<PicassoScenesSystem>();
		_weapons = scene.GetSystem<PicassoWeaponSystem>();
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_editor = editor;
		_key = key;
		var o = _system.ObjectOf( key );
		_name = o is null ? "Object" : PicassoScenesHost.NameOf( o );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-appearance-code" );
		_code = AddChild( new PicassoCodeEditor( _effects ) );
		var docs = new PicassoItemSkinDocs( _name, new List<string>(), _weapons.FinishNames(), _weapons.PatternNames(), _weapons.MotionNames(), new List<string>(), _weapons.LibraryEffects() );
		docs.PutValues( _code.Values );
		var document = new PicassoCodeDocument();
		document.Title = "Code: " + _name;
		document.Source = o is null ? "" : o.Skin ?? "";
		System.Func<string, PicassoFxError> check = Check;
		document.Check = check;
		System.Action<string> changed = Preview;
		document.Changed = changed;
		document.TryExample = changed;
		System.Action<string> keep = Save;
		document.Save = keep;
		System.Action closed = EditorClosed;
		document.Closed = closed;
		document.Docs = docs.Entries;
		document.MostLength = PicassoSceneRules.MostSkin;
		_code.OpenDocument( document );
		_code.Describe( "Code: " + _name, "Shows as you type. Save keeps it for everyone.", PicassoItemSkinDocs.Home );
	}

	public override bool Hovered => _code.HasHovered;

	public override Sandbox.UI.Panel MouseOwner => _code;

	public override float CharacterShift( float from, float width ) => _code.FreeMiddle( from ) - width * 0.5f;

	public override bool Back()
	{
		if ( _code.Reference.IsOpen )
		{
			_code.Reference.Hide();
			return true;
		}
		GoBack();
		return true;
	}

	public override void GoBack()
	{
		if ( _code.IsOpen ) _code.Close();
		else EditorClosed();
	}

	void Preview( string text )
	{
		var script = _source.ScriptOf( text );
		var runs = script == "" || _effects.Compile( script ).IsGood;
		_system.View.Preview( _key, runs ? text : _source.WithoutScript( text ) );
	}

	PicassoFxError Check( string text )
	{
		var mistake = Mistake( text );
		_code.ShowNote( mistake is null ? "Shows as you type. Save keeps it for everyone." : "Line " + mistake.Line + ": " + mistake.Message, mistake is not null );
		_code.SetSaveEnabled( mistake is null, mistake is null ? "" : "Fix the mistakes first" );
		return mistake;
	}

	// The first mistake: the skin's reader, then the script's compiler; null for none
	PicassoFxError Mistake( string text )
	{
		var errors = _weapons.SkinCodeErrors( text );
		if ( errors.Count > 0 )
		{
			var error = new PicassoFxError();
			error.Line = 1;
			error.Message = errors[0];
			return error;
		}
		var script = _source.ScriptOf( text );
		if ( script == "" ) return null;
		var program = _effects.Compile( script );
		return program.IsGood ? null : program.Errors[0];
	}

	void Save( string text )
	{
		if ( Mistake( text ) is not null ) return;
		if ( _system.ObjectOf( _key ) is null )
		{
			_code.ShowNote( "This object is gone.", true );
			return;
		}
		_editor.SetTextOn( _key, "Code", "skin", text );
		_code.MarkSaved();
		PicassoMotion.Sweep( _code );
		PicassoUiSound.Confirm();
	}

	void EditorClosed()
	{
		if ( _done ) return;
		_done = true;
		_system.View.Preview( _key, "" );
		Delete( true );
		var finished = Finished;
		if ( finished is not null ) finished();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _done ) return;
		_done = true;
		_system.View.Preview( _key, "" );
	}
}
