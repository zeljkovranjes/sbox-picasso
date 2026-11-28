/// <summary>
/// The inbox's line to the cloud workshop: <c>inbox do=…</c> signed with this device's identity, read as a
/// <see cref="PicassoInboxReply"/> (a refusal, a rate limit or no answer leave Ok false with the words in Error).
/// </summary>
public sealed class PicassoInboxClient
{
	PicassoWorkshopSystem _workshop;
	PicassoCloudCodec _codec = new PicassoCloudCodec();

	public PicassoInboxClient( PicassoWorkshopSystem workshop )
	{
		_workshop = workshop;
	}

	public string Text( string text ) => _codec.Text64( text ?? "" );

	public void Ask( string action, string query, System.Action<PicassoInboxReply> done )
	{
		if ( _workshop is null )
		{
			done.Invoke( Read( "" ) );
			return;
		}
		System.Action<string> heard = text => done.Invoke( Read( text ) );
		_workshop.CloudRequest( "inbox", "do=" + action + (string.IsNullOrEmpty( query ) ? "" : "&" + query), heard );
	}

	/// <summary>Asks the unread count again (after reading or replying).</summary>
	public void RefreshCount()
	{
		if ( _workshop is not null ) _workshop.InboxRefresh();
	}

	public static PicassoInboxReply Read( string text )
	{
		PicassoInboxReply reply = null;
		if ( !string.IsNullOrEmpty( text ) )
		{
			try
			{
				reply = Json.Deserialize<PicassoInboxReply>( text );
			}
			catch ( System.Exception e )
			{
				Log.Warning( "Picasso inbox: couldn't read an answer: " + e.Message );
			}
		}
		if ( reply is null )
		{
			reply = new PicassoInboxReply();
			reply.Error = PicassoModerationWords.Refusal( false, "", 0 );
			return reply;
		}
		if ( !reply.Ok ) reply.Error = PicassoModerationWords.Refusal( true, reply.Error, reply.Wait );
		return reply;
	}
}
