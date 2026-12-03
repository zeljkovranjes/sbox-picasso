/// <summary>
/// What an effect script run on a scene object (<c>PicassoEffectsSystem.ShowOnObject</c>) sets on that object
/// (<c>Prop</c>): its colour (<c>Prop.Color</c>, also <c>Prop.Tint</c>), how bright it glows, whether it shows, and where
/// it is drawn against where it stands (<c>Prop.Offset</c> in inches in its own frame, <c>Prop.Turn</c> in degrees,
/// <c>Prop.Size</c> times its size). Visual only: the object itself (its physics, its place) never moves. Every value
/// is held to its range here; <see cref="Version"/> goes up with every real change, so whoever draws it does work only
/// then. Shared by every run on the same object. Engine-free.
/// </summary>
public sealed class PicassoFxProp
{
	/// <summary>The farthest an offset reaches from where the object stands, per axis (inches).</summary>
	public const float MostOffset = 256f;
	public const float LeastSize = 0.05f;
	public const float MostSize = 20f;

	public bool HasColour { get; private set; }
	public Color Colour { get; private set; } = new Color( 1f, 1f, 1f, 1f );
	public float Glow { get; private set; }
	public bool Visible { get; private set; } = true;
	public Vector3 Offset { get; private set; }
	/// <summary>Pitch, yaw and roll in degrees.</summary>
	public Vector3 Turn { get; private set; }
	public float Size { get; private set; } = 1f;

	/// <summary>Bumped by every real change.</summary>
	public int Version { get; private set; }

	/// <summary>Whether it is drawn somewhere else than where it stands (an offset, a turn or another size).</summary>
	public bool Moved => Offset != Vector3.Zero || Turn != Vector3.Zero || Size != 1f;

	public void SetColour( Color c )
	{
		var kept = new Color( Unit( c.r ), Unit( c.g ), Unit( c.b ), 1f );
		if ( HasColour && kept.r == Colour.r && kept.g == Colour.g && kept.b == Colour.b ) return;
		Colour = kept;
		HasColour = true;
		Version++;
	}

	public void SetGlow( float value )
	{
		var v = Unit( value );
		if ( v == Glow ) return;
		Glow = v;
		Version++;
	}

	public void SetVisible( bool visible )
	{
		if ( visible == Visible ) return;
		Visible = visible;
		Version++;
	}

	public void SetOffset( Vector3 v )
	{
		var kept = new Vector3( Reach( v.x ), Reach( v.y ), Reach( v.z ) );
		if ( kept == Offset ) return;
		Offset = kept;
		Version++;
	}

	public void SetTurn( Vector3 v )
	{
		var kept = new Vector3( Angle( v.x ), Angle( v.y ), Angle( v.z ) );
		if ( kept == Turn ) return;
		Turn = kept;
		Version++;
	}

	public void SetSize( float value )
	{
		var v = float.IsFinite( value ) ? Math.Clamp( value, LeastSize, MostSize ) : 1f;
		if ( v == Size ) return;
		Size = v;
		Version++;
	}

	/// <summary>Everything back as made (a new script on the object starts from here).</summary>
	public void Reset()
	{
		HasColour = false;
		Colour = new Color( 1f, 1f, 1f, 1f );
		Glow = 0f;
		Visible = true;
		Offset = Vector3.Zero;
		Turn = Vector3.Zero;
		Size = 1f;
		Version++;
	}

	static float Unit( float v ) => float.IsFinite( v ) ? Math.Clamp( v, 0f, 1f ) : 0f;

	static float Reach( float v ) => float.IsFinite( v ) ? Math.Clamp( v, -MostOffset, MostOffset ) : 0f;

	// Degrees, kept within one turn either way
	static float Angle( float v ) => float.IsFinite( v ) ? v % 360f : 0f;
}
