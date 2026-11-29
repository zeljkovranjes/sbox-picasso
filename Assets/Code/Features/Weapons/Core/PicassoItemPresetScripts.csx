/// <summary>
/// The scripted skins of the preset library (<see cref="PicassoItemPresets"/>, category
/// <see cref="PicassoItemPreset.ScriptCategory"/>): each a plain look at the top (what cards, thumbnails and other menus
/// show) and a short commented script under it that runs while the item is held. They are the examples players fork and
/// learn from, so each shows one idea: time (<c>t</c>), events (OnShoot, OnReload, OnKill), inputs (moving, sprinting,
/// health), a Light(), Skin.Revert, a counter. They change the whole item (<c>Skin.</c>) and, where they name parts,
/// only "Body" (most items' main piece) and "Front" (one-piece items' front); a part an item lacks is left alone.
/// </summary>
public static class PicassoItemPresetScripts
{
	public static void AddTo( List<PicassoItemPreset> list )
	{
		Add( list, "Hue cycle", "the whole weapon running round the colour wheel", """
			// Hue cycle: the whole weapon runs round the colour wheel
			// The look: what cards and thumbnails show before the script runs
			Skin.Color = Color.Parse( "#ff3b3b" );
			Skin.Finish = "Gloss";
			Skin.Glow = 0.2;

			// Change these
			var secondsPerTurn = 6; // one trip round the wheel
			var saturation = 0.9;   // 0 grey, 1 full colour

			void OnUpdate( float dt )
			{
				// t is the seconds since the skin started; hue is in degrees: 0 red, 120 green, 240 blue, 360 red again
				var hue = t / secondsPerTurn * 360;
				Skin.Color = Color.FromHsv( hue, saturation, 1 );
			}
			""" );

		Add( list, "Rainbow wave", "the body and the rest chasing each other round the wheel", """
			// Rainbow wave: the body and the rest of the weapon chase each other round the colour wheel
			Skin.Color = Color.Parse( "#3b8bff" );
			Part( "Body" ).Color = Color.Parse( "#ff3bd0" );
			Skin.Finish = "Gloss";

			// Change these
			var turnSpeed = 90; // degrees of hue a second
			var apart = 120;    // how far apart in hue the parts are

			void OnUpdate( float dt )
			{
				var hue = t * turnSpeed;
				// Skin is every part; a part set by name goes its own way
				Skin.Color = Color.FromHsv( hue, 0.85, 1 );
				Part( "Body" ).Color = Color.FromHsv( hue + apart, 0.85, 1 );
				Part( "Front" ).Color = Color.FromHsv( hue + apart * 2, 0.85, 1 );
			}
			""" );

		Add( list, "Heartbeat glow", "a deep red glow that beats twice, then rests", """
			// Heartbeat glow: a deep red glow that beats twice, rests, and beats again
			Skin.Color = Color.Parse( "#8a0f1e" );
			Skin.Finish = "Candy";
			Skin.Glow = 0;

			// Change these
			var beatsPerMinute = 70;

			void OnUpdate( float dt )
			{
				// Where we are in this beat, 0 to 1: Frac keeps what is after the decimal point
				var beat = Math.Frac( t * beatsPerMinute / 60 );
				// Two quick bumps, the second a little later and softer: Exp falls away fast from 1
				var first = Math.Exp( -beat * 30 );
				var second = Math.Exp( -Math.Abs( beat - 0.25 ) * 30 ) * 0.7;
				Skin.Glow = Math.Min( 1, first + second );
			}
			""" );

		Add( list, "Overheat", "every shot heats it red and glowing, then it cools", """
			// Overheat: every shot heats the weapon; it reddens and glows, then cools while you hold fire
			Skin.Color = Color.Parse( "#3a3d42" );
			Skin.Finish = "Satin metal";

			// Change these
			var cold = Color.Parse( "#3a3d42" );
			var hot = Color.Parse( "#ff4a12" );
			var heatPerShot = 0.08;
			var coolPerSecond = 0.35;

			// A variable outside the events keeps its value between them
			var heat = 0;

			var glow = Light();
			glow.Color = hot;
			glow.Size = 40;
			glow.Amount = 0;

			void OnShoot( Shot shot )
			{
				heat = Math.Min( 1, heat + heatPerShot );
			}

			void OnUpdate( float dt )
			{
				// dt is the seconds since the last frame, so it cools at the same pace however fast the game runs
				heat = Math.Max( 0, heat - coolPerSecond * dt );
				// Heat times itself stays dull for a while, then glows fast
				var shown = heat * heat;
				Skin.Color = Color.Lerp( cold, hot, shown );
				Skin.Glow = shown;
				glow.Amount = shown * 2;
			}
			""" );

		Add( list, "Muzzle light", "each shot lights the muzzle and the weapon for a blink", """
			// Muzzle light: each shot lights up the muzzle and the weapon for a blink
			Skin.Color = Color.Parse( "#2a2a2a" );
			Skin.Finish = "Gloss";

			// Change these
			var fadePerSecond = 40;

			// A light sits at the muzzle: the skin's script runs there
			var flash = Light();
			flash.Color = Color.Parse( "#ffd27a" );
			flash.Size = 120;
			flash.Amount = 0;

			void OnShoot( Shot shot )
			{
				flash.Amount = 4;
				Skin.Glow = 1;
				// Puts back what the script changed after 0.08 seconds
				Skin.Revert( 0.08 );
			}

			void OnUpdate( float dt )
			{
				flash.Amount = Math.Max( 0, flash.Amount - fadePerSecond * dt );
			}
			""" );

		Add( list, "Police lights", "red and blue taking turns, with a flashing light", """
			// Police lights: red and blue take turns, the body against the rest, with a light flashing with them
			Skin.Color = Color.Parse( "#ff1a1a" );
			Part( "Body" ).Color = Color.Parse( "#1a4dff" );
			Skin.Finish = "Gloss";
			Skin.Glow = 0.6;

			// Change these
			var red = Color.Parse( "#ff1a1a" );
			var blue = Color.Parse( "#1a4dff" );
			var flashesPerSecond = 3;

			var siren = Light();
			siren.Size = 90;
			siren.Amount = 2;

			void OnUpdate( float dt )
			{
				// Floor counts the flashes so far; % 2 tells odd from even
				var redTurn = Math.Floor( t * flashesPerSecond ) % 2 == 0;
				Skin.Color = redTurn ? red : blue;
				Part( "Body" ).Color = redTurn ? blue : red;
				siren.Color = redTurn ? red : blue;
			}
			""" );

		Add( list, "Disco", "every part jumping to a new colour on the beat", """
			// Disco: on every beat each part jumps to a new bright colour and a light flashes in time
			Skin.Color = Color.Parse( "#ff2bd6" );
			Part( "Body" ).Color = Color.Parse( "#2bd6ff" );
			Part( "Front" ).Color = Color.Parse( "#d6ff2b" );
			Skin.Finish = "Gloss";
			Skin.Glow = 0.4;

			// Change these
			var beatsPerMinute = 120;

			var lastBeat = -1;
			var strobe = Light();
			strobe.Size = 100;
			strobe.Amount = 0;

			void OnUpdate( float dt )
			{
				var beat = Math.Floor( t * beatsPerMinute / 60 );
				// Only when a new beat starts
				if ( beat != lastBeat )
				{
					lastBeat = beat;
					// Math.Random( n ) gives the same number, 0 to 1, for the same n: new colours each beat
					Skin.Color = Color.FromHsv( Math.Random( beat ) * 360, 1, 1 );
					Part( "Body" ).Color = Color.FromHsv( Math.Random( beat + 0.5 ) * 360, 1, 1 );
					Part( "Front" ).Color = Color.FromHsv( Math.Random( beat + 0.25 ) * 360, 1, 1 );
					strobe.Color = Color.FromHsv( Math.Random( beat + 0.75 ) * 360, 1, 1 );
					strobe.Amount = 3;
				}
				strobe.Amount = Math.Max( 0, strobe.Amount - dt * 12 );
			}
			""" );

		Add( list, "Glitch", "now and then its colour jumps and the front blinks out", """
			// Glitch: every so often the weapon breaks up for a moment: its colour jumps and the front blinks out
			Skin.Color = Color.Parse( "#1fd2ff" );
			Skin.Finish = "Gloss";
			Skin.Glow = 0.3;

			// Change these
			var calm = Color.Parse( "#1fd2ff" );
			var rollsPerSecond = 6; // chances a second to glitch
			var chance = 0.15;      // how many of them glitch

			void OnUpdate( float dt )
			{
				// A new roll of the dice six times a second
				var roll = Math.Floor( t * rollsPerSecond );
				if ( Math.Random( roll ) < chance )
				{
					Skin.Color = Color.FromHsv( Math.Random( roll + 0.5 ) * 360, 1, 1 );
					Part( "Front" ).Hidden = Math.Random( roll + 0.25 ) < 0.5;
				}
				else
				{
					Skin.Color = calm;
					Part( "Front" ).Hidden = false;
				}
			}
			""" );

		Add( list, "Ember core", "smouldering orange with a firelight that flickers", """
			// Ember core: a smouldering orange glow with a firelight that flickers like coals
			Skin.Color = Color.Parse( "#c2410c" );
			Skin.Finish = "Cast iron";
			Skin.Glow = 0.3;

			var fire = Light();
			fire.Color = Color.Parse( "#ff7a1f" );
			fire.Size = 70;
			fire.Amount = 1;

			void OnUpdate( float dt )
			{
				// Noise drifts smoothly between 0 and 1; a fast one and a slow one make coals that shimmer and swell
				var flicker = Math.Noise( t * 8 ) * 0.6 + Math.Noise( t * 1.5 ) * 0.4;
				fire.Amount = 0.6 + flicker * 1.6;
				Skin.Glow = 0.2 + flicker * 0.5;
			}
			""" );

		Add( list, "Toxic", "bubbling green that breathes a sickly glow", """
			// Toxic: sickly green with bubbles rising through it, breathing a glow and a green light
			Skin.Color = Color.Parse( "#3dff3a" );
			Skin.Finish = "Gloss";
			Skin.Pattern = "Dots";
			Skin.PatternColor = Color.Parse( "#0f3d0e" );
			Skin.PatternScroll = 0.3;
			Skin.Glow = 0.4;

			var ooze = Light();
			ooze.Color = Color.Parse( "#5aff3a" );
			ooze.Size = 60;

			void OnUpdate( float dt )
			{
				// Sin swings from -1 to 1; half of it plus a half is a 0 to 1 breath
				var breath = Math.Sin( t * 2 ) * 0.5 + 0.5;
				Skin.Glow = 0.25 + breath * 0.5;
				ooze.Amount = 0.5 + breath;
			}
			""" );

		Add( list, "Reload flash", "reloading floods it with white light that fades", """
			// Reload flash: reloading floods the weapon with white light that fades back to its colour
			Skin.Color = Color.Parse( "#295fc4" );
			Skin.Finish = "Gloss";

			// Change these
			var rest = Color.Parse( "#295fc4" );
			var white = Color.Parse( "#ffffff" );
			var fadeSeconds = 0.6;

			var flash = 0; // 1 just reloaded, 0 back to normal
			var light = Light();
			light.Color = white;
			light.Size = 80;
			light.Amount = 0;

			void OnReload()
			{
				flash = 1;
			}

			void OnUpdate( float dt )
			{
				// Nothing to do until the next reload
				if ( flash > 0 )
				{
					flash = Math.Max( 0, flash - dt / fadeSeconds );
					Skin.Color = Color.Lerp( rest, white, flash );
					Skin.Glow = flash;
					light.Amount = flash * 3;
				}
			}
			""" );

		Add( list, "Frost", "frost creeps over it while you stand still; a shot shakes it off", """
			// Frost: stand still and frost creeps over the weapon; moving thaws it and a shot shakes it off
			Skin.Color = Color.Parse( "#2d3a4a" );
			Skin.Finish = "Satin metal";

			// Change these
			var warm = Color.Parse( "#2d3a4a" );
			var ice = Color.Parse( "#cfeeff" );
			var secondsToFreeze = 6;

			var frost = 0;

			void OnShoot( Shot shot )
			{
				frost = 0;
			}

			void OnUpdate( float dt )
			{
				// moving is true while you walk or run
				if ( moving ) frost = Math.Max( 0, frost - dt / secondsToFreeze );
				else frost = Math.Min( 1, frost + dt / secondsToFreeze );
				Skin.Color = Color.Lerp( warm, ice, frost );
				Skin.Roughness = 0.3 + frost * 0.6; // frost is matte
				Skin.Glow = frost * 0.15;
			}
			""" );

		Add( list, "Hard light", "see-through blue light with rolling scan lines", """
			// Hard light: see-through blue light with scan lines rolling along it, flickering now and then
			// The scan lines are the look alone: a scaled pattern that scrolls
			Skin.Color = Color.Parse( "#4fd8ff" );
			Skin.Finish = "Glass";
			Skin.Glow = 0.8;
			Skin.Pattern = "Stripes";
			Skin.PatternColor = Color.Parse( "#bff4ff" );
			Skin.PatternScale = 4;
			Skin.PatternScroll = 1;

			void OnUpdate( float dt )
			{
				// Steady, with a short dip when the noise runs high
				var n = Math.Noise( t * 6 );
				Skin.Glow = n > 0.8 ? 0.3 : 0.8;
			}
			""" );

		Add( list, "Lava", "dark crust over molten veins that crawl and swell", """
			// Lava: dark crust over molten veins that crawl along the weapon, the heat swelling and easing
			Skin.Color = Color.Parse( "#1a0d08" );
			Skin.Finish = "Clay";
			Skin.Pattern = "Marble";
			Skin.PatternColor = Color.Parse( "#ff5a00" );
			Skin.PatternScroll = 0.15;
			Skin.Glow = 0.5;

			// Change these
			var cooler = Color.Parse( "#ff3a00" );
			var hotter = Color.Parse( "#ffb000" );

			var heat = Light();
			heat.Color = Color.Parse( "#ff5a00" );
			heat.Size = 60;

			void OnUpdate( float dt )
			{
				var swell = Math.Sin( t * 1.2 ) * 0.5 + 0.5;
				Skin.Glow = 0.35 + swell * 0.5;
				Skin.PatternColor = Color.Lerp( cooler, hotter, swell );
				heat.Amount = 0.5 + swell;
			}
			""" );

		Add( list, "Adrenaline", "sprinting pumps it full of red light", """
			// Adrenaline: sprinting pumps the weapon full of red light; walking lets it fade back
			Skin.Color = Color.Parse( "#2b2b2b" );
			Skin.Finish = "Gloss";

			// Change these
			var calm = Color.Parse( "#2b2b2b" );
			var rush = Color.Parse( "#ff2040" );
			var catchUp = 3; // how fast it follows, higher is faster

			var charge = 0;

			void OnUpdate( float dt )
			{
				// sprinting is true while you sprint; charge eases towards 1 then, and towards 0 otherwise
				var target = sprinting ? 1 : 0;
				charge += (target - charge) * Math.Min( 1, dt * catchUp );
				Skin.Color = Color.Lerp( calm, rush, charge );
				Skin.Glow = charge * 0.7;
			}
			""" );

		Add( list, "Shot by shot", "every shot turns it a step round the colour wheel", """
			// Shot by shot: every shot turns the weapon a step further round the colour wheel
			Skin.Color = Color.Parse( "#ff3b3b" );
			Skin.Finish = "Candy";

			// Change these
			var step = 30; // degrees of hue a shot: 30 is twelve shots round the wheel

			// A counter: kept between shots
			var hue = 0;

			void OnShoot( Shot shot )
			{
				hue = (hue + step) % 360;
				Skin.Color = Color.FromHsv( hue, 0.9, 1 );
			}
			""" );

		Add( list, "Last stand", "pulses red at low health, faster near the end", """
			// Last stand: at low health the weapon pulses red, faster the closer you are to the end
			Skin.Color = Color.Parse( "#d0d3d8" );
			Skin.Finish = "Satin metal";

			// Change these
			var lowHealth = 35;
			var steel = Color.Parse( "#d0d3d8" );
			var danger = Color.Parse( "#ff1a1a" );

			void OnUpdate( float dt )
			{
				// 0 at the line, 1 at no health left; health is 0 to 100
				var low = health < lowHealth ? 1 - health / lowHealth : 0;
				// From two pulses a second at the line to six near the end
				var pulse = Math.Sin( t * Math.PI * 2 * (2 + low * 4) ) * 0.5 + 0.5;
				var amount = low > 0 ? 0.3 + pulse * 0.7 : 0;
				Skin.Color = Color.Lerp( steel, danger, amount );
				Skin.Glow = amount * 0.6;
			}
			""" );

		Add( list, "Gold rush", "every kill turns it gold for two seconds", """
			// Gold rush: every kill turns the weapon gold and glowing for two seconds
			Skin.Color = Color.Parse( "#3a3a3a" );
			Skin.Finish = "Gloss";

			void OnKill()
			{
				Skin.Finish = "Gold";
				Skin.Color = Color.Parse( "#ffffff" ); // white leaves the gold its own colour
				Skin.Glow = 0.4;
				// Everything the script changed goes back in two seconds
				Skin.Revert( 2 );
			}
			""" );
	}

	static void Add( List<PicassoItemPreset> list, string name, string about, string source )
	{
		var preset = new PicassoItemPreset();
		preset.Name = name;
		preset.Kind = PicassoItemPreset.SkinKind;
		preset.Category = PicassoItemPreset.ScriptCategory;
		preset.About = about;
		preset.Animated = true;
		preset.Source = source + "\n";
		list.Add( preset );
	}
}
