/// <summary>
/// Engine-free checks of the view model: code round trips (every setting, weapons' own, arms, effects carried with
/// long scripts), mistakes with lines, clamping, presets distinct and as described, the library's names, the stride's
/// bob and the lag. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoViewModelTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var code = new PicassoViewModelCode();

		// The original writes nothing and reads back as the original
		var original = new PicassoViewModelLook();
		if ( code.Write( original ) != "" ) failures.Add( "Code: the original wrote something" );
		var none = code.Read( "" );
		if ( !none.IsGood || !none.Look.IsOriginal() ) failures.Add( "Code: empty code isn't the original" );

		// Everything set: written, read back, written the same
		var full = new PicassoViewModelLook();
		var s = full.Settings;
		s.Fov = 68f; s.Forward = 2.25f; s.Left = -1f; s.Up = -0.5f; s.Pitch = 3f; s.Yaw = -4.5f; s.Roll = 5f;
		s.Scale = 0.9f; s.Bob = 0f; s.Sway = 0.35f; s.Lag = 0.3f; s.HideArms = true;
		full.Arms.Model = "weapons/shared/first_person/v_first_person_arms_human.vmdl";
		full.Arms.Colour = "#c08060";
		full.Arms.Finish = "Gold";
		full.ModelArms = true;
		full.Effects.Add( "Ember hands" );
		var carried = new PicassoEffectShare();
		carried.Name = "Glow \"quoted\"";
		var script = new System.Text.StringBuilder();
		for ( int i = 0; i < 40; i++ ) script.Append( "// line " + i + " with \\ and \"quotes\" and a\ttab\n" );
		carried.Source = script.ToString();
		full.Carried.Add( carried );
		var m4 = full.SetOwn( "weapons/m4a1/w_m4a1.vmdl", true );
		m4.Settings.Forward = 1f; m4.Settings.Fov = 0f; m4.Settings.Hide = true;
		var plain = full.SetOwn( "weapons/physgun/w_physgun.vmdl", true );
		plain.Settings = new PicassoViewModelSettings();

		var written = code.Write( full );
		var back = code.Read( written );
		if ( !back.IsGood ) failures.Add( "Code: full look doesn't read: " + back.FirstError() );
		else
		{
			if ( code.Write( back.Look ) != written ) failures.Add( "Code: full look doesn't round-trip:\n" + written + "\n---\n" + code.Write( back.Look ) );
			if ( !back.Look.Settings.Same( s ) ) failures.Add( "Code: settings changed on the way back" );
			if ( back.Look.Weapons.Count != 2 ) failures.Add( "Code: weapons' own lost: " + back.Look.Weapons.Count );
			else
			{
				if ( !back.Look.For( "weapons/m4a1/w_m4a1.vmdl" ).Same( m4.Settings ) ) failures.Add( "Code: the m4's own changed" );
				if ( !back.Look.For( "weapons/physgun/w_physgun.vmdl" ).IsOriginal() ) failures.Add( "Code: an original weapon override changed" );
			}
			if ( !back.Look.Arms.Same( full.Arms ) ) failures.Add( "Code: arms changed" );
			if ( !back.Look.ModelArms ) failures.Add( "Code: ModelArms lost" );
			if ( back.Look.Carried.Count != 1 || back.Look.Carried[0].Source != carried.Source || back.Look.Carried[0].Name != carried.Name ) failures.Add( "Code: carried effect changed" );
			if ( back.Look.Effects.Count != 1 || back.Look.Effects[0] != "Ember hands" ) failures.Add( "Code: effect names changed" );
			if ( back.Look.For( "weapons/crowbar/w_crowbar.vmdl" ).Fov != 68f ) failures.Add( "Code: a weapon without its own doesn't take the look's" );
		}

		// The forms the owner writes by hand
		var hand = code.Read( "ViewModel.Fov = 68;\nViewModel.Offset = new Vector3( 1, 2, -3 );\n// a comment\nWeapon( \"m4\" ).ViewModel.Offset = new Vector3( 0, 1, 0 );\nViewModel.ArmsColour = \"#FF0000\";\n" );
		if ( !hand.IsGood ) failures.Add( "Code: hand-written code doesn't read: " + hand.FirstError() );
		else
		{
			if ( hand.Look.Settings.Fov != 68f || hand.Look.Settings.Up != -3f ) failures.Add( "Code: hand-written values wrong" );
			if ( hand.Look.For( "m4" ).Left != 1f || hand.Look.For( "m4" ).Fov != 0f ) failures.Add( "Code: a weapon's own doesn't start from the original" );
			if ( hand.Look.Arms.Colour != "#ff0000" ) failures.Add( "Code: colour not normalised: " + hand.Look.Arms.Colour );
		}

		// Mistakes: each with its line, reading goes on
		var bad = code.Read( "ViewModel.Fov = 10;\nViewModel.Wobble = 2;\nViewModel.Scale = 1.2;\nViewModel.Bob = -1;\nViewModel.ArmsFinish = \"Velvet\";\nWeapon( \"m4\" ).ViewModel.ArmsColor = \"#ffffff\";\nLook.Skin( \"x\" );\nViewModel.Offset = new Vector3( 1, 2 );\n" );
		if ( bad.Errors.Count != 7 ) failures.Add( "Code: expected 7 mistakes, got " + bad.Errors.Count + ": " + string.Join( " | ", bad.Errors ) );
		else
		{
			int[] lines = new int[] { 1, 2, 4, 5, 6, 7, 8 };
			for ( int i = 0; i < lines.Length; i++ )
				if ( bad.Errors[i].Line != lines[i] ) failures.Add( $"Code: mistake {i} on line {bad.Errors[i].Line}, not {lines[i]}" );
		}
		if ( bad.Look.Settings.Scale != 1.2f ) failures.Add( "Code: a good line among mistakes was lost" );
		if ( code.Read( new string( ' ', PicassoViewModelCode.MostLength + 1 ) ).IsGood ) failures.Add( "Code: oversize code read" );
		var effects = code.Read( "ViewModel.Effects.Add( \"a\" ); ViewModel.Effects.Add( \"b\" ); ViewModel.Effects.Add( \"c\" ); ViewModel.Effects.Add( \"d\" ); ViewModel.Effects.Add( \"e\" );" );
		if ( effects.Errors.Count != 1 || effects.Look.Effects.Count != PicassoViewModelLook.MostEffects ) failures.Add( "Code: the effects cap isn't kept" );

		// Clamping what a file can hold
		var wild = new PicassoViewModelSettings();
		wild.Fov = 500f; wild.Scale = 9f; wild.Lag = -2f; wild.Forward = 99f;
		wild.Clamp();
		if ( wild.Fov != PicassoViewModelSettings.MaxFov || wild.Scale != PicassoViewModelSettings.MaxScale || wild.Lag != 0f || wild.Forward != PicassoViewModelSettings.MostOffset ) failures.Add( "Settings: clamp wrong" );

		// Presets: four, distinct, Default the original, Competitive steady, each one round-trips
		var presets = new PicassoViewModelPresets();
		if ( presets.All.Count != 4 ) failures.Add( "Presets: expected 4" );
		if ( presets.Find( "Default" ) is null || !presets.Find( "Default" ).Settings.IsOriginal() ) failures.Add( "Presets: Default isn't the original" );
		var competitive = presets.Find( "Competitive" );
		if ( competitive is null || competitive.Settings.Bob != 0f || competitive.Settings.Fov == 0f ) failures.Add( "Presets: Competitive isn't low FOV, no bob" );
		var minimal = presets.Find( "Minimal" );
		if ( minimal is null || minimal.Settings.Scale >= 1f || minimal.Settings.Up >= 0f ) failures.Add( "Presets: Minimal isn't small and low" );
		var classic = presets.Find( "Classic" );
		if ( classic is null || classic.Settings.Left <= 0f ) failures.Add( "Presets: Classic isn't centred (moved left)" );
		// The old Minimal (2.5" lower, 1" nearer: it hid the physgun's hands) loads as today's; a tuned one is left alone
		var oldMinimal = new PicassoViewModelSettings();
		oldMinimal.Forward = -1f; oldMinimal.Left = -0.5f; oldMinimal.Up = -2.5f; oldMinimal.Pitch = -2f;
		oldMinimal.Scale = 0.8f; oldMinimal.Bob = 0.5f; oldMinimal.Sway = 0.5f;
		if ( !presets.Migrate( oldMinimal ) || minimal is null || !oldMinimal.Same( minimal.Settings ) ) failures.Add( "Presets: the old Minimal doesn't become today's" );
		var tuned = new PicassoViewModelSettings();
		tuned.Forward = -1f; tuned.Left = -0.5f; tuned.Up = -2.5f; tuned.Pitch = -2f;
		tuned.Scale = 0.8f; tuned.Bob = 0.5f; tuned.Sway = 0.6f;
		if ( presets.Migrate( tuned ) || tuned.Up != -2.5f || tuned.Sway != 0.6f ) failures.Add( "Presets: a tuned old Minimal was changed" );
		if ( presets.Migrate( presets.Find( "Default" ).Settings.Copy() ) || (minimal is not null && presets.Migrate( minimal.Settings.Copy() )) ) failures.Add( "Presets: a current preset was migrated" );
		for ( int i = 0; i < presets.All.Count; i++ )
		{
			for ( int j = i + 1; j < presets.All.Count; j++ )
				if ( presets.All[i].Settings.Same( presets.All[j].Settings ) ) failures.Add( "Presets: two are the same" );
			var look = new PicassoViewModelLook();
			look.Settings = presets.All[i].Settings.Copy();
			var again = code.Read( code.Write( look ) );
			if ( !again.IsGood || presets.Matching( again.Look.Settings ) is null || presets.Matching( again.Look.Settings ).Name != presets.All[i].Name ) failures.Add( "Presets: " + presets.All[i].Name + " doesn't round-trip" );
			var inRange = presets.All[i].Settings.Copy();
			inRange.Clamp();
			if ( !inRange.Same( presets.All[i].Settings ) ) failures.Add( "Presets: " + presets.All[i].Name + " is out of range" );
		}

		// Library: unique tidy names, rename, remove and restore
		var library = new PicassoViewModelLibrary();
		library.Add( "Mine", "ViewModel.Fov = 70;\n" );
		var second = library.Add( "Mine", "" );
		if ( library.Skins[second].Name != "Mine 2" ) failures.Add( "Library: repeated name not made unique: " + library.Skins[second].Name );
		library.Using = "Mine 2";
		if ( library.Rename( second, "  Low \n and wide  " ) != "Low   and wide" || library.Using != "Low   and wide" ) failures.Add( "Library: rename wrong: " + library.Skins[second].Name + " using " + library.Using );
		var gone = library.Remove( 0 );
		if ( library.Skins.Count != 1 || gone.Name != "Mine" ) failures.Add( "Library: remove wrong" );
		library.Restore( gone, 0 );
		if ( library.IndexOf( "Mine" ) != 0 ) failures.Add( "Library: restore wrong" );
		if ( PicassoViewModelLibrary.Tidy( "" ) != "View model" ) failures.Add( "Library: empty name" );

		// Stride: still at rest, rises with speed; lag closes the gap
		var stride = new PicassoViewModelStride();
		stride.Step( 0f, 0.1f );
		if ( stride.Vertical != 0f || stride.Lateral != 0f ) failures.Add( "Stride: bobs standing still" );
		stride.Step( 200f, 0.1f );
		if ( stride.Vertical <= 0f ) failures.Add( "Stride: doesn't bob walking" );
		if ( PicassoViewModelStride.Follow( 0f, 0.016f, 6f ) != 1f ) failures.Add( "Lag: none still lags" );
		var a = PicassoViewModelStride.Follow( 0.2f, 0.016f, 6f );
		var b = PicassoViewModelStride.Follow( 1f, 0.016f, 6f );
		if ( !(a > b && b > 0f && a < 1f) ) failures.Add( $"Lag: more lag should close less ({a} vs {b})" );

		// Inside appearance code: read, written in its own section, read back the same; a weapon's own beside its skin
		var reader = new PicassoAppearanceReader();
		var writer = new PicassoAppearanceWriter();
		var appearanceCode = "Look.Morph( \"brow_raise\", 0.4 );\nViewModel.Fov = 68;\nWeapon( \"weapons/m4a1/w_m4a1.vmdl\" ).ViewModel.Offset = new Vector3( 0, 1, 0 );\nWeapon( \"weapons/m4a1/w_m4a1.vmdl\" ).Code( \"Skin.Finish = \\\"Gold\\\";\" );\nViewModel.ArmsColor = \"#336699\";\n";
		var read = reader.Read( appearanceCode, null );
		if ( !read.IsGood ) failures.Add( "Appearance: view model statements don't read: " + read.FirstError() );
		else
		{
			var vm = code.Read( read.Appearance.ViewModel );
			if ( !vm.IsGood || vm.Look.Settings.Fov != 68f || vm.Look.For( "weapons/m4a1/w_m4a1.vmdl" ).Left != 1f || vm.Look.Arms.Colour != "#336699" ) failures.Add( "Appearance: view model lost: " + read.Appearance.ViewModel );
			if ( read.Appearance.Weapons.Count != 1 ) failures.Add( "Appearance: the weapon's skin beside its view model was lost" );
			var again = writer.Write( read.Appearance, null );
			if ( PicassoAppearanceSections.LineOf( again, "viewmodel" ) <= 0 ) failures.Add( "Appearance: no view model heading" );
			var back2 = reader.Read( again, null );
			if ( !back2.IsGood || back2.Appearance.ViewModel != read.Appearance.ViewModel || writer.Write( back2.Appearance, null ) != again ) failures.Add( "Appearance: view model doesn't round-trip:\n" + again );
		}
		var full2 = new PicassoAppearance();
		full2.ViewModel = written;
		var fullBack = reader.Read( writer.Write( full2, null ), null );
		if ( !fullBack.IsGood || fullBack.Appearance.ViewModel != written ) failures.Add( "Appearance: the full view model doesn't round-trip: " + fullBack.FirstError() );
		var hinted = PicassoAppearanceSections.WithPart( writer.Write( new PicassoAppearance(), null ), "viewmodel" );
		var hintRead = reader.Read( hinted, null );
		if ( !hintRead.IsGood || hintRead.Appearance.ViewModel != "" ) failures.Add( "Appearance: the view model hint isn't a comment" );
		var badVm = reader.Read( "ViewModel.Fov = 5;\nViewModel.Scale = 0.9;\n", null );
		if ( badVm.Errors.Count != 1 || badVm.Errors[0].Line != 1 || badVm.Errors[0].Column != 17 ) failures.Add( "Appearance: a view model mistake isn't placed: " + string.Join( " | ", badVm.Errors ) );

		// Arms looks fit their own model only
		var arms = new PicassoViewModelArms();
		arms.Model = "a.vmdl";
		if ( !arms.Fits( "a.vmdl" ) || arms.Fits( "b.vmdl" ) ) failures.Add( "Arms: model fit wrong" );
		return failures;
	}
}
