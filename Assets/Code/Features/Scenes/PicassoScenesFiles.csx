/// <summary>
/// Saving and loading, on this computer only (a modal): save the scene you work in under its name; each saved scene
/// loads into a new scene of yours where you are looking ("Load here") or, on the map it was made on, where it was
/// ("Load where it was"); the host also saves and loads the World (the map's own changes and its objects, this map
/// only; loading one replaces the World there is, which is saved first so it can be loaded back). A deleted file can
/// be brought back from its toast.
/// </summary>
public sealed class PicassoScenesFiles : Sandbox.UI.Panel
{
	PicassoScenesSystem _system;
	PicassoScenesPage _page;
	PicassoModal _modal;
	PicassoSceneStore _store = new PicassoSceneStore();
	PicassoTextField _name;
	Sandbox.UI.Panel _list;

	public static void Open( Sandbox.UI.Panel anyPanel, PicassoScenesSystem system, PicassoScenesPage page )
	{
		var modal = PicassoModal.Open( anyPanel, "M", "Scenes", "Kept on this computer only, never uploaded" );
		modal.Body.AddChild( new PicassoScenesFiles( system, page, modal ) );
	}

	public PicassoScenesFiles( PicassoScenesSystem system, PicassoScenesPage page, PicassoModal modal )
	{
		_system = system;
		_page = page;
		_modal = modal;
		StyleSheet.Load( "/Code/Features/Scenes/PicassoScenes.scss" );
		AddClass( "scenes-files" );
		var share = system.Shares.Find( system.Working );
		var world = share is not null && share.Id == PicassoScenesHost.WorldId;
		var row = AddChild<Sandbox.UI.Panel>( "scenes-save-row" );
		_name = row.AddChild( new PicassoTextField() );
		_name.AddClass( "picasso-field" );
		_name.MaxLength = PicassoSceneRules.MostName;
		_name.Text = world ? PicassoScenesWorld.MapName( system.Scene ) : share is null ? "My scene" : share.Name;
		_name.Placeholder = "Name";
		_list = AddChild<Sandbox.UI.Panel>( "scenes-file-list picasso-scroll" );
		Fill();
		System.Action save = Save;
		var button = modal.AddAction( world ? "Save the World" : "Save scene", "primary", save );
		button.SetEnabled( share is not null && (!world || system.IsHost), share is null ? "Pick a scene first" : "Only the server owner saves the World" );
	}

	void Fill()
	{
		_list.DeleteChildren( true );
		var names = _store.Names( false );
		_list.AddChild( new Sandbox.UI.Label( "Scenes" ) ).AddClass( "scenes-label" );
		if ( names.Count == 0 ) _list.AddChild( new Sandbox.UI.Label( "No saved scenes yet. Save the one you work in to keep it." ) ).AddClass( "scenes-help" );
		for ( int i = 0; i < names.Count; i++ ) Row( names[i], false );
		if ( !_system.IsHost ) return;
		var worlds = _store.Names( true );
		_list.AddChild( new Sandbox.UI.Label( "Worlds" ) ).AddClass( "scenes-label" );
		if ( worlds.Count == 0 ) _list.AddChild( new Sandbox.UI.Label( "No saved Worlds. A World keeps your changes to this map itself." ) ).AddClass( "scenes-help" );
		for ( int i = 0; i < worlds.Count; i++ ) Row( worlds[i], true );
	}

	void Row( string name, bool world )
	{
		var read = _store.Read( name, world );
		var row = _list.AddChild<Sandbox.UI.Panel>( "scenes-file" );
		var words = row.AddChild<Sandbox.UI.Panel>( "scenes-file-words" );
		var title = words.AddChild( new Sandbox.UI.Label( read.File is null ? name : read.File.Name == "" ? name : read.File.Name ) );
		title.AddClass( "scenes-row-name" );
		PicassoText.Clip( title );
		var map = PicassoScenesWorld.MapName( _system.Scene );
		var here = read.File is not null && read.File.Map == map;
		var about = read.File is null ? read.Problem : read.File.Items.Count + " objects" + (read.File.Map == "" ? "" : ", made on " + read.File.Map);
		var line = words.AddChild( new Sandbox.UI.Label( about ) );
		line.AddClass( "scenes-sub" );
		PicassoText.Clip( line );
		if ( read.File is not null )
		{
			var file = read.File;
			if ( world )
			{
				System.Action replace = () => { LoadWorld( file ); };
				var button = row.AddChild( new PicassoButton( "Replace the World", "secondary", replace ) );
				button.SetEnabled( here, "Made on another map" );
			}
			else
			{
				System.Action there = () => { _page.Load( file, new Vector3( file.X, file.Y, file.Z ), file.Yaw ); Done(); };
				var at = row.AddChild( new PicassoButton( "Where it was", "ghost", there ) );
				at.SetEnabled( here, "Made on another map" );
				System.Action load = () => { LoadHere( file ); };
				row.AddChild( new PicassoButton( "Load here", "secondary", load ) );
			}
		}
		System.Action delete = () => { Delete( name, world ); };
		row.AddChild( new PicassoIconButton( "delete", "Delete this file", "", delete ) );
	}

	void LoadHere( PicassoSceneFile file )
	{
		var camera = _system.Scene.Camera;
		if ( camera is null ) return;
		var from = camera.WorldPosition;
		var trace = _system.Scene.Trace.Ray( from, from + camera.WorldRotation.Forward * 600f ).Run();
		var spot = trace.Hit ? trace.HitPosition : from + camera.WorldRotation.Forward * 200f;
		_page.Load( file, spot, camera.WorldRotation.Angles().yaw );
		Done();
	}

	void LoadWorld( PicassoSceneFile file )
	{
		// The World there is now is saved first, so it can be loaded back
		var backup = Build( PicassoScenesHost.WorldId, PicassoScenesWorld.MapName( _system.Scene ) + " before " + System.DateTime.Now.ToString( "yyyy-MM-dd HH-mm" ), true );
		if ( backup.Items.Count > 0 || backup.Edits.All.Count > 0 ) _store.Write( backup, true );
		_page.LoadWorld( file );
		Done();
	}

	/// <summary>Saves the scene you work in under the name typed (the modal's primary action).</summary>
	public void Save()
	{
		var share = _system.Shares.Find( _system.Working );
		if ( share is null ) return;
		var world = share.Id == PicassoScenesHost.WorldId;
		var name = PicassoSceneRules.CleanName( _name.Text );
		if ( name == "" ) name = world ? PicassoScenesWorld.MapName( _system.Scene ) : share.Name;
		var file = Build( share.Id, name, world );
		var error = _store.Write( file, world );
		if ( error != "" )
		{
			PicassoToasts.Show( this, error, "error", "", null );
			return;
		}
		PicassoMotion.Sweep( this );
		PicassoUiSound.Confirm();
		PicassoToasts.Show( this, "Saved " + name + " on this computer", "ok", "", null );
		Fill();
	}

	// The scene's objects (heavy texts too) around their middle; a World keeps the map's changes and stays where it is
	PicassoSceneFile Build( string sceneId, string name, bool world )
	{
		var file = new PicassoSceneFile();
		file.Name = name;
		file.Map = PicassoScenesWorld.MapName( _system.Scene );
		file.IsWorld = world;
		file.Created = System.DateTime.UtcNow.Ticks;
		file.Updated = file.Created;
		var items = new List<PicassoSceneItem>();
		var middle = Vector3.Zero;
		var lowest = float.MaxValue;
		var objects = _system.Objects;
		for ( int i = 0; i < objects.Count; i++ )
		{
			var o = objects[i];
			if ( !o.IsValid() || o.SceneId != sceneId ) continue;
			var item = PicassoSceneText.ReadItem( PicassoScenesHost.FullRecord( o ) );
			if ( PicassoSceneRules.Clean( item ) != "" ) continue;
			items.Add( item );
			middle += new Vector3( item.X, item.Y, 0f );
			lowest = MathF.Min( lowest, item.Z );
		}
		if ( world )
		{
			file.Edits = PicassoSceneMapEdits.Read( _system.World.Edits.Write() );
			middle = Vector3.Zero;
		}
		else if ( items.Count > 0 ) middle = new Vector3( middle.x / items.Count, middle.y / items.Count, lowest );
		file.X = middle.x;
		file.Y = middle.y;
		file.Z = middle.z;
		for ( int i = 0; i < items.Count; i++ )
		{
			items[i].X -= middle.x;
			items[i].Y -= middle.y;
			items[i].Z -= middle.z;
		}
		file.Items = items;
		return file;
	}

	void Delete( string name, bool world )
	{
		var text = _store.Text( name, world );
		_store.Delete( name, world );
		Fill();
		System.Action undo = () =>
		{
			_store.WriteText( name, text, world );
			if ( _list is not null && _list.IsValid() ) Fill();
		};
		PicassoToasts.Show( this, "Deleted " + name, "info", "Undo", undo );
	}

	void Done()
	{
		_modal.Close();
	}
}
