/// <summary>
/// Your body paint's layers (<see cref="PicassoPaintSheet"/>), bottom first, and the one you paint on
/// (<see cref="ActiveId"/>). One list for the whole character: each skin material's canvas keeps its strokes in the
/// layers' order (a stroke names its layer; a name no layer has, as in strokes painted before layers, is the bottom
/// layer's). Playing a canvas skips strokes on hidden layers (<see cref="Shown"/>) and lays the rest as opaque as their
/// layer lets them (<see cref="Played"/>), each still numbered by its place in the whole list. There is always one layer
/// at least, at most <see cref="MostSheets"/>. Engine-free.
/// </summary>
public sealed class PicassoPaintSheets
{
	public const int MostSheets = 16;
	/// <summary>The longest layer name, in characters.</summary>
	public const int MostName = 32;

	public List<PicassoPaintSheet> All { get; private set; } = new List<PicassoPaintSheet>();

	/// <summary>The layer new paint goes on.</summary>
	public int ActiveId { get; set; }

	public PicassoPaintSheets()
	{
		Reset();
	}

	/// <summary>One empty layer, "Layer 1".</summary>
	public void Reset()
	{
		All = new List<PicassoPaintSheet>();
		var first = new PicassoPaintSheet();
		first.Id = 1;
		first.Name = "Layer 1";
		All.Add( first );
		ActiveId = 1;
	}

	/// <summary>The layer new paint goes on.</summary>
	public PicassoPaintSheet Active => Of( ActiveId );

	/// <summary>The layer with id <paramref name="id"/>, or the bottom one when none has it.</summary>
	public PicassoPaintSheet Of( int id )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Id == id ) return All[i];
		return All[0];
	}

	/// <summary>Where the layer <paramref name="id"/> stands, 0 at the bottom (the bottom's for an unknown id).</summary>
	public int IndexOf( int id )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Id == id ) return i;
		return 0;
	}

	/// <summary>Whether a layer has id <paramref name="id"/>.</summary>
	public bool Has( int id )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Id == id ) return true;
		return false;
	}

	/// <summary>Whether another layer can be added.</summary>
	public bool CanAdd => All.Count < MostSheets;

	/// <summary>The layer under <paramref name="id"/>, or null at the bottom.</summary>
	public PicassoPaintSheet Below( int id )
	{
		var index = IndexOf( id );
		return index > 0 && All[index].Id == id ? All[index - 1] : null;
	}

	// ---- Strokes in layer order

	/// <summary>Where a new stroke on layer <paramref name="id"/> goes in <paramref name="strokes"/>: after every stroke on it and the layers under it.</summary>
	public int InsertAt( List<PicassoItemPaintStroke> strokes, int id )
	{
		var order = IndexOf( id );
		for ( int i = strokes.Count - 1; i >= 0; i-- )
			if ( IndexOf( strokes[i].Layer ) <= order ) return i + 1;
		return 0;
	}

	/// <summary><paramref name="strokes"/> in layer order, bottom first, each layer's in the order they were.</summary>
	public List<PicassoItemPaintStroke> Sorted( List<PicassoItemPaintStroke> strokes )
	{
		var sorted = new List<PicassoItemPaintStroke>( strokes.Count );
		for ( int order = 0; order < All.Count; order++ )
			foreach ( var stroke in strokes )
				if ( IndexOf( stroke.Layer ) == order ) sorted.Add( stroke );
		return sorted;
	}

	/// <summary>Whether <paramref name="strokes"/> are in layer order already.</summary>
	public bool InOrder( List<PicassoItemPaintStroke> strokes )
	{
		var last = 0;
		foreach ( var stroke in strokes )
		{
			var order = IndexOf( stroke.Layer );
			if ( order < last ) return false;
			last = order;
		}
		return true;
	}

	/// <summary>The places of the strokes that show (their layer isn't hidden), oldest first.</summary>
	public List<int> Shown( List<PicassoItemPaintStroke> strokes )
	{
		var places = new List<int>( strokes.Count );
		for ( int i = 0; i < strokes.Count; i++ )
			if ( Of( strokes[i].Layer ).Visible ) places.Add( i );
		return places;
	}

	/// <summary>
	/// <paramref name="strokes"/> as they are laid: the same list when every layer is fully opaque, else one as long
	/// with copies of the strokes on a fainter layer, their opacity times the layer's.
	/// </summary>
	public List<PicassoItemPaintStroke> Played( List<PicassoItemPaintStroke> strokes )
	{
		var faint = false;
		foreach ( var sheet in All )
			if ( sheet.Opacity < 1f ) faint = true;
		if ( !faint ) return strokes;
		var played = new List<PicassoItemPaintStroke>( strokes.Count );
		foreach ( var stroke in strokes )
		{
			var opacity = Of( stroke.Layer ).Opacity;
			if ( opacity >= 1f )
			{
				played.Add( stroke );
				continue;
			}
			var copy = stroke.Copy();
			copy.Opacity = Math.Clamp( stroke.Opacity * opacity, 0f, 1f );
			played.Add( copy );
		}
		return played;
	}

	// ---- Saving and undo

	/// <summary>A copy of every layer (undo keeps it).</summary>
	public List<PicassoPaintSheet> Snapshot()
	{
		var copy = new List<PicassoPaintSheet>( All.Count );
		foreach ( var sheet in All ) copy.Add( sheet.Copy() );
		return copy;
	}

	/// <summary>
	/// Takes saved or kept layers (copied): ids that are whole and different, names given, opacities kept to 0 to 1;
	/// none (or null) is one empty layer. The active layer stays when it is still there, else the top one.
	/// </summary>
	public void Load( List<PicassoPaintSheet> sheets, int active )
	{
		var kept = new List<PicassoPaintSheet>();
		if ( sheets is not null )
		{
			foreach ( var sheet in sheets )
			{
				if ( sheet is null || sheet.Id <= 0 || kept.Count >= MostSheets ) continue;
				var taken = false;
				foreach ( var other in kept )
					if ( other.Id == sheet.Id ) taken = true;
				if ( taken ) continue;
				var copy = sheet.Copy();
				copy.Name = (copy.Name ?? "").Trim() == "" ? "Layer " + copy.Id : copy.Name.Trim();
				copy.Opacity = Math.Clamp( copy.Opacity, 0f, 1f );
				kept.Add( copy );
			}
		}
		if ( kept.Count == 0 )
		{
			Reset();
			return;
		}
		All = kept;
		ActiveId = Has( active ) ? active : All[All.Count - 1].Id;
	}

	// ---- Changing the list (strokes are the caller's)

	/// <summary>A new empty layer over the active one, made active; null when there are as many as can be.</summary>
	public PicassoPaintSheet Add()
	{
		if ( !CanAdd ) return null;
		var sheet = new PicassoPaintSheet();
		sheet.Id = NextId();
		sheet.Name = NextName();
		All.Insert( IndexOf( ActiveId ) + 1, sheet );
		ActiveId = sheet.Id;
		return sheet;
	}

	/// <summary>A copy of layer <paramref name="id"/> (named "… copy") over it, made active; null when there are as many as can be.</summary>
	public PicassoPaintSheet Duplicate( int id )
	{
		if ( !CanAdd || !Has( id ) ) return null;
		var source = Of( id );
		var sheet = source.Copy();
		sheet.Id = NextId();
		sheet.Name = source.Name + " copy";
		sheet.Locked = false;
		All.Insert( IndexOf( id ) + 1, sheet );
		ActiveId = sheet.Id;
		return sheet;
	}

	/// <summary>Takes layer <paramref name="id"/> out (never the last one); the one under it (or over) becomes active.</summary>
	public bool Remove( int id )
	{
		if ( All.Count <= 1 || !Has( id ) ) return false;
		var index = IndexOf( id );
		All.RemoveAt( index );
		if ( ActiveId == id || !Has( ActiveId ) ) ActiveId = All[Math.Max( 0, index - 1 )].Id;
		return true;
	}

	/// <summary>Moves layer <paramref name="id"/> to place <paramref name="to"/> (0 at the bottom); false when it stays.</summary>
	public bool Move( int id, int to )
	{
		if ( !Has( id ) ) return false;
		var from = IndexOf( id );
		to = Math.Clamp( to, 0, All.Count - 1 );
		if ( to == from ) return false;
		var sheet = All[from];
		All.RemoveAt( from );
		All.Insert( to, sheet );
		return true;
	}

	int NextId()
	{
		var most = 0;
		foreach ( var sheet in All ) most = Math.Max( most, sheet.Id );
		return most + 1;
	}

	// "Layer n" with the lowest n no layer is called
	string NextName()
	{
		for ( int n = 1; n <= All.Count; n++ )
		{
			var name = "Layer " + n;
			var taken = false;
			foreach ( var sheet in All )
				if ( sheet.Name == name ) taken = true;
			if ( !taken ) return name;
		}
		return "Layer " + (All.Count + 1);
	}
}
