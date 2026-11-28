/// <summary>
/// The signals one wearer's worn effects send each other (<c>Signal( "name" )</c>, <c>OnSignal( string name )</c>).
/// Every machine runs all of a wearer's effects from the same events, so signals stay on the machine: nothing goes
/// over the network. What is sent in one frame is heard by every one of the wearer's effects the next frame (the
/// sender too, so one effect can answer its own events the same way as another's), once each.
/// At most <see cref="PicassoFxCaps.SignalsPerFrame"/> a frame for the wearer; a signal sent from inside
/// <c>OnSignal</c> is one deep, and one sent from a one-deep handler is dropped
/// (<see cref="PicassoFxCaps.SignalMostDepth"/>), so two effects can't ping-pong forever within a frame or across them.
/// </summary>
public sealed class PicassoFxSignals
{
	public const int Most = PicassoFxCaps.SignalsPerFrame;

	string[] _sent = new string[Most];
	int[] _sentFrom = new int[Most];
	int[] _sentDepth = new int[Most];
	int _sentCount;

	string[] _heard = new string[Most];
	int[] _heardFrom = new int[Most];
	int[] _heardDepth = new int[Most];
	int _heardCount;

	double _frame = double.NaN;

	/// <summary>Signals refused (past the frame's cap or too deep), since the start (for checks).</summary>
	public int Refused { get; private set; }

	int _members;

	/// <summary>A new effect of the wearer's joins: its id among them.</summary>
	public int Join()
	{
		_members++;
		return _members;
	}

	/// <summary>Moves on to frame <paramref name="frame"/> (any number the frame is known by; each run calls it, the first one each frame turns it): last frame's signals become the ones heard.</summary>
	public void Begin( double frame )
	{
		if ( frame == _frame ) return;
		_frame = frame;
		for ( int i = 0; i < _sentCount; i++ )
		{
			_heard[i] = _sent[i];
			_heardFrom[i] = _sentFrom[i];
			_heardDepth[i] = _sentDepth[i];
			_sent[i] = null;
		}
		_heardCount = _sentCount;
		_sentCount = 0;
	}

	/// <summary>
	/// Sends <paramref name="name"/> from effect <paramref name="from"/> (its run's id) at <paramref name="depth"/> (0
	/// outside <c>OnSignal</c>, one more than the signal being handled inside it). False when refused.
	/// </summary>
	public bool Send( string name, int from, int depth )
	{
		if ( string.IsNullOrEmpty( name ) || depth > PicassoFxCaps.SignalMostDepth || _sentCount >= Most )
		{
			Refused++;
			return false;
		}
		if ( name.Length > PicassoFxCaps.SignalNameMostLength ) name = name.Substring( 0, PicassoFxCaps.SignalNameMostLength );
		_sent[_sentCount] = name;
		_sentFrom[_sentCount] = from;
		_sentDepth[_sentCount] = depth;
		_sentCount++;
		return true;
	}

	/// <summary>Signals heard this frame (sent last frame).</summary>
	public int HeardCount => _heardCount;
	public string HeardName( int i ) => _heard[i];
	public int HeardFrom( int i ) => _heardFrom[i];
	public int HeardDepth( int i ) => _heardDepth[i];

	/// <summary>Signals sent so far this frame.</summary>
	public int SentCount => _sentCount;
}
