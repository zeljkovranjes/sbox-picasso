/// <summary>
/// What stickers do when things happen to their wearer (each design's <see cref="PicassoStickerReaction"/>s, and
/// effect scripts through <see cref="Play"/>): a flash of the finish, the print lighting up, a light running round the
/// border, another material or tint for a while, an effect played on the sticker. Kept per player and placement as
/// timers; <see cref="Apply"/> writes them into the shown slots (shader values only: nothing rebuilt). Events come
/// from the effects' actors (<see cref="Hear"/>: shots, hits, reloads, keys …) and from the player's own movement
/// (jump, land, crouch, sprint), polled here. An effect a reaction plays goes to <see cref="PicassoStickerEffects"/>.
/// </summary>
public sealed class PicassoStickerReactions
{
	/// <summary>The most reactions playing at once on one player.</summary>
	public const int MostPlaying = 32;

	List<PicassoStickerPlaying> _playing = new List<PicassoStickerPlaying>();
	Dictionary<string, PicassoStickerMover> _movers = new Dictionary<string, PicassoStickerMover>();

	/// <summary>The effects reactions play (and those worn on stickers).</summary>
	public PicassoStickerEffects Effects { get; private set; } = new PicassoStickerEffects();

	/// <summary>How many play now (checks).</summary>
	public int Playing => _playing.Count;

	/// <summary>Counts time down; true while any plays (their values must be written this frame).</summary>
	public bool Tick( float dt )
	{
		for ( var i = _playing.Count - 1; i >= 0; i-- )
		{
			var p = _playing[i];
			p.Left -= dt;
			if ( p.Left <= -0.05f ) _playing.RemoveAt( i );
		}

		var any = _playing.Count > 0 || _ended;
		_ended = false;
		return any;
	}

	bool _ended;

	/// <summary>
	/// An event for player <paramref name="id"/> ("" you): every sticker of theirs answering it starts its reaction.
	/// <paramref name="kind"/> is the reaction's event name (Shoot, Hit, Key …), <paramref name="key"/> the key for Key.
	/// </summary>
	public void Fire( string id, PicassoStickerSet set, PicassoStickerDesigns designs, string kind, string key, PicassoStickerWearer wearer )
	{
		if ( set is null ) return;
		for ( var i = 0; i < set.Placements.Count; i++ )
		{
			var design = designs.Of( set.Placements[i] );
			if ( design is null ) continue;
			foreach ( var r in design.Reactions )
			{
				if ( r.Event != kind || ( kind == "Key" && r.Key != key ) ) continue;
				if ( r.Action == "Effect" )
				{
					var slot = wearer is not null && i < wearer.Slots.Count ? wearer.Slots[i] : null;
					Effects.Play( id, i, r.Value, r.Border, r.Seconds, slot );
					continue;
				}

				Start( id, i, r.Action, r.Value, r.Seconds );
			}
		}
	}

	/// <summary>Starts one reaction on one sticker (effect scripts call this too); a running one of the same kind restarts.</summary>
	public void Start( string id, int index, string action, string value, float seconds )
	{
		for ( var i = 0; i < _playing.Count; i++ )
		{
			var p = _playing[i];
			if ( p.Player == id && p.Index == index && p.Action == action )
			{
				p.Value = value ?? "";
				p.Seconds = Math.Max( seconds, 0.05f );
				p.Left = p.Seconds;
				return;
			}
		}

		if ( _playing.Count >= MostPlaying ) _playing.RemoveAt( 0 );
		var playing = new PicassoStickerPlaying();
		playing.Player = id;
		playing.Index = index;
		playing.Action = action;
		playing.Value = value ?? "";
		playing.Seconds = Math.Clamp( seconds, 0.05f, PicassoStickerReaction.MostSeconds );
		playing.Left = playing.Seconds;
		_playing.Add( playing );
	}

	/// <summary>Writes what plays for player <paramref name="id"/> into their wearer's slots (each slot's own values otherwise).</summary>
	public void Apply( string id, PicassoStickerWearer wearer, PicassoStickerSet set, PicassoStickerDesigns designs )
	{
		var slots = wearer.AllSlots;
		for ( var s = 0; s < slots.Count; s++ )
		{
			var slot = slots[s];
			if ( slot is null ) continue;
			var flash = 0f;
			var glow = 0f;
			var run = 0f;
			var material = 0f;
			var tinted = "";
			foreach ( var p in _playing )
			{
				if ( p.Player != id || p.Index != slot.Index ) continue;
				var t = Math.Clamp( p.Left / p.Seconds, 0f, 1f );
				if ( p.Action == "Flash" ) flash = Math.Max( flash, t * t );
				else if ( p.Action == "Glow" ) glow = Math.Max( glow, Math.Min( 1f, t * 4f ) );
				else if ( p.Action == "BorderRun" ) run = Math.Max( run, Math.Min( 1f, t * 4f ) );
				else if ( p.Action == "Material" && p.Left > 0f )
				{
					var m = PicassoStickerMaterials.Find( p.Value );
					if ( m >= 0 ) material = m + 1f;
				}
				else if ( p.Action == "Colour" && p.Left > 0f ) tinted = p.Value;
			}

			var fx = new Vector4( flash, glow, run, material );
			if ( fx != slot.Fx )
			{
				slot.Fx = fx;
				_ended = true;
			}

			var placed = slot.Index < set.Placements.Count ? set.Placements[slot.Index] : null;
			var design = placed is not null ? designs.Of( placed ) : null;
			var own = placed is not null && PicassoStickerMaterials.IsColour( placed.Tint ) ? placed.Tint : design is null ? "#ffffff" : design.Tint;
			var tint = PicassoStickerMaterials.IsColour( tinted ) ? tinted : own;
			var tintVector = new Vector4( PicassoStickerMaterials.Channel( tint, 0 ), PicassoStickerMaterials.Channel( tint, 1 ), PicassoStickerMaterials.Channel( tint, 2 ), slot.Tint.w );
			if ( tintVector != slot.Tint )
			{
				slot.Tint = tintVector;
				_ended = true;
			}
		}
	}

	/// <summary>Fires the reactions to the events player <paramref name="id"/>'s actor heard this frame (shots, hits, reloads, keys …).</summary>
	public void HearActor( string id, PicassoStickerSet set, PicassoStickerDesigns designs, PicassoStickerWearer wearer )
	{
		if ( set is null || set.Placements.Count == 0 ) return;
		var actor = Effects.ActorOf( id );
		for ( var i = 0; i < actor.EventCount; i++ )
		{
			var e = actor.Events[i];
			int kind = e.Kind;
			var name = NameOf( kind );
			if ( name == "" ) continue;
			Fire( id, set, designs, name, kind == PicassoFxEvent.Key ? e.Text : "", wearer );
		}
	}

	/// <summary>Whether any sticker in <paramref name="set"/> answers <paramref name="kind"/> (a reaction's event name).</summary>
	public static bool Answers( PicassoStickerSet set, PicassoStickerDesigns designs, string kind )
	{
		foreach ( var p in set.Placements )
		{
			var design = designs.Of( p );
			if ( design is null ) continue;
			foreach ( var r in design.Reactions )
			{
				if ( r.Event == kind ) return true;
			}
		}

		return false;
	}

	/// <summary>Polls a player's movement (jump, land, crouch, sprint) and fires its reactions.</summary>
	public void Move( string id, PlayerController controller, PicassoStickerSet set, PicassoStickerDesigns designs, PicassoStickerWearer wearer )
	{
		if ( controller is null || !controller.IsValid() || set is null || set.Placements.Count == 0 ) return;
		if ( !_movers.ContainsKey( id ) ) _movers[id] = new PicassoStickerMover();
		var mover = _movers[id];
		var grounded = controller.IsOnGround;
		var player = controller.GameObject.Components.Get<Player>();
		var alive = player is null || player.Health > 0f;
		var ducking = controller.IsDucking;
		var velocity = controller.Velocity;
		var speed = velocity.WithZ( 0f ).Length;
		var sprinting = grounded && speed > ( controller.WalkSpeed + controller.RunSpeed ) * 0.5f;
		if ( mover.Known )
		{
			// Deaths and respawns go to the player's actor: HearActor fires them, and effects on stickers hear them
			if ( mover.Alive && !alive ) Effects.Hear( id, PicassoFxEvent.Death, "" );
			if ( !mover.Alive && alive ) Effects.Hear( id, PicassoFxEvent.Respawn, "" );

			if ( mover.Grounded && !grounded && velocity.z > 50f ) Fire( id, set, designs, "Jump", "", wearer );
			if ( !mover.Grounded && grounded ) Fire( id, set, designs, "Land", "", wearer );
			if ( !mover.Ducking && ducking ) Fire( id, set, designs, "Crouch", "", wearer );
			if ( !mover.Sprinting && sprinting ) Fire( id, set, designs, "Sprint", "", wearer );
		}

		mover.Known = true;
		mover.Alive = alive;
		mover.Grounded = grounded;
		mover.Ducking = ducking;
		mover.Sprinting = sprinting;
	}

	/// <summary>Lets a player go (their reactions and movement state).</summary>
	public void Forget( string id )
	{
		for ( var i = _playing.Count - 1; i >= 0; i-- )
		{
			if ( _playing[i].Player == id ) _playing.RemoveAt( i );
		}

		_movers.Remove( id );
		Effects.Forget( id );
	}

	/// <summary>A reaction's event name for an effects event kind ("" for one stickers don't answer).</summary>
	public static string NameOf( int kind )
	{
		switch ( kind )
		{
			case 1: return "Death";
			case 2: return "Respawn";
			case 3: return "Shoot";
			case 4: return "Reload";
			case 5: return "WeaponChange";
			case 6: return "Hit";
			case 7: return "Hurt";
			case 8: return "Kill";
			case 9: return "Key";
		}

		return "";
	}
}
