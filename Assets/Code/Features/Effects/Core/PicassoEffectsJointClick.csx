/// <summary>
/// Whether a click on a joint (or a spot on a limb) of your character in the Effects stage moves the picked layer
/// there. A click that keeps it on its body part (the head to above the head, a spot on the same arm) moves it at once;
/// one that would take it to another part (devil horns from the head to the right hand) only asks, and a second click
/// on the same joint within <see cref="DoubleSeconds"/> (a double-click) moves it. A stray click on the stage can no
/// longer carry a head effect off to the hands.
/// </summary>
public sealed class PicassoEffectsJointClick
{
	/// <summary>The longest gap between the two clicks of a double-click, in seconds.</summary>
	public const float DoubleSeconds = 0.5f;

	PicassoFxJoints _joints = new PicassoFxJoints();
	string _owner = "";
	string _joint = "";
	float _at = -1000f;

	/// <summary>
	/// A click asked to put <paramref name="owner"/> (a layer, or the whole effect), now on <paramref name="from"/>, on
	/// <paramref name="to"/> (joint script names, "LeftHand") at <paramref name="now"/> seconds: true when it moves.
	/// False when the click only asks (another part, not the second of a double-click on that joint).
	/// </summary>
	public bool Moves( string owner, string from, string to, float now )
	{
		if ( SamePart( from, to ) )
		{
			Forget();
			return true;
		}
		var second = owner == _owner && to == _joint && now >= _at && now - _at <= DoubleSeconds;
		if ( second )
		{
			Forget();
			return true;
		}
		_owner = owner ?? "";
		_joint = to ?? "";
		_at = now;
		return false;
	}

	/// <summary>Forgets a first click (the pick or the effect changed).</summary>
	public void Forget()
	{
		_owner = "";
		_joint = "";
		_at = -1000f;
	}

	/// <summary>Whether two joints (script names) are on the same part of the body ("Head" and "Crown" are).</summary>
	public bool SamePart( string a, string b )
	{
		var part = PartOf( a );
		return part != "" && part == PartOf( b );
	}

	/// <summary>The body part <paramref name="joint"/> (a script name) is on, in lower case ("hands"); "" for none.</summary>
	public string PartOf( string joint )
	{
		var index = _joints.Names.IndexOf( joint ?? "" );
		return index < 0 ? "" : _joints.Part( index ).ToLowerInvariant();
	}
}
