/// <summary>
/// One change to an object the map itself placed (a prop, an entity's model, a light): found again on every machine by
/// <see cref="Key"/> (its name and where the map put it, to the inch), then hidden, moved, tinted, given another
/// material, or (a light) switched off or recoloured. Part of the World (see <see cref="PicassoSceneMapEdits"/>).
/// Engine-free.
/// </summary>
public sealed class PicassoSceneMapEdit
{
	public string Key { get; set; } = "";
	public string Name { get; set; } = "";
	public bool Hidden { get; set; }
	/// <summary>Whether it stands somewhere else (then X to Scale are its new place).</summary>
	public bool Moved { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public float Roll { get; set; }
	public float Scale { get; set; } = 1f;
	public string Tint { get; set; } = "";
	public string Material { get; set; } = "";
	public string Finish { get; set; } = "";
	public bool LightOn { get; set; } = true;
	public string LightColour { get; set; } = "";
	public float Brightness { get; set; } = -1f;

	/// <summary>A map object's key: its name and its place as the map put it, in whole inches.</summary>
	public static string KeyOf( string name, float x, float y, float z )
	{
		return PicassoSceneRules.CleanName( name ) + "@" + PicassoSceneText.Number( x, 1f ) + "," + PicassoSceneText.Number( y, 1f ) + "," + PicassoSceneText.Number( z, 1f );
	}

	/// <summary>Whether it changes nothing (then it can go).</summary>
	public bool IsEmpty => !Hidden && !Moved && Tint == "" && Material == "" && Finish == "" && LightOn && LightColour == "" && Brightness < 0f;

	public string Write()
	{
		var item = new PicassoSceneItem();
		item.Kind = PicassoSceneRules.Prop;
		item.X = X;
		item.Y = Y;
		item.Z = Z;
		item.Pitch = Pitch;
		item.Yaw = Yaw;
		item.Roll = Roll;
		item.Scale = Scale;
		item.Tint = Tint;
		item.Material = Material;
		item.Finish = Finish;
		var flags = (Hidden ? "H" : "") + (Moved ? "M" : "") + (LightOn ? "L" : "") + ".";
		return "key=" + PicassoSceneText.Escape( Key ) + ";n=" + PicassoSceneText.Escape( Name ) + ";e=" + flags + ";lc=" + PicassoSceneText.Escape( LightColour )
			+ ";lb=" + PicassoSceneText.Number( Brightness, 100f ) + ";" + PicassoSceneText.WriteItem( item, false );
	}

	/// <summary>An edit from <see cref="Write"/>'s line, made safe; null without a key.</summary>
	public static PicassoSceneMapEdit Read( string line )
	{
		var f = PicassoSceneText.Fields( line );
		var edit = new PicassoSceneMapEdit();
		edit.Key = PicassoSceneText.Get( f, "key" );
		if ( edit.Key == "" || edit.Key.Length > 80 ) return null;
		edit.Name = PicassoSceneRules.CleanName( PicassoSceneText.Get( f, "n" ) );
		var flags = PicassoSceneText.Get( f, "e" );
		edit.Hidden = flags.Contains( "H" );
		edit.Moved = flags.Contains( "M" );
		edit.LightOn = flags == "" || flags.Contains( "L" );
		var colour = PicassoSceneText.Get( f, "lc" );
		edit.LightColour = PicassoSceneRules.SafeColour( colour ) ? colour : "";
		edit.Brightness = f.ContainsKey( "lb" ) ? PicassoSceneRules.Between( PicassoSceneText.Read( PicassoSceneText.Get( f, "lb" ), 100f, -1f ), -1f, 50f, -1f ) : -1f;
		var item = PicassoSceneText.ReadItem( line );
		item.Kind = PicassoSceneRules.Light;
		PicassoSceneRules.Clean( item );
		edit.X = item.X;
		edit.Y = item.Y;
		edit.Z = item.Z;
		edit.Pitch = item.Pitch;
		edit.Yaw = item.Yaw;
		edit.Roll = item.Roll;
		edit.Scale = item.Scale;
		edit.Tint = item.Tint;
		edit.Material = item.Material;
		edit.Finish = item.Finish;
		return edit;
	}
}
