/// <summary>
/// The right dock: what the picked objects are and the few things most players change, basic open and the rest
/// folded; every change goes to all picked objects as one undo step, through the host.
/// - Nothing picked: what to do, and Add a prop.
/// - Look: tint, material (presets, or copy another prop's with the eyedropper); a character's clothes and paint
///   (as they are, like you now, or a saved loadout).
/// - Character: the weapon in its hand and its skin, an emote, pose or animation, and for NPCs pausing their behaviour.
/// - Light, Paint: colour, brightness and reach; colour and size.
/// - Physics: frozen, gravity, collision. Effects: wear your effects, or none. Cosmetics on a prop: add what you wear,
///   move one with the gizmo, take one off. Code: the object's skin in the IDE.
/// - Advanced (folded): straighten, original size, drop to the ground, lock.
/// A map object (the World) offers hide, tint, material and putting it back as the map had it.
/// </summary>
public sealed class PicassoScenesInspector : Sandbox.UI.Panel
{
	Scene _scene;
	PicassoScenesSystem _system;
	PicassoScenesEditor _editor;
	Sandbox.UI.Label _note;
	string _noteShown = "";
	// The Look section being built (the default row goes at its end)
	Sandbox.UI.Panel _look;

	public PicassoScenesInspector( Scene scene, PicassoScenesSystem system, PicassoScenesEditor editor )
	{
		_scene = scene;
		_system = system;
		_editor = editor;
		AddClass( "scenes-inspector" );
		Rebuild();
	}

	PicassoSceneObject First()
	{
		for ( int i = 0; i < _editor.Picked.Count; i++ )
		{
			var o = _system.ObjectOf( _editor.Picked[i] );
			if ( o is not null ) return o;
		}
		return null;
	}

	/// <summary>Builds the dock again for the picks now.</summary>
	public void Rebuild()
	{
		DeleteChildren( true );
		_note = null;
		_noteShown = "";
		if ( _editor.Picked.Count == 0 )
		{
			var empty = AddChild<Sandbox.UI.Panel>( "scenes-empty" );
			empty.AddChild( new Sandbox.UI.Label( "Nothing picked" ) ).AddClass( "scenes-empty-title" );
			empty.AddChild( new Sandbox.UI.Label( "Click an object in the world to change it, or add one." ) ).AddClass( "scenes-empty-text" );
			System.Action add = () =>
			{
				var ask = _editor.AddAt;
				if ( ask is not null ) ask.Invoke( "prop" );
			};
			empty.AddChild( new PicassoButton( "Add a prop", "secondary", add ) );
			return;
		}
		if ( _editor.Picked[0].StartsWith( "map:" ) )
		{
			BuildMap( _editor.Picked[0].Substring( 4 ) );
			StudioSwitch( this );
			return;
		}
		var o = First();
		if ( o is null ) return;
		var item = o.Item();
		var kind = item.Kind;
		var character = PicassoSceneRules.IsCharacter( kind ) || kind == PicassoSceneRules.Entity;
		var paint = kind == PicassoSceneRules.Paint || kind == PicassoSceneRules.Sticker;

		// Header: its name over who placed it; Back to original and Close at the right edge
		var top = AddChild<Sandbox.UI.Panel>( "scenes-head-row" );
		var head = top.AddChild<Sandbox.UI.Panel>( "scenes-head" );
		var tools = top.AddChild<Sandbox.UI.Panel>( "scenes-head-tools" );
		if ( !paint && kind != PicassoSceneRules.Light )
		{
			System.Action back = () => { _editor.BackToOriginal(); };
			var restore = tools.AddChild( new PicassoIconButton( "restore", "Back to original", "", back ) );
			var changed = false;
			for ( int i = 0; i < _editor.Picked.Count; i++ )
				if ( PicassoScenesSystem.IsChanged( _system.ObjectOf( _editor.Picked[i] ) ) ) changed = true;
			restore.SetEnabled( changed, "It is as it was made" );
		}
		System.Action letGo = () => { _editor.LetGo(); };
		tools.AddChild( new PicassoIconButton( "close", "Close", "Esc", letGo ) );
		var name = head.AddChild( new PicassoTextField() );
		name.AddClass( "picasso-field" );
		name.Text = PicassoScenesHost.NameOf( o );
		name.MaxLength = PicassoSceneRules.MostName;
		System.Action rename = () =>
		{
			var text = PicassoSceneRules.CleanName( name.Text );
			System.Action<PicassoSceneItem> change = it => { it.Name = text; };
			_editor.SetEach( "Rename", change );
		};
		name.AddEventListener( "onsubmit", rename );
		name.AddEventListener( "onblur", rename );
		var by = o.MakerName == "" ? "" : "Placed by " + o.MakerName;
		var count = _editor.Picked.Count > 1 ? _editor.Picked.Count + " picked" : "";
		var line = head.AddChild( new Sandbox.UI.Label( count != "" ? count : by ) );
		line.AddClass( "scenes-sub" );
		PicassoText.Clip( line );
		_note = AddChild( new Sandbox.UI.Label( "" ) );
		_note.AddClass( "scenes-note" );
		StudioSwitch( this );

		_look = null;
		if ( !paint ) BuildLook( item, character );
		if ( _look is not null ) BuildDefault( _look, o, item );
		if ( character ) BuildCharacter( o, item );
		if ( kind == PicassoSceneRules.Light ) BuildLight( item );
		if ( paint ) BuildPaint( item );
		if ( !paint && kind != PicassoSceneRules.Light ) BuildPhysics( item );
		if ( !paint ) BuildEffects( o );
		if ( !character && !paint && kind != PicassoSceneRules.Light ) BuildCosmetics( o );
		BuildAdvanced( o, item );

		var footer = AddChild<Sandbox.UI.Panel>( "scenes-footer" );
		System.Action delete = _editor.Delete;
		footer.AddChild( new PicassoButton( "Delete", "destructive", delete ) );
		if ( !paint && kind != PicassoSceneRules.Light )
		{
			System.Action code = () => { OpenCode( o ); };
			footer.AddChild( new PicassoButton( "Edit as code", "secondary", code ) );
		}
	}

	/// <summary>Keeps the note in step: who else holds it, its lock.</summary>
	public void Follow()
	{
		if ( _note is null ) return;
		var o = First();
		var text = o is null ? "" : o.Pinned ? (o.Maker == _system.Me || o.Owner == _system.Me ? "Locked: only you can change it." : "Locked by its owner.") : "";
		if ( text == _noteShown ) return;
		_noteShown = text;
		_note.Text = text;
	}

	// The editor's own light on what is picked: on by default, remembered
	void StudioSwitch( Sandbox.UI.Panel parent )
	{
		var studio = _system.Studio;
		System.Action<bool> set = on => { studio.On = on; };
		Switch( parent, "Studio light", studio.On, "Lights what you edit for you alone: others and the game see the world's own light", set );
	}

	// ---- Sections

	Sandbox.UI.Panel Section( string title, bool open )
	{
		var section = AddChild( new PicassoPropertySection( title, open ) );
		return section.Content;
	}

	PicassoColourSwatch Swatch( Sandbox.UI.Panel parent, string title, string hex, System.Action<string> set )
	{
		var row = parent.AddChild( new PicassoPropertyRow( title, "colour" ) );
		var swatch = row.AddControl( new PicassoColourSwatch() ) as PicassoColourSwatch;
		swatch.Show( hex );
		// Live while you drag (at most 10 a second, one undo step: the editor merges them), so everyone sees it change
		var sentAt = new float[] { -10f };
		System.Action<string> live = value =>
		{
			swatch.Show( value );
			if ( !PicassoSceneRules.SafeColour( value ) || RealTime.Now - sentAt[0] < 0.1f ) return;
			sentAt[0] = RealTime.Now;
			set.Invoke( value );
		};
		System.Action<string> kept = value =>
		{
			if ( !PicassoSceneRules.SafeColour( value ) ) return;
			swatch.Show( value );
			set.Invoke( value );
		};
		System.Action open = () => { PicassoColourPanel.OpenBelow( swatch, hex == "" ? "#ffffff" : hex, live, kept ); };
		swatch.Clicked = open;
		return swatch;
	}

	// "Finish": Edit opens the finish panel (live: every change is set, one undo step while you work) and a clear icon takes it off.
	// The popover sits at the button's place, not on it, so the inspector rebuilding under a change keeps it open.
	void FinishRow( Sandbox.UI.Panel parent, string code, System.Action<string> set )
	{
		var row = parent.AddChild( new PicassoPropertyRow( "Finish", "finish" ) );
		row.SetTip( "Metal, roughness, iridescence and moving layers. A finish shows instead of the material." );
		var tools = row.AddControl( new Sandbox.UI.Panel() );
		tools.AddClass( "scenes-finish-tools" );
		Sandbox.UI.Panel edit = null;
		System.Action open = () =>
		{
			var rect = edit.Box.Rect;
			PicassoFinishPanel.OpenPopover( this, new Vector2( rect.Left, rect.Bottom ), code, set );
		};
		edit = tools.AddChild( new PicassoButton( code == "" ? "Add finish" : "Edit finish", "ghost", open ) );
		if ( code == "" ) return;
		System.Action clear = () => { set.Invoke( "" ); };
		tools.AddChild( new PicassoIconButton( "clear", "Clear finish", "", clear ) ).AddClass( "scenes-edge" );
	}

	PicassoDropdown Choice( Sandbox.UI.Panel parent, string title )
	{
		var row = parent.AddChild( new PicassoPropertyRow( title, "dropdown" ) );
		return row.AddDropdown();
	}

	PicassoToggle Switch( Sandbox.UI.Panel parent, string title, bool on, string tip, System.Action<bool> set )
	{
		var row = parent.AddChild( new PicassoPropertyRow( title, "toggle" ) );
		row.SetTip( tip );
		var toggle = row.AddToggle();
		toggle.Default = on;
		toggle.Set( on, false );
		toggle.Changed = set;
		return toggle;
	}

	PicassoSlider Slider( Sandbox.UI.Panel parent, string title, float min, float max, float value, float defaultValue, System.Action<float> set )
	{
		var slider = parent.AddChild( new PicassoPropertyRow( title, "slider" ) ).AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Default = defaultValue;
		slider.Decimals = max > 50f ? 0 : 1;
		slider.Set( value, false );
		slider.Changed = set;
		return slider;
	}

	void BuildLook( PicassoSceneItem item, bool character )
	{
		var look = Section( "Look", true );
		_look = look;
		System.Action<string> tint = hex =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Tint = hex; };
			_editor.SetEach( "Tint", change );
		};
		Swatch( look, "Tint", item.Tint, tint );
		var material = Choice( look, "Material" );
		material.Add( "", "Its own" );
		var paths = PicassoSceneCatalog.Materials();
		var names = PicassoSceneCatalog.MaterialNames();
		for ( int i = 0; i < paths.Length; i++ ) material.Add( paths[i], names[i] );
		if ( item.Material != "" && PicassoSceneCatalog.IndexOf( paths, item.Material ) < 0 ) material.Add( item.Material, "Copied" );
		material.Set( item.Material, false );
		System.Action<string> setMaterial = path =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Material = path; };
			_editor.SetEach( "Material", change );
		};
		material.Changed = setMaterial;
		System.Action<string> setFinish = code =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Finish = code; };
			_editor.SetEach( "Finish", change );
		};
		FinishRow( look, item.Finish, setFinish );
		var copy = look.AddChild<Sandbox.UI.Panel>( "scenes-row-actions" );
		System.Action eyedrop = () => { _editor.SetMode( PicassoScenesEditor.CopyMaterial ); };
		copy.AddChild( new PicassoIconButton( "eyedropper", "Copy another prop's material", "", eyedrop ) );
		copy.AddChild( new Sandbox.UI.Label( "Copy from another prop" ) ).AddClass( "scenes-help" );
		if ( !character )
		{
			BuildPaintButton( look );
			return;
		}

		var dress = Choice( look, "Clothes and paint" );
		dress.Add( "", "As they are" );
		dress.Add( "me", "Like you now" );
		var loadouts = _scene.GetSystem<PicassoLoadoutSystem>();
		if ( loadouts is not null )
			foreach ( var loadout in loadouts.Loadouts ) dress.Add( "loadout:" + loadout.Id, loadout.Name );
		dress.Set( "", false );
		System.Action<string> dressed = value =>
		{
			if ( value == "me" )
			{
				_editor.DressLikeYou();
				return;
			}
			var text = value.StartsWith( "loadout:" ) ? LoadoutLook( loadouts, value.Substring( 8 ) ) : "";
			_editor.SetText( "Dress", "look", text, "" );
		};
		dress.Changed = dressed;
		// Your worn effects on it too: off unless asked for (they'd show a second copy of yours in the world)
		var o = First();
		if ( o is not null && (o.Look ?? "") != "" )
		{
			var wearing = PicassoSceneText.Get( PicassoSceneText.Fields( o.Look ), "fx" ) != "";
			System.Action<bool> effects = on => { _editor.SetText( on ? "Wear my effects" : "No effects", "look", WithMyEffects( _scene, o.Look, on ), "" ); };
			Switch( look, "Wear my effects too", wearing, "Your worn effects on this character as well", effects );
		}
	}

	// Paint on the prop itself: Paint's workspace, aimed at this prop; its strokes come back here and go to everyone
	void BuildPaintButton( Sandbox.UI.Panel parent )
	{
		var o = First();
		var painter = _scene.GetSystem<PicassoBodyPaintSystem>();
		var renderer = o is null ? null : o.GameObject.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		var problem = painter is null || renderer is null ? "This has no model to paint on." : painter.ObjectPaintProblem( renderer );
		var row = parent.AddChild<Sandbox.UI.Panel>( "scenes-buttons" );
		System.Action paint = () => { PaintProp( o, renderer ); };
		var button = row.AddChild( new PicassoButton( "Paint it", "secondary", paint ) );
		button.SetEnabled( problem == "" && _editor.Picked.Count == 1, problem != "" ? problem : "Pick one prop to paint" );
		if ( o is not null && (o.PaintCode ?? "") != "" )
		{
			System.Action clear = () => { _editor.SetTextOn( o.Key, "Clear paint", "paint", "" ); };
			row.AddChild( new PicassoButton( "Clear paint", "ghost", clear ) );
		}
	}

	void PaintProp( PicassoSceneObject o, ModelRenderer renderer )
	{
		var painter = _scene.GetSystem<PicassoBodyPaintSystem>();
		var menus = _scene.GetSystem<PicassoMenuSystem>();
		if ( o is null || renderer is null || painter is null || menus is null ) return;
		var key = o.Key;
		var id = "scene-" + key;
		var editor = _editor;
		// Every stroke, edit, undo or clear goes to the host as the prop's paint (one undo step each in Scenes)
		System.Action<string> changed = code => { editor.SetTextOn( key, "Paint", "paint", code ?? "" ); };
		painter.PaintObject( renderer, id, PicassoScenesHost.NameOf( o ), o.PaintCode ?? "", changed );
		var menu = menus.OpenMenu();
		if ( menu is null ) return;
		menu.PickSection( "paint" );
		painter.IsolateObject( id );
	}

	void BuildCharacter( PicassoSceneObject o, PicassoSceneItem item )
	{
		var section = Section( "Character", true );
		var weapon = Choice( section, "Holding" );
		weapon.Add( "", "Nothing" );
		var weapons = PicassoSceneCatalog.Weapons();
		var weaponNames = PicassoSceneCatalog.WeaponNames();
		for ( int i = 0; i < weapons.Length; i++ ) weapon.Add( weapons[i], weaponNames[i] );
		weapon.Set( item.Weapon, false );
		System.Action<string> hold = path =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Weapon = path; };
			_editor.SetEach( "Weapon", change );
		};
		weapon.Changed = hold;

		var skins = _scene.GetSystem<PicassoWeaponSystem>();
		if ( item.Weapon != "" && skins is not null && skins.SkinCount( item.Weapon ) > 0 )
		{
			var skin = Choice( section, "Skin" );
			skin.Add( "", "Its own" );
			for ( int i = 0; i < skins.SkinCount( item.Weapon ); i++ ) skin.Add( i.ToString(), skins.SkinName( item.Weapon, i ) );
			skin.Set( "", false );
			var key = item.Weapon;
			System.Action<string> wear = value =>
			{
				var source = value == "" ? "" : skins.SkinSource( key, (int)PicassoSceneText.Whole( value, 0 ) );
				_editor.SetText( "Skin", "skin", source, "" );
			};
			skin.Changed = wear;
		}

		var animation = Choice( section, "Animation" );
		FillAnimations( animation );
		var current = (o.Animation ?? "").StartsWith( "emote:" ) ? o.Animation : "";
		animation.Set( current, false );
		System.Action<string> play = value => { Animate( value ); };
		animation.Changed = play;
		if ( item.AnimationName != "" ) section.AddChild( new Sandbox.UI.Label( "Playing " + item.AnimationName ) ).AddClass( "scenes-help" );
		if ( _editor.Picked.Count > 1 && (o.Animation ?? "") != "" )
		{
			// Characters picked together restart their animations on one beat (each keeps its own animation)
			var together = section.AddChild<Sandbox.UI.Panel>( "scenes-row-actions" );
			System.Action sync = () => { _editor.PlayTogether(); };
			together.AddChild( new PicassoButton( "Play together", "ghost", sync ) ).Tooltip = "Restarts every picked character's animation at the same moment, in step for everyone";
		}

		if ( item.Kind == PicassoSceneRules.Entity )
		{
			System.Action<bool> pause = on =>
			{
				System.Action<PicassoSceneItem> change = it => { it.Paused = on; };
				_editor.SetEach( on ? "Pause" : "Resume", change );
			};
			Switch( section, "Paused", item.Paused, "Stops its own behaviour: it stands where it is", pause );
		}
	}

	// Emotes and poses from the catalog, your saved poses and your animations
	void FillAnimations( PicassoDropdown list )
	{
		list.Add( "", "Its own" );
		var poses = _scene.GetSystem<PicassoPoseSystem>();
		if ( poses is not null )
		{
			foreach ( var emote in poses.Catalog.All ) list.Add( "emote:" + emote.Id, emote.Name );
			var saved = poses.Library;
			for ( int i = 0; saved is not null && i < saved.Poses.Count; i++ ) list.Add( "pose:" + i, saved.Poses[i].Name );
		}
		var animations = _scene.GetSystem<PicassoAnimationSystem>();
		if ( animations is not null )
			foreach ( var entry in animations.Saved ) list.Add( "anim:" + entry.Id, entry.Name );
	}

	/// <summary>Plays <paramref name="value"/> (a choice of <see cref="FillAnimations"/>) on the picked characters.</summary>
	public void Animate( string value )
	{
		var text = "";
		var name = "";
		var poses = _scene.GetSystem<PicassoPoseSystem>();
		if ( value.StartsWith( "emote:" ) && poses is not null )
		{
			var emote = poses.Catalog.Find( value.Substring( 6 ) );
			if ( emote is null ) return;
			text = value;
			name = emote.Name;
		}
		else if ( value.StartsWith( "pose:" ) && poses is not null )
		{
			var index = (int)PicassoSceneText.Whole( value.Substring( 5 ), -1 );
			if ( index < 0 || index >= poses.Library.Poses.Count ) return;
			var pose = poses.Library.Poses[index];
			text = "pose:" + Json.Serialize( pose );
			name = pose.Name;
		}
		else if ( value.StartsWith( "anim:" ) )
		{
			var animations = _scene.GetSystem<PicassoAnimationSystem>();
			if ( animations is null ) return;
			text = animations.CodeOf( value.Substring( 5 ) );
			foreach ( var entry in animations.Saved )
				if ( entry.Id == value.Substring( 5 ) ) name = entry.Name;
		}
		if ( !PicassoSceneRules.SafeAnimation( text ) )
		{
			PicassoToasts.Show( this, "This is too long to play on a character here.", "error", "", null );
			return;
		}
		_editor.SetText( name == "" ? "Stop animation" : "Play " + name, "anim", text, name );
	}

	void BuildLight( PicassoSceneItem item )
	{
		var light = Section( "Light", true );
		System.Action<string> colour = hex =>
		{
			System.Action<PicassoSceneItem> change = it => { it.LightColour = hex; };
			_editor.SetEach( "Light colour", change );
		};
		Swatch( light, "Colour", item.LightColour, colour );
		System.Action<float> bright = value =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Brightness = value; };
			_editor.SetEach( "Brightness", change );
		};
		Slider( light, "Brightness", 0f, 10f, item.Brightness, 2f, bright );
		System.Action<float> reach = value =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Radius = value; };
			_editor.SetEach( "Reach", change );
		};
		Slider( light, "Reach", 32f, 2000f, item.Radius, 400f, reach ).Unit = " in";
	}

	void BuildPaint( PicassoSceneItem item )
	{
		var section = Section( item.Kind == PicassoSceneRules.Sticker ? "Sticker" : "Paint", true );
		if ( item.Kind == PicassoSceneRules.Paint )
		{
			System.Action<string> colour = hex =>
			{
				System.Action<PicassoSceneItem> change = it => { it.Colour = hex; };
				_editor.SetEach( "Paint colour", change );
			};
			Swatch( section, "Colour", item.Colour, colour );
		}
		System.Action<float> size = value =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Size = value; };
			_editor.SetEach( "Size", change );
		};
		Slider( section, "Size", 1f, 128f, item.Size, item.Kind == PicassoSceneRules.Sticker ? 16f : 6f, size ).Unit = " in";
	}

	void BuildPhysics( PicassoSceneItem item )
	{
		var physics = Section( "Physics", true );
		System.Action<bool> freeze = on =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Frozen = on; };
			_editor.SetEach( on ? "Freeze" : "Unfreeze", change );
		};
		Switch( physics, "Frozen", item.Frozen, "Held still; the physgun lets it go, as in Sandbox", freeze );
		System.Action<bool> gravity = on =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Gravity = on; };
			_editor.SetEach( "Gravity", change );
		};
		Switch( physics, "Gravity", item.Gravity, "Falls when it isn't frozen", gravity );
		System.Action<bool> solid = on =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Solid = on; };
			_editor.SetEach( "Collision", change );
		};
		Switch( physics, "Collision", item.Solid, "Players and props bump into it", solid );
	}

	void BuildEffects( PicassoSceneObject o )
	{
		var section = Section( "Effects", false );
		// Effects put on it before (from code or an older Picasso) can still be taken off
		if ( (o.Effects ?? "") != "" )
		{
			var row = section.AddChild<Sandbox.UI.Panel>( "scenes-buttons" );
			System.Action none = () => { _editor.SetText( "No effects", "fx", "", "" ); };
			row.AddChild( new PicassoButton( "Remove effects", "ghost", none ) );
		}

		// Its own effects (a thruster's flame, a lamp's light: recolour, off, or a Picasso effect in their place) and its
		// behaviour ("When … then …"): WeaponRuntime's panel, saved in the thing's design
		if ( PicassoSceneRules.IsCharacter( o.Item().Kind ) ) return;
		System.Action<string> own = design =>
		{
			System.Action<PicassoSceneItem> change = it => { it.OwnFx = design; };
			_editor.SetEach( "Own effects", change );
		};
		section.AddChild( PicassoEffectsEntityPanel.For( o.GameObject, o.Item().OwnFx, own ) );
	}

	// Back to original (as it was before Picasso changed it), and "Use this look for every … I spawn" with its Clear
	// "Use for every one I spawn" (or Update default) and its Clear, at the end of the Look section
	void BuildDefault( Sandbox.UI.Panel parent, PicassoSceneObject o, PicassoSceneItem item )
	{
		var ident = PicassoScenesSystem.IdentOf( o );
		if ( _editor.Picked.Count != 1 || !PicassoSceneDefaults.SafeIdent( ident ) ) return;
		var row = parent.AddChild<Sandbox.UI.Panel>( "scenes-row-actions" );
		var what = PicassoSceneRules.CleanName( item.Name ) == "" ? "one" : item.Name;
		System.Action keep = () =>
		{
			var why = _system.UseAsDefault( o );
			PicassoToasts.Show( this, why == "" ? "Every " + what + " you spawn will look like this" : why, why == "" ? "info" : "error", "", null );
			Rebuild();
		};
		var use = row.AddChild( new PicassoButton( _system.HasDefault( ident ) ? "Update default" : "Use for every one I spawn", "ghost", keep ) );
		use.Tooltip = "Every " + what + " you spawn from now on gets this look";
		if ( !_system.HasDefault( ident ) ) return;
		System.Action clear = () =>
		{
			_system.ClearDefault( ident );
			PicassoToasts.Show( this, "New ones come out as made", "info", "", null );
			Rebuild();
		};
		row.AddChild( new PicassoIconButton( "clear", "Clear default", "", clear ) ).AddClass( "scenes-edge-right" );
	}

	void BuildCosmetics( PicassoSceneObject o )
	{
		// Only what it already wears (from code or a copy): moved with the gizmo or taken off
		var list = _system.View.CosmeticsOf( o.Key );
		if ( list is null || list.Count == 0 ) return;
		var section = Section( "Cosmetics", false );
		var dresser = _scene.GetSystem<PicassoDresserSystem>();
		for ( int i = 0; list is not null && i < list.Count; i++ )
		{
			int index = i;
			var row = section.AddChild<Sandbox.UI.Panel>( "scenes-cosmetic" );
			var label = row.AddChild( new Sandbox.UI.Label( NameOfItem( list[i].Item ) ) );
			label.AddClass( "scenes-row-name" );
			PicassoText.Clip( label );
			System.Action move = () => { _editor.Cosmetic = index; };
			row.AddChild( new PicassoIconButton( "select", "Move it with the gizmo", "G", move ) );
			System.Action off = () =>
			{
				var now = _system.View.CosmeticsOf( o.Key );
				if ( now is null || index >= now.Count ) return;
				var copy = new List<PicassoCosmetic>( now );
				copy.RemoveAt( index );
				_editor.Cosmetic = -1;
				_system.View.ShowCosmetics( o.Key, copy );
				_editor.SendCosmetics( "Take off a cosmetic" );
			};
			row.AddChild( new PicassoIconButton( "take-off", "Take it off", "", off ) );
		}
	}

	static string NameOfItem( string path )
	{
		var name = path ?? "";
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		var dot = name.IndexOf( '.' );
		if ( dot > 0 ) name = name.Substring( 0, dot );
		return name.Replace( '_', ' ' );
	}

	void BuildAdvanced( PicassoSceneObject o, PicassoSceneItem item )
	{
		var section = Section( "Advanced", false );
		var row = section.AddChild<Sandbox.UI.Panel>( "scenes-buttons" );
		System.Action straight = () =>
		{
			System.Action<PicassoSceneItem> change = it =>
			{
				it.Pitch = 0f;
				it.Roll = 0f;
			};
			Move( "Straighten", change );
		};
		row.AddChild( new PicassoButton( "Straighten", "ghost", straight ) );
		System.Action size = () =>
		{
			System.Action<PicassoSceneItem> change = it => { it.Scale = 1f; };
			Move( "Original size", change );
		};
		row.AddChild( new PicassoButton( "Original size", "ghost", size ) );
		System.Action drop = () =>
		{
			System.Action<PicassoSceneItem> change = it =>
			{
				var from = new Vector3( it.X, it.Y, it.Z + 4f );
				var trace = _scene.Trace.Ray( from, from + Vector3.Down * 4000f ).Run();
				if ( trace.Hit ) it.Z = trace.HitPosition.z;
			};
			Move( "Drop to the ground", change );
		};
		row.AddChild( new PicassoButton( "Drop to the ground", "ghost", drop ) );
		var mine = PicassoSceneAccess.MayPin( o.Owner, _system.Me, _system.Unlimited ) || PicassoSceneAccess.MayPin( o.Maker, _system.Me, _system.Unlimited );
		System.Action<bool> pin = on => { Pin( on ); };
		var toggle = Switch( section, "Locked", o.Pinned, "Only you (and the host) can move or change it", pin );
		toggle.SetClass( "disabled", !mine );
	}

	// Moves each picked object by changing its record's place (one undo step)
	void Move( string label, System.Action<PicassoSceneItem> change )
	{
		for ( int i = 0; i < _editor.Picked.Count; i++ )
		{
			var key = _editor.Picked[i];
			if ( key.StartsWith( "map:" ) ) continue;
			var item = PicassoSceneText.ReadItem( _editor.RecordOf( key ) );
			change.Invoke( item );
			System.Action<string> told = answer => { _editor.Good( answer ); };
			_system.Send( "op=move;id=" + PicassoSceneText.Escape( key ) + ";item=" + PicassoSceneText.Escape( PicassoSceneText.WriteItem( item, false ) ) + ";", told );
		}
	}

	void Pin( bool on )
	{
		for ( int i = 0; i < _editor.Picked.Count; i++ )
		{
			System.Action<string> told = answer => { _editor.Good( answer ); };
			_system.Send( "op=pin;id=" + PicassoSceneText.Escape( _editor.Picked[i] ) + ";v=" + (on ? "1" : "0") + ";", told );
		}
	}

	void OpenCode( PicassoSceneObject o )
	{
		var menus = _scene.GetSystem<PicassoMenuSystem>();
		var menu = menus is null ? null : menus.OpenMenu();
		if ( menu is null ) return;
		var key = o.Key;
		var editor = _editor;
		System.Func<PicassoCodeWindowPanel> make = () => new PicassoSceneCodePanel( _scene, key, editor );
		menu.OpenCodePanel( make );
	}

	// ---- The World: one of the map's own objects

	void BuildMap( string key )
	{
		var go = _system.World.ObjectOf( key );
		var edit = PicassoSceneMapEdit.Read( _editor.RecordOf( "map:" + key ) );
		var head = AddChild<Sandbox.UI.Panel>( "scenes-head" );
		head.AddChild( new Sandbox.UI.Label( go is null ? "Map object" : go.Name ) ).AddClass( "scenes-title" );
		head.AddChild( new Sandbox.UI.Label( "Part of the map. Changes are kept in the World." ) ).AddClass( "scenes-sub" );
		var section = Section( "Map object", true );
		System.Action<bool> hide = on => { MapEdit( key, "Hide", e => { e.Hidden = on; } ); };
		Switch( section, "Hidden", edit.Hidden, "Hidden for everyone on this server", hide );
		System.Action<string> tint = hex => { MapEdit( key, "Tint", e => { e.Tint = hex; } ); };
		Swatch( section, "Tint", edit.Tint, tint );
		if ( go is not null && go.Components.Get<ModelRenderer>() is not null )
		{
			System.Action<string> finish = code => { MapEdit( key, "Finish", e => { e.Finish = code; } ); };
			FinishRow( section, edit.Finish, finish );
		}
		if ( go is not null && go.Components.Get<Light>() is not null )
		{
			System.Action<bool> lit = on => { MapEdit( key, "Light", e => { e.LightOn = on; } ); };
			Switch( section, "Light on", edit.LightOn, "Switches the map's light", lit );
			System.Action<string> colour = hex => { MapEdit( key, "Light colour", e => { e.LightColour = hex; } ); };
			Swatch( section, "Light colour", edit.LightColour, colour );
		}
		var footer = AddChild<Sandbox.UI.Panel>( "scenes-footer" );
		System.Action back = () =>
		{
			var fresh = new PicassoSceneMapEdit();
			fresh.Key = key;
			fresh.Name = edit.Name;
			_editor.SendMap( fresh.Write() );
		};
		footer.AddChild( new PicassoButton( "Put back as the map had it", "secondary", back ) );
	}

	void MapEdit( string key, string label, System.Action<PicassoSceneMapEdit> change )
	{
		var edit = PicassoSceneMapEdit.Read( _editor.RecordOf( "map:" + key ) );
		if ( edit is null ) return;
		change.Invoke( edit );
		_editor.SendMap( edit.Write() );
	}

	// ---- Context menu rows for the picks

	public void MenuRows( PicassoContextMenu menu )
	{
		var o = First();
		if ( o is null ) return;
		var item = o.Item();
		System.Action freeze = () =>
		{
			var on = !item.Frozen;
			System.Action<PicassoSceneItem> change = it => { it.Frozen = on; };
			_editor.SetEach( on ? "Freeze" : "Unfreeze", change );
		};
		menu.Add( "pin", item.Frozen ? "Unfreeze" : "Freeze", "", true, "", freeze );
		System.Action back = () => { _editor.BackToOriginal(); };
		menu.Add( "restore", "Back to original", "", PicassoScenesSystem.IsChanged( o ), "It is as it was made", back );
		System.Action pin = () => { Pin( !o.Pinned ); };
		menu.Add( o.Pinned ? "unlock" : "lock", o.Pinned ? "Unlock" : "Lock", "", true, "", pin );
		if ( !PicassoSceneRules.IsCharacter( item.Kind ) && item.Kind != PicassoSceneRules.Entity ) return;
		System.Action<PicassoContextMenu> animations = FillAnimationRows;
		menu.AddSubmenu( "play", "Play animation", animations );
	}

	void FillAnimationRows( PicassoContextMenu sub )
	{
		System.Action stop = () => { Animate( "" ); };
		sub.Add( "pause", "Its own", "", true, "", stop );
		var poses = _scene.GetSystem<PicassoPoseSystem>();
		if ( poses is not null )
		{
			foreach ( var emote in poses.Catalog.All )
			{
				string id = "emote:" + emote.Id;
				System.Action play = () => { Animate( id ); };
				sub.Add( "play", emote.Name, "", true, "", play );
			}
		}
		var animations = _scene.GetSystem<PicassoAnimationSystem>();
		if ( animations is null ) return;
		foreach ( var entry in animations.Saved )
		{
			string id = "anim:" + entry.Id;
			System.Action play = () => { Animate( id ); };
			sub.Add( "play", entry.Name, "", true, "", play );
		}
	}

	// ---- Looks

	/// <summary>How you look now, as a character's look (the network's sections: look, cosmetics, paint, effects).</summary>
	/// <summary>
	/// Your look, clothes and paint as a character's look. Your worn effects only with <paramref name="effects"/>: a
	/// character dressed like you used to copy them too, and one kept in the World showed your effects a second time
	/// (floating alone when its body didn't load).
	/// </summary>
	public static string MyLook( Scene scene, bool effects )
	{
		var appearance = scene.GetSystem<PicassoAppearanceSystem>();
		if ( appearance is null ) return "";
		var look = appearance.Export( PicassoAppearanceSystem.LookSection ) ?? "";
		var cosmetics = appearance.Export( PicassoAppearanceSystem.CosmeticsSection ) ?? "";
		var paint = appearance.Export( PicassoAppearanceSystem.PaintSection ) ?? "";
		var worn = effects ? appearance.Export( PicassoAppearanceSystem.EffectsSection ) ?? "" : "";
		return Pack( look, cosmetics, paint, worn, MyHead( scene ) );
	}

	/// <summary>Your body as a character's source ("npc:" and its model; the citizen when yours can't be placed).</summary>
	public static string MySource( Scene scene )
	{
		var watch = scene.GetSystem<PicassoCharacterWatch>();
		var body = watch is null ? null : watch.Body;
		var path = body is not null && body.Model is not null ? body.Model.ResourcePath ?? "" : "";
		if ( !PicassoSceneRules.SafePath( path, ".vmdl" ) ) path = PicassoSceneCatalog.Citizen;
		return "npc:" + path;
	}

	/// <summary><paramref name="look"/> (a character's packed look) with your worn effects put in, or taken out.</summary>
	public static string WithMyEffects( Scene scene, string look, bool on )
	{
		var f = PicassoSceneText.Fields( look ?? "" );
		var appearance = scene.GetSystem<PicassoAppearanceSystem>();
		var effects = on && appearance is not null ? appearance.Export( PicassoAppearanceSystem.EffectsSection ) ?? "" : "";
		return Pack( PicassoSceneText.Get( f, "look" ), PicassoSceneText.Get( f, "cos" ), PicassoSceneText.Get( f, "paint" ), effects, PicassoSceneText.Get( f, "head" ) );
	}

	/// <summary>
	/// The head your body shows (its Head body group's choice, which your avatar picks; "" for none). A character
	/// dressed like you wears it too: body paint is made for one head, and the default head shows none of it.
	/// </summary>
	public static string MyHead( Scene scene )
	{
		var watch = scene.GetSystem<PicassoCharacterWatch>();
		return watch is null ? "" : PicassoScenesView.HeadOf( watch.Body );
	}

	static string Pack( string look, string cosmetics, string paint, string effects, string head )
	{
		if ( paint.Length > PicassoSceneRules.MostLookSection ) paint = "";
		var worn = "look=" + PicassoSceneText.Escape( look ) + ";cos=" + PicassoSceneText.Escape( cosmetics ) + ";head=" + PicassoSceneText.Escape( head ) + ";";
		var text = worn + "paint=" + PicassoSceneText.Escape( paint ) + ";fx=" + PicassoSceneText.Escape( effects ) + ";";
		return text.Length <= PicassoSceneRules.MostLook ? text : worn;
	}

	// A saved loadout as a character's look: its sections given the character they were made on
	static string LoadoutLook( PicassoLoadoutSystem loadouts, string id )
	{
		PicassoLoadout found = null;
		foreach ( var loadout in loadouts.Loadouts )
			if ( loadout.Id == id ) found = loadout;
		if ( found is null ) return "";
		var character = Json.Serialize( found.Character ?? "" );
		var look = found.Section( "look" );
		var cosmetics = found.Section( "cosmetics" );
		var lookText = look.StartsWith( "{" ) ? "{\"Character\":" + character + ",\"Look\":" + look + "}" : "";
		var cosmeticsText = cosmetics.StartsWith( "{" ) && cosmetics.Length > 2 ? "{\"Character\":" + character + "," + cosmetics.Substring( 1 ) : "";
		return Pack( lookText, cosmeticsText, found.Section( "paint" ), found.Section( "effects" ), "" );
	}
}
