/// <summary>
/// Blocked's "Block something" (or, on Allowed models, "Allow a model"), one level under the list (back arrow,
/// Escape): what kind (a dropdown: a player model, an sbox.game model, a game's models, an organisation's, a tag; a
/// cosmetic, a cosmetic category, skins on a weapon, a posing prop, a game's posing props), a field that suggests as
/// you type (with pictures; Browse opens the model selector), a reason players read and how long, and the primary
/// action bottom right. Blocking says so in a toast with Undo, and the view goes back to the list.
/// </summary>
public sealed class PicassoAdminAdd : PicassoAdminScreen
{
	const string ModelPrefix = "model:";
	const string ItemPrefix = "item:";
	const int MostSuggested = 8;

	bool _allow;
	System.Action _done;
	PicassoDropdown _kind;
	PicassoSuggestField _find;
	Sandbox.UI.Panel _chosen;
	Sandbox.UI.Panel _chosenPicture;
	Sandbox.UI.Label _chosenName;
	string _key = "";
	string _title = "";
	PicassoTextField _reason;
	PicassoDropdown _duration;
	Sandbox.UI.Panel _reasonRow;
	Sandbox.UI.Label _hint;
	Sandbox.UI.Panel _durationRow;
	PicassoButton _browse;
	Sandbox.UI.Label _error;
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;

	/// <param name="allow">Allow a model (the allowed list) rather than block something.</param>
	/// <param name="done">Back to the list (the back arrow, after adding).</param>
	public PicassoAdminAdd( PicassoAdminNavigator owner, bool allow, System.Action done )
	{
		Kit = new PicassoAdminRows( owner );
		_allow = allow;
		_done = done;
		AddClass( "admin-add" );
		AddClass( "column" );

		var top = AddChild<Sandbox.UI.Panel>( "detail-top" );
		top.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", done ) ).AddClass( "detail-back" );
		top.AddChild( new Sandbox.UI.Label( allow ? "Allow a model" : "Block something" ) ).AddClass( "detail-title" );

		var form = AddChild<Sandbox.UI.Panel>( "add-form picasso-scroll" );
		Label( form, "What" );
		_kind = form.AddChild( new PicassoDropdown() );
		Kit.Keep( _kind );
		Kind( ModelPrefix + PicassoAdminModelRule.Model, "A player model" );
		Kind( ModelPrefix + PicassoAdminModelRule.Workshop, "An sbox.game model" );
		Kind( ModelPrefix + PicassoAdminModelRule.Game, "Every model of a game" );
		Kind( ModelPrefix + PicassoAdminModelRule.Org, "Every model of an sbox.game organisation" );
		Kind( ModelPrefix + PicassoAdminModelRule.Tag, "Every sbox.game model with a tag" );
		if ( !allow )
		{
			Kind( ItemPrefix + PicassoAdminItemKind.Cosmetic, "A cosmetic" );
			Kind( ItemPrefix + PicassoAdminItemKind.CosmeticCategory, "A cosmetic category" );
			Kind( ItemPrefix + PicassoAdminItemKind.Weapon, "Custom skins on a weapon" );
			Kind( ItemPrefix + PicassoAdminItemKind.Prop, "A posing prop" );
			Kind( ItemPrefix + PicassoAdminItemKind.Mount, "Every posing prop of a game" );
		}
		var kept = PicassoUiMemory.Get( allow ? "server/add/allow" : "server/add/block", ModelPrefix + PicassoAdminModelRule.Model );
		_kind.Set( kept, false );
		if ( _kind.Value == "" ) _kind.Set( ModelPrefix + PicassoAdminModelRule.Model, false );
		System.Action<string> kindChanged = value =>
		{
			PicassoUiMemory.Set( _allow ? "server/add/allow" : "server/add/block", value );
			_find.Text = "";
			_find.Close();
			Choose( "", "" );
			ShowKind();
		};
		_kind.Changed = kindChanged;

		Label( form, "Which" );
		_hint = form.AddChild( new Sandbox.UI.Label( "" ) );
		_hint.AddClass( "admin-note" );
		var findRow = form.AddChild<Sandbox.UI.Panel>( "add-find" );
		_find = findRow.AddChild( new PicassoSuggestField( "Type a name, an ident or a path" ) );
		_find.KeepText = true;
		_find.Limit( PicassoAdminModelRule.MostKey );
		_find.Empty = "Nothing known matches: type its ident or path";
		System.Action<string> asked = Suggest;
		_find.Asked = asked;
		System.Action<PicassoSuggestion> picked = item => Choose( item.Key, item.Kind == "typed" ? "" : item.Name );
		_find.Picked = picked;
		System.Action<string> entered = text => Choose( text, "" );
		_find.Entered = entered;
		System.Action browse = Browse;
		_browse = findRow.AddChild( new PicassoButton( "Browse models", "ghost", browse ) );

		_chosen = form.AddChild<Sandbox.UI.Panel>( "admin-chosen" );
		_chosenPicture = _chosen.AddChild<Sandbox.UI.Panel>( "chosen-picture" );
		_chosenName = _chosen.AddChild( new Sandbox.UI.Label( "" ) );
		_chosenName.AddClass( "chosen-name" );
		PicassoText.Clip( _chosenName );

		if ( !allow )
		{
			_reasonRow = form.AddChild<Sandbox.UI.Panel>( "add-reason" );
			Label( _reasonRow, "Reason players read (optional)" );
			_reason = _reasonRow.AddChild( new PicassoTextField() );
			_reason.AddClass( "picasso-field" );
			_reason.AddClass( "admin-field" );
			_reason.MaxLength = PicassoAdminModelRule.MostReason;
			_reason.Placeholder = "Shown when they try to use it";

			_durationRow = form.AddChild<Sandbox.UI.Panel>( "add-duration" );
			Label( _durationRow, "How long" );
			_duration = _durationRow.AddChild( new PicassoDropdown() );
			Kit.Keep( _duration );
			foreach ( var choice in PicassoAdminDuration.Choices() ) _duration.Add( choice, PicassoAdminDuration.Title( choice ) );
			_duration.Set( PicassoAdminDuration.Forever, false );
		}

		_error = form.AddChild( new Sandbox.UI.Label( "" ) );
		_error.AddClass( "admin-error" );
		_error.AddClass( "hidden" );

		Choose( "", "" );
		ShowKind();
	}

	static void Label( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "side-title" );

	void Kind( string value, string label ) => _kind.Add( value, label );

	bool IsModel => _kind.Value.StartsWith( ModelPrefix );

	string KindKey => IsModel ? _kind.Value.Substring( ModelPrefix.Length ) : _kind.Value.Substring( ItemPrefix.Length );

	// Browse only for single models; how long only for things (model rules last until lifted)
	void ShowKind()
	{
		var kind = KindKey;
		var browsable = IsModel && (kind == PicassoAdminModelRule.Model || kind == PicassoAdminModelRule.Workshop);
		_browse.SetClass( "hidden", !browsable );
		if ( browsable ) _browse.SetEnabled( Server.ModelPicker is not null, "The model selector isn't here: type what to add" );
		if ( _durationRow is not null ) _durationRow.SetClass( "hidden", IsModel );
		if ( _reasonRow is not null ) _reasonRow.SetClass( "hidden", !IsModel );
		_hint.Text = IsModel ? PicassoAdminModelRule.KeyHint( kind ) + "." : kind == PicassoAdminItemKind.Prop ? "Type the prop's model path." : "Type a name and pick it from the list.";
	}

	void Suggest( string text )
	{
		if ( IsModel )
		{
			_find.Show( text, Owner.SuggestModels( KindKey, text ) );
			return;
		}
		var kind = KindKey;
		var keys = new List<string>();
		var titles = new List<string>();
		PicassoAdminCandidates.Of( Owner, kind, (text ?? "").ToLowerInvariant(), keys, titles );
		var items = new List<PicassoSuggestion>();
		var now = Server.Now;
		for ( int i = 0; i < keys.Count && items.Count < MostSuggested; i++ )
		{
			var item = new PicassoSuggestion();
			item.Key = keys[i];
			item.Kind = kind;
			item.Name = titles[i];
			item.Sub = Server.Rules.BlocksItem( kind, keys[i], "", false, now ) ? "Blocked already" : PicassoAdminItemKind.Title( kind );
			item.Picture = PicassoAdminCandidates.PictureOf( Owner, kind, keys[i] );
			item.Icon = PicassoAdminModeration.Glyph( kind );
			items.Add( item );
		}
		_find.Show( text, items );
	}

	// What the primary action will add: its key and the name to list it by, with its picture
	void Choose( string key, string name )
	{
		_key = (key ?? "").Trim();
		_title = name ?? "";
		_error.SetClass( "hidden", true );
		var kind = KindKey;
		var normal = IsModel ? PicassoAdminModelRule.Normal( kind, _key ) : _key;
		_chosen.SetClass( "hidden", normal == "" );
		if ( normal == "" ) return;
		var picture = IsModel ? Owner.RuleThumb( kind, normal ) : PicassoAdminCandidates.PictureOf( Owner, kind, normal );
		_chosenPicture.SetClass( "hidden", picture == "" );
		if ( picture != "" ) _chosenPicture.Style.SetBackgroundImage( picture );
		_chosenName.Text = _title != "" ? _title : normal;
	}

	void Browse()
	{
		System.Action<PicassoAdminModelPick> picked = pick =>
		{
			var workshop = pick.Source == PicassoAdminModelRules.SourceWorkshop;
			_kind.Set( ModelPrefix + (workshop ? PicassoAdminModelRule.Workshop : PicassoAdminModelRule.Model), false );
			ShowKind();
			_find.Text = pick.Name;
			Choose( workshop ? pick.Ident : pick.Model, pick.Name );
		};
		Server.PickModel( _allow ? "A model to allow" : "A model to block", picked );
	}

	/// <summary>The primary action's words, for the window's footer.</summary>
	public string PrimaryLabel => _allow ? "Allow model" : "Block it";

	/// <summary>The primary action (the window's footer): adds what is chosen, then goes back to the list.</summary>
	public void Commit()
	{
		var kind = KindKey;
		var key = _key != "" ? _key : (_find.Text ?? "").Trim();
		if ( key == "" )
		{
			Say( "Pick something from the list first, or type its ident or path." );
			return;
		}
		var reason = _reason is null ? "" : _reason.Text ?? "";
		if ( IsModel )
		{
			var why = _allow ? Server.Edits.ListModel( kind, key, _title ) : Server.Edits.BanModel( kind, key, _title, reason );
			if ( why != "" )
			{
				Say( why );
				return;
			}
			var name = _title != "" ? _title : key.ToLowerInvariant();
			var allow = _allow;
			System.Action undo = () =>
			{
				if ( allow ) Server.Edits.UnlistModel( kind, key, name );
				else Server.Edits.UnbanModel( kind, key, name );
			};
			PicassoToasts.Show( Parent, (allow ? "Allowed " : "Blocked ") + name, "ok", "Undo", undo );
		}
		else
		{
			if ( kind == PicassoAdminItemKind.Prop && !PicassoAdminModelRule.IsModelPath( key.ToLowerInvariant() ) )
			{
				Say( "Type the prop's model path, for example mount://hl2/models/props_c17/chair01.vmdl." );
				return;
			}
			var title = _title != "" ? _title : kind == PicassoAdminItemKind.Prop ? PicassoCharacterName.Of( key ) : key;
			Server.Edits.BlockItem( kind, key, title, "", "", "", _duration.Value );
			System.Action undo = () => Server.Edits.UnblockItem( kind, key, "", title );
			PicassoToasts.Show( Parent, "Blocked " + title + " for everyone", "ok", "Undo", undo );
		}
		var done = _done;
		if ( done is not null ) done();
	}

	void Say( string words )
	{
		_error.Text = words;
		_error.SetClass( "hidden", false );
	}

	public override bool Back() => Kit.CloseDropdowns();
}
