/// <summary>
/// Keeps your look on your character: applies <see cref="Look"/> to the local player's body every frame, so it
/// survives respawns and holds the face where the animation would move it, and saves it to your local data, one look
/// per character (player model): switching character switches the look (see <see cref="PicassoCharacterFiles"/>).
/// Other players' looks, heard over the network (see <see cref="PicassoAppearanceSystem"/>), are put on their bodies
/// the same way (<see cref="ShowRemote"/>).
/// </summary>
public sealed class PicassoLookSystem : GameObjectSystem
{
	const string FileName = "look.json";

	// The character whose look is loaded (its model's path); null until a body is first seen
	string _character = null;
	// The watch's count of answered rewrites last seen: another system rewrote your body, the look goes on again
	int _redresses;
	// The look as last read or written for the character (JSON): a save of the same isn't written again
	string _written;

	// Puts the look on your body; one more for each other player whose look is shown
	PicassoLookWearer _wearer = new PicassoLookWearer();
	List<PicassoLookWearer> _remotes = new List<PicassoLookWearer>();

	// Paints effects put over a body's look for a while (Skin.Part in an effect; see PicassoEffectsSystem), by whose
	// ("" for yours); the look shown with them, and the version of the body's own look it was made from
	Dictionary<string, List<PicassoPaint>> _effectPaints = new Dictionary<string, List<PicassoPaint>>();
	Dictionary<string, PicassoLook> _effectLooks = new Dictionary<string, PicassoLook>();
	Dictionary<string, int> _effectMadeFrom = new Dictionary<string, int>();
	Dictionary<string, int> _remoteVersions = new Dictionary<string, int>();

	// A look shown instead of yours, unsaved (outfit and workshop previews, the code editor's live preview); null when
	// none. Its version counts the try-ons, so effect paints over it are made again for each.
	PicassoLook _tryOn;
	string _tryOnJson = "";
	int _tryOnVersion;

	/// <summary>Your changes. Edit through the page, then call <see cref="Save"/>.</summary>
	public PicassoLook Look { get; private set; } = new PicassoLook();

	/// <summary>Bumped by every save and every look loaded or put on, so the network knows to send it again.</summary>
	public int Changes { get; private set; }

	public PicassoLookSystem( Scene scene ) : base( scene )
	{
		// After the animation has posed the body, so set face shapes win
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 0, Apply, "PicassoLook" );
		// Proportions pose the bones right after the animation (0) and its merges, before hitboxes (100) and anything
		// reading bones later in the frame
		Listen( GameObjectSystem.Stage.UpdateBones, 50, Shape, "PicassoLookShape" );
	}

	/// <summary>How much taller your look's proportions make your body (1 as made): the camera frames by it.</summary>
	public float Growth => _wearer.Growth;

	/// <summary>The body proportions you can change (the morpher's dials and presets).</summary>
	public PicassoBodyDials Dials { get; private set; } = new PicassoBodyDials();

	// Each model's skeleton as the morpher reads it, by path
	Dictionary<string, PicassoBodyRig> _rigs = new Dictionary<string, PicassoBodyRig>();

	/// <summary>The skeleton of <paramref name="model"/> as the morpher reads it, read once per model; null for none.</summary>
	public PicassoBodyRig RigOf( Model model )
	{
		if ( model is null || model.BoneCount == 0 ) return null;
		var path = model.ResourcePath ?? "";
		if ( _rigs.ContainsKey( path ) ) return _rigs[path];
		var rig = new PicassoBodyRig( model, Dials );
		_rigs[path] = rig;
		return rig;
	}

	// Poses your body and every other player's kept up to their looks' proportions, after the animation
	void Shape()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;

		var body = MergeRoot( Body );
		if ( body.IsValid() && body.Model is not null ) _wearer.Shape( body, _tryOn ?? Look, RigOf( body.Model ) );
		for ( int i = 0; i < _remotes.Count; i++ )
		{
			var remote = _remotes[i];
			if ( !remote.Sight.Detailed || !remote.Body.IsValid() || remote.Body.Model is null ) continue;
			var shaped = MergeRoot( remote.Body );
			if ( shaped.Model is not null ) remote.Shape( shaped, remote.Look, RigOf( shaped.Model ) );
		}
	}

	// The body that poses a drawn body: the one it is bone merged onto (a worn Picasso model rides the hidden citizen,
	// which also holds the weapon), else itself. Shaping that one shapes the drawn body, its clothing and what it holds.
	static SkinnedModelRenderer MergeRoot( SkinnedModelRenderer body )
	{
		if ( !body.IsValid() ) return body;
		var at = body;
		for ( int i = 0; i < 8 && at.BoneMergeTarget.IsValid(); i++ ) at = at.BoneMergeTarget;
		return at;
	}

	/// <summary>The local player's body as drawn now, or null while there is none (see <see cref="PicassoCharacterWatch"/>).</summary>
	public SkinnedModelRenderer Body => Scene.GetSystem<PicassoCharacterWatch>().Body;

	// When a change asked to be saved soon is written (0 for none): edits that run every frame (a drag) save once they settle
	float _saveAt;

	/// <summary>Saves the look half a second after the last call (a slider or handle dragged changes it every frame).</summary>
	public void SaveSoon()
	{
		_saveAt = RealTime.Now + 0.5f;
	}

	void Apply()
	{
		// Every scene gets this system: only the game's scene has your character
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		if ( _saveAt > 0f && RealTime.Now >= _saveAt )
		{
			_saveAt = 0f;
			Save();
		}

		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		var body = watch.Body;
		if ( body.IsValid() && body.Model is not null )
		{
			if ( watch.Character != _character ) SwitchTo( watch.Character );
			if ( watch.Redresses != _redresses )
			{
				_redresses = watch.Redresses;
				_wearer.Rewritten();
			}
			if ( _tryOn is not null ) _wearer.Wear( body, Shown( "", _tryOn, -1 - _tryOnVersion ) );
			else _wearer.Wear( body, Shown( "", Look, Changes ) );
		}

		// Other players: only those on screen and near enough (see PicassoAppearanceSight); the rest keep what they had
		for ( int i = 0; i < _remotes.Count; i++ )
		{
			var remote = _remotes[i];
			if ( !remote.Sight.Detailed || !remote.Body.IsValid() || remote.Body.Model is null ) continue;
			remote.Wear( remote.Body, Shown( remote.Id, remote.Look, _remoteVersions.ContainsKey( remote.Id ) ? _remoteVersions[remote.Id] : 0 ) );
		}
	}

	/// <summary>
	/// Shows another player's <paramref name="look"/> on their <paramref name="body"/> from now on, in place of the
	/// last one shown for <paramref name="id"/>; null hands their body back to their avatar. <paramref name="sight"/>
	/// (theirs, kept up by the network) says when to keep it up.
	/// </summary>
	public void ShowRemote( string id, SkinnedModelRenderer body, PicassoLook look, PicassoAppearanceSight sight )
	{
		var index = RemoteIndex( id );
		_remoteVersions[id] = (_remoteVersions.ContainsKey( id ) ? _remoteVersions[id] : 0) + 1;
		if ( index >= 0 )
		{
			var old = _remotes[index];
			if ( look is not null && body.IsValid() && old.Body == body )
			{
				// The same body: as with your own (Wear), morphs the new look doesn't set go back to rest
				for ( int i = 0; i < old.Look.Morphs.Count; i++ ) body.Morphs.Set( old.Look.Morphs[i].Morph, 0f );
				old.Look = look;
				old.Sight = sight;
				return;
			}

			old.Release( old.Body, old.Look );
			_remotes.RemoveAt( index );
		}
		if ( look is null || sight is null || !body.IsValid() ) return;

		var wearer = new PicassoLookWearer();
		wearer.Id = id;
		wearer.Body = body;
		wearer.Look = look;
		wearer.Sight = sight;
		_remotes.Add( wearer );
	}

	/// <summary>Stops showing <paramref name="id"/>'s look (they left, or changed character).</summary>
	public void ForgetRemote( string id ) => ShowRemote( id, null, null, null );

	/// <summary>
	/// Another player's body was rewritten by something else (their game Dresser finished dressing it, clearing its
	/// material overrides): their look's paints go on again at the next frame it is kept up.
	/// </summary>
	public void RemoteRewritten( string id )
	{
		var index = RemoteIndex( id );
		if ( index >= 0 ) _remotes[index].Rewritten();
	}

	/// <summary>How many other players' looks are shown, for checks.</summary>
	public int RemoteCount => _remotes.Count;

	/// <summary>The look shown on <paramref name="id"/>'s body ("" yours: a try-on while one shows), null when none is known (effects read its colours).</summary>
	public PicassoLook LookOf( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return _tryOn ?? Look;
		var index = RemoteIndex( id );
		return index >= 0 ? _remotes[index].Look : null;
	}

	int RemoteIndex( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return i;
		return -1;
	}

	/// <summary>Whether a look is being tried on (<see cref="TryOn"/>).</summary>
	public bool IsTryingOn => _tryOn is not null;

	/// <summary>
	/// Shows <paramref name="look"/> on your body instead of yours, saving nothing (<see cref="Save"/> still writes your
	/// own look); each call replaces the last try-on, and the same look again costs nothing. Local only.
	/// </summary>
	public void TryOn( PicassoLook look )
	{
		if ( look is null )
		{
			StopTryOn();
			return;
		}

		var json = Json.Serialize( look );
		if ( _tryOn is not null && json == _tryOnJson ) return;

		RestMorphs( _tryOn ?? Look );
		_tryOn = Json.Deserialize<PicassoLook>( json ) ?? new PicassoLook();
		_tryOnJson = json;
		_tryOnVersion++;
	}

	/// <summary>Your own look back, exactly as it was.</summary>
	public void StopTryOn()
	{
		if ( _tryOn is null ) return;
		RestMorphs( _tryOn );
		_tryOn = null;
		_tryOnJson = "";
		_effectLooks.Remove( "" );
	}

	// Face shapes a look set go back to rest, before another look takes the body
	void RestMorphs( PicassoLook look )
	{
		var body = Body;
		if ( !body.IsValid() || look is null ) return;
		for ( int i = 0; i < look.Morphs.Count; i++ ) body.Morphs.Set( look.Morphs[i].Morph, 0f );
	}

	/// <summary>
	/// Puts <paramref name="paints"/> over <paramref name="id"/>'s look ("" for yours) until called again; null or none
	/// gives the look back. Each paint changes its piece (<see cref="PicassoPaint.Part"/>): its Finish (null keeps the
	/// look's), its Hue and Tint (a Tint below 0 keeps the look's). Effects call this (<c>Skin.Part</c>); nothing is saved.
	/// </summary>
	public void SetEffectPaints( string id, List<PicassoPaint> paints )
	{
		id = id ?? "";
		_effectLooks.Remove( id );
		if ( paints is null || paints.Count == 0 ) _effectPaints.Remove( id );
		else _effectPaints[id] = paints;
	}

	// The look to put on: the body's own, or (while effects change it) a copy with their paints over it, made again
	// only when the paints or the own look (its version) change
	PicassoLook Shown( string id, PicassoLook look, int version )
	{
		if ( !_effectPaints.ContainsKey( id ) ) return look;
		if ( _effectLooks.ContainsKey( id ) && _effectMadeFrom[id] == version ) return _effectLooks[id];

		var shown = new PicassoLook();
		shown.BodyGroups = look.BodyGroups;
		shown.Skin = look.Skin;
		shown.Morphs = look.Morphs;
		shown.Body = look.Body;
		shown.Paints = new List<PicassoPaint>();
		foreach ( var kept in look.Paints ) shown.Paints.Add( kept );
		foreach ( var over in _effectPaints[id] )
		{
			var own = look.FindPaint( over.Part );
			var paint = new PicassoPaint();
			paint.Part = over.Part;
			paint.Finish = over.Finish ?? (own is null ? "" : own.Finish);
			paint.Hue = over.Tint >= 0f ? over.Hue : own is null ? paint.Hue : own.Hue;
			paint.Tint = over.Tint >= 0f ? over.Tint : own is null ? 0f : own.Tint;
			for ( int i = shown.Paints.Count - 1; i >= 0; i-- )
				if ( shown.Paints[i].Part == over.Part ) shown.Paints.RemoveAt( i );
			shown.Paints.Add( paint );
		}

		_effectLooks[id] = shown;
		_effectMadeFrom[id] = version;
		return shown;
	}

	/// <summary>
	/// Hands everything back to your avatar: clears the look; the next frame puts back the body groups and skin it
	/// had, and face shapes go back to rest now.
	/// </summary>
	public void Reset()
	{
		var body = Body;
		if ( body.IsValid() )
		{
			for ( int i = 0; i < Look.Morphs.Count; i++ ) body.Morphs.Set( Look.Morphs[i].Morph, 0f );
		}

		Look.Clear();
		Save();
	}

	/// <summary>Puts on <paramref name="look"/> (an outfit's) in place of the look now, and saves it.</summary>
	public void Wear( PicassoLook look )
	{
		var body = Body;
		if ( body.IsValid() )
		{
			// Morphs the new look doesn't set go back to rest
			for ( int i = 0; i < Look.Morphs.Count; i++ ) body.Morphs.Set( Look.Morphs[i].Morph, 0f );
		}

		Look = look ?? new PicassoLook();
		Save();
	}

	/// <summary>
	/// Writes the look to your local data, for the character it is on; a look the same as the one last read or
	/// written isn't written again (switching away from a character you didn't change leaves its file as it was).
	/// </summary>
	public void Save()
	{
		Changes++;
		if ( _character is null ) return;
		var json = Json.Serialize( Look );
		if ( json == _written ) return;
		_written = json;
		PicassoCharacterFiles.Write( _character, FileName, json );
	}

	/// <summary>The character whose look this is (its model's path); "" before a body is seen.</summary>
	public string Character => _character ?? "";

	// Another character: the last one's look is kept, this one's is loaded (or it starts at its avatar's, Original:
	// nothing carries over). A look tried on was for the last one, so it stops.
	void SwitchTo( string character )
	{
		Save();
		_tryOn = null;
		_tryOnJson = "";
		_effectLooks.Remove( "" );
		_character = character;
		Look = ReadLook( character );
		_written = Json.Serialize( Look );
	}

	// The look saved for <paramref name="character"/>, or a fresh one
	static PicassoLook ReadLook( string character )
	{
		var text = PicassoCharacterFiles.Read( character, FileName );
		if ( text is null ) return new PicassoLook();

		try
		{
			var saved = Json.Deserialize<PicassoLook>( text );
			if ( saved is not null ) return saved;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read this character's saved look, starting from your avatar: {e.Message}" );
		}
		return new PicassoLook();
	}
}
