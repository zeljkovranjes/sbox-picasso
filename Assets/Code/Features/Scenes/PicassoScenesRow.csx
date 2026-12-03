/// <summary>
/// One object in the Scenes outliner: its kind's icon, its name, and who is editing it now (their name in their colour)
/// or a lock when its owner locked it. A click picks it (Ctrl adds), a double click frames it.
/// </summary>
public sealed class PicassoScenesRow : Sandbox.UI.Panel
{
	PicassoSceneObject _object;
	PicassoScenesSystem _system;
	PicassoScenesEditor _editor;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _holder;
	int _revision = -1;
	string _lockShown = "?";
	bool _pickedShown;

	public PicassoScenesRow( PicassoSceneObject o, PicassoScenesSystem system, PicassoScenesEditor editor )
	{
		_object = o;
		_system = system;
		_editor = editor;
		AddClass( "scenes-row" );
		var kind = PicassoSceneText.Get( PicassoSceneText.Fields( o.Record ), "k" );
		PicassoIcons.Add( this, IconOf( kind ) );
		_name = AddChild( new Sandbox.UI.Label( "" ) );
		_name.AddClass( "scenes-row-name" );
		PicassoText.Clip( _name );
		_holder = AddChild( new Sandbox.UI.Label( "" ) );
		_holder.AddClass( "scenes-row-holder" );
		System.Action click = Click;
		AddEventListener( "onclick", click );
		System.Action twice = () =>
		{
			_editor.Pick( _object.Key, false );
			_editor.FramePicked();
		};
		AddEventListener( "ondoubleclick", twice );
	}

	public static string IconOf( string kind )
	{
		if ( kind == PicassoSceneRules.Npc || kind == PicassoSceneRules.Entity || kind == PicassoSceneRules.Ragdoll ) return "person";
		if ( kind == PicassoSceneRules.Light ) return "glow";
		if ( kind == PicassoSceneRules.Paint ) return "brush";
		if ( kind == PicassoSceneRules.Sticker ) return "sticker";
		return "prop";
	}

	void Click()
	{
		if ( !_object.IsValid() ) return;
		var add = Input.Keyboard.Down( "ctrl" ) || Input.Keyboard.Down( "shift" );
		_editor.Pick( _object.Key, add );
	}

	public override void Tick()
	{
		base.Tick();
		if ( !_object.IsValid() ) return;
		if ( _object.Revision != _revision )
		{
			_revision = _object.Revision;
			_name.Text = PicassoScenesHost.NameOf( _object );
		}
		var lockText = _object.LockedBy != "" && _object.LockedBy != _system.Me ? _object.LockedName : _object.Pinned ? "Locked" : "";
		if ( lockText != _lockShown )
		{
			_lockShown = lockText;
			_holder.Text = lockText;
			_holder.Style.FontColor = _object.LockedBy != "" && _object.LockedBy != _system.Me ? _system.Presence.ColourOf( _object.LockedBy ) : (Color?)null;
		}
		var picked = _editor.Picked.Contains( _object.Key );
		if ( picked != _pickedShown )
		{
			_pickedShown = picked;
			SetClass( "picked", picked );
		}
	}
}
