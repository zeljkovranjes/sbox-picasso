/// <summary>
/// Members of a co-edit session see each other: each sends where its mouse meets the character and the part under it,
/// unreliably, at most 12 times a second and only when it changed (once a second anyway); the host relays it to the
/// session's other members only. While the menu is open and you edit together, each other member shows as a ring in
/// their colour (the same palette as Scenes) with a short stem, drawn for the studio camera, and the overlay writes
/// their name and part beside it. Someone silent for 3 s is taken away.
/// </summary>
public sealed class PicassoCoEditPresence
{
	const float SendSeconds = 1f / 12f;
	const float KeepSeconds = 1f;
	const float GoneSeconds = 3f;

	PicassoCoEditSystem _system;
	PicassoLines _lines = new PicassoLines( "Picasso co-edit cursors", PicassoLines.StudioTag );
	string[] _palette = new string[] { "#ff5a5f", "#3ec7ff", "#ffc23e", "#7bdc5a", "#c08bff", "#ff8fd1", "#4fe3c1", "#ff9b4a" };
	Vector3 _sentAt;
	string _sentPart = "";
	float _sentTime = -10f;

	public PicassoCoEditPresence( PicassoCoEditSystem system )
	{
		_system = system;
	}

	/// <summary>Whether cursors show (the menu is open and you edit together).</summary>
	public bool Visible { get; set; }

	public List<PicassoCoEditPeer> Peers { get; private set; } = new List<PicassoCoEditPeer>();

	public Color ColourOf( string steam )
	{
		var sum = 0;
		for ( int i = 0; i < steam.Length; i++ ) sum += steam[i] * (i + 1);
		return Color.Parse( _palette[sum % _palette.Length] ) ?? Color.White;
	}

	public void Send( Vector3 at, string part )
	{
		if ( !_system.Together ) return;
		var now = RealTime.Now;
		if ( now - _sentTime < SendSeconds ) return;
		part = part ?? "";
		var same = part == _sentPart && (at - _sentAt).LengthSquared < 0.25f;
		if ( same && now - _sentTime < KeepSeconds ) return;
		_sentTime = now;
		_sentAt = at;
		_sentPart = part;
		var net = _system.Net;
		if ( net is null ) return;
		if ( _system.IsHost ) _system.Host.Cursor( net, Connection.Local, at, part );
		else net.Cursor( at, part );
	}

	/// <summary>A cursor the host relayed (or, for probes, a simulated member's).</summary>
	public void Heard( Connection from, string who, string name, Vector3 at, string part )
	{
		if ( from is not null && !from.IsHost ) return;
		if ( who == _system.Me || !PicassoSceneShare.IsSteam( who ) ) return;
		PicassoCoEditPeer peer = null;
		for ( int i = 0; i < Peers.Count; i++ )
			if ( Peers[i].Steam == who ) peer = Peers[i];
		if ( peer is null )
		{
			if ( Peers.Count >= PicassoCoEditSession.MostGuests + 1 ) return;
			peer = new PicassoCoEditPeer();
			peer.Steam = who;
			peer.Colour = ColourOf( who );
			Peers.Add( peer );
		}
		peer.Name = PicassoCoEditRules.CleanName( name );
		peer.At = at;
		peer.Part = PicassoCoEditRules.CleanPart( part ?? "" );
		peer.HeardAt = RealTime.Now;
	}

	public void Tick( float now )
	{
		for ( int i = Peers.Count - 1; i >= 0; i-- )
			if ( now - Peers[i].HeardAt >= GoneSeconds ) Peers.RemoveAt( i );
		var camera = _system.Scene.Camera;
		if ( !Visible || Peers.Count == 0 || camera is null || !camera.IsValid() )
		{
			_lines.Hide();
			return;
		}
		_lines.Begin();
		for ( int i = 0; i < Peers.Count; i++ )
		{
			var peer = Peers[i];
			var size = MathF.Max( (peer.At - camera.WorldPosition).Length * 0.01f, 0.4f );
			var towards = (camera.WorldPosition - peer.At).Normal;
			_lines.Ring( peer.At, towards, size, peer.Colour, size * 0.15f, 24 );
		}
		_lines.End();
	}

	/// <summary>Takes every cursor away.</summary>
	public void Clear()
	{
		Peers.Clear();
		_lines.Hide();
	}
}
