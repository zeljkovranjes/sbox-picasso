/// <summary>
/// Collaborators in the editor see each other: each editor sends where its mouse meets the world and what it has
/// picked, unreliably, at most 12 times a second and only when it changed (once a second anyway, which also renews its
/// edit locks); the host meters and relays it to everyone. Here, while the editor is open, each other player shows as
/// a ring in their colour where their cursor is, their picked objects outlined in it, and their name beside the ring
/// (the page draws the names from <see cref="Peers"/>). Someone silent for 3 s is taken away.
/// </summary>
public sealed class PicassoScenesPresence
{
	const float SendSeconds = 1f / 12f;
	const float KeepSeconds = 1f;
	const float GoneSeconds = 3f;

	PicassoScenesSystem _system;
	PicassoLines _lines = new PicassoLines( "Picasso cursors", "" );
	string[] _palette = new string[] { "#ff5a5f", "#3ec7ff", "#ffc23e", "#7bdc5a", "#c08bff", "#ff8fd1", "#4fe3c1", "#ff9b4a" };
	Vector3 _sentAt;
	string _sentPicked = "";
	bool _sentHit;
	float _sentTime = -10f;

	public PicassoScenesPresence( PicassoScenesSystem system )
	{
		_system = system;
	}

	/// <summary>Whether this machine's editor is open (cursors and outlines show only then).</summary>
	public bool Visible { get; set; }

	public List<PicassoScenesPeer> Peers { get; private set; } = new List<PicassoScenesPeer>();

	/// <summary>A player's colour, the same on every machine.</summary>
	public Color ColourOf( string steam )
	{
		var sum = 0;
		for ( int i = 0; i < steam.Length; i++ ) sum += steam[i] * (i + 1);
		return PicassoScenesView.ColourOf( _palette[sum % _palette.Length], Color.White );
	}

	/// <summary>Your cursor and picks, sent when they changed (at most 12 a second) or once a second.</summary>
	public void Send( Vector3 at, bool hit, string picked )
	{
		var now = RealTime.Now;
		if ( now - _sentTime < SendSeconds ) return;
		var same = hit == _sentHit && picked == _sentPicked && (at - _sentAt).LengthSquared < 1f;
		if ( same && now - _sentTime < KeepSeconds ) return;
		_sentTime = now;
		_sentAt = at;
		_sentHit = hit;
		_sentPicked = picked;
		var net = _system.Net;
		if ( net is null ) return;
		if ( _system.IsHost ) _system.Host.Cursor( net, Connection.Local, at, hit, picked );
		else net.Cursor( at, hit, picked );
	}

	/// <summary>A cursor the host relayed.</summary>
	public void Heard( Connection from, string who, string name, Vector3 at, bool hit, string picked )
	{
		if ( from is not null && !from.IsHost ) return;
		if ( who == _system.Me || !PicassoSceneShare.IsSteam( who ) ) return;
		PicassoScenesPeer peer = null;
		for ( int i = 0; i < Peers.Count; i++ )
			if ( Peers[i].Steam == who ) peer = Peers[i];
		if ( peer is null )
		{
			peer = new PicassoScenesPeer();
			peer.Steam = who;
			peer.Colour = ColourOf( who );
			Peers.Add( peer );
		}
		peer.Name = PicassoSceneRules.CleanName( name );
		peer.At = at;
		peer.Hit = hit;
		peer.Picked = picked ?? "";
		peer.HeardAt = RealTime.Now;
	}

	public void Tick( float now )
	{
		for ( int i = Peers.Count - 1; i >= 0; i-- )
		{
			var peer = Peers[i];
			if ( now - peer.HeardAt < GoneSeconds ) continue;
			Unoutline( peer );
			Peers.RemoveAt( i );
		}
		var camera = _system.Scene.Camera;
		if ( !Visible || camera is null || !camera.IsValid() )
		{
			_lines.Hide();
			for ( int i = 0; i < Peers.Count; i++ ) Unoutline( Peers[i] );
			return;
		}
		_lines.Begin();
		for ( int i = 0; i < Peers.Count; i++ )
		{
			var peer = Peers[i];
			Outline( peer );
			if ( !peer.Hit ) continue;
			var size = MathF.Max( (peer.At - camera.WorldPosition).Length * 0.012f, 1f );
			_lines.Ring( peer.At, Vector3.Up, size, peer.Colour, size * 0.15f, 24 );
			_lines.Line( peer.At, peer.At + Vector3.Up * size * 2.5f, peer.Colour, size * 0.15f );
		}
		_lines.End();
	}

	// Their picked objects outlined in their colour (made again only when their picks change)
	void Outline( PicassoScenesPeer peer )
	{
		if ( peer.Outlined == peer.Picked ) return;
		Unoutline( peer );
		peer.Outlined = peer.Picked;
		if ( peer.Picked == "" ) return;
		var keys = peer.Picked.Split( ',' );
		for ( int i = 0; i < keys.Length && i < 8; i++ )
		{
			var o = _system.ObjectOf( keys[i] );
			if ( o is null ) continue;
			var outline = o.GameObject.Components.Create<HighlightOutline>();
			outline.Color = peer.Colour;
			outline.Width = 0.2f;
			peer.Outlines.Add( outline );
		}
	}

	void Unoutline( PicassoScenesPeer peer )
	{
		for ( int i = 0; i < peer.Outlines.Count; i++ )
			if ( peer.Outlines[i] is not null && peer.Outlines[i].IsValid() ) peer.Outlines[i].Destroy();
		peer.Outlines.Clear();
		peer.Outlined = "";
	}

	/// <summary>Takes every cursor and outline away (the editor closed).</summary>
	public void Clear()
	{
		for ( int i = 0; i < Peers.Count; i++ ) Unoutline( Peers[i] );
		_lines.Hide();
	}
}
