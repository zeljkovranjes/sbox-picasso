/// <summary>
/// A still picture's body standing as players see it (shared by the loadout and Workshop pictures): the stand-in is a
/// citizen with its anim graph on (its idle pose, not the bind pose) and bone objects, and a picked player model goes on
/// it the way another player's does (<see cref="PicassoModelsSystem.ShowRemote"/>: fetched, read, merged or retargeted
/// onto the citizen, the citizen hidden). <see cref="On"/> says when the model is on (or won't be: it can't show, or it
/// took longer than <see cref="ModelWait"/>); <see cref="Shown"/> is the body to dress; <see cref="Stop"/> takes it off.
/// The choice must come from the player's own data (their worn model, a loadout's model section), never a share's path.
/// </summary>
public sealed class PicassoModelsStillBody
{
	/// <summary>The body a picked model goes on.</summary>
	public const string Citizen = "models/citizen/citizen.vmdl";

	/// <summary>The most seconds a picked model is given to arrive (a workshop download) before the citizen is drawn as others see it.</summary>
	public const float ModelWait = 20f;

	Scene _scene;
	string _id;
	PicassoModelChoice _choice;
	float _since;

	/// <param name="id">The remote's id with the models feature (one per picture maker).</param>
	public PicassoModelsStillBody( Scene scene, string id )
	{
		_scene = scene;
		_id = id;
	}

	/// <summary><paramref name="choice"/> when it is a picked model that can be put on, else null (the original).</summary>
	public static PicassoModelChoice Picked( PicassoModelChoice choice ) => choice is not null && !choice.IsOriginal && PicassoModelChoice.Valid( choice ) ? choice : null;

	/// <summary>The picked model being put on (null for none).</summary>
	public PicassoModelChoice Choice => _choice;

	/// <summary>The stand-in stands idle with its bone objects, and <paramref name="choice"/> (if picked) goes on it.</summary>
	public void Start( SkinnedModelRenderer stand, PicassoModelChoice choice )
	{
		_since = RealTime.Now;
		_choice = Picked( choice );
		if ( stand is null || !stand.IsValid() ) return;
		// Nothing of an earlier picture stays on the stand-in (one stand-in draws every picture)
		TakeOffAll( stand );
		stand.UseAnimGraph = true;
		stand.CreateBoneObjects = true;
		var models = _scene.GetSystem<PicassoModelsSystem>();
		if ( _choice is null || models is null )
		{
			_choice = null;
			return;
		}
		var section = new PicassoModelsBodySection();
		section.Choice = _choice;
		models.ShowRemote( _id, null, stand, Json.Serialize( section ) );
	}

	/// <summary>
	/// Whether the picked model is on the stand-in and its switch glitch is over (its copies of the citizen and the
	/// model would draw over each other in the picture), or won't be: it can't show here, or it took too long.
	/// </summary>
	public bool On( SkinnedModelRenderer stand )
	{
		if ( _choice is null ) return true;
		if ( RealTime.Now - _since >= ModelWait ) return true;
		var models = _scene.GetSystem<PicassoModelsSystem>();
		if ( models is null ) return true;
		if ( models.RemoteSwitching( _id ) ) return false;
		if ( models.RemoteFallback( _id ) ) return true;
		var body = PicassoModelsBody.On( stand );
		return body is not null && body.Key == _choice.Key;
	}

	/// <summary>The body the picture shows: the picked model on the stand-in, else the stand-in itself.</summary>
	public static SkinnedModelRenderer Shown( SkinnedModelRenderer stand ) => PicassoCharacterWatch.ShownBodyOf( stand ) ?? stand;

	/// <summary>The picked model off the stand-in (Models takes it off and lets it go), its graph and bone objects off.</summary>
	public void Stop( SkinnedModelRenderer stand )
	{
		var models = _scene.GetSystem<PicassoModelsSystem>();
		if ( models is not null && _choice is not null ) models.ForgetRemote( _id );
		_choice = null;
		if ( stand is null || !stand.IsValid() ) return;
		TakeOffAll( stand );
		stand.UseAnimGraph = false;
		stand.CreateBoneObjects = false;
	}

	// Every model body on the stand-in off (Models takes off only the one it knows)
	static void TakeOffAll( SkinnedModelRenderer stand )
	{
		for ( int i = 0; i < 4; i++ )
		{
			var body = PicassoModelsBody.On( stand );
			if ( body is null ) return;
			body.TakeOff();
		}
	}
}
