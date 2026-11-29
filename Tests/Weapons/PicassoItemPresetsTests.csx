/// <summary>
/// Engine-free checks of the item preset library (<see cref="PicassoItemPresets"/>): every preset's code reads with no
/// errors, sits in the category its code makes it (finish, pattern, motion, script) and in <see cref="PicassoItemPresets.Categories"/>,
/// names are unique and never an effect preset's, the words follow the UI text rule, every category has presets, and
/// every scripted preset's script compiles, builds and runs its events over six seconds of play as the held weapon runs
/// it (<c>Effect.Joint = Joint.Muzzle; </c> first) inside the budgets. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoItemPresetsTests
{
	const string WeaponLine = "Effect.Joint = Joint.Muzzle; ";
	const int FrameBudget = 2000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Library( failures );
		Contract( failures );
		Scripts( failures );
		return failures;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( what );
	}

	static void Library( List<string> failures )
	{
		var presets = new PicassoItemPresets();
		var skinCode = new PicassoItemSkinSource();
		var finishCode = new PicassoItemFinishSource();
		var names = new List<string>();
		var effects = new List<string>();
		foreach ( var effect in new PicassoEffectPresets().All ) effects.Add( effect.Name.ToLowerInvariant() );

		foreach ( var preset in presets.All )
		{
			var name = preset.Name;
			Check( failures, name != "", "a preset has no name" );
			Check( failures, !names.Contains( name ), name + ": the name is used twice" );
			names.Add( name );
			Check( failures, !effects.Contains( name.ToLowerInvariant() ), name + ": an effect preset has this name" );
			Check( failures, preset.About != "", name + ": no about" );
			Check( failures, PicassoUiTextTests.Clean( name ) && PicassoUiTextTests.Clean( preset.About ), name + ": a dot or dash character in its name or about" );
			Check( failures, presets.Categories.Contains( preset.Category ), name + ": category '" + preset.Category + "' isn't one of the library's" );

			if ( preset.Kind == PicassoItemPreset.FinishKind )
			{
				finishCode.Read( new PicassoItemFinish(), preset.Source );
				Check( failures, finishCode.Errors.Count == 0, name + ": the finish code has errors: " + string.Join( "; ", finishCode.Errors ) );
				Check( failures, preset.Category == PicassoItemPreset.FinishCategory, name + ": a finish not in the finish category" );
				Check( failures, !preset.Animated, name + ": a finish is never animated" );
				continue;
			}

			Check( failures, preset.Kind == PicassoItemPreset.SkinKind, name + ": unknown kind " + preset.Kind );
			var look = skinCode.Read( preset.Source );
			Check( failures, skinCode.Errors.Count == 0, name + ": the skin code has errors: " + string.Join( "; ", skinCode.Errors ) );
			var scripted = skinCode.ScriptOf( preset.Source ) != "";
			var whole = look.Whole;
			var category = scripted ? PicassoItemPreset.ScriptCategory
				: whole.Motion != "" ? PicassoItemPreset.MotionCategory
				: PicassoItemPreset.PatternCategory;
			Check( failures, preset.Category == category, name + ": in " + preset.Category + " but its code makes it " + category );
			Check( failures, scripted || whole.Pattern != "" || whole.Motion != "", name + ": a skin with no pattern, motion or script" );
			Check( failures, preset.Animated == (scripted || whole.Motion != "" || whole.PatternScroll != 0f), name + ": Animated should be true just when it moves" );
			if ( scripted ) Check( failures, whole.Colour != "", name + ": a scripted skin's look should have a plain colour for its card" );
		}
	}

	static void Contract( List<string> failures )
	{
		var presets = new PicassoItemPresets();
		var categories = presets.Categories;
		Check( failures, categories.Count == 4 && categories[0] == PicassoItemPreset.FinishCategory && categories[1] == PicassoItemPreset.PatternCategory
			&& categories[2] == PicassoItemPreset.MotionCategory && categories[3] == PicassoItemPreset.ScriptCategory, "Categories should be finish, pattern, motion, script" );
		Check( failures, PicassoItemPreset.CategoryTitle( PicassoItemPreset.FinishCategory ) == "Finishes" && PicassoItemPreset.CategoryTitle( PicassoItemPreset.PatternCategory ) == "Patterns"
			&& PicassoItemPreset.CategoryTitle( PicassoItemPreset.MotionCategory ) == "Motion" && PicassoItemPreset.CategoryTitle( PicassoItemPreset.ScriptCategory ) == "Scripted"
			&& PicassoItemPreset.CategoryTitle( "other" ) == "", "CategoryTitle's words are wrong" );

		var counted = 0;
		foreach ( var category in categories )
		{
			var some = presets.InCategory( category );
			counted += some.Count;
			Check( failures, some.Count >= 8, "category " + category + " has only " + some.Count + " presets" );
			foreach ( var preset in some ) Check( failures, preset.Category == category, "InCategory( " + category + " ) gave " + preset.Name );
		}
		Check( failures, counted == presets.All.Count, "the categories don't hold every preset once" );
		Check( failures, presets.InCategory( PicassoItemPreset.ScriptCategory ).Count >= 14, "fewer than 14 scripted presets" );
		Check( failures, presets.InCategory( "nothing" ).Count == 0, "an unknown category should hold nothing" );
	}

	static void Scripts( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var code = new PicassoItemSkinSource();
		foreach ( var preset in new PicassoItemPresets().InCategory( PicassoItemPreset.ScriptCategory ) )
		{
			var name = preset.Name;
			var run = WeaponLine + code.ScriptOf( preset.Source );
			Check( failures, run.Length <= PicassoFxCompiler.MaxSourceLength, name + ": the script is longer than a script may be" );
			var program = compiler.Compile( run );
			if ( !program.IsGood )
			{
				failures.Add( name + ": the script doesn't compile: line " + program.Errors[0].Line + ": " + program.Errors[0].Message );
				continue;
			}

			var effect = new PicassoFxEffect();
			var machine = new PicassoFxMachine( library, program, effect );
			if ( !machine.Build( 30000 ) )
			{
				failures.Add( name + ": the script faults while building at line " + machine.FaultLine + ": " + machine.Fault );
				continue;
			}
			Check( failures, effect.Layers.Count <= 8, name + ": " + effect.Layers.Count + " layers" );

			var most = Play( machine, effect );
			if ( machine.Fault is not null ) failures.Add( name + ": the script faults at line " + machine.FaultLine + ": " + machine.Fault );
			else Check( failures, most <= FrameBudget, name + ": " + most + " instructions in a frame, over " + FrameBudget );
			Check( failures, effect.Skin.Version > 0, name + ": the script never changed the skin" );
		}
	}

	// Six seconds of play: standing still, then moving and sprinting at low health, with shots, a reload and a kill;
	// the most instructions a frame took, or stops at the first fault (left in machine.Fault)
	static int Play( PicassoFxMachine machine, PicassoFxEffect effect )
	{
		var most = 0;
		var update = machine.FunctionOf( "OnUpdate" );
		for ( var frame = 0; frame < 360; frame++ )
		{
			effect.T = frame / 60f;
			effect.Dt = 1f / 60f;
			effect.Moving = frame >= 180;
			effect.Sprinting = frame >= 240;
			effect.Speed = frame >= 180 ? 320f : 0f;
			effect.Health = frame >= 300 ? 10f : 100f;
			var used = 0;
			if ( frame % 20 == 10 ) used += Shoot( machine );
			if ( frame == 150 ) used += Event( machine, "OnReload" );
			if ( frame == 200 ) used += Event( machine, "OnKill" );
			effect.Step();
			if ( machine.Fault is not null ) return most;
			if ( update >= 0 )
			{
				machine.ArgumentNumber( 0, 1.0 / 60.0 );
				if ( !machine.Call( update, 1, FrameBudget * 2 ) ) return most;
				used += machine.Used;
			}
			if ( used > most ) most = used;
		}
		return most;
	}

	static int Event( PicassoFxMachine machine, string name )
	{
		var function = machine.FunctionOf( name );
		if ( function < 0 ) return 0;
		machine.Call( function, 0, FrameBudget * 2 );
		return machine.Used;
	}

	// A shot from the muzzle forward that hits
	static int Shoot( PicassoFxMachine machine )
	{
		var function = machine.FunctionOf( "OnShoot" );
		if ( function < 0 ) return 0;
		var e = new PicassoFxEvent();
		e.Kind = PicassoFxEvent.Shoot;
		e.Text = "m4a1";
		e.From = new Vector3( 10, 0, 50 );
		e.To = new Vector3( 500, 0, 50 );
		e.Struck = true;
		var shot = new PicassoFxShot();
		shot.Take( e );
		machine.ArgumentObject( 0, shot );
		machine.Call( function, 1, FrameBudget * 2 );
		return machine.Used;
	}
}
