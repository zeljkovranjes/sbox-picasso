/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for batch 6 of the effect-code additions: lightning, the
/// physgun's and toolgun's state, recorded trails, the date, the team colour and the seat anchors, and the tool names
/// a text compared with <c>Weapon.ToolMode</c> completes to. Each has a whole example script (the docs tests compile and
/// build every one).
/// </summary>
public sealed class PicassoFxRigDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Lightning( d );
		Tools( d );
		Recordings( d );
		Dates( d );
		Seats( d );
		var tools = PicassoFxRigState.ToolNames();
		var toolDocs = new List<string>();
		for ( int i = 0; i < tools.Count; i++ ) toolDocs.Add( "The toolgun's " + tools[i] + " tool" );
		d.Values.Put( "tools", tools, toolDocs );
		d.Values.ForMember( ".ToolMode", "tools" );
	}

	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}

	static void Guides( PicassoFxDocs d )
	{
		E( d, PicassoFxDoc.KindGuide, "Start here", "Lightning, tools and seasons", "Lightning( Joint.LeftHand, Joint.RightHand, 2 )",
			"Lightning( from, to, branches ) draws a crackling arc between two joints or places. Weapon.Grabbing, Weapon.BeamEnd and OnGrab follow your physgun, Weapon.ToolMode and OnToolUse your toolgun. Trail.Record( seconds ) remembers where a joint was, for a path, a ribbon or bursts along it. Date.Month and Date.Hour switch an effect by the season or the time of day, and Joint.Seat sits it on your seat.",
			"var arc = Lightning( Joint.LeftHand, Joint.RightHand, 2 );\narc.Color = Color.Cyan;\n\nvoid OnUpdate( float dt )\n{\n\tarc.Off = !Weapon.Grabbing;\n}" );
	}

	static void Lightning( PicassoFxDocs d )
	{
		var c = "Functions";
		E( d, PicassoFxDoc.KindFunction, c, "Lightning", "Lightning( from, to, branches )",
			"A crackling arc from one end to the other: each end a joint (Joint.LeftHand, Joint.Seat, a chain's Tip) or a place (a Vector3). It takes a new shape every Every seconds (0.08 unless set), the same on every screen, with up to 4 branches forking off. Set Width, Color, Jitter (how far it wanders, inches), Segments (2 to 24), Branches, Seed and Off. Its first end stays within 256 inches of you and its far end within 2,048 of the first; 4 arcs an effect.",
			"var arc = Lightning( Joint.LeftHand, Joint.RightHand, 3 );\narc.Width = 1.5;\narc.Jitter = 6;\narc.Color = Color.Parse( \"#8fd0ff\" );" );
		var f = "Lightning fields";
		E( d, PicassoFxDoc.KindProperty, f, ".Branches", "arc.Branches = 2;",
			"How many branches fork off a lightning arc (0 to 4).",
			"var arc = Lightning( Joint.Chest, Joint.Crown );\narc.Branches = 4;" );
		E( d, PicassoFxDoc.KindProperty, f, ".Jitter", "arc.Jitter = 6;",
			"How far a lightning arc wanders from the straight line between its ends (inches, 0 to 48; 4 unless set).",
			"var arc = Lightning( Joint.LeftHand, Joint.RightHand );\narc.Jitter = 10;\narc.Every = 0.05;\narc.Seed = 3;" );
	}

	static void Tools( PicassoFxDocs d )
	{
		var c = "Inputs";
		E( d, PicassoFxDoc.KindProperty, c, ".Grabbing", "Weapon.Grabbing",
			"Whether your physgun holds something now. Other players see the same, from the beam their game already shows.",
			"var glow = Sprite();\nglow.Joint = Joint.Muzzle;\n\nvoid OnUpdate( float dt )\n{\n\tglow.Amount = Weapon.Grabbing ? 40 : 0;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".BeamEnd", "Weapon.BeamEnd",
			"Where your physgun's beam ends: on what it holds, or at the muzzle when it holds nothing.",
			"var arc = Lightning( Joint.Muzzle, Vector3.Zero );\n\nvoid OnUpdate( float dt )\n{\n\tarc.To = Weapon.BeamEnd;\n\tarc.Off = !Weapon.Grabbing;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".GrabbedSize", "Weapon.GrabbedSize",
			"How big the thing your physgun holds is: the radius of its bounds in inches (0 when it holds nothing). Only its size, never what it is.",
			"var ring = Sprite();\nring.ComesFrom = ComesFrom.Ring;\n\nvoid OnUpdate( float dt )\n{\n\tring.Spread = Weapon.GrabbedSize;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".ToolMode", "Weapon.ToolMode == \"balloon\"",
			"The tool your toolgun is set to, in small letters (\"balloon\", \"weld\", \"remover\", ...), the same in every language; \"\" without a toolgun.",
			"var sparks = Sprite();\nsparks.Joint = Joint.Muzzle;\n\nvoid OnUpdate( float dt )\n{\n\tsparks.Amount = Weapon.ToolMode == \"remover\" ? 30 : 0;\n}" );
		var e = "Events";
		E( d, PicassoFxDoc.KindEvent, e, "OnGrab", "void OnGrab() { }",
			"Runs when your physgun takes hold of something.",
			"var burst = Sprite();\nburst.Amount = 0;\nburst.Joint = Joint.Muzzle;\n\nvoid OnGrab()\n{\n\tburst.Emit( 20 );\n}" );
		E( d, PicassoFxDoc.KindEvent, e, "OnDrop", "void OnDrop() { }",
			"Runs when your physgun lets go of what it held.",
			"var puff = Sprite();\npuff.Amount = 0;\npuff.Joint = Joint.Muzzle;\n\nvoid OnDrop()\n{\n\tpuff.Emit( 10 );\n}" );
		E( d, PicassoFxDoc.KindEvent, e, "OnToolUse", "void OnToolUse() { }",
			"Runs each time you click with the toolgun. Other players' copies hear the click too.",
			"var flash = Sprite();\nflash.Amount = 0;\nflash.Joint = Joint.Muzzle;\n\nvoid OnToolUse()\n{\n\tflash.Emit( 15 );\n}" );
	}

	static void Recordings( PicassoFxDocs d )
	{
		var c = "Functions";
		E( d, PicassoFxDoc.KindFunction, c, "Trail.Record", "Trail.Record( seconds )  Trail.Record( seconds, joint )",
			"Remembers where the effect's joint (or the joint given) was over the last seconds (0.1 to 4), up to 64 points. Ride it with layer.Path = rec, draw it as a ribbon by giving it a Width (Color, ColorEnd, Off), or burst along it with rec.Along( share ). Count is how many points it has now, Lifetime its seconds. 4 an effect.",
			"var rec = Trail.Record( 1.5, Joint.RightHand );\nrec.Width = 2;\nrec.Color = Color.Cyan;" );
		E( d, PicassoFxDoc.KindMethod, c, ".Along", "rec.Along( share )",
			"The place a share of the way along a recording: 0 where its joint is now, 1 where it was the longest ago.",
			"var rec = Trail.Record( 1, Joint.LeftHand );\nvar sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnUpdate( float dt )\n{\n\tsparks.EmitAt( rec.Along( Random.Next() ), 1 );\n}" );
	}

	static void Dates( PicassoFxDocs d )
	{
		var c = "Inputs";
		E( d, PicassoFxDoc.KindInput, c, "Date", "Date.Month  Date.Day  Date.Weekday  Date.Hour",
			"Today's date and the hour on the clock of whoever is watching: every player sees it by their own date and time zone, so two players far apart may see different days.",
			"var snow = Sprite();\nsnow.Picture = Picture.Snowflake;\nsnow.Off = Date.Month > 2 && Date.Month < 12;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Month", "Date.Month",
			"The month, 1 January to 12 December (each player's own clock).",
			"var leaves = Sprite();\nleaves.Color = Date.Month >= 9 && Date.Month <= 11 ? Color.Orange : Color.Green;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Day", "Date.Day",
			"The day of the month, 1 to 31 (each player's own clock).",
			"var hearts = Sprite();\nhearts.Picture = Picture.Heart;\nhearts.Off = !(Date.Month == 2 && Date.Day == 14);" );
		E( d, PicassoFxDoc.KindProperty, c, ".Weekday", "Date.Weekday",
			"The day of the week, 1 Monday to 7 Sunday (each player's own clock).",
			"var confetti = Sprite();\nconfetti.Off = Date.Weekday < 6;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Hour", "Date.Hour",
			"The hour, 0 to 23 (each player's own clock and time zone).",
			"var glow = Sprite();\nglow.Off = Date.Hour >= 7 && Date.Hour < 19;" );
		E( d, PicassoFxDoc.KindProperty, c, ".TeamColor", "Player.TeamColor",
			"The wearer's team colour from the game mode. Sandbox has no teams, so it is the first colour of the wearer's outfit (white without one).",
			"var aura = Sprite();\naura.Color = Player.TeamColor;" );
		E( d, PicassoFxDoc.KindProperty, c, ".HasTeam", "Player.HasTeam",
			"Whether the game mode put the wearer in a team (always false in Sandbox).",
			"var flag = Sprite();\nflag.Off = !Player.HasTeam;" );
	}

	static void Seats( PicassoFxDocs d )
	{
		var c = "Inputs";
		E( d, PicassoFxDoc.KindProperty, c, ".Seated", "Player.Seated",
			"Whether the wearer sits in a seat (a chair, a vehicle's seat).",
			"var dust = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tdust.Off = Player.Seated;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".InVehicle", "Player.InVehicle",
			"Whether the seat the wearer sits in belongs to a vehicle.",
			"var exhaust = Sprite();\nexhaust.Joint = Joint.Vehicle;\n\nvoid OnUpdate( float dt )\n{\n\texhaust.Off = !Player.InVehicle;\n}" );
		var j = "Joint";
		E( d, PicassoFxDoc.KindChoice, j, "Joint.Seat", "Joint.Seat",
			"On the seat the wearer sits in, turning with it (the body's middle when not seated).",
			"var glow = Sprite();\nglow.Joint = Joint.Seat;" );
		E( d, PicassoFxDoc.KindChoice, j, "Joint.Vehicle", "Joint.Vehicle",
			"On the vehicle the wearer's seat belongs to, turning with it (the body's middle when not in one).",
			"var trail = Sprite();\ntrail.Joint = Joint.Vehicle;\ntrail.Trail = 0.5;" );
	}
}
