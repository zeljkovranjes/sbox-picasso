/// <summary>
/// How much of each pixel of a square canvas a shape covers (0 to 1, rows from the top), with the box of pixels it
/// touches (nothing outside it is set; <see cref="IsEmpty"/> when it touches none).
/// </summary>
public sealed class PicassoShapeMask
{
	public int Size { get; private set; }
	public float[] Data { get; private set; }
	public int MinX { get; set; }
	public int MinY { get; set; }
	public int MaxX { get; set; }
	public int MaxY { get; set; }

	public PicassoShapeMask( int size )
	{
		Size = size;
		Data = new float[size * size];
		MinX = size;
		MinY = size;
		MaxX = -1;
		MaxY = -1;
	}

	public bool IsEmpty() => MaxX < MinX || MaxY < MinY;

	public float At( int x, int y )
	{
		if ( x < MinX || x > MaxX || y < MinY || y > MaxY ) return 0f;
		return Data[y * Size + x];
	}

	/// <summary>Grows the box to take in a pixel's row span.</summary>
	public void Include( int x0, int x1, int y )
	{
		if ( x0 < MinX ) MinX = x0;
		if ( x1 > MaxX ) MaxX = x1;
		if ( y < MinY ) MinY = y;
		if ( y > MaxY ) MaxY = y;
	}

	/// <summary>How many pixels are at least half covered.</summary>
	public int Covered()
	{
		var count = 0;
		for ( var y = MinY; y <= MaxY; y++ )
		{
			var row = y * Size;
			for ( var x = MinX; x <= MaxX; x++ )
			{
				if ( Data[row + x] >= 0.5f ) count++;
			}
		}

		return count;
	}
}
