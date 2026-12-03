/// <summary>
/// Cosmetics worn by things that aren't bodies (a scene's props: rigid models with no bones), for Scenes: each item a
/// local child of its target, at its rest pose, its model's middle placed at the target's origin moved by the
/// cosmetic's Forward/Left/Up (the target's directions, in inches at the target's size), turned by its Pitch/Yaw/Roll
/// and sized by its Scale (within <see cref="PicassoCosmeticRules.BoundFree"/>): no fitting. Placed every frame from
/// the very cosmetics given (editing them moves the items); the whole item takes its colour as one tint, set when the
/// list is given again. Local only:
/// whoever owns the target sends the list (see <see cref="PicassoDresserSystem.ShowOnObject"/>).
/// </summary>
public sealed class PicassoCosmeticProps
{
	const string ObjectTag = "picasso-prop-cosmetic";

	PicassoCosmeticRules _rules;
	PicassoCosmeticCatalog _catalog;
	PicassoFaceColours _colours = new PicassoFaceColours();
	List<string> _ids = new List<string>();
	List<GameObject> _targets = new List<GameObject>();
	List<List<PicassoCosmetic>> _worn = new List<List<PicassoCosmetic>>();
	List<List<PicassoWornCosmetic>> _on = new List<List<PicassoWornCosmetic>>();

	public PicassoCosmeticProps( PicassoCosmeticRules rules, PicassoCosmeticCatalog catalog )
	{
		_rules = rules;
		_catalog = catalog;
	}

	/// <summary>Wears <paramref name="worn"/> on <paramref name="target"/> for <paramref name="id"/>, in place of what it wore; null or empty takes them all off.</summary>
	public void Show( string id, GameObject target, List<PicassoCosmetic> worn )
	{
		var at = _ids.IndexOf( id ?? "" );
		if ( worn is null || worn.Count == 0 || target is null || !target.IsValid() )
		{
			if ( at >= 0 ) Drop( at );
			return;
		}

		if ( at >= 0 && _targets[at] != target ) Drop( at );
		at = _ids.IndexOf( id ?? "" );
		if ( at < 0 )
		{
			_ids.Add( id ?? "" );
			_targets.Add( target );
			_worn.Add( worn );
			_on.Add( new List<PicassoWornCosmetic>() );
			at = _ids.Count - 1;
		}
		_worn[at] = worn;

		// Items that changed are made again; the rest stay
		var on = _on[at];
		for ( int i = 0; i < worn.Count; i++ )
		{
			var path = worn[i] is null ? "" : worn[i].Item ?? "";
			if ( i < on.Count && on[i].Built == path ) continue;
			var made = Build( worn[i], target );
			if ( i < on.Count )
			{
				Destroy( on[i] );
				on[i] = made;
			}
			else on.Add( made );
		}
		while ( on.Count > worn.Count )
		{
			Destroy( on[on.Count - 1] );
			on.RemoveAt( on.Count - 1 );
		}
		for ( int i = 0; i < on.Count; i++ )
			if ( worn[i] is not null && on[i].Renderer is not null && on[i].Renderer.IsValid() ) Tint( on[i], worn[i] );
	}

	/// <summary>Takes <paramref name="id"/>'s cosmetics off.</summary>
	public void Forget( string id )
	{
		var at = _ids.IndexOf( id ?? "" );
		if ( at >= 0 ) Drop( at );
	}

	void Drop( int at )
	{
		foreach ( var on in _on[at] ) Destroy( on );
		_ids.RemoveAt( at );
		_targets.RemoveAt( at );
		_worn.RemoveAt( at );
		_on.RemoveAt( at );
	}

	/// <summary>The cosmetic at <paramref name="index"/> on <paramref name="id"/> as it is placed now (its Pivot and Heading for the gizmo), or null.</summary>
	public PicassoWornCosmetic At( string id, int index )
	{
		var at = _ids.IndexOf( id ?? "" );
		if ( at < 0 || index < 0 || index >= _on[at].Count ) return null;
		return _on[at][index];
	}

	/// <summary>The cosmetic on <paramref name="id"/> that <paramref name="ray"/> meets (by its bounds; of several, the smallest), or -1.</summary>
	public int Hit( string id, Ray ray )
	{
		var at = _ids.IndexOf( id ?? "" );
		if ( at < 0 ) return -1;
		var found = -1;
		var smallest = float.MaxValue;
		var on = _on[at];
		for ( int i = 0; i < on.Count; i++ )
		{
			if ( on[i].Renderer is null || !on[i].Renderer.IsValid() ) continue;
			var box = on[i].Renderer.Bounds;
			if ( PicassoCosmeticRack.Enters( ray, box ) < 0f ) continue;
			var size = box.Size;
			var volume = MathF.Max( size.x, 0.1f ) * MathF.Max( size.y, 0.1f ) * MathF.Max( size.z, 0.1f );
			if ( volume >= smallest ) continue;
			smallest = volume;
			found = i;
		}
		return found;
	}

	/// <summary>Places every item on its target (after the targets have moved this frame); a target gone takes its items with it.</summary>
	public void Place()
	{
		for ( int at = _ids.Count - 1; at >= 0; at-- )
		{
			var target = _targets[at];
			if ( target is null || !target.IsValid() )
			{
				Drop( at );
				continue;
			}

			var worn = _worn[at];
			var on = _on[at];
			var frame = target.WorldTransform;
			var scale = target.WorldScale.x;
			for ( int i = 0; i < on.Count && i < worn.Count; i++ )
			{
				var item = on[i];
				var c = worn[i];
				if ( c is null || item.Object is null || !item.Object.IsValid() ) continue;
				_rules.BoundFree( c );
				var turned = frame.Rotation * Rotation.From( c.Pitch, c.Yaw, c.Roll );
				var size = c.Scale * scale;
				var pivot = frame.Position + frame.Rotation * (new Vector3( c.Forward, c.Left, c.Up ) * scale);
				item.Object.WorldTransform = new Transform( pivot - turned * (item.Model.Bounds.Center * size), turned, Vector3.One * size );
				item.Pivot = pivot;
				item.Heading = frame.Rotation;
				item.Size = scale;
				item.Centre = pivot;
			}
		}
	}

	PicassoWornCosmetic Build( PicassoCosmetic cosmetic, GameObject target )
	{
		var on = new PicassoWornCosmetic();
		on.Cosmetic = cosmetic;
		on.Built = cosmetic is null ? "" : cosmetic.Item ?? "";
		on.Item = cosmetic is null ? null : _catalog.Resolve( cosmetic.Item );
		if ( on.Item is null )
		{
			if ( cosmetic is not null && !string.IsNullOrEmpty( cosmetic.Package ) ) _catalog.Want( cosmetic.Package );
			return on;
		}

		var model = Model.Load( on.Item.Model );
		if ( model is null || model.IsError ) return on;
		on.Model = model;
		on.Object = new GameObject( target, true, "Picasso cosmetic: " + on.Item.Title );
		on.Object.NetworkMode = NetworkMode.Never;
		on.Object.Tags.Add( ObjectTag );
		on.Renderer = on.Object.Components.Create<SkinnedModelRenderer>();
		on.Renderer.UseAnimGraph = false;
		on.Renderer.Model = model;
		if ( on.Item.MaterialGroup != "" ) on.Renderer.MaterialGroup = on.Item.MaterialGroup;
		return on;
	}

	// The whole item's colour as one tint (white while it has none)
	void Tint( PicassoWornCosmetic on, PicassoCosmetic c )
	{
		var paint = c.Paint;
		var showing = paint is not null && paint.IsSet() ? paint.Hue + "/" + paint.Tint : "";
		if ( showing == on.Showing ) return;
		on.Showing = showing;
		on.Renderer.Tint = showing == "" ? Color.White : _colours.Of( null, paint.Hue, paint.Tint );
	}

	static void Destroy( PicassoWornCosmetic on )
	{
		if ( on.Object is not null && on.Object.IsValid() ) on.Object.Destroy();
	}
}
