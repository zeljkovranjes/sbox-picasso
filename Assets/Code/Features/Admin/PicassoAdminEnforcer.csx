/// <summary>
/// On every player's machine: what the host set on your character shows on your own body too. While a force sets
/// parts of your appearance (<see cref="PicassoAdminForce"/>: look, cosmetics, paint, effects), the texts the host
/// wrote on your appearance object are tried on (the features' try-ons: nothing of yours is saved or changed), and
/// taken off when the host gives your character back. Others already see the host's texts. Tells you in a toast when
/// a force starts or ends (<see cref="Tell"/>, which the model selector uses too). The host is never forced.
/// Checked twice a second; a try-on is asked again only when its text changed or something took it off.
/// </summary>
public sealed class PicassoAdminEnforcer : GameObjectSystem
{
	const float CheckSeconds = 0.5f;

	GameObject _hud;
	string _forceKey = "";
	// A notice waiting for the screen panel to be built
	string _waiting = "";
	float _checkedAt = -100f;
	// How many parts were worn when last logged
	int _wornCount;
	// The texts last tried on, and what they read as (parsed once per text)
	string _lookText;
	PicassoAppearanceLook _look;
	string _cosmeticsText;
	PicassoAppearanceCosmetics _cosmetics;
	string _paintText;
	string _effectsText;
	bool[] _wearing = new bool[4];

	public PicassoAdminEnforcer( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		// After the network (StartUpdate 1) and the rules (0), before the features dress your body (FinishUpdate)
		Listen( GameObjectSystem.Stage.StartUpdate, 3, Update, "PicassoAdminEnforcer" );
	}

	/// <summary>What the host set on your character now (null: nothing).</summary>
	public PicassoAdminForce Force { get; private set; }

	/// <summary>How many parts of your appearance are tried on for a force now (checks).</summary>
	public int Wearing
	{
		get
		{
			var count = 0;
			for ( int i = 0; i < _wearing.Length; i++ )
				if ( _wearing[i] ) count++;
			return count;
		}
	}

	/// <summary>Shows <paramref name="text"/> in a toast over the game's screen (and over the menu when it is open).</summary>
	public void Tell( string text )
	{
		var hud = Hud();
		if ( hud is null || hud.Panel is null )
		{
			// Its screen panel is built next frame: shown then
			_waiting = text ?? "";
			return;
		}
		_waiting = "";
		hud.Theme();
		PicassoToasts.Show( hud.Panel, text ?? "", "info", "", null );
	}

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		var now = RealTime.Now;
		if ( _waiting != "" ) Tell( _waiting );
		if ( now - _checkedAt < CheckSeconds ) return;
		_checkedAt = now;

		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var force = rules is null ? null : rules.ForceOn( Connection.Local );
		var key = force is null ? "" : force.Player + "/" + force.Since;
		if ( key != _forceKey )
		{
			// Once per change, in the game's log too (what a player was shown, for the server's records)
			var words = force is not null ? force.Words + " (" + force.Summary() + ")" : "The server owner gave you your character back.";
			Log.Info( "Picasso: " + words );
			Tell( force is not null ? force.Words : words );
			_forceKey = key;
		}
		Force = force;
		Wear( force );
		var wearing = Wearing;
		if ( wearing != _wornCount )
		{
			_wornCount = wearing;
			Log.Info( "Picasso: parts of your appearance set by the server owner, on you now: " + wearing );
		}
	}

	// Each part the force sets is tried on from your object's text; the others are yours
	void Wear( PicassoAdminForce force )
	{
		var appearance = Scene.GetSystem<PicassoAppearanceSystem>();
		var net = appearance is null ? null : appearance.Mine;
		var has = net is not null && net.IsValid();

		var looks = Scene.GetSystem<PicassoLookSystem>();
		if ( looks is not null )
		{
			if ( force is not null && force.Look )
			{
				var text = has ? net.Look ?? "" : "";
				if ( text != _lookText || !looks.IsTryingOn || !_wearing[0] )
				{
					_lookText = text;
					_look = ReadLook( text );
					var fits = _look is not null && _look.Look is not null && PicassoCharacterBinding.Same( _look.Character, looks.Character );
					looks.TryOn( fits ? _look.Look : new PicassoLook() );
					_wearing[0] = true;
				}
			}
			else if ( _wearing[0] )
			{
				looks.StopTryOn();
				_wearing[0] = false;
				_lookText = null;
			}
		}

		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		if ( dresser is not null )
		{
			if ( force is not null && force.Cosmetics )
			{
				var text = has ? net.Cosmetics ?? "" : "";
				if ( text != _cosmeticsText || !dresser.IsTryingOn || !_wearing[1] )
				{
					_cosmeticsText = text;
					_cosmetics = ReadCosmetics( text );
					var fits = _cosmetics is not null && _cosmetics.Worn is not null && PicassoCharacterBinding.Same( _cosmetics.Character, dresser.Character );
					dresser.TryOnAll( fits ? _cosmetics.Worn : new List<PicassoCosmetic>() );
					_wearing[1] = true;
				}
			}
			else if ( _wearing[1] )
			{
				dresser.StopTryOn();
				_wearing[1] = false;
				_cosmeticsText = null;
			}
		}

		var paint = Scene.GetSystem<PicassoBodyPaintSystem>();
		if ( paint is not null )
		{
			if ( force is not null && force.Paint )
			{
				var text = has ? net.Paint ?? "" : "";
				if ( text != _paintText || !paint.IsTryingOn || !_wearing[2] )
				{
					_paintText = text;
					paint.TryOn( text );
					_wearing[2] = true;
				}
			}
			else if ( _wearing[2] )
			{
				paint.StopTryOn();
				_wearing[2] = false;
				_paintText = null;
			}
		}

		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is not null )
		{
			if ( force is not null && force.Effects )
			{
				var text = has ? net.Effects ?? "" : "";
				if ( text != _effectsText || !effects.IsTryingOnOutfit || !_wearing[3] )
				{
					_effectsText = text;
					effects.TryOnOutfit( text );
					_wearing[3] = true;
				}
			}
			else if ( _wearing[3] )
			{
				effects.StopTryOnOutfit();
				_wearing[3] = false;
				_effectsText = null;
			}
		}
	}

	static PicassoAppearanceLook ReadLook( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return null;
		try
		{
			return Json.Deserialize<PicassoAppearanceLook>( text );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	static PicassoAppearanceCosmetics ReadCosmetics( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return null;
		try
		{
			return Json.Deserialize<PicassoAppearanceCosmetics>( text );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	// The toasts' own screen panel over the game (and the menu), made once and found again after a reload
	PicassoAdminHud Hud()
	{
		if ( _hud.IsValid() )
		{
			var kept = _hud.GetComponent<PicassoAdminHud>();
			if ( kept is not null ) return kept;
		}
		foreach ( var go in Scene.GetAllObjects( false ) )
		{
			var found = go.GetComponent<PicassoAdminHud>( true );
			if ( found is null ) continue;
			_hud = go;
			return found;
		}
		_hud = new GameObject( true, "Picasso admin notices" );
		_hud.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_hud.NetworkMode = NetworkMode.Never;
		var screen = _hud.AddComponent<ScreenPanel>();
		screen.ZIndex = 300;
		return _hud.AddComponent<PicassoAdminHud>();
	}
}
