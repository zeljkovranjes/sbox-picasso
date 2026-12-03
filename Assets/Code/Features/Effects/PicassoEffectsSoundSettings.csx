/// <summary>
/// "Effect sounds" in the menu settings: how loud everyone's effects play for you, the scene's objects, and each other
/// player in the server (their volume, and an on switch: off mutes them), remembered by Steam id in
/// <see cref="PicassoEffectsSoundVolumes"/>. Built when the settings open (the players there then).
/// </summary>
public sealed class PicassoEffectsSoundSettings : Sandbox.UI.Panel
{
	public PicassoEffectsSoundSettings()
	{
		AddClass( "fx-sound-settings" );
		StyleSheet.Load( "/Code/Features/Effects/PicassoEffectsSound.scss" );
		AddChild( new Sandbox.UI.Label( "Effect sounds" ) ).AddClass( "popover-title" );

		var everyoneRow = AddChild( new PicassoPropertyRow( "Everyone", "fx-sound-everyone" ) );
		everyoneRow.SetTip( "How loud other players' effects play for you" );
		var everyone = Volume( everyoneRow, PicassoEffectsSoundVolumes.Everyone() );
		System.Action<float> setEveryone = value => PicassoEffectsSoundVolumes.SetEveryone( value / 100f );
		everyone.Changed = setEveryone;

		// Everyone else in a list of its own that scrolls past a few rows (a full server keeps the settings on screen)
		var list = AddChild<Sandbox.UI.Panel>( "fx-sound-list" );
		list.AddClass( "picasso-scroll" );
		Who( list, "Scene objects", PicassoEffectsSoundVolumes.Objects, "Sounds from scripts on props in scenes" );

		var shown = 0;
		foreach ( var connection in Connection.All )
		{
			if ( connection is null || Connection.Local is not null && connection.Id == Connection.Local.Id ) continue;
			Who( list, connection.DisplayName ?? "", connection.SteamId.ToString(), "Their effects' sounds. Off mutes them" );
			shown++;
		}
		if ( shown == 0 ) list.AddChild( new Sandbox.UI.Label( "No other players here. Hold Alt while looking at a player to change their sound in play." ) ).AddClass( "fx-sound-empty" );
	}

	// One owner's row: their volume and whether you hear them
	static void Who( Sandbox.UI.Panel list, string title, string who, string tip )
	{
		var row = list.AddChild( new PicassoPropertyRow( title, "fx-sound-player" ) );
		row.SetTip( tip );
		var volume = Volume( row, PicassoEffectsSoundVolumes.VolumeOf( who ) );
		System.Action<float> setVolume = value => PicassoEffectsSoundVolumes.SetVolume( who, value / 100f );
		volume.Changed = setVolume;
		// The switch as a plain control: a row's own switch (AddToggle) gives its name three quarters of the width, which
		// pushes the volume onto a line of its own
		var on = new PicassoToggle();
		row.AddControl( on );
		on.Default = true;
		on.Set( !PicassoEffectsSoundVolumes.IsMuted( who ), false );
		System.Action<bool> setOn = value => PicassoEffectsSoundVolumes.SetMuted( who, !value );
		on.Changed = setOn;
	}

	static PicassoSlider Volume( PicassoPropertyRow row, float volume )
	{
		var slider = row.AddSlider();
		slider.Min = 0f;
		slider.Max = 100f;
		slider.Step = 1f;
		slider.Decimals = 0;
		slider.Unit = "%";
		slider.Default = 100f;
		slider.Set( volume * 100f, false );
		return slider;
	}
}
