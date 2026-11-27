/// <summary>
/// An animated item's paintable parts: its most detailed meshes, each shown by its own body-group bits, named as the
/// boneless world model's parts are ("magazine_full" on v_m4a1 → "Magazine full", the main mesh "Body"); meshes with
/// the same name are one part. Read from <c>Model.MeshInfo</c> alone (no vertices), so it costs nothing to work out.
/// A part is drawn by a bone-merged copy of the model that shows only its meshes (<see cref="PicassoItemSkinDresser"/>),
/// so it bends and moves with every bone exactly as made.
/// </summary>
public sealed class PicassoItemMeshParts
{
	PicassoItemPartNames _names = new PicassoItemPartNames();

	/// <summary>The parts' names and the body-group bits that show each.</summary>
	public List<string> Names { get; private set; } = new List<string>();
	public List<ulong> Masks { get; private set; } = new List<ulong>();

	/// <summary>The material each part is drawn with when it has only one (a finish keeps its bumps), else null.</summary>
	public List<Material> Materials { get; private set; } = new List<Material>();

	public PicassoItemMeshParts( Model model )
	{
		if ( model is null || model.IsError ) return;
		var file = model.ResourcePath ?? "";
		foreach ( var mesh in model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 || mesh.MeshGroupMask == 0 ) continue;
			var name = _names.FromAsset( mesh.Name, file );
			if ( name == "" ) name = PicassoItemPartNames.Body;

			Material only = null;
			var calls = 0;
			foreach ( var call in mesh.DrawCalls )
			{
				calls++;
				only = call.Material;
			}
			if ( calls != 1 ) only = null;

			var at = Names.IndexOf( name );
			if ( at < 0 )
			{
				Names.Add( name );
				Masks.Add( mesh.MeshGroupMask );
				Materials.Add( only );
				continue;
			}
			Masks[at] = Masks[at] | mesh.MeshGroupMask;
			if ( Materials[at] is not null && (only is null || (Materials[at].ResourcePath ?? "") != (only.ResourcePath ?? "")) ) Materials[at] = null;
		}
	}

	/// <summary>Whether it can be painted part by part: two parts or more, no body-group bit shared between parts.</summary>
	public bool Usable
	{
		get
		{
			if ( Names.Count < 2 ) return false;
			ulong seen = 0;
			foreach ( var mask in Masks )
			{
				if ( (seen & mask) != 0 ) return false;
				seen |= mask;
			}
			return true;
		}
	}
}
