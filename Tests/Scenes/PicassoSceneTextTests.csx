/// <summary>
/// Engine-free checks of the scene file format and its checks: a full round trip (every field, awkward characters),
/// the caps a file and a stroke keep to, and untrusted files (wrong header, unsafe paths, bad numbers and colours,
/// oversized texts) made safe or refused. Also the scene shares' text, who may edit, and the cap words.
/// </summary>
public static class PicassoSceneTextTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// ---- Round trip
		var file = new PicassoSceneFile();
		file.Name = "Café; =100% done";
		file.Map = "facepunch.flatgrass";
		file.X = 1234.56f;
		file.Y = -78.9f;
		file.Z = 10f;
		file.Yaw = 90f;
		file.Created = 638000000000000000;
		file.Updated = 638000000000000123;

		var npc = new PicassoSceneItem();
		npc.Kind = PicassoSceneRules.Npc;
		npc.Source = "npc:" + PicassoSceneCatalog.Citizen;
		npc.Name = "Guard\nOne";
		npc.X = -12.34f;
		npc.Y = 56.78f;
		npc.Z = 0.5f;
		npc.Yaw = 45f;
		npc.Pitch = -10f;
		npc.Roll = 3.25f;
		npc.Scale = 1.25f;
		npc.Frozen = false;
		npc.Pinned = true;
		npc.Paused = true;
		npc.Tint = "#ff8800";
		npc.Weapon = "weapons/m4a1/w_m4a1.vmdl";
		npc.Skin = "Skin.Color = Color.Parse( \"#20d060\" ); a=b; c%d";
		npc.Animation = "emote:wave";
		npc.AnimationName = "Wave";
		npc.Look = "look={\"a\":1};cos=;paint=";
		npc.Effects = "{\"Effects\":[]}";
		file.Items.Add( npc );

		var stroke = new PicassoSceneItem();
		stroke.Kind = PicassoSceneRules.Paint;
		stroke.Colour = "#1020ff80";
		stroke.Size = 12.5f;
		stroke.Dabs = "10,20,30,0,0,1000|-15,25,35,0,1000,0";
		file.Items.Add( stroke );

		var light = new PicassoSceneItem();
		light.Kind = PicassoSceneRules.Light;
		light.LightColour = "#ffeecc";
		light.Brightness = 3.5f;
		light.Radius = 512f;
		light.Gravity = false;
		file.Items.Add( light );

		var prop = new PicassoSceneItem();
		prop.Kind = PicassoSceneRules.Prop;
		prop.Source = "prop:facepunch.beachball#3";
		prop.Material = "materials/shine.vmat";
		prop.Solid = false;
		prop.Skin = "Skin.Motion = \"Cycle\";";
		prop.Cosmetics = "[{\"Path\":\"x\"}]";
		prop.PaintCode = "Stroke( 1; 2 ) = 50%";
		file.Items.Add( prop );

		var text = PicassoSceneText.WriteFile( file );
		if ( text.Split( '\n' ).Length != 5 ) failures.Add( "A file should be a header and one line per item, got " + text.Split( '\n' ).Length + " lines" );
		var read = PicassoSceneText.ReadFile( text );
		if ( read.File is null ) failures.Add( "Round trip: the file didn't read back: " + read.Problem );
		else
		{
			var back = read.File;
			Same( failures, "name", back.Name, "Café; =100% done" );
			Same( failures, "map", back.Map, file.Map );
			Near( failures, "origin x", back.X, 1234.56f );
			Near( failures, "origin y", back.Y, -78.9f );
			Near( failures, "yaw", back.Yaw, 90f );
			if ( back.Created != file.Created || back.Updated != file.Updated ) failures.Add( "Round trip: times changed" );
			if ( back.Items.Count != 4 ) failures.Add( "Round trip: " + back.Items.Count + " items, expected 4 (dropped " + read.Dropped + ")" );
			else
			{
				var n = back.Items[0];
				Same( failures, "npc source", n.Source, npc.Source );
				Same( failures, "npc name (control characters dropped)", n.Name, "GuardOne" );
				Near( failures, "npc x", n.X, -12.34f );
				Near( failures, "npc roll", n.Roll, 3.25f );
				Near( failures, "npc scale", n.Scale, 1.25f );
				if ( n.Frozen || !n.Pinned || !n.Paused || !n.Gravity || !n.Solid ) failures.Add( "Round trip: npc flags changed" );
				Same( failures, "tint", n.Tint, "#ff8800" );
				Same( failures, "weapon", n.Weapon, npc.Weapon );
				Same( failures, "skin (escaped characters)", n.Skin, npc.Skin );
				Same( failures, "animation", n.Animation, "emote:wave" );
				Same( failures, "look", n.Look, npc.Look );
				Same( failures, "effects", n.Effects, npc.Effects );
				var s = back.Items[1];
				Same( failures, "stroke colour", s.Colour, "#1020ff80" );
				Near( failures, "stroke size", s.Size, 12.5f );
				Same( failures, "dabs", s.Dabs, stroke.Dabs );
				var l = back.Items[2];
				Near( failures, "brightness", l.Brightness, 3.5f );
				Near( failures, "radius", l.Radius, 512f );
				if ( l.Gravity ) failures.Add( "Round trip: light gravity off came back on" );
				var p = back.Items[3];
				Same( failures, "cloud prop", p.Source, prop.Source );
				Same( failures, "material", p.Material, prop.Material );
				Same( failures, "prop skin", p.Skin, prop.Skin );
				Same( failures, "prop cosmetics", p.Cosmetics, prop.Cosmetics );
				Same( failures, "prop paint", p.PaintCode, prop.PaintCode );
				if ( p.Solid ) failures.Add( "Round trip: collision off came back on" );
			}
		}
		if ( PicassoSceneText.Unescape( PicassoSceneText.Escape( "a%3B;b=\r\n%" ) ) != "a%3B;b=\r\n%" ) failures.Add( "Escape round trip lost characters" );

		// ---- Untrusted files
		if ( PicassoSceneText.ReadFile( "" ).File is not null ) failures.Add( "An empty file read as a scene" );
		if ( PicassoSceneText.ReadFile( "{\"Name\":\"x\"}" ).File is not null ) failures.Add( "JSON read as a scene" );
		var hostile = "picasso-scene=1;n=x;o=1e40,NaN,--5,abc;\n"
			+ "k=prop;src=prop:../../secret.vmdl;\n"
			+ "k=prop;src=prop:models/a/b.vmdl;p=99999999999,0,0;s=-5;r=720000,0,0;tint=red;mat=/abs.vmat;wpn=weapons/usp/w_usp.vmdl;\n"
			+ "k=npc;src=npc:models/citizen/citizen.vmdl;wpn=weapons/evil/w_evil.vmdl;anim=rm -rf;\n"
			+ "k=npc;src=npc:c:\\windows\\x.vmdl;\n"
			+ "k=prop;src=mount://hl2/../x.vmdl;\n"
			+ "k=entity;src=entity:entities/sents/npc/scientist.sent;\n"
			+ "k=sticker;dec=graffiti_nope;dabs=1,2,3,0,0,1000;\n"
			+ "k=paint;dabs=1,2,3,0,0,99999|x,y,z,1,2,3;\n"
			+ "k=bomb;src=prop:models/a.vmdl;\n"
			+ "garbage line without fields";
		var h = PicassoSceneText.ReadFile( hostile );
		if ( h.File is null ) failures.Add( "Hostile file: refused whole instead of cleaned: " + h.Problem );
		else
		{
			if ( h.File.Items.Count != 3 ) failures.Add( "Hostile file: kept " + h.File.Items.Count + " items, expected 3 (safe prop, npc, entity)" );
			Near( failures, "origin from bad numbers", h.File.X, 0f );
			if ( h.File.Items.Count >= 2 )
			{
				var p = h.File.Items[0];
				Near( failures, "far position clamped", p.X, PicassoSceneRules.Reach );
				Near( failures, "negative scale clamped", p.Scale, PicassoSceneRules.SmallestScale );
				Same( failures, "bad tint emptied", p.Tint, "" );
				Same( failures, "absolute material emptied", p.Material, "" );
				Same( failures, "weapon on a prop emptied", p.Weapon, "" );
				if ( p.Pitch <= -360f || p.Pitch >= 360f ) failures.Add( "Hostile file: angle not wrapped: " + p.Pitch );
				var n = h.File.Items[1];
				Same( failures, "unknown weapon emptied", n.Weapon, "" );
				Same( failures, "bad animation emptied", n.Animation, "" );
			}
		}

		// ---- Limits
		var big = new System.Text.StringBuilder( "picasso-scene=1;" );
		for ( int i = 0; i < PicassoSceneRules.MostItems + 5; i++ ) big.Append( "\nk=light;" );
		var many = PicassoSceneText.ReadFile( big.ToString() );
		if ( many.File is null || many.File.Items.Count != PicassoSceneRules.MostItems || many.Dropped != 5 )
			failures.Add( "Item cap: expected " + PicassoSceneRules.MostItems + " kept and 5 dropped" );
		var dabs = new System.Text.StringBuilder();
		for ( int i = 0; i < PicassoSceneRules.MostDabs + 50; i++ ) dabs.Append( i == 0 ? "" : "|" ).Append( "1,2,3,0,0,1000" );
		if ( PicassoSceneRules.DabCount( PicassoSceneRules.CleanDabs( dabs.ToString() ) ) != PicassoSceneRules.MostDabs ) failures.Add( "Dab cap not kept" );
		var longSkin = new PicassoSceneItem();
		longSkin.Kind = PicassoSceneRules.Npc;
		longSkin.Source = "npc:" + PicassoSceneCatalog.Citizen;
		longSkin.Weapon = "weapons/usp/w_usp.vmdl";
		longSkin.Skin = new string( 'x', PicassoSceneRules.MostSkin + 1 );
		PicassoSceneRules.Clean( longSkin );
		if ( longSkin.Skin != "" ) failures.Add( "An oversized skin was kept" );
		if ( PicassoSceneText.ReadFile( "picasso-scene=1;" + new string( 'x', PicassoSceneRules.MostFileCharacters ) ).File is not null ) failures.Add( "An oversized file was read" );
		if ( PicassoSceneRules.CapRefusal( "props", 59, 60 ) != "" ) failures.Add( "Cap refused under the cap" );
		if ( PicassoSceneRules.CapRefusal( "props", 60, 60 ) == "" ) failures.Add( "Cap allowed at the cap" );
		if ( PicassoSceneRules.CapRefusal( "npcs", 500, -1 ) != "" ) failures.Add( "Unlimited refused" );
		if ( PicassoSceneRules.CapKey( PicassoSceneRules.Ragdoll ) != "npcs" ) failures.Add( "Ragdolls should count as characters" );
		if ( !PicassoSceneRules.SafeIdent( "facepunch.beachball" ) || PicassoSceneRules.SafeIdent( "a.b.c" ) || PicassoSceneRules.SafeIdent( "../x" ) ) failures.Add( "Package idents checked wrongly" );

		// ---- Shares and access
		var shares = new PicassoSceneShares();
		var share = new PicassoSceneShare();
		share.Id = "6f1d2c3a-0000-4000-8000-000000000001";
		share.Owner = "76561190000000001";
		share.OwnerName = "Ana";
		share.Name = "Plaza; night";
		share.Members.Add( "76561190000000002" );
		share.Names.Add( "Bo|b" );
		shares.All.Add( share );
		var again = PicassoSceneShares.Read( shares.Write() + "\nid=../x;o=abc;\n" + share.Write() );
		if ( again.All.Count != 1 ) failures.Add( "Shares: expected 1 after bad and repeated lines, got " + again.All.Count );
		else
		{
			var s = again.All[0];
			Same( failures, "share name", s.Name, "Plaza; night" );
			Same( failures, "member name", s.Names.Count > 0 ? s.Names[0] : "", "Bo/b" );
			if ( !s.MayEdit( "76561190000000002", false ) ) failures.Add( "An invited member may not edit" );
			if ( s.MayEdit( "76561190000000003", false ) ) failures.Add( "A stranger may edit" );
			if ( !s.MayEdit( "76561190000000003", true ) ) failures.Add( "The host may not edit" );
			s.Closed = true;
			if ( s.MayEdit( "76561190000000002", false ) ) failures.Add( "A closed scene lets members edit" );
			if ( !s.MayEdit( share.Owner, false ) ) failures.Add( "A closed scene keeps its owner out" );
		}

		// ---- Worlds: map edits ride in the file, only a World keeps them
		var world = new PicassoSceneFile();
		world.IsWorld = true;
		world.Map = "facepunch.flatgrass";
		var hide = new PicassoSceneMapEdit();
		hide.Key = PicassoSceneMapEdit.KeyOf( "crate; big", 10.4f, -20.6f, 0f );
		hide.Hidden = true;
		world.Edits.Set( hide );
		var lamp = new PicassoSceneMapEdit();
		lamp.Key = "lamp@1,2,3";
		lamp.LightOn = false;
		lamp.LightColour = "#ff0000";
		lamp.Brightness = 2.5f;
		lamp.Moved = true;
		lamp.Z = 64f;
		world.Edits.Set( lamp );
		var nothing = new PicassoSceneMapEdit();
		nothing.Key = "empty@0,0,0";
		world.Edits.Set( nothing );
		var worldBack = PicassoSceneText.ReadFile( PicassoSceneText.WriteFile( world ) ).File;
		if ( worldBack is null || !worldBack.IsWorld || worldBack.Edits.All.Count != 2 ) failures.Add( "World: map edits didn't come back (expected 2, the empty one left out)" );
		else
		{
			var h2 = worldBack.Edits.Find( hide.Key );
			var l2 = worldBack.Edits.Find( "lamp@1,2,3" );
			if ( h2 is null || !h2.Hidden ) failures.Add( "World: the hidden crate came back shown" );
			if ( l2 is null || l2.LightOn || l2.LightColour != "#ff0000" || MathF.Abs( l2.Brightness - 2.5f ) > 0.01f || !l2.Moved || MathF.Abs( l2.Z - 64f ) > 0.01f )
				failures.Add( "World: the lamp's edit changed" );
		}
		Same( failures, "map key", hide.Key, "crate; big@10,-21,0" );
		var notWorld = new PicassoSceneFile();
		notWorld.Edits.Set( hide );
		var plain = PicassoSceneText.ReadFile( PicassoSceneText.WriteFile( notWorld ) );
		if ( plain.File is null || plain.File.Edits.All.Count != 0 ) failures.Add( "A scene (not a World) kept map edits" );

		// ---- History: capped, newest first per player, put back once
		var history = new PicassoSceneHistory();
		for ( int i = 0; i < PicassoSceneHistory.MostChanges + 10; i++ )
		{
			var change = new PicassoSceneChange();
			change.Who = i % 2 == 0 ? "1" : "2";
			change.Op = "set";
			change.Before = "k=prop;";
			history.Add( change );
		}
		if ( history.All.Count != PicassoSceneHistory.MostChanges ) failures.Add( "History not capped" );
		var mine = history.ByPlayer( "1" );
		if ( mine.Count != PicassoSceneHistory.MostChanges / 2 || mine[0].Id < mine[1].Id ) failures.Add( "History by player not newest first" );
		history.MarkReverted( mine[0] );
		if ( PicassoSceneHistory.CanRevert( mine[0] ) || history.ByPlayer( "1" ).Count != mine.Count - 1 ) failures.Add( "A put back change can be put back again" );
		var huge = new PicassoSceneChange();
		huge.Op = "text";
		huge.Before = new string( 'x', PicassoSceneHistory.MostText + 1 );
		history.Add( huge );
		if ( PicassoSceneHistory.CanRevert( huge ) ) failures.Add( "An oversized change kept its texts" );
		if ( PicassoSceneAccess.EditRefusal( "1", false, "2", "Bo", false, "3", true, true ) == "" ) failures.Add( "A live edit lock let the host through" );
		if ( PicassoSceneAccess.EditRefusal( "1", false, "2", "Bo", true, "3", false, true ) != "" ) failures.Add( "An expired lock still held" );
		if ( PicassoSceneAccess.EditRefusal( "1", true, "", "", true, "3", false, true ) == "" ) failures.Add( "A pinned object let a stranger in" );
		if ( PicassoSceneAccess.EditRefusal( "1", true, "", "", true, "1", false, true ) != "" ) failures.Add( "A pinned object kept its owner out" );
		// Words a player reads keep the owner's text rule (no dot separators, bullets or dashes)
		var banned = "\u00B7\u2022\u2219\u22C5\u2027\u25CF\u2014\u2013";
		var words = new List<string> { PicassoSceneRules.CapRefusal( "npcs", 8, 8 ), PicassoSceneRules.CapRefusal( "paint", 0, 0 ),
			PicassoSceneAccess.EditRefusal( "1", true, "", "", true, "2", false, true ), PicassoSceneAccess.EditRefusal( "1", false, "2", "", false, "3", false, true ),
			PicassoSceneAccess.EditRefusal( "1", false, "", "", true, "3", false, false ), PicassoSceneCatalog.StickerName( "graffiti_hearts01" ) };
		for ( int i = 0; i < words.Count; i++ )
			for ( int c = 0; c < banned.Length; c++ )
				if ( words[i].IndexOf( banned[c] ) >= 0 ) failures.Add( "Banned character in \"" + words[i] + "\"" );
		Same( failures, "sticker name", PicassoSceneCatalog.StickerName( "graffiti_hearts01" ), "Hearts 01" );
		return failures;
	}

	static void Same( List<string> failures, string what, string got, string wanted )
	{
		if ( got != wanted ) failures.Add( what + ": got \"" + got + "\", wanted \"" + wanted + "\"" );
	}

	static void Near( List<string> failures, string what, float got, float wanted )
	{
		if ( MathF.Abs( got - wanted ) > 0.011f ) failures.Add( what + ": got " + got + ", wanted " + wanted );
	}
}
