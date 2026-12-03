/// <summary>
/// The Workshop's pictures of view model shares (kinds "viewmodel" and "viewmodel-effect"): arms on the Workshop's
/// stand-in, wearing the share's arms colour and finish (read from its code by <see cref="PicassoViewModelCode"/>, put
/// on by a <see cref="PicassoViewModelArmsLook"/> of its own). Only known arms are drawn: the arms a share was made for
/// when they are the stock human arms or the arms the game shows you now, else those. An effect share shows the arms
/// bare (effects don't draw in a still). One instance per kind (each has its own hooks and so its own share being made).
/// Registered once by <see cref="PicassoViewModelSystem"/>: <c>PicassoViewModelStills.Register( Scene )</c>.
/// </summary>
public sealed class PicassoViewModelStills
{
	/// <summary>The stock human arms, drawn when nothing better is known.</summary>
	public const string HumanArms = "weapons/shared/first_person/v_first_person_arms_human.vmdl";

	Scene _scene;
	PicassoWorkshopStillHooks _hooks;
	PicassoViewModelCode _code = new PicassoViewModelCode();
	PicassoViewModelArmsLook _look = new PicassoViewModelArmsLook();
	string _readFor = "";
	PicassoViewModelArms _arms = new PicassoViewModelArms();

	/// <summary>Gives the Workshop pictures of both view model kinds (no Workshop: nothing).</summary>
	public static void Register( Scene scene )
	{
		var workshop = scene.GetSystem<PicassoWorkshopSystem>();
		if ( workshop is null ) return;
		workshop.RegisterStill( new PicassoViewModelStills( scene, "viewmodel" ).Hooks );
		workshop.RegisterStill( new PicassoViewModelStills( scene, "viewmodel-effect" ).Hooks );
	}

	public PicassoViewModelStills( Scene scene, string kind )
	{
		_scene = scene;
		_hooks = new PicassoWorkshopStillHooks();
		_hooks.Kind = kind;
		System.Func<PicassoWorkshopStillAsk, string> model = ModelOf;
		_hooks.Model = model;
		System.Func<SkinnedModelRenderer, bool> dress = Dress;
		_hooks.Dress = dress;
		System.Action<SkinnedModelRenderer> undress = Undress;
		_hooks.Undress = undress;
	}

	/// <summary>What the Workshop calls.</summary>
	public PicassoWorkshopStillHooks Hooks => _hooks;

	// Known arms only: the stock human arms, or the arms the game shows you now
	string ModelOf( PicassoWorkshopStillAsk ask )
	{
		var system = _scene.GetSystem<PicassoViewModelSystem>();
		var yours = system is null ? "" : system.ArmsModel ?? "";
		var madeFor = ask is null ? "" : ask.MadeFor ?? "";
		if ( madeFor != "" && (madeFor == HumanArms || madeFor == yours) ) return madeFor;
		return yours != "" ? yours : HumanArms;
	}

	// The share's arms look on the stand-in (read once per share); on at once
	bool Dress( SkinnedModelRenderer stand )
	{
		var making = _hooks.Making;
		if ( stand is null || !stand.IsValid() || making is null ) return true;
		var key = (making.Id ?? "") + "\n" + (making.Item ?? "").Length;
		if ( key != _readFor )
		{
			_readFor = key;
			var read = _code.Read( making.Item ?? "" );
			var arms = read is not null && read.Look is not null && read.Look.Arms is not null ? read.Look.Arms.Copy() : new PicassoViewModelArms();
			// Shown on whichever known arms stand in (a colour and finish apply to any arms)
			arms.Model = "";
			_arms = arms;
		}
		var model = stand.Model is null ? "" : stand.Model.ResourcePath ?? "";
		_look.Show( stand, model, _arms );
		return true;
	}

	void Undress( SkinnedModelRenderer stand )
	{
		_look.Release();
		_readFor = "";
	}
}
