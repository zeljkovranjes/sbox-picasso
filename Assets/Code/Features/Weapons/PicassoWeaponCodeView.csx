/// <summary>
/// A skin as code: its source (every edit made on the page is written here), editable, applied with the page's
/// primary action, and what of it can't be read ("Line 2: …", in plain words); then sharing: the skin as JSON (with
/// the scripts of the effects it attaches) to copy out, and a box to paste one in (the same item's skins never hold
/// the same code twice, and its effects join your library without duplicates).
/// </summary>
public sealed class PicassoWeaponCodeView : Sandbox.UI.Panel
{
	PicassoWeaponSystem _system;
	string _key;
	int _skin;
	Sandbox.UI.TextEntry _code;
	Sandbox.UI.Label _errors;
	Sandbox.UI.TextEntry _export;
	Sandbox.UI.TextEntry _import;
	Sandbox.UI.Label _answer;

	/// <summary>Called after the skin's code or the item's skins changed here.</summary>
	public System.Action Changed { get; set; }

	public PicassoWeaponCodeView( PicassoWeaponSystem system, string key, int skin )
	{
		_system = system;
		_key = key;
		_skin = skin;
		AddClass( "picasso-weapon-code" );

		var codeSection = AddChild( new PicassoPropertySection( "Skin code", true ) );
		_code = codeSection.Content.AddChild( new Sandbox.UI.TextEntry() );
		_code.AddClass( "code-text" );
		_code.Multiline = true;
		_code.Text = system.SkinSource( key, skin );
		_errors = codeSection.Content.AddChild( new Sandbox.UI.Label( "" ) );
		_errors.AddClass( "code-errors" );

		var share = AddChild( new PicassoPropertySection( "Share", true ) );
		share.Content.AddChild( new Sandbox.UI.Label( "Select it all and copy it: the skin, with its effects." ) ).AddClass( "picasso-hint" );
		_export = share.Content.AddChild( new Sandbox.UI.TextEntry() );
		_export.AddClass( "picasso-field" );
		_export.AddClass( "share-text" );
		_export.Multiline = true;
		_export.Text = system.ExportSkin( key, skin );

		var importRow = share.Content.AddChild<Sandbox.UI.Panel>( "share-import" );
		_import = importRow.AddChild( new Sandbox.UI.TextEntry() );
		_import.AddClass( "picasso-field" );
		_import.Placeholder = "Paste a skin to add it";
		System.Action importSkin = Import;
		importRow.AddChild( new PicassoButton( "Import", "secondary", importSkin ) );
		_answer = share.Content.AddChild( new Sandbox.UI.Label( "" ) );
		_answer.AddClass( "picasso-hint" );
		ShowErrors();
	}

	/// <summary>Writes the code into the skin; it shows at once.</summary>
	public void Apply()
	{
		_system.SetSkinSource( _key, _skin, _code.Text ?? "" );
		_export.Text = _system.ExportSkin( _key, _skin );
		ShowErrors();
		Tell();
	}

	void Import()
	{
		var before = _system.SkinCount( _key );
		var index = _system.ImportSkin( _import.Text ?? "" );
		_answer.Text = index < 0 ? "That isn't a skin, or there is no room for another (32 at most)."
			: _system.SkinCount( _key ) > before ? "Added \u201c" + _system.SkinName( _key, index ) + "\u201d to your skins."
			: "You have it already: \u201c" + _system.SkinName( _key, index ) + "\u201d.";
		if ( index >= 0 ) _import.Text = "";
		Tell();
	}

	void ShowErrors()
	{
		var errors = _system.SkinErrors( _key, _skin );
		_errors.Text = errors.Count == 0 ? "No problems: every line reads." : string.Join( "\n", errors );
		_errors.SetClass( "bad", errors.Count > 0 );
	}

	void Tell()
	{
		var changed = Changed;
		if ( changed is not null ) changed.Invoke();
	}
}
