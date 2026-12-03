/// <summary>
/// Turns pasted text into Picasso animation code, a slice per <see cref="Step"/>: a BVH, a glTF or an MMD motion as
/// base64 is read (<see cref="PicassoAnimationBvh"/>, <see cref="PicassoAnimationGltf"/>, <see cref="PicassoAnimationVmd"/>) and retargeted onto the citizen's rest
/// (<see cref="PicassoAnimationRetarget"/>). <see cref="Detect"/> tells pasted mocap from code. Engine-free.
/// </summary>
public sealed class PicassoAnimationImport
{
	public const string Bvh = "BVH";
	public const string Gltf = "glTF";
	public const string Vmd = "MMD motion";

	/// <summary>"BVH", "glTF", "MMD motion", or "" when it isn't mocap Picasso reads (code, or anything else).</summary>
	public static string Detect( string text )
	{
		if ( PicassoAnimationBvh.Is( text ) ) return Bvh;
		if ( PicassoAnimationGltf.Is( text ) ) return Gltf;
		if ( PicassoAnimationVmd.Is( text ) ) return Vmd;
		return "";
	}

	/// <summary><paramref name="what"/> after "a" or "an" ("a BVH", "an MMD motion").</summary>
	public static string Article( string what )
	{
		var w = what ?? "";
		var an = w.StartsWith( "MMD" ) || (w.Length > 0 && "AEIOUaeiou".IndexOf( w[0] ) >= 0);
		return (an ? "an " : "a ") + w;
	}

	public string Format { get; private set; } = "";
	public string Error { get; private set; } = "";
	public bool Done { get; private set; }
	/// <summary>The code made (when done without an error).</summary>
	public string Code { get; private set; } = "";
	/// <summary>The made code read back.</summary>
	public PicassoAnimationClip Clip { get; private set; }
	/// <summary>The skeleton it read as ("Mixamo"...), "" when unsure.</summary>
	public string Skeleton => _retarget is null ? "" : _retarget.Skeleton;

	/// <summary>0 to 1: reading is the first half, retargeting the second.</summary>
	public float Progress
	{
		get
		{
			if ( Done ) return 1f;
			if ( _retarget is not null ) return 0.5f + 0.5f * _retarget.Progress;
			if ( _bvh is not null ) return 0.5f * _bvh.Progress;
			if ( _gltf is not null ) return 0.5f * _gltf.Progress;
			if ( _vmd is not null ) return 0.5f * _vmd.Progress;
			return 0f;
		}
	}

	PicassoAnimationBvh _bvh;
	PicassoAnimationGltf _gltf;
	PicassoAnimationVmd _vmd;
	PicassoAnimationRetarget _retarget;
	PicassoAnimationRest _onto;
	string _name;

	/// <summary>Starts on <paramref name="text"/>, made for <paramref name="onto"/>'s rest, named <paramref name="name"/> ("" for the file's own or "Imported animation").</summary>
	public PicassoAnimationImport( string text, PicassoAnimationRest onto, string name )
	{
		_onto = onto;
		_name = name ?? "";
		Format = Detect( text );
		if ( text is not null && text.Length > PicassoAnimationLimits.MostPaste )
		{
			End( "It is " + PicassoAnimationCode.Thousands( text.Length ) + " characters; Picasso reads at most " + PicassoAnimationCode.Thousands( PicassoAnimationLimits.MostPaste ) + ": export a shorter part, or at 30 frames a second" );
			return;
		}
		if ( Format == Bvh ) _bvh = new PicassoAnimationBvh( text );
		else if ( Format == Gltf ) _gltf = new PicassoAnimationGltf( text );
		else if ( Format == Vmd ) _vmd = new PicassoAnimationVmd( text );
		else End( "This isn't a BVH, a glTF or an MMD motion" );
	}

	/// <summary>Does the next slice; true once done (see <see cref="Error"/>).</summary>
	public bool Step()
	{
		if ( Done ) return true;
		if ( _retarget is not null )
		{
			if ( _retarget.Step() ) End( _retarget.Error );
			return Done;
		}
		PicassoAnimationSource source = null;
		if ( _bvh is not null )
		{
			if ( !_bvh.Step() ) return false;
			if ( _bvh.Error != "" )
			{
				End( _bvh.Error );
				return true;
			}
			source = _bvh.Source;
		}
		else if ( _gltf is not null )
		{
			if ( !_gltf.Step() ) return false;
			if ( _gltf.Error != "" )
			{
				End( _gltf.Error );
				return true;
			}
			source = _gltf.Source;
			if ( _name == "" ) _name = _gltf.Name;
		}
		else if ( _vmd is not null )
		{
			if ( !_vmd.Step() ) return false;
			if ( _vmd.Error != "" )
			{
				End( _vmd.Error );
				return true;
			}
			source = _vmd.Source;
		}
		if ( source is null ) return Done;
		_retarget = new PicassoAnimationRetarget( source, _onto, _name );
		return false;
	}

	/// <summary>Runs every step at once (tests; the game spreads them over frames).</summary>
	public void RunAll()
	{
		for ( int guard = 0; guard < 100000 && !Done; guard++ ) Step();
	}

	void End( string error )
	{
		Done = true;
		Error = error ?? "";
		if ( Error != "" || _retarget is null ) return;
		Code = _retarget.Code;
		Clip = _retarget.Clip;
	}
}
