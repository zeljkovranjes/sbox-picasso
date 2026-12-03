/// <summary>
/// How loud you hear other players' effect sounds, kept in <see cref="PicassoUiMemory"/> (picasso/ui.json, Steam Cloud):
/// one volume for everyone, and a volume and a mute per player (by Steam id, so it holds next time you meet them) and
/// for the scene's objects (<see cref="Objects"/>). Read when a sound plays (a few a second at most), never per frame.
/// </summary>
public sealed class PicassoEffectsSoundVolumes
{
	/// <summary>Who a scene object's sounds count as.</summary>
	public const string Objects = "objects";
	const string EveryoneKey = "fx-sound/everyone";
	const string VolumePrefix = "fx-sound/volume/";
	const string MutePrefix = "fx-sound/mute/";

	/// <summary>Everyone's effect sounds, 0 to 1 (1 by default).</summary>
	public static float Everyone() => Math.Clamp( PicassoUiMemory.GetNumber( EveryoneKey, 100 ), 0, 100 ) / 100f;

	public static void SetEveryone( float volume ) => PicassoUiMemory.SetNumber( EveryoneKey, Percent( volume ) );

	/// <summary><paramref name="who"/>'s own volume, 0 to 1 (1 by default), before <see cref="Everyone"/> and their mute.</summary>
	public static float VolumeOf( string who ) => Math.Clamp( PicassoUiMemory.GetNumber( VolumePrefix + (who ?? ""), 100 ), 0, 100 ) / 100f;

	public static void SetVolume( string who, float volume ) => PicassoUiMemory.SetNumber( VolumePrefix + (who ?? ""), Percent( volume ) );

	public static bool IsMuted( string who ) => PicassoUiMemory.GetFlag( MutePrefix + (who ?? ""), false );

	public static void SetMuted( string who, bool muted ) => PicassoUiMemory.SetFlag( MutePrefix + (who ?? ""), muted );

	/// <summary>How loud <paramref name="who"/>'s sounds play for you, 0 to 1: muted is 0, else their volume times everyone's.</summary>
	public static float Heard( string who ) => IsMuted( who ) ? 0f : VolumeOf( who ) * Everyone();

	static int Percent( float volume ) => (int)MathF.Round( Math.Clamp( float.IsFinite( volume ) ? volume : 1f, 0f, 1f ) * 100f );
}
