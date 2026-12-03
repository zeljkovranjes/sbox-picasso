/// <summary>
/// Photo mode's set in the world, on this machine only (never networked, never saved): each
/// <see cref="PicassoPhotoThing"/> as objects placed from <see cref="Origin"/> (where your character stood when photo
/// mode opened). Stand-ins are bodies standing idle (the anim graph) until posed by their own
/// <see cref="PicassoPosePlayer"/>; a copy of you wears your picked player model (Models' remote path, as others see
/// it) and then your look, clothing, paint and effects (the appearance stand-in). Props load as a pose's props do
/// (never an error model); lights are point or spot lights. <see cref="Show"/> remakes only what changed;
/// <see cref="Place"/> moves one thing without remaking it (a gizmo drag); <see cref="Clear"/> takes everything away.
/// </summary>
public sealed class PicassoPhotoStaging
{
	// Spot lights' cone, degrees
	const float SpotOuter = 40f;
	const float SpotInner = 25f;
	// A light picks within this many inches of its middle
	const float LightPickRadius = 8f;

	Scene _scene;
	PicassoPoseSystem _poses;
	List<PicassoPhotoStaged> _shown = new List<PicassoPhotoStaged>();
	int _made;

	public PicassoPhotoStaging( Scene scene, PicassoPoseSystem poses )
	{
		_scene = scene;
		_poses = poses;
	}

	/// <summary>The photo's own frame in the world: your character's feet and facing when photo mode opened.</summary>
	public Transform Origin { get; set; } = Transform.Zero;

	public int Count => _shown.Count;

	/// <summary>Thing <paramref name="index"/>'s objects (null when out of range).</summary>
	public PicassoPhotoStaged At( int index ) => index >= 0 && index < _shown.Count ? _shown[index] : null;

	/// <summary>Where thing <paramref name="index"/> stands in the world (its root), or the origin.</summary>
	public Vector3 PlaceOf( int index )
	{
		var staged = At( index );
		return staged is not null && staged.Root.IsValid() ? staged.Root.WorldPosition : Origin.Position;
	}

	/// <summary>Makes the world match <paramref name="set"/>: new things made, changed ones remade or moved, gone ones taken away.</summary>
	public void Show( PicassoPhotoSet set )
	{
		var things = set.Things;
		for ( int i = 0; i < things.Count; i++ )
		{
			var thing = things[i];
			var key = KeyOf( thing );
			if ( i < _shown.Count && _shown[i].Key != key )
			{
				Drop( _shown[i] );
				_shown[i] = Make( thing, key );
			}
			else if ( i >= _shown.Count ) _shown.Add( Make( thing, key ) );
			Place( i, thing );
			Dress( _shown[i], thing );
		}
		while ( _shown.Count > things.Count )
		{
			Drop( _shown[_shown.Count - 1] );
			_shown.RemoveAt( _shown.Count - 1 );
		}
	}

	/// <summary>Moves thing <paramref name="index"/> to where <paramref name="thing"/> says (its size too).</summary>
	public void Place( int index, PicassoPhotoThing thing )
	{
		var staged = At( index );
		if ( staged is null || !staged.Root.IsValid() ) return;
		var local = new Transform( thing.At(), Rotation.From( thing.Turn() ), thing.Kind == PicassoPhotoThing.StandIn ? thing.Scale : 1f );
		staged.Root.WorldTransform = Origin.ToWorld( local );
		if ( thing.Kind == PicassoPhotoThing.Prop ) DressProp( staged, thing );
	}

	/// <summary>Thing <paramref name="index"/>'s pose is put on again at the next <see cref="Show"/> (after the pose editor held another).</summary>
	public void Repose( int index )
	{
		var staged = At( index );
		if ( staged is not null ) staged.PoseKey = "";
	}

	/// <summary>Every frame: poses move on, props finish loading, a copy of you gets your look once its model is on.</summary>
	public void Update( float delta )
	{
		foreach ( var staged in _shown )
		{
			if ( staged.Player is not null && staged.Player.Active ) staged.Player.Update( delta );
			if ( staged.Props is not null ) staged.Props.Update();
			if ( staged.ModelsBody is not null && staged.Peer is null ) DressYou( staged );
		}
	}

	/// <summary>The nearest thing the ray meets (its bounds, or a light's small ball): its index, -1 for none.</summary>
	public int Hit( Ray ray )
	{
		var best = -1;
		var nearest = float.MaxValue;
		for ( int i = 0; i < _shown.Count; i++ )
		{
			var distance = DistanceTo( i, ray );
			if ( distance < 0f || distance >= nearest ) continue;
			nearest = distance;
			best = i;
		}
		return best;
	}

	/// <summary>How far along <paramref name="ray"/> thing <paramref name="index"/> is met, -1 when it isn't.</summary>
	public float DistanceTo( int index, Ray ray )
	{
		var staged = At( index );
		if ( staged is null || !staged.Root.IsValid() ) return -1f;
		if ( staged.Kind == PicassoPhotoThing.Light )
		{
			var centre = staged.Root.WorldPosition;
			var along = Vector3.Dot( centre - ray.Position, ray.Forward );
			if ( along <= 0f ) return -1f;
			return (ray.Position + ray.Forward * along - centre).Length <= LightPickRadius ? along : -1f;
		}
		var bounds = staged.Root.GetBounds();
		if ( bounds.Size.Length < 0.01f ) return -1f;
		return RayBox( ray, bounds.Mins, bounds.Maxs );
	}

	/// <summary>Takes every thing away.</summary>
	public void Clear()
	{
		foreach ( var staged in _shown ) Drop( staged );
		_shown.Clear();
	}

	// ------------------------------------------------------------------ making

	static string KeyOf( PicassoPhotoThing thing )
	{
		if ( thing.Kind == PicassoPhotoThing.StandIn ) return "s|" + thing.Body;
		if ( thing.Kind == PicassoPhotoThing.Prop ) return "p|" + (thing.Model is null ? "" : thing.Model.Model + "|" + thing.Model.Package + "|" + thing.Model.Mount);
		return "l|" + thing.Shape;
	}

	PicassoPhotoStaged Make( PicassoPhotoThing thing, string key )
	{
		var staged = new PicassoPhotoStaged();
		staged.Key = key;
		staged.Kind = thing.Kind;
		_made++;
		var root = new GameObject( true, "Picasso photo " + thing.Kind + " " + _made );
		root.Flags = root.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		root.NetworkMode = NetworkMode.Never;
		staged.Root = root;
		if ( thing.Kind == PicassoPhotoThing.StandIn ) MakeStandIn( staged, thing );
		else if ( thing.Kind == PicassoPhotoThing.Prop )
		{
			// The prop rides an empty body at the root (a pose's props stand on a body)
			staged.Anchor = root.AddComponent<SkinnedModelRenderer>();
			// Never drawn: a renderer without a model draws the engine's default cube (a white box under the prop)
			staged.Anchor.Enabled = false;
			staged.Props = new PicassoPoseProps();
		}
		else if ( thing.Shape == "spot" )
		{
			staged.Spot = root.AddComponent<SpotLight>();
			staged.Spot.ConeOuter = SpotOuter;
			staged.Spot.ConeInner = SpotInner;
			staged.Spot.Shadows = true;
		}
		else
		{
			staged.Point = root.AddComponent<PointLight>();
			staged.Point.Shadows = true;
		}
		return staged;
	}

	void MakeStandIn( PicassoPhotoStaged staged, PicassoPhotoThing thing )
	{
		var you = thing.Body == PicassoPhotoThing.You;
		var go = new GameObject( staged.Root, true, "Body" );
		go.Flags = go.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		go.NetworkMode = NetworkMode.Never;
		var body = go.AddComponent<SkinnedModelRenderer>();
		var models = _scene.GetSystem<PicassoModelsSystem>();
		var picked = you && models is not null ? PicassoModelsStillBody.Picked( models.Worn ) : null;
		var model = Model.Load( you ? (picked is not null ? PicassoModelsStillBody.Citizen : YourModel()) : thing.Body );
		body.Model = model is null || model.IsError ? Model.Load( PicassoModelsStillBody.Citizen ) : model;
		body.UseAnimGraph = true;
		staged.Body = body;
		staged.Player = new PicassoPosePlayer();
		if ( !you ) return;
		// A copy of you: your picked model first, then your look (in Update, once the model is on)
		staged.StandInId = "photo-" + _made;
		staged.ModelsBody = new PicassoModelsStillBody( _scene, staged.StandInId );
		staged.ModelsBody.Start( body, picked );
	}

	// Your character's own body model (the one poses drive), the citizen without one
	string YourModel()
	{
		var driven = PicassoPoseSystem.Driven( _poses.Body );
		var path = driven is not null && driven.IsValid() && driven.Model is not null ? driven.Model.ResourcePath ?? "" : "";
		return path == "" ? PicassoModelsStillBody.Citizen : path;
	}

	// A copy of you once its model is on: your look, clothing, paint and effects, as other players see them
	void DressYou( PicassoPhotoStaged staged )
	{
		if ( staged.Body is null || !staged.Body.IsValid() || !staged.ModelsBody.On( staged.Body ) ) return;
		var appearance = _scene.GetSystem<PicassoAppearanceSystem>();
		if ( appearance is null ) return;
		var shown = PicassoModelsStillBody.Shown( staged.Body );
		staged.Peer = appearance.StandIn( staged.StandInId, shown, null );
		staged.Peer.AlwaysSeen = true;
		for ( int s = 0; s < PicassoAppearanceSystem.Sections; s++ )
		{
			var section = s == PicassoAppearanceSystem.BodySection || s == PicassoAppearanceSystem.WeaponsSection ? "" : appearance.Export( s );
			staged.Peer.Incoming[s] = section ?? "";
		}
		// The model is the still body's (Models), the weapons are none: never handed
		staged.Peer.Shown[PicassoAppearanceSystem.BodySection] = staged.Peer.Incoming[PicassoAppearanceSystem.BodySection];
		staged.Peer.Shown[PicassoAppearanceSystem.WeaponsSection] = staged.Peer.Incoming[PicassoAppearanceSystem.WeaponsSection];
	}

	// A stand-in's pose, a prop's model or a light's colour, when they changed
	void Dress( PicassoPhotoStaged staged, PicassoPhotoThing thing )
	{
		if ( thing.Kind == PicassoPhotoThing.StandIn ) Pose( staged, thing );
		else if ( thing.Kind == PicassoPhotoThing.Prop ) DressProp( staged, thing );
		else DressLight( staged, thing );
	}

	void Pose( PicassoPhotoStaged staged, PicassoPhotoThing thing )
	{
		var body = staged.Body;
		if ( body is null || !body.IsValid() || body.Model is null ) return;
		var key = thing.Pose is not null ? "pose:" + PicassoPoseStore.Print( thing.Pose ) : thing.Emote + "@" + thing.Frame;
		if ( key == staged.PoseKey ) return;
		staged.PoseKey = key;
		var rig = _poses.RigOf( body.Model );
		var player = staged.Player;
		if ( thing.Pose is not null )
		{
			if ( player.HoldPose( body, rig, thing.Pose ) ) return;
		}
		else if ( thing.Emote != "" )
		{
			var saved = PicassoPosePrefs.SavedName( thing.Emote );
			if ( saved != "" )
			{
				var at = _poses.Library.IndexOf( saved );
				if ( at >= 0 && player.HoldPose( body, rig, _poses.Library.Poses[at] ) ) return;
			}
			else
			{
				var emote = _poses.Catalog.Find( thing.Emote );
				if ( emote is not null && player.PlayEmote( body, rig, emote, _poses.TrackOf( emote.Track ), thing.Frame ) ) return;
			}
		}
		// Standing: the idle of its own anim graph
		player.Release();
		body.UseAnimGraph = true;
	}

	void DressProp( PicassoPhotoStaged staged, PicassoPhotoThing thing )
	{
		if ( staged.Props is null || thing.Model is null || !staged.Anchor.IsValid() ) return;
		var key = thing.Model.Model + "|" + thing.Scale;
		if ( key == staged.PropKey ) return;
		staged.PropKey = key;
		// The prop stands at the root: no offset of its own, the thing's size
		var prop = Json.Deserialize<PicassoPoseProp>( Json.Serialize( thing.Model ) );
		prop.Bone = "";
		prop.Place( Vector3.Zero, new Angles( 0f, 0f, 0f ) );
		prop.Scale = thing.Scale;
		var list = new List<PicassoPoseProp>();
		list.Add( prop );
		staged.Props.Show( staged.Anchor, null, list, key );
	}

	void DressLight( PicassoPhotoStaged staged, PicassoPhotoThing thing )
	{
		var key = thing.Colour + "|" + thing.Brightness + "|" + thing.Reach;
		if ( key == staged.LightKey ) return;
		staged.LightKey = key;
		var colour = (Color.Parse( thing.Colour ) ?? Color.White) * thing.Brightness;
		if ( staged.Point.IsValid() )
		{
			staged.Point.LightColor = colour;
			staged.Point.Radius = thing.Reach;
		}
		if ( staged.Spot.IsValid() )
		{
			staged.Spot.LightColor = colour;
			staged.Spot.Radius = thing.Reach;
		}
	}

	void Drop( PicassoPhotoStaged staged )
	{
		if ( staged.Player is not null ) staged.Player.Release();
		if ( staged.Props is not null ) staged.Props.Clear();
		if ( staged.StandInId != "" )
		{
			var appearance = _scene.GetSystem<PicassoAppearanceSystem>();
			if ( appearance is not null && staged.Peer is not null ) appearance.DropStandIn( staged.StandInId );
			if ( staged.ModelsBody is not null ) staged.ModelsBody.Stop( staged.Body );
		}
		if ( staged.Root.IsValid() ) staged.Root.Destroy();
		staged.Root = null;
	}

	/// <summary>Where a ray first meets a box (slabs): the distance along it, -1 for a miss or a box behind it.</summary>
	public static float RayBox( Ray ray, Vector3 mins, Vector3 maxs )
	{
		var near = 0f;
		var far = float.MaxValue;
		for ( int axis = 0; axis < 3; axis++ )
		{
			var origin = axis == 0 ? ray.Position.x : axis == 1 ? ray.Position.y : ray.Position.z;
			var direction = axis == 0 ? ray.Forward.x : axis == 1 ? ray.Forward.y : ray.Forward.z;
			var low = axis == 0 ? mins.x : axis == 1 ? mins.y : mins.z;
			var high = axis == 0 ? maxs.x : axis == 1 ? maxs.y : maxs.z;
			if ( MathF.Abs( direction ) < 0.00001f )
			{
				if ( origin < low || origin > high ) return -1f;
				continue;
			}
			var a = (low - origin) / direction;
			var b = (high - origin) / direction;
			if ( a > b )
			{
				var swap = a;
				a = b;
				b = swap;
			}
			near = MathF.Max( near, a );
			far = MathF.Min( far, b );
			if ( near > far ) return -1f;
		}
		return near;
	}
}
