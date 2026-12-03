/// <summary>
/// One object of a scene: what it is (<see cref="Kind"/>, one of <see cref="PicassoSceneRules"/>' kinds), what it was
/// spawned from (<see cref="Source"/>: "prop:", "mount:", "npc:", "entity:" or "mountprefab:" and a path or ident),
/// where it stands (inches and degrees; relative to the scene's origin in a file, absolute in the world), and every
/// change Picasso makes to it: physics, tint and material, an NPC's look, weapon, skin and animation, a light's colour,
/// a paint stroke's dabs. The heavy texts (look, animation, dabs, effects, skin, paint, cosmetics) travel in their own synced
/// strings. Engine-free: written and read by <see cref="PicassoSceneText"/>, checked by
/// <see cref="PicassoSceneRules.Clean"/>.
/// </summary>
public sealed class PicassoSceneItem
{
	public string Kind { get; set; } = "";
	public string Source { get; set; } = "";
	public string Name { get; set; } = "";

	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public float Roll { get; set; }
	public float Scale { get; set; } = 1f;

	/// <summary>Physics held still (the physgun's freeze; a grab lets it go, as in Sandbox).</summary>
	public bool Frozen { get; set; } = true;
	/// <summary>Locked by its owner: nobody else moves or changes it until they unlock it (the host always may).</summary>
	public bool Pinned { get; set; }
	public bool Gravity { get; set; } = true;
	public bool Solid { get; set; } = true;
	/// <summary>An NPC's own behaviour (its AI and navigation) stopped.</summary>
	public bool Paused { get; set; }

	/// <summary>"#rrggbb" or "#rrggbbaa"; "" leaves the model's colour.</summary>
	public string Tint { get; set; } = "";
	/// <summary>A material path (.vmat) drawn over the whole model; "" for its own.</summary>
	public string Material { get; set; } = "";
	/// <summary>Finish code (metal, roughness, iridescence, animated layers; <see cref="PicassoFinishCode"/>); wins over <see cref="Material"/>.</summary>
	public string Finish { get; set; } = "";
	/// <summary>The thing's own effects (a thruster's flame, its particles and lights) as WeaponRuntime's entity-effect design: "" as made.</summary>
	public string OwnFx { get; set; } = "";

	/// <summary>An NPC's weapon: a world model from <see cref="PicassoSceneCatalog"/>; "" for none.</summary>
	public string Weapon { get; set; } = "";
	/// <summary>A skin in the weapon skin language (its code): a character's weapon wears it, a prop wears it itself; "" for none.</summary>
	public string Skin { get; set; } = "";
	/// <summary>What <see cref="Animation"/> is called, for the outliner.</summary>
	public string AnimationName { get; set; } = "";

	public string LightColour { get; set; } = "#ffffff";
	public float Brightness { get; set; } = 1f;
	public float Radius { get; set; } = 400f;

	/// <summary>A paint stroke's colour, its dabs' size (inches) and, for a sticker, the decal it stamps.</summary>
	public string Colour { get; set; } = "#ffffff";
	public float Size { get; set; } = 8f;
	public string Decal { get; set; } = "";

	/// <summary>An NPC's look: <see cref="PicassoSceneText"/> fields look, cos, paint, fx (the network's appearance sections).</summary>
	public string Look { get; set; } = "";
	/// <summary>"emote:id", "pose:" and a pose file, or an animation's code; "" for its own idle.</summary>
	public string Animation { get; set; } = "";
	/// <summary>A paint stroke's dabs: "x,y,z,nx,ny,nz" groups split by "|", tenths of an inch and thousandths.</summary>
	public string Dabs { get; set; } = "";
	/// <summary>Effects worn by the object: an effects outfit as the effects feature exports it; "" for none.</summary>
	public string Effects { get; set; } = "";
	/// <summary>Paint strokes on a prop's own surface (Paint's object paint code); "" for none.</summary>
	public string PaintCode { get; set; } = "";
	/// <summary>Cosmetics standing on a prop: the Dresser's worn list as JSON; "" for none (characters wear theirs in <see cref="Look"/>).</summary>
	public string Cosmetics { get; set; } = "";

	/// <summary>A copy, heavy texts too.</summary>
	public PicassoSceneItem Copy()
	{
		return PicassoSceneText.ReadItem( PicassoSceneText.WriteItem( this, true ) );
	}
}
