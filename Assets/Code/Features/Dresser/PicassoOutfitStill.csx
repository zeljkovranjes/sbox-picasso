/// <summary>
/// The Workshop's picture of a shared outfit (<see cref="PicassoWorkshopStillHooks"/>, kind "outfit"): a stand-in of a
/// known body wearing the outfit's cosmetics, look (Customize) and body paint (Paint), put on through the same paths
/// other players' appearances use (<c>ShowRemote</c> of each system, with a sight that always counts as near), so
/// cosmetics are fitted as anyone's are. <see cref="Dress"/> is true once every cosmetic that can be built is placed.
/// Registered by <see cref="PicassoDresserSystem"/> once the Workshop system is there.
/// </summary>
public sealed class PicassoOutfitStill
{
	const string StandInId = "picasso-still-outfit";
	// The bodies a picture may show besides your own: the stock citizen and the human citizen, one model whose sex and
	// head are body groups (the outfit's look sets them); never a path read from the share
	const string Human = "models/citizen_human/human.vmdl";
	string[] _bodies = new string[] { "models/citizen/citizen.vmdl", Human };

	Scene _scene;
	PicassoAppearanceSight _sight = new PicassoAppearanceSight();
	// The share and the stand-in dressed now (another of either dresses afresh)
	string _dressedFor = "";
	SkinnedModelRenderer _dressedOn;

	public PicassoOutfitStill( Scene scene )
	{
		_scene = scene;
		_sight.Everything();
		Hooks = new PicassoWorkshopStillHooks();
		Hooks.Kind = "outfit";
		System.Func<PicassoWorkshopStillAsk, string> model = ModelFor;
		System.Func<SkinnedModelRenderer, bool> dress = Dress;
		System.Action<SkinnedModelRenderer> undress = Undress;
		Hooks.Model = model;
		Hooks.Dress = dress;
		Hooks.Undress = undress;
	}

	/// <summary>The hooks the Workshop draws outfits with.</summary>
	public PicassoWorkshopStillHooks Hooks { get; private set; }

	// The body the picture shows: the one it was made for when that is a stock citizen or yours, else yours. Outfits made
	// on the human citizen's old male or female models (no longer shipped) show on the one human model
	string ModelFor( PicassoWorkshopStillAsk ask )
	{
		var made = (ask.MadeFor ?? "").ToLowerInvariant();
		var mine = ask.MyModel ?? "";
		if ( made != "" && made == mine.ToLowerInvariant() ) return mine;
		if ( made.StartsWith( "models/citizen_human/" ) && made.EndsWith( ".vmdl" ) ) return Human;
		foreach ( var body in _bodies )
			if ( body == made ) return body;
		return mine;
	}

	// Puts the outfit being made on the stand-in (once per share and stand-in), then waits for its cosmetics to be placed
	bool Dress( SkinnedModelRenderer stand )
	{
		var ask = Hooks.Making;
		if ( ask is null || !stand.IsValid() ) return true;
		var dresser = _scene.GetSystem<PicassoDresserSystem>();
		if ( ask.Id != _dressedFor || stand != _dressedOn )
		{
			Undress( _dressedOn );
			_dressedFor = ask.Id;
			_dressedOn = stand;
			var outfit = Read( ask.Item );
			if ( outfit is null ) return true;

			dresser.ShowRemote( StandInId, stand, Known( dresser, outfit.Cosmetics ), _sight );
			var looks = _scene.GetSystem<PicassoLookSystem>();
			if ( looks is not null && outfit.Look is not null ) looks.ShowRemote( StandInId, stand, outfit.Look, _sight );
			var paint = _scene.GetSystem<PicassoBodyPaintSystem>();
			var record = ReadPaint( outfit.Paint );
			if ( paint is not null && record is not null ) paint.ShowRemote( StandInId, stand, record, outfit.Paint.Md5(), _sight );
			return false;
		}
		return dresser.RemoteDressed( StandInId );
	}

	void Undress( SkinnedModelRenderer stand )
	{
		if ( _dressedOn is null ) return;
		_scene.GetSystem<PicassoDresserSystem>().ForgetRemote( StandInId );
		_scene.GetSystem<PicassoLookSystem>()?.ForgetRemote( StandInId );
		_scene.GetSystem<PicassoBodyPaintSystem>()?.ForgetRemote( StandInId );
		_dressedOn = null;
		_dressedFor = "";
	}

	// The outfit's cosmetics the catalog already holds (stock, or loaded this session): a picture drawn without a click
	// never loads clothing by a path from the share nor fetches a Workshop package; the share itself isn't changed
	static List<PicassoCosmetic> Known( PicassoDresserSystem dresser, List<PicassoCosmetic> worn )
	{
		var known = new List<PicassoCosmetic>();
		if ( worn is null ) return known;
		foreach ( var cosmetic in worn )
			if ( cosmetic is not null && string.IsNullOrEmpty( cosmetic.Package ) && dresser.Catalog.Find( cosmetic.Item ) is not null ) known.Add( cosmetic );
		return known;
	}

	static PicassoOutfit Read( string json )
	{
		if ( string.IsNullOrEmpty( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoOutfit>( json );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	static PicassoPaintSave ReadPaint( string json )
	{
		if ( string.IsNullOrEmpty( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoPaintSave>( json );
		}
		catch ( Exception )
		{
			return null;
		}
	}
}
