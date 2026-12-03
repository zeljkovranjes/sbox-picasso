/// <summary>
/// How a body dial changes its bones: <c>Grow</c> sizes the bone and everything on it alike (the head, the hands, the whole
/// body); <c>Length</c> stretches it along its own line, carrying the bones after it; <c>Girth</c> fattens it across that
/// line, and moves the bones beside it (the arms off a broader chest, the legs off wider hips).
/// </summary>
public enum PicassoBodyDialKind
{
	Grow,
	Length,
	Girth
}
