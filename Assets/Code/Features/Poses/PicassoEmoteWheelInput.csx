/// <summary>
/// The emote wheel's key in play (H until changed, see <see cref="PicassoPosePrefs.WheelKey"/>): held, the wheel opens
/// (<see cref="PicassoEmoteWheel"/>) and the mouse picks a slot by direction while looking around pauses; released, the
/// picked slot plays. A quick tap with nothing picked stops what plays, or plays the last emote again. Keys typed into
/// a text field (chat, the menu) never reach it.
/// </summary>
public sealed class PicassoEmoteWheelInput
{
	// Mouse travel (pixels) before a direction counts, and the tap's longest hold
	const float DeadZone = 40f;
	const float TapSeconds = 0.25f;

	bool _open;
	float _openedAt;
	Vector2 _travel;
	int _picked = -1;
	string _last = "";
	bool _lookWas;
	PlayerController _player;

	/// <summary>The slot picked now (-1 for none), for the wheel panel.</summary>
	public int Picked => _picked;

	public bool IsOpen => _open;

	/// <summary>Call every frame in play.</summary>
	public void Follow( PicassoPoseSystem poses )
	{
		var key = poses.Prefs.WheelKey;
		if ( key == "" ) return;
		if ( !_open && Input.Keyboard.Pressed( key ) )
		{
			Open( poses );
			return;
		}
		if ( !_open ) return;

		_travel += Input.MouseDelta;
		_picked = _travel.Length < DeadZone ? -1 : SlotOf( _travel );
		if ( Input.Keyboard.Down( key ) ) return;
		Close( poses );
	}

	void Open( PicassoPoseSystem poses )
	{
		_open = true;
		_openedAt = RealTime.Now;
		_travel = Vector2.Zero;
		_picked = -1;
		_player = poses.Scene.GetSystem<PicassoCharacterWatch>().Player;
		if ( _player.IsValid() )
		{
			_lookWas = _player.UseLookControls;
			_player.UseLookControls = false;
		}
		PicassoEmoteWheel.Show( poses.Scene, true );
	}

	void Close( PicassoPoseSystem poses )
	{
		_open = false;
		PicassoEmoteWheel.Show( poses.Scene, false );
		if ( _player.IsValid() ) _player.UseLookControls = _lookWas;
		_player = null;

		var id = _picked >= 0 ? poses.Prefs.Wheel[_picked] : "";
		if ( id == "" && RealTime.Now - _openedAt <= TapSeconds )
		{
			if ( poses.State.IsActive ) poses.Stop();
			else if ( _last != "" ) PlaySlot( poses, _last );
			return;
		}
		if ( id == "" ) return;
		_last = id;
		PlaySlot( poses, id );
	}

	/// <summary>Plays a wheel slot's id: a catalog emote or pose, or "my:&lt;name&gt;" a saved pose.</summary>
	public static void PlaySlot( PicassoPoseSystem poses, string id )
	{
		var saved = PicassoPosePrefs.SavedName( id );
		if ( saved == "" )
		{
			poses.Play( id );
			return;
		}
		var at = poses.Library.IndexOf( saved );
		if ( at >= 0 ) poses.UsePose( poses.Library.Poses[at] );
	}

	// Slot 0 is straight up, then clockwise every 45 degrees (screen y grows downwards)
	static int SlotOf( Vector2 travel )
	{
		var degrees = MathF.Atan2( travel.x, -travel.y ) * 180f / MathF.PI;
		if ( degrees < 0f ) degrees += 360f;
		return (int)MathF.Floor( (degrees + 22.5f) / 45f ) % PicassoPosePrefs.WheelSlots;
	}
}
