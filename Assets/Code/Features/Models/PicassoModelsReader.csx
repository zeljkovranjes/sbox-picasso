/// <summary>
/// Reads a loaded model for the selector: its armature (<see cref="PicassoArmature"/>, from the bones' names, parents
/// and bind positions), how many of the citizen's key bones it shares by name, whether it has an animation graph and
/// how many sequences, and from those how it will move (<see cref="PicassoModelMotion.Plan"/>). Done once per model;
/// the system keeps the result in its verdict cache.
/// </summary>
public sealed class PicassoModelsReader
{
	public PicassoArmature Armature { get; private set; }
	public int Shared { get; private set; }
	public bool Graph { get; private set; }
	public int Sequences { get; private set; }
	public PicassoModelAnimation Animation { get; private set; } = PicassoModelAnimation.Still;
	public PicassoModelKind Kind { get; private set; } = PicassoModelKind.NotBody;
	public string Reason { get; private set; } = "";

	/// <summary>Reads <paramref name="model"/> (an error model or none is not a body).</summary>
	public static PicassoModelsReader Read( Model model )
	{
		var reader = new PicassoModelsReader();
		reader.ReadModel( model );
		return reader;
	}

	/// <summary>The verdict to keep for <paramref name="key"/>.</summary>
	public PicassoModelVerdict Verdict( string key, string path )
	{
		var verdict = new PicassoModelVerdict();
		verdict.Key = key ?? "";
		verdict.Kind = PicassoArmature.NameOf( Kind );
		verdict.Reason = Reason;
		verdict.Bones = Armature is null ? 0 : Armature.BoneCount;
		verdict.Animation = Animation == PicassoModelAnimation.Merge ? "Merge" : Animation == PicassoModelAnimation.Retarget ? "Retarget" : Animation == PicassoModelAnimation.Graph ? "Graph" : Animation == PicassoModelAnimation.Sequences ? "Sequences" : "Still";
		verdict.Model = path ?? "";
		return verdict;
	}

	void ReadModel( Model model )
	{
		if ( model is null || model.IsError )
		{
			Reason = "It didn't load";
			return;
		}

		var names = new List<string>();
		var parents = new List<int>();
		var xs = new List<float>();
		var ys = new List<float>();
		var zs = new List<float>();
		foreach ( var bone in model.Bones.AllBones )
		{
			names.Add( bone.Name );
			parents.Add( bone.Parent is null ? -1 : bone.Parent.Index );
			var p = bone.LocalTransform.Position;
			xs.Add( p.x );
			ys.Add( p.y );
			zs.Add( p.z );
		}

		Armature = PicassoArmature.Read( names, parents, xs, ys, zs );
		Kind = Armature.Kind;
		Reason = Armature.Reason;

		var size = model.Bounds.Size;
		var largest = Math.Max( size.x, Math.Max( size.y, size.z ) );

		var shared = 0;
		foreach ( var key in PicassoModelMotion.CitizenKeyBones() )
			if ( names.Contains( key ) ) shared++;
		Shared = shared;
		// The citizen's own skeleton (a citizen-rigged workshop body) is a human whatever its proportions
		if ( Kind == PicassoModelKind.NotBody && shared >= PicassoModelMotion.MergeBones && Math.Max( size.x, Math.Max( size.y, size.z ) ) >= 40f )
		{
			Kind = PicassoModelKind.Human;
			Reason = "The citizen's skeleton";
		}

		// Clothing rigged to a body has the body's bones but not its mesh: a human's mesh reaches its head and its feet
		if ( Kind == PicassoModelKind.Human )
		{
			var head = names.IndexOf( Armature.BoneFor( "head" ) );
			var foot = names.IndexOf( Armature.BoneFor( "ankle_L" ) );
			if ( head >= 0 && foot >= 0 && zs[head] > zs[foot] )
			{
				var tall = zs[head] - zs[foot];
				var box = model.Bounds;
				if ( box.Maxs.z < zs[head] - tall * 0.02f || box.Mins.z > zs[foot] + tall * 0.15f )
				{
					Kind = PicassoModelKind.NotBody;
					Reason = "A piece of clothing rigged to a body";
				}
			}
		}
		// The quick check's floors, on the model itself: 15 bones, and a body's size (a human 48 units, an animal or bird 12)
		if ( Kind != PicassoModelKind.NotBody )
		{
			var floor = PicassoModelsBodyFilter.MetadataReason( Armature.BoneCount, largest, Kind != PicassoModelKind.Human );
			if ( floor != "" )
			{
				Kind = PicassoModelKind.NotBody;
				Reason = floor;
			}
		}
		// A mesh away from its bones (HL2's strider) is drawn where its bounds aren't: never a body
		if ( Kind != PicassoModelKind.NotBody && zs.Count > 0 )
		{
			float low = zs[0], high = zs[0];
			foreach ( var z in zs ) { low = Math.Min( low, z ); high = Math.Max( high, z ); }
			var held = PicassoModelsBodyFilter.SkeletonReason( low, high, model.Bounds.Mins.z, model.Bounds.Maxs.z );
			if ( held != "" )
			{
				Kind = PicassoModelKind.NotBody;
				Reason = held;
			}
		}
		Graph = model.AnimGraph is not null;
		Sequences = model.AnimationCount;
		Animation = PicassoModelMotion.Plan( Kind, shared, Graph, Sequences );
	}
}
