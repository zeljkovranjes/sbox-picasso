/// <summary>
/// A skin shared as text: the skin as JSON (its code, script included, with the scripts of the effects it attaches and
/// your sticker designs it places) to copy out, and a box to paste one in (the same item's skins never hold the same
/// code twice, and its effects join your library without duplicates). With the original in use there is nothing to copy
/// out, only the box. The skin's code itself is edited in the effects IDE (<see cref="PicassoSkinCodePanel"/>).
/// </summary>
public sealed class PicassoWeaponCodeView : Sandbox.UI.Panel
{
	PicassoWeaponSystem _system;
	string _key;
	Sandbox.UI.TextEntry _import;
	Sandbox.UI.Label _answer;

	/// <summary>Called after the item's skins changed here.</summary>
	public System.Action Changed { get; set; }

	/// <param name="skin">The skin to copy out; -1 (the original) shows only the box to paste one in.</param>
	public PicassoWeaponCodeView( PicassoWeaponSystem system, string key, int skin )
	{
		_system = system;
		_key = key;
		AddClass( "picasso-weapon-code" );

		var share = AddChild( new PicassoPropertySection( "Share", true ) );
		if ( skin >= 0 )
		{
			share.Content.AddChild( new Sandbox.UI.Label( "Press Ctrl+A, then Ctrl+C to copy: the skin, with its effects and sticker designs." ) ).AddClass( "picasso-hint" );
			var export = share.Content.AddChild( new Sandbox.UI.TextEntry() );
			export.AddClass( "picasso-field" );
			export.AddClass( "share-text" );
			export.Multiline = true;
			export.Text = system.ExportSkin( key, skin );
		}

		var importRow = share.Content.AddChild<Sandbox.UI.Panel>( "share-import" );
		_import = importRow.AddChild( new Sandbox.UI.TextEntry() );
		_import.AddClass( "picasso-field" );
		_import.Placeholder = "Paste a skin to add it";
		System.Action importSkin = Import;
		importRow.AddChild( new PicassoButton( "Import", "secondary", importSkin ) );
		_answer = share.Content.AddChild( new Sandbox.UI.Label( "" ) );
		_answer.AddClass( "picasso-hint" );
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

	void Tell()
	{
		var changed = Changed;
		if ( changed is not null ) changed.Invoke();
	}
}
