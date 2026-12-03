/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for scripts on scene objects: the input <c>Prop</c> and its
/// fields, the events <c>OnUse</c>, <c>OnTouch</c> and <c>OnShot</c>, and three whole examples. Each has a whole example
/// script (the docs tests compile and build every one).
/// </summary>
public sealed class PicassoFxPropDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Fields( d );
		Events( d );
	}

	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}

	static void Guides( PicassoFxDocs d )
	{
		var c = "Scene props";
		E( d, PicassoFxDoc.KindGuide, c, "Props that do things", "Prop.Color = Color.Red;  void OnUse( string who ) { }",
			"A script on a prop in a scene runs on every player's screen. Prop changes how the prop looks (its Color, Glow, Visible, and where it is drawn: Offset, Turn, Size, never moving the prop itself), and OnUse, OnTouch and OnShot run when someone uses it (the use key while looking at it), walks into it or shoots it. Sprites, lights and trails sit on the middle of the prop.",
			"var spin = 0.0;\n\nvoid OnUse( string who )\n{\n\tspin = spin + 90;\n\tProp.Turn = new Vector3( 0, spin, 0 );\n}" );
		E( d, PicassoFxDoc.KindGuide, c, "Spin on use", "Prop.Turn = new Vector3( 0, angle, 0 );",
			"Each use turns the prop a quarter round, easing there over half a second.",
			"var target = 0.0;\nvar angle = 0.0;\n\nvoid OnUse( string who )\n{\n\ttarget = target + 90;\n}\n\nvoid OnUpdate( float dt )\n{\n\tangle = angle + (target - angle) * Math.Min( 1, dt * 6 );\n\tProp.Turn = new Vector3( 0, angle, 0 );\n}" );
		E( d, PicassoFxDoc.KindGuide, c, "Glow when touched", "Prop.Glow = 1;",
			"Walking into the prop lights it up, fading back over two seconds, with a burst of sparks.",
			"var sparks = Sprite();\nsparks.Amount = 0;\nsparks.Color = Color.Cyan;\nvar glow = 0.0;\n\nvoid OnTouch( string who )\n{\n\tglow = 1;\n\tsparks.Emit( 30 );\n}\n\nvoid OnUpdate( float dt )\n{\n\tglow = Math.Max( 0, glow - dt / 2 );\n\tProp.Glow = glow;\n\tProp.Color = Color.Lerp( Color.White, Color.Cyan, glow );\n}" );
		E( d, PicassoFxDoc.KindGuide, c, "Bob up and down", "Prop.Offset = new Vector3( 0, 0, height );",
			"The prop floats up and down four inches, once every two seconds, slowly turning.",
			"void OnUpdate( float dt )\n{\n\tProp.Offset = new Vector3( 0, 0, Math.Sin( t * Math.PI ) * 4 );\n\tProp.Turn = new Vector3( 0, t * 20, 0 );\n}" );
	}

	static void Fields( PicassoFxDocs d )
	{
		var c = "Scene props";
		E( d, PicassoFxDoc.KindInput, c, "Prop", "Prop.Color  Prop.Glow  Prop.Visible  Prop.Offset  Prop.Turn  Prop.Size",
			"The scene prop this script runs on: its Color (also Tint), Glow (0 to 1), Visible, and where it is drawn against where it stands: Offset (inches: forward, left, up, at most 256 each way), Turn (degrees: pitch, yaw, roll) and Size (0.05 to 20 times). Only how it looks changes, on every screen; the prop itself stays where it was placed. Run anywhere else (on you, in the preview), Prop is a stand-in nothing draws.",
			"Prop.Color = Color.Parse( \"#ffcc00\" );\nProp.Glow = 0.5;\nProp.Size = 1.2;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Visible", "Prop.Visible = false;",
			"Whether the scene prop shows (true) or is hidden (false). Its effects still show.",
			"void OnUse( string who )\n{\n\tProp.Visible = !Prop.Visible;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Tint", "Prop.Tint = Color.Red;",
			"The scene prop's colour, the same as Prop.Color: its own colours times this one.",
			"Prop.Tint = Color.Parse( \"#66ccff\" );" );
		E( d, PicassoFxDoc.KindProperty, c, ".Turn", "Prop.Turn = new Vector3( 0, 45, 0 );",
			"How the scene prop is drawn turned, in degrees: pitch, yaw, roll. The prop itself doesn't turn.",
			"void OnUpdate( float dt )\n{\n\tProp.Turn = new Vector3( 0, t * 45, 0 );\n}" );
	}

	static void Events( PicassoFxDocs d )
	{
		var c = "Events";
		E( d, PicassoFxDoc.KindEvent, c, "OnUse", "void OnUse( string who ) { }",
			"Runs on a scene prop's script when a player uses the prop (the use key while looking at it, close by); who is their name. Every screen runs it.",
			"var pop = Sprite();\npop.Amount = 0;\n\nvoid OnUse( string who )\n{\n\tpop.Emit( 20 );\n\tPrint( who );\n}" );
		E( d, PicassoFxDoc.KindEvent, c, "OnTouch", "void OnTouch( string who ) { }",
			"Runs on a scene prop's script when a player walks into the prop; who is their name.",
			"var glow = Sprite();\nglow.Amount = 0;\n\nvoid OnTouch( string who )\n{\n\tglow.Emit( 10 );\n}" );
		E( d, PicassoFxDoc.KindEvent, c, "OnShot", "void OnShot( string who ) { }",
			"Runs on a scene prop's script when a player's shot hits the prop; who is their name.",
			"var sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnShot( string who )\n{\n\tsparks.Emit( 25 );\n\tProp.Color = Color.Red;\n}" );
	}
}
