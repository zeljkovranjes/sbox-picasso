/// <summary>
/// How your first-person view model sits and moves: its own field of view, where it stands (inches, from where the
/// game puts it: forward, left, up), how it is turned (degrees: pitch, yaw, roll), its size, how much it bobs with your
/// stride and sways as you turn (1 is the game's own, 0 none), how far it lags behind a turn (0 none, 1 most), and
/// whether the arms or the whole view model are hidden. <see cref="Original"/> is the game's own in every way.
/// </summary>
public sealed class PicassoViewModelSettings
{
	/// <summary>The smallest and largest field of view (degrees, horizontal at 16:9, like the game's own).</summary>
	public const float MinFov = 50f;
	public const float MaxFov = 120f;
	/// <summary>How far an offset goes either way, in inches.</summary>
	public const float MostOffset = 12f;
	/// <summary>How far a tilt turns either way, in degrees.</summary>
	public const float MostTilt = 45f;
	public const float MinScale = 0.5f;
	public const float MaxScale = 1.5f;
	/// <summary>The most bob and sway (times the game's own).</summary>
	public const float MostMotion = 3f;

	/// <summary>Field of view in degrees; 0 keeps each weapon's own.</summary>
	public float Fov { get; set; }
	public float Forward { get; set; }
	public float Left { get; set; }
	public float Up { get; set; }
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public float Roll { get; set; }
	public float Scale { get; set; } = 1f;
	public float Bob { get; set; } = 1f;
	public float Sway { get; set; } = 1f;
	public float Lag { get; set; }
	public bool HideArms { get; set; }
	public bool Hide { get; set; }

	/// <summary>The game's own view model, nothing changed.</summary>
	public bool IsOriginal()
	{
		return Fov == 0f && Forward == 0f && Left == 0f && Up == 0f && Pitch == 0f && Yaw == 0f && Roll == 0f
			&& Scale == 1f && Bob == 1f && Sway == 1f && Lag == 0f && !HideArms && !Hide;
	}

	/// <summary>Whether it moves or turns the view model at all (offset, tilt, size, field of view, lag).</summary>
	public bool Places() => Fov != 0f || Forward != 0f || Left != 0f || Up != 0f || Pitch != 0f || Yaw != 0f || Roll != 0f || Scale != 1f || Lag != 0f;

	public PicassoViewModelSettings Copy()
	{
		var copy = new PicassoViewModelSettings();
		copy.CopyFrom( this );
		return copy;
	}

	public void CopyFrom( PicassoViewModelSettings other )
	{
		Fov = other.Fov;
		Forward = other.Forward;
		Left = other.Left;
		Up = other.Up;
		Pitch = other.Pitch;
		Yaw = other.Yaw;
		Roll = other.Roll;
		Scale = other.Scale;
		Bob = other.Bob;
		Sway = other.Sway;
		Lag = other.Lag;
		HideArms = other.HideArms;
		Hide = other.Hide;
	}

	/// <summary>Every value brought into its range (a hand-edited file or code can hold anything).</summary>
	public void Clamp()
	{
		Fov = Fov == 0f ? 0f : Math.Clamp( Fov, MinFov, MaxFov );
		Forward = Math.Clamp( Forward, -MostOffset, MostOffset );
		Left = Math.Clamp( Left, -MostOffset, MostOffset );
		Up = Math.Clamp( Up, -MostOffset, MostOffset );
		Pitch = Math.Clamp( Pitch, -MostTilt, MostTilt );
		Yaw = Math.Clamp( Yaw, -MostTilt, MostTilt );
		Roll = Math.Clamp( Roll, -MostTilt, MostTilt );
		Scale = Math.Clamp( Scale, MinScale, MaxScale );
		Bob = Math.Clamp( Bob, 0f, MostMotion );
		Sway = Math.Clamp( Sway, 0f, MostMotion );
		Lag = Math.Clamp( Lag, 0f, 1f );
	}

	/// <summary>Whether every value is the same as <paramref name="other"/>'s.</summary>
	public bool Same( PicassoViewModelSettings other )
	{
		return other is not null && Fov == other.Fov && Forward == other.Forward && Left == other.Left && Up == other.Up
			&& Pitch == other.Pitch && Yaw == other.Yaw && Roll == other.Roll && Scale == other.Scale && Bob == other.Bob
			&& Sway == other.Sway && Lag == other.Lag && HideArms == other.HideArms && Hide == other.Hide;
	}
}
