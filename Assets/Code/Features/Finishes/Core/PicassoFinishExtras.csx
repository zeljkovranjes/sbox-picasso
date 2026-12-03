/// <summary>
/// What a finish has beyond its base, colour, metalness, roughness and glow (<see cref="PicassoItemFinish.Extras"/>):
/// iridescence (a thin film's shifting colours), a holographic foil, a layer (<see cref="PicassoFinishLayers"/>) laid on
/// in its own colour, and a motion (<see cref="PicassoFinishNames"/>). Written and read as finish code by
/// <see cref="PicassoFinishCode"/>; drawn by <c>shaders/picasso/picasso_finish.shader</c> (<see cref="PicassoFinishMaterial"/>).
/// Every value is a known name or a clamped number. Engine-free.
/// </summary>
public sealed class PicassoFinishExtras
{
	public const float MinScale = 0.25f;
	public const float MaxScale = 32f;
	public const float MaxSpeed = 4f;

	/// <summary>0..1: how strongly it shifts colour with the viewing angle, like a soap film or oil on water.</summary>
	public float Iridescence { get; set; }

	/// <summary>0..1: the film's thickness, which colours it shifts through.</summary>
	public float Film { get; set; } = 0.5f;

	/// <summary>0..1: a rainbow foil that flashes as it turns, with fine sparkles.</summary>
	public float Holographic { get; set; }

	/// <summary>The layer (<see cref="PicassoFinishLayers"/> id; 0 none).</summary>
	public int Layer { get; set; }

	/// <summary>The layer's colour, "#rrggbb".</summary>
	public string LayerColour { get; set; } = "#ffffff";

	/// <summary>0..1: how much of the layer shows.</summary>
	public float LayerAmount { get; set; } = 1f;

	/// <summary>How many times the layer repeats across the surface's texture (0.25 to 32).</summary>
	public float LayerScale { get; set; } = 2f;

	/// <summary>How the layer is laid on (<see cref="PicassoFinishNames.Paint"/>, Glow, Inlay).</summary>
	public int LayerMode { get; set; }

	/// <summary>How it moves (<see cref="PicassoFinishNames.Still"/>, Scroll, Pulse, Flipbook, Cycle).</summary>
	public int Motion { get; set; }

	/// <summary>0..4: how fast it moves (repeats, pulses or loops a second at 1).</summary>
	public float Speed { get; set; } = 1f;

	/// <summary>The direction a Scroll slides, degrees (0 along the surface, 90 across).</summary>
	public float Direction { get; set; }

	/// <summary>Whether it needs the finish shader (anything set beyond the defaults).</summary>
	public bool Active => Iridescence > 0f || Holographic > 0f || (Layer > PicassoFinishLayers.None && LayerAmount > 0f) || Motion != PicassoFinishNames.Still;

	/// <summary>Back to nothing extra.</summary>
	public void Clear()
	{
		CopyFrom( new PicassoFinishExtras() );
	}

	public void CopyFrom( PicassoFinishExtras other )
	{
		if ( other is null ) return;
		Iridescence = other.Iridescence;
		Film = other.Film;
		Holographic = other.Holographic;
		Layer = other.Layer;
		LayerColour = other.LayerColour;
		LayerAmount = other.LayerAmount;
		LayerScale = other.LayerScale;
		LayerMode = other.LayerMode;
		Motion = other.Motion;
		Speed = other.Speed;
		Direction = other.Direction;
	}

	/// <summary>Brings every value into its range and an unknown layer, mode or motion to none.</summary>
	public void Clamp()
	{
		Iridescence = Clamp01( Iridescence );
		Film = Clamp01( Film );
		Holographic = Clamp01( Holographic );
		LayerAmount = Clamp01( LayerAmount );
		LayerScale = float.IsNaN( LayerScale ) ? 2f : Math.Clamp( LayerScale, MinScale, MaxScale );
		Speed = float.IsNaN( Speed ) ? 1f : Math.Clamp( Speed, 0f, MaxSpeed );
		Direction = float.IsNaN( Direction ) ? 0f : ((Direction % 360f) + 360f) % 360f;
		if ( Layer < 0 || Layer >= PicassoFinishLayers.Count ) Layer = PicassoFinishLayers.None;
		if ( LayerMode < 0 || LayerMode >= PicassoFinishNames.ModeCount ) LayerMode = PicassoFinishNames.Paint;
		if ( Motion < 0 || Motion >= PicassoFinishNames.MotionCount ) Motion = PicassoFinishNames.Still;
		if ( LayerColour is null || LayerColour.Length != 7 || LayerColour[0] != '#' ) LayerColour = "#ffffff";
	}

	/// <summary>Text telling this look from another's (what a shared material is keyed by).</summary>
	public string Key()
	{
		if ( !Active ) return "";
		return Iridescence + "," + Film + "," + Holographic + "," + Layer + "," + LayerColour + "," + LayerAmount + "," + LayerScale + "," + LayerMode + "," + Motion + "," + Speed + "," + Direction;
	}

	static float Clamp01( float value ) => float.IsNaN( value ) ? 0f : Math.Clamp( value, 0f, 1f );
}
