/// <summary>
/// What a transition changes at its swap (<see cref="PicassoModelsTransition.Play"/>), handed back to
/// <see cref="PicassoModelsSystem.Apply"/> when the copies cover the whole body. An object, never a delegate: the
/// system and its transitions live across script reloads, and a kept delegate can't be upgraded by a hotload.
/// - <see cref="Request"/> set: its model goes on <see cref="Renderer"/> (yours, or <see cref="Remote"/>'s player's).
/// - <see cref="Request"/> null: the model comes off: yours, or <see cref="Body"/> (another player's).
/// </summary>
public sealed class PicassoModelsSwap
{
	/// <summary>The system that applies it.</summary>
	public PicassoModelsSystem Models { get; private set; }
	/// <summary>The model to put on (null: take it off).</summary>
	public PicassoModelsRequest Request { get; private set; }
	/// <summary>The citizen it goes on.</summary>
	public SkinnedModelRenderer Renderer { get; private set; }
	public PlayerController Player { get; private set; }
	/// <summary>Another player's (null: yours).</summary>
	public PicassoModelsRemote Remote { get; private set; }
	/// <summary>Another player's model to take off.</summary>
	public PicassoModelsBody Body { get; private set; }

	/// <summary>Puts <paramref name="request"/>'s model on <paramref name="renderer"/> (<paramref name="remote"/> null: yours).</summary>
	public static PicassoModelsSwap PutOn( PicassoModelsSystem system, PicassoModelsRequest request, SkinnedModelRenderer renderer, PlayerController player, PicassoModelsRemote remote )
	{
		var swap = new PicassoModelsSwap();
		swap.Models = system;
		swap.Request = request;
		swap.Renderer = renderer;
		swap.Player = player;
		swap.Remote = remote;
		return swap;
	}

	/// <summary>Takes a model off: yours (<paramref name="body"/> null), or another player's <paramref name="body"/>.</summary>
	public static PicassoModelsSwap TakeOff( PicassoModelsSystem system, PicassoModelsBody body )
	{
		var swap = new PicassoModelsSwap();
		swap.Models = system;
		swap.Body = body;
		return swap;
	}
}
