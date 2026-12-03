/// <summary>
/// The moderation window's line to the cloud workshop: every op signed with this device's identity through
/// <see cref="PicassoWorkshopSystem.CloudRequest"/> and read as a <see cref="PicassoModerationReply"/>. It decides
/// nothing: the server checks the role on every op, and a refusal comes back as <see cref="PicassoModerationReply.Error"/>
/// in words (a full window as "Try again in N min", no answer as a connection note).
/// </summary>
public sealed class PicassoModerationClient
{
	PicassoWorkshopSystem _workshop;
	PicassoCloudCodec _codec = new PicassoCloudCodec();

	public PicassoModerationClient( PicassoWorkshopSystem workshop )
	{
		_workshop = workshop;
	}

	/// <summary>The workshop system (the staff autocomplete lives there).</summary>
	public PicassoWorkshopSystem Workshop => _workshop;

	/// <summary>The role the server's whoami gave ("admin", "moderator", ""): what the window shows, never what it may do.</summary>
	public string Role => _workshop is null ? "" : _workshop.CloudRole ?? "";

	public bool IsAdmin => Role == PicassoModerationWords.Admin;

	/// <summary>Whether the server links devices with a code (DEVICE_LINKING); off, the device links list stays hidden.</summary>
	public bool Linking => _workshop is not null && _workshop.CloudLinking;

	/// <summary>This player's Steam id.</summary>
	public string Me => _workshop is null ? "" : _workshop.Me;

	/// <summary>Free text as the server takes it (base64url of its UTF-8).</summary>
	public string Text( string text ) => _codec.Text64( text ?? "" );

	/// <summary>Asks <c>mod do=<paramref name="action"/></c> with <paramref name="query"/> (URL-safe parameters joined with &amp;, or "").</summary>
	public void Ask( string action, string query, System.Action<PicassoModerationReply> done )
	{
		Send( "mod", "do=" + action + (string.IsNullOrEmpty( query ) ? "" : "&" + query), done );
	}

	/// <summary>Asks any signed op (<c>whoami</c>) and reads its answer.</summary>
	public void Send( string op, string query, System.Action<PicassoModerationReply> done )
	{
		if ( _workshop is null )
		{
			done.Invoke( Read( "" ) );
			return;
		}
		System.Action<string> heard = text => done.Invoke( Read( text ) );
		_workshop.CloudRequest( op, query, heard );
	}

	/// <summary>Asks <c>mod do=queue</c> with <paramref name="query"/> and reads its page (<see cref="PicassoModerationQueueReply"/>).</summary>
	public void AskQueue( string query, System.Action<PicassoModerationQueueReply> done )
	{
		if ( _workshop is null )
		{
			done.Invoke( ReadQueue( "" ) );
			return;
		}
		System.Action<string> heard = text => done.Invoke( ReadQueue( text ) );
		_workshop.CloudRequest( "mod", "do=queue" + (string.IsNullOrEmpty( query ) ? "" : "&" + query), heard );
	}

	/// <summary>A queue page's JSON read; a refusal, a rate limit or no answer leaves Ok false with the words in Error.</summary>
	public static PicassoModerationQueueReply ReadQueue( string text )
	{
		PicassoModerationQueueReply reply = null;
		if ( !string.IsNullOrEmpty( text ) )
		{
			try
			{
				reply = Json.Deserialize<PicassoModerationQueueReply>( text );
			}
			catch ( System.Exception e )
			{
				Log.Warning( "Picasso moderation: couldn't read the queue: " + e.Message );
			}
		}
		if ( reply is null )
		{
			reply = new PicassoModerationQueueReply();
			reply.Error = PicassoModerationWords.Refusal( false, "", 0 );
			return reply;
		}
		if ( !reply.Ok ) reply.Error = PicassoModerationWords.Refusal( true, reply.Error, reply.Wait );
		if ( reply.Items is null ) reply.Items = new List<PicassoModerationEntry>();
		return reply;
	}

	/// <summary>An answer's JSON read; a refusal, a rate limit or no answer at all leaves Ok false with the words in Error.</summary>
	public static PicassoModerationReply Read( string text )
	{
		PicassoModerationReply reply = null;
		if ( !string.IsNullOrEmpty( text ) )
		{
			try
			{
				reply = Json.Deserialize<PicassoModerationReply>( text );
			}
			catch ( System.Exception e )
			{
				Log.Warning( "Picasso moderation: couldn't read an answer: " + e.Message );
			}
		}
		if ( reply is null )
		{
			reply = new PicassoModerationReply();
			reply.Error = PicassoModerationWords.Refusal( false, "", 0 );
			return reply;
		}
		if ( !reply.Ok ) reply.Error = PicassoModerationWords.Refusal( true, reply.Error, reply.Wait );
		return reply;
	}
}
