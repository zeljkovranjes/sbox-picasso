/// <summary>
/// The Workshop tiles' and item page's real pictures, made by two shared still caches (<see cref="PicassoStillCache"/>,
/// each with its own tag, folder under <c>FileSystem.Data</c> and spot far below the world): items (skins, a weapon
/// effect's weapon) seen from the side as Weapons' cards are, and bodies (hooked kinds) seen three quarters from the
/// front. One render at a time per cache, only for shares shown, kept on disk so a picture is made once per machine,
/// freed when no longer shown.
/// - Weapon skins and cosmetic skins: their item (weapon or cosmetic, only from the known lists,
///   <see cref="PicassoWorkshopApply.PreviewModel"/>) wearing the share's look, dressed by Weapons' skin dresser.
/// - Weapon effects: the weapon they were made on, as it comes.
/// - Outfits, effects, view models and animations: the model and dressing their owners register
///   (<see cref="PicassoWorkshopSystem.RegisterStill"/>, <see cref="PicassoWorkshopStillHooks"/>), settled 3 frames.
/// - Stickers: their design's own picture from the sticker system. Poses keep their own picture (in the item).
/// A picture is keyed by the share's id and fingerprint (its content: a new version makes a new picture); its item is
/// fetched first (the listing carries none). The placeholder shows while it waits, and stays when it can't be made.
/// </summary>
public sealed class PicassoWorkshopStills
{
	const string Tag = "picasso-workshop-still";
	const string Folder = "picasso/workshop-stills";
	const string BodyTag = "picasso-workshop-body";
	// "3": bodies stand idle on the citizen with your picked model put on as players see it (earlier pictures stood in
	// the bind pose: a picked model loaded straight has no anim graph)
	// "4": effects drawn with all their afterimages (made again after the effects' still fix)
	// "5": kept by the body drawn too, and taken only once a picked model's switch glitch is over (pictures before
	// could hold the old and the new body over each other)
	// "6": effects drawn alone with their glow
	const string BodyFolder = "picasso/workshop-bodies6";
	// Your picked player model's id with the models feature while a body picture wears it
	const string BodyModelId = "picasso-workshop-still-model";
	const int Size = 256;
	// Seconds a body stands in its idle pose before it is drawn (out of the bind pose, as loadout pictures do), and the
	// most a body waits for its owner's dressing (an effect may take 2.6 s to show)
	const float IdleSeconds = 0.6f;
	// (a picked model may take PicassoModelsStillBody.ModelWait to arrive first)
	const float BodyWaitSeconds = 24f;

	PicassoWorkshopSystem _workshop;
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	// Items (skins on their weapon or cosmetic) and bodies (outfits, effects, view models, animations: hooked kinds)
	PicassoStillCache _items;
	PicassoStillCache _bodies;
	PicassoWeaponSystem _weapons;
	// Stickers show as themselves: their design's own picture from the sticker system (drawn and shared there)
	PicassoStickerSystem _stickers;
	List<PicassoStickerTexture> _stickerPictures = new List<PicassoStickerTexture>();
	PicassoItemSkinDresser _dresser;
	// Pictures on their way: the panel each goes into, and its share
	List<Sandbox.UI.Panel> _panels = new List<Sandbox.UI.Panel>();
	List<PicassoShare> _shares = new List<PicassoShare>();

	public PicassoWorkshopStills( PicassoWorkshopSystem workshop, Scene scene )
	{
		_workshop = workshop;
		_weapons = scene.GetSystem<PicassoWeaponSystem>();
		_stickers = scene.GetSystem<PicassoStickerSystem>();
		_look = scene.GetSystem<PicassoLookSystem>();
		// Their own spots: Models' stills stand at (8000, 0, -30000), Weapons' at (-8000, 0, -30000)
		_items = new PicassoStillCache( Tag, Folder, Size );
		_items.Spot = new Vector3( 0f, 16000f, -30000f );
		_items.View = new Angles( 10f, 115f, 0f );
		System.Func<SkinnedModelRenderer, bool> dressItem = DressItem;
		_items.Dress = dressItem;
		System.Action<SkinnedModelRenderer> undressItem = stand => { if ( _dresser is not null ) _dresser.Clear(); };
		_items.Undress = undressItem;
		// Bodies face the viewer, 30 degrees off the camera (a body faces +x; yaw 180 looks at its front)
		_bodies = new PicassoStillCache( BodyTag, BodyFolder, Size );
		_bodies.Spot = new Vector3( 0f, -16000f, -30000f );
		_bodies.View = new Angles( 8f, 210f, 0f );
		_bodies.WaitSeconds = BodyWaitSeconds;
		// Glowing parts (fx lines, additive sprites, trails) stay in the picture: an effect drawn alone may be only glow
		_bodies.KeepsGlow = true;
		System.Func<SkinnedModelRenderer, bool> dressBody = DressBody;
		_bodies.Dress = dressBody;
		System.Action<SkinnedModelRenderer> undressBody = UndressBody;
		_bodies.Undress = undressBody;
		_body = new PicassoModelsStillBody( scene, BodyModelId );
		_models = scene.GetSystem<PicassoModelsSystem>();
		if ( _weapons is null ) return;
		_dresser = _weapons.NewDresser();
	}

	// The body pictures' stand-in as players see it (idle citizen, your picked model on it), and your worn model
	PicassoModelsStillBody _body;
	PicassoModelsSystem _models;
	// The renderer the owner's hooks dressed (the shown body, or the stand-in for an animation's pose)
	SkinnedModelRenderer _dressed;

	// Your picked player model (null for the original), worn on the citizen when a body picture shows your model
	PicassoModelChoice Worn() => _models is null ? null : PicassoModelsStillBody.Picked( _models.Worn );

	void UndressBody( SkinnedModelRenderer stand )
	{
		if ( _hooks is not null && _hooks.Undress is not null && _dressed is not null && _dressed.IsValid() ) _hooks.Undress.Invoke( _dressed );
		_hooks = null;
		_dressed = null;
		_body.Stop( stand );
	}

	// The owner's hooks for the share being made (its dress data is "id\nkind\npicked\nitem", picked your picked
	// model's choice as JSON when the picture wears it: the one its key names, not whatever you wear by then), with Making set
	PicassoWorkshopStillHooks Hooked( string source )
	{
		var first = source.IndexOf( '\n' );
		var second = first < 0 ? -1 : source.IndexOf( '\n', first + 1 );
		var third = second < 0 ? -1 : source.IndexOf( '\n', second + 1 );
		if ( third < 0 ) return null;
		var hooks = _workshop.StillHooks( source.Substring( first + 1, second - first - 1 ) );
		if ( hooks is null ) return null;
		if ( _hooks != hooks || _ask.Id != source.Substring( 0, first ) )
		{
			_ask.Id = source.Substring( 0, first );
			_ask.Kind = hooks.Kind;
			_ask.Item = source.Substring( third + 1 );
			_picked = third > second + 1 ? Choice( source.Substring( second + 1, third - second - 1 ) ) : null;
			_ask.MyModel = Mine();
			hooks.Tag = BodyTag;
			hooks.Making = _ask;
			_settled = 0;
			_idleSince = -1f;
			_dressed = null;
			_hooks = hooks;
		}
		return hooks;
	}

	/// <summary>The player's own character model now (the page's, for hooks' asks).</summary>
	public System.Func<string> MyModel { get; set; }

	string Mine() => MyModel is null ? "" : MyModel.Invoke() ?? "";

	/// <summary>How many pictures are kept, and how many wait (for checks).</summary>
	public int Count => _items.Count + _bodies.Count;
	public int Waiting => _items.Waiting + _bodies.Waiting + _panels.Count;

	// Other kinds' pictures, given by their owners (PicassoWorkshopSystem.RegisterStill)
	PicassoWorkshopStillHooks _hooks;
	PicassoWorkshopStillAsk _ask = new PicassoWorkshopStillAsk();
	// The ask a hook's Model reads while tiles are filled (not the one a picture being made is dressed from)
	PicassoWorkshopStillAsk _query = new PicassoWorkshopStillAsk();
	int _settled;
	// The picked model the body being made wears (null: none)
	PicassoModelChoice _picked;

	static PicassoModelChoice Choice( string json )
	{
		try
		{
			return PicassoModelsStillBody.Picked( Json.Deserialize<PicassoModelChoice>( json ) );
		}
		catch ( Exception )
		{
			return null;
		}
	}
	// When the body being made started standing idle (-1: not yet)
	float _idleSince = -1f;

	/// <summary>Whether <paramref name="share"/>'s kind gets a made picture here.</summary>
	public bool Makes( PicassoShare share )
	{
		var kind = share.Kind;
		if ( _workshop.StillHooks( kind ) is not null ) return true;
		if ( kind == PicassoShareRules.StickerKind ) return _stickers is not null;
		if ( kind == PicassoShareRules.EyesKind ) return _look is not null;
		if ( _weapons is null ) return false;
		return kind == PicassoShareRules.SkinKind || kind == PicassoShareRules.CosmeticSkinKind || kind == PicassoShareRules.WeaponEffectKind;
	}

	// The model a share's picture shows: from its owner's hooks (their known list) or Apply's known lists
	string ModelOf( PicassoShare share, string item )
	{
		var hooks = _workshop.StillHooks( share.Kind );
		if ( hooks is null || hooks.Model is null ) return _workshop.Apply.PreviewModel( share );
		if ( item is null ) return "";
		_query.Id = share.Id;
		_query.Kind = share.Kind;
		_query.Item = item;
		_query.MadeFor = share.Model ?? "";
		_query.MyModel = Mine();
		return hooks.Model.Invoke( _query ) ?? "";
	}

	/// <summary>
	/// Puts <paramref name="share"/>'s picture on <paramref name="picture"/> (a panel filling its tile's picture area) at
	/// once when it is kept, else when it is made (<see cref="Step"/>); false when its kind gets none here.
	/// </summary>
	public bool Show( Sandbox.UI.Panel picture, PicassoShare share )
	{
		if ( !Makes( share ) ) return false;
		if ( share.Kind != PicassoShareRules.StickerKind && share.Kind != PicassoShareRules.EyesKind && _workshop.StillHooks( share.Kind ) is null && _workshop.Apply.PreviewModel( share ) == "" ) return false;
		picture.AddClass( "waiting" );
		_panels.Add( picture );
		_shares.Add( share );
		Fill( _panels.Count - 1 );
		return true;
	}

	/// <summary>Before a list is built: nothing is in use until shown again.</summary>
	public void Hold()
	{
		_items.Hold();
		_bodies.Hold();
		_look?.HoldEyeStills();
		ReleaseStickers();
		// Pictures still waiting stay: the list's tiles go with the list (their panels leave the tree and are forgotten
		// in Fill), the item page's picture is asked for again before the sweep
	}

	/// <summary>After a list is built: pictures nothing showed since <see cref="Hold"/> are freed.</summary>
	public void Sweep()
	{
		// Everything still waiting is asked for again first (the item page's picture, built outside the list), so the
		// sweep keeps it
		_stepping = false;
		for ( int i = _panels.Count - 1; i >= 0; i-- ) Fill( i );
		_items.Sweep();
		_bodies.Sweep();
		_look?.SweepEyeStills();
	}

	/// <summary>Every frame while the window is open: one stage of the picture being made, and finished ones put in place.</summary>
	public void Step()
	{
		if ( _panels.Count == 0 ) return;
		_items.Step();
		_bodies.Step();
		_eyesAsking = false;
		_stepping = true;
		for ( int i = _panels.Count - 1; i >= 0; i-- ) Fill( i );
		_stepping = false;
		if ( _eyesAsking ) _eyesAskedAt = RealTime.Now;
		_eyesAsking = false;
	}

	// Whether Fill runs from Step (eye pictures spaced EyesEvery apart) or from a build or sweep (asked at once)
	bool _stepping;

	/// <summary>Frees every picture (the window closed).</summary>
	public void Destroy()
	{
		ReleaseStickers();
		_panels.Clear();
		_shares.Clear();
		_items.Destroy();
		_bodies.Destroy();
	}

	// The picture at <paramref name="i"/>: asked for once its item is here (its look is in it), put in place once made
	void Fill( int i )
	{
		var picture = _panels[i];
		var share = _shares[i];
		if ( picture is null || !picture.IsValid() )
		{
			Forget( i );
			return;
		}
		// The item: asked for once (ungated, like a pose tile's picture), read again each frame until it is here
		var item = share.Kind == PicassoShareRules.WeaponEffectKind && _workshop.StillHooks( share.Kind ) is null ? "" : _workshop.ItemOf( share.Id );
		if ( item is null ) return;
		if ( share.Kind == PicassoShareRules.StickerKind )
		{
			FillSticker( i, picture, item );
			return;
		}
		if ( share.Kind == PicassoShareRules.EyesKind )
		{
			FillEyes( i, picture, share, item );
			return;
		}
		var hooked = _workshop.StillHooks( share.Kind ) is not null;
		// Hooked kinds dress from the whole item (prefixed with the share's id and kind, see Dress); skins from their code
		var model = ModelOf( share, item );
		if ( model == "" )
		{
			Forget( i );
			return;
		}
		// Your own model when it is a picked one: the citizen stands in and it goes on as players see it (its own file
		// has no anim graph: it would stand in its bind pose)
		var worn = hooked && model == Mine() ? Worn() : null;
		if ( worn is not null ) model = PicassoModelsStillBody.Citizen;
		var picked = worn is null ? "" : Json.Serialize( worn ).Replace( "\n", "" );
		var source = hooked ? share.Id + "\n" + share.Kind + "\n" + picked + "\n" + item : share.Kind == PicassoShareRules.WeaponEffectKind ? "" : _contents.Source( item );
		// Skins: also by the finishes their look names as they are here (Weapons' key), so an edited finish makes a new one
		var key = !hooked && source != "" && _weapons is not null ? share.Id + "-" + _weapons.StillKey( model, source ) : KeyOf( share ) + "-" + PicassoFingerprint.Of( model + "|" + (worn is null ? "" : worn.Key) );
		var cache = hooked ? _bodies : _items;
		var still = cache.Still( key, model, source );
		if ( still is null && !cache.Failed( key ) ) return;
		if ( still is not null )
		{
			picture.Style.SetBackgroundImage( still );
			picture.RemoveClass( "waiting" );
			picture.AddClass( "ready" );
			// The tile's picture area: the kind's art steps aside for it
			if ( picture.Parent is not null ) picture.Parent.AddClass( "still-ready" );
		}
		Forget( i );
	}

	// A sticker's picture: its design drawn by the sticker system, held while shown
	void FillSticker( int i, Sandbox.UI.Panel picture, string item )
	{
		var design = PicassoWorkshopStickers.Read( item );
		if ( design is null )
		{
			Forget( i );
			return;
		}
		var pictures = _stickers.Textures.Of( design );
		if ( !_stickerPictures.Contains( pictures ) )
		{
			_stickers.Textures.Use( pictures );
			_stickerPictures.Add( pictures );
		}
		if ( !pictures.Ready )
		{
			if ( pictures.Errors.Count > 0 ) Forget( i );
			return;
		}
		if ( pictures.Colour is not null )
		{
			picture.Style.SetBackgroundImage( pictures.Colour );
			picture.RemoveClass( "waiting" );
			picture.AddClass( "ready" );
			if ( picture.Parent is not null ) picture.Parent.AddClass( "still-ready" );
		}
		Forget( i );
	}

	// Eyes as one eyeball wearing them (Customize's close-up, kept on disk), asked for at most every EyesEvery seconds
	// while it waits its turn; eyes that can't be read keep the kind's art
	void FillEyes( int i, Sandbox.UI.Panel picture, PicassoShare share, string item )
	{
		var eyes = PicassoLookSystem.ReadEyes( item );
		if ( eyes is null || _look is null )
		{
			Forget( i );
			return;
		}
		if ( _stepping && RealTime.Now - _eyesAskedAt < EyesEvery && !_eyesAsking ) return;
		_eyesAsking = true;
		var still = _look.EyeStill( share.Id, eyes );
		if ( still is null )
		{
			if ( _look.EyeStillFailed( share.Id ) ) Forget( i );
			return;
		}
		picture.Style.SetBackgroundImage( still );
		picture.RemoveClass( "waiting" );
		picture.AddClass( "ready" );
		if ( picture.Parent is not null ) picture.Parent.AddClass( "still-ready" );
		Forget( i );
	}

	// Eye pictures: the look system that makes them, and when they were last asked for (every EyesEvery seconds, all
	// waiting tiles in that frame)
	PicassoLookSystem _look;
	const float EyesEvery = 0.3f;
	float _eyesAskedAt = -10f;
	bool _eyesAsking;

	void ReleaseStickers()
	{
		if ( _stickers is not null ) foreach ( var pictures in _stickerPictures ) _stickers.Textures.Release( pictures );
		_stickerPictures.Clear();
	}

	void Forget( int i )
	{
		_panels.RemoveAt( i );
		_shares.RemoveAt( i );
	}

	// A picture's key: the share and its content (hex only, so it is its own file name)
	static string KeyOf( PicassoShare share ) => share.Fingerprint == "" ? share.Id : share.Id + "-" + share.Fingerprint;

	// A body dressed by its kind's owner: true once it says the look is on and 3 more frames passed
	bool DressBody( SkinnedModelRenderer stand )
	{
		var hooks = Hooked( _bodies.DressData );
		if ( hooks is null ) return true;
		// Once per body: it stands idle (anim graph on) and your picked model goes on it as players see it; the owner
		// dresses the body shown once it is on (an animation's pose goes on the stand-in, which the model follows)
		if ( _dressed is null )
		{
			if ( stand is null || !stand.IsValid() ) return true;
			if ( _idleSince < 0f )
			{
				_body.Start( stand, _picked );
				_idleSince = RealTime.Now;
			}
			if ( !_body.On( stand ) ) return false;
			_dressed = hooks.Kind == PicassoShareRules.AnimationKind ? stand : PicassoModelsStillBody.Shown( stand );
			_idleSince = RealTime.Now;
		}
		// Some looks show a frame or two after their owner says they're on (Paint's pictures)
		if ( hooks.Dress is not null && !hooks.Dress.Invoke( _dressed ) )
		{
			_settled = 0;
			return false;
		}
		_settled++;
		return _settled > 3 && RealTime.Now - _idleSince >= IdleSeconds;
	}

	// The item wearing the share's look (Weapons' own still dressing): true once its parts and patterns are ready
	bool DressItem( SkinnedModelRenderer stand )
	{
		var source = _items.DressData;
		if ( source == "" || _weapons is null ) return true;
		return _weapons.DressStill( _dresser, stand, source );
	}
}
