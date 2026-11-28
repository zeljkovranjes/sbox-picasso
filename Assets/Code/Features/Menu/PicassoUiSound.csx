/// <summary>
/// The menu's sounds, off by default (Menu settings → Sound, kept in <c>picasso/ui.json</c> as "sound/on" and
/// "sound/volume"): a very quiet room tone while the menu is open, a soft tick when the mouse comes onto something
/// you can click, a click when you click it, and <see cref="Confirm"/> (a click and a light chime) for saves,
/// publishes and approvals. All sounds are Picasso's own (Assets/sounds/picasso, made by Tools/PicassoAtmosphere). Every
/// call is a no-op while sound is off, and none allocates. The one instance lives on <see cref="PicassoMenuSystem.UiSound"/>.
/// </summary>
public sealed class PicassoUiSound
{
	const string RoomTone = "sounds/picasso/room_tone.sound";
	const string HoverSound = "sounds/picasso/ui_hover.sound";
	const string SelectSound = "sounds/picasso/ui_select.sound";
	const string ConfirmSound = "sounds/picasso/ui_confirm.sound";
	// The room tone's file is this long; a fresh copy fades in over the old one before it ends
	const float RoomSeconds = 16f;
	const string OnKey = "sound/on";
	const string VolumeKey = "sound/volume";
	const int DefaultVolume = 60;

	PicassoUiSoundSettings _settings = new PicassoUiSoundSettings();
	SoundHandle _room;
	float _roomStarted;
	bool _roomWanted;
	float _hoveredAt = -10f;
	// What was last pointed at (its hash; 0 for nothing you can click), so moving over a button's own parts ticks once
	int _pointed;

	/// <summary>Whether sound is on (off by default).</summary>
	public static bool IsOn() => PicassoUiMemory.GetFlag( OnKey, false );

	static bool On( PicassoUiMemory memory ) => memory.ReadFlag( OnKey, false );

	static float VolumeOf( PicassoUiMemory memory ) => Math.Clamp( memory.ReadNumber( VolumeKey, DefaultVolume ), 0, 100 ) / 100f;

	/// <summary>Turns sound on or off (saved); off stops the room tone at once.</summary>
	public static void SetOn( bool on )
	{
		PicassoUiMemory.SetFlag( OnKey, on );
		var system = PicassoMenuSystem.Current();
		if ( !on && system is not null ) system.UiSound.StopRoom( 0.3f );
	}

	/// <summary>Your volume, 0–1 (saved as a percentage).</summary>
	public static float Volume() => Math.Clamp( PicassoUiMemory.GetNumber( VolumeKey, DefaultVolume ), 0, 100 ) / 100f;

	/// <summary>Sets your volume, 0–1 (saved).</summary>
	public static void SetVolume( float volume ) => PicassoUiMemory.SetNumber( VolumeKey, (int)MathF.Round( Math.Clamp( volume, 0f, 1f ) * 100f ) );

	/// <summary>Uses <paramref name="settings"/> for each sound's own volume (the menu, when it opens).</summary>
	public static void Use( PicassoUiSoundSettings settings )
	{
		var system = PicassoMenuSystem.Current();
		if ( settings is not null && system is not null ) system.UiSound._settings = settings;
	}

	/// <summary>A soft tick: the mouse came onto something you can click.</summary>
	public static void Hover()
	{
		var system = PicassoMenuSystem.Current();
		if ( system is not null ) system.UiSound.Tick( system.UiMemory );
	}

	void Tick( PicassoUiMemory memory )
	{
		if ( !On( memory ) || RealTime.Now - _hoveredAt < _settings.HoverGapSeconds ) return;
		_hoveredAt = RealTime.Now;
		Play( HoverSound, _settings.Hover, memory );
	}

	/// <summary>A click: something was picked or pressed.</summary>
	public static void Select()
	{
		var system = PicassoMenuSystem.Current();
		if ( system is not null && On( system.UiMemory ) ) Play( SelectSound, system.UiSound._settings.Select, system.UiMemory );
	}

	/// <summary>A click and a light chime: something was saved, published or approved.</summary>
	public static void Confirm()
	{
		var system = PicassoMenuSystem.Current();
		if ( system is not null && On( system.UiMemory ) ) Play( ConfirmSound, system.UiSound._settings.Confirm, system.UiMemory );
	}

	/// <summary>The mouse came onto <paramref name="target"/> (a hover anywhere in the menu): a tick when it is onto something new you can click.</summary>
	public static void Pointed( Sandbox.UI.Panel target )
	{
		var system = PicassoMenuSystem.Current();
		if ( system is null || !On( system.UiMemory ) ) return;
		var clickable = Clickable( target );
		var id = clickable is null ? 0 : clickable.GetHashCode();
		var sound = system.UiSound;
		if ( id == sound._pointed ) return;
		sound._pointed = id;
		if ( id != 0 ) sound.Tick( system.UiMemory );
	}

	/// <summary>A click on <paramref name="target"/> anywhere in the menu: a click sound when it is something you can click.</summary>
	public static void Clicked( Sandbox.UI.Panel target )
	{
		if ( IsOn() && Clickable( target ) is not null ) Select();
	}

	// The nearest panel from here up that shows the pointing hand: a button, a row, a tab
	static Sandbox.UI.Panel Clickable( Sandbox.UI.Panel panel )
	{
		var p = panel;
		while ( p is not null )
		{
			var style = p.ComputedStyle;
			if ( style is not null && style.Cursor == "pointer" ) return p;
			p = p.Parent;
		}
		return null;
	}

	/// <summary>Starts (<paramref name="open"/>) or fades out the room tone, once (the menu closing).</summary>
	public static void Room( bool open )
	{
		var system = PicassoMenuSystem.Current();
		if ( system is not null ) system.UiSound.Keep( open, system.UiMemory );
	}

	/// <summary>Starts (<paramref name="open"/>) or fades out the room tone; the menu calls it every frame while open.</summary>
	public void Keep( bool open, PicassoUiMemory memory ) => KeepRoom( open && On( memory ), memory );

	static void Play( string sound, float volume, PicassoUiMemory memory )
	{
		var handle = Sound.Play( sound );
		if ( handle is not null ) handle.Volume = volume * VolumeOf( memory );
	}

	void KeepRoom( bool wanted, PicassoUiMemory memory )
	{
		if ( !wanted )
		{
			if ( _roomWanted ) StopRoom( _settings.RoomFadeSeconds );
			_roomWanted = false;
			return;
		}

		var fade = _settings.RoomFadeSeconds;
		var playing = _room is not null && _room.IsValid() && _room.IsPlaying;
		// A fresh copy fades in over the old one as it nears its end: the tone never stops (the file loops seamlessly)
		if ( !_roomWanted || !playing || RealTime.Now - _roomStarted > RoomSeconds - fade )
		{
			if ( playing ) _room.Stop( fade );
			_room = Sound.Play( RoomTone, fade );
			_roomStarted = RealTime.Now;
		}
		_roomWanted = true;
		if ( _room is not null && _room.IsValid() ) _room.Volume = _settings.Room * VolumeOf( memory );
	}

	void StopRoom( float fade )
	{
		if ( _room is not null && _room.IsValid() ) _room.Stop( fade );
		_room = null;
		_roomWanted = false;
	}
}
