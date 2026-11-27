/// <summary>
/// The numbers of auto-fit for rigid cosmetics, after the research notes for chomnr's tailor (fit against the reference
/// body the item was made for, reproduce it on the target; rigid pieces apart from cloth; a clearance from the body;
/// preparation cached, redone only when something changes). The fitting itself, against the body's skin, is in
/// <see cref="PicassoCosmeticRack"/>:
/// - Transfer: the citizen's skin round the joint is fitted onto yours (a least-squares step for a move and a size in
///   each of the item's directions, repeated until it settles; the skin under the item counts most), and the item is
///   carried along: a beard follows your jaw, a beanie your crown. Fitting skin to skin sees every side of the part,
///   so the move and the sizes come apart; fitting the item's own points (seen face on) can't tell growing from moving.
/// - Push out: moved, turned or sized deeper into the skin than it sat as fitted, it is pushed back out along the way it
///   lies from its part, just far enough.
/// </summary>
public sealed class PicassoCosmeticFit
{
	/// <summary>Under this, in inches, an item is never pushed out: it may touch the skin.</summary>
	public const float Clearance = 0.15f;

	/// <summary>The middle of <paramref name="points"/>.</summary>
	public Vector3 Middle( List<Vector3> points )
	{
		var sum = Vector3.Zero;
		for ( int i = 0; i < points.Count; i++ ) sum += points[i];
		return points.Count > 0 ? sum / points.Count : Vector3.Zero;
	}

	/// <summary>
	/// Solves the <paramref name="n"/> equations <paramref name="matrix"/> · x = <paramref name="values"/> (the matrix
	/// row by row, n·n numbers) by elimination, the answer left in <paramref name="values"/>; false when they have none.
	/// Both are changed.
	/// </summary>
	public bool Solve( float[] matrix, float[] values, int n )
	{
		for ( int column = 0; column < n; column++ )
		{
			var pivot = column;
			for ( int row = column + 1; row < n; row++ )
				if ( MathF.Abs( matrix[row * n + column] ) > MathF.Abs( matrix[pivot * n + column] ) ) pivot = row;
			if ( MathF.Abs( matrix[pivot * n + column] ) < 0.000001f ) return false;

			if ( pivot != column )
			{
				for ( int k = 0; k < n; k++ )
				{
					var swap = matrix[column * n + k];
					matrix[column * n + k] = matrix[pivot * n + k];
					matrix[pivot * n + k] = swap;
				}
				var value = values[column];
				values[column] = values[pivot];
				values[pivot] = value;
			}

			for ( int row = column + 1; row < n; row++ )
			{
				var factor = matrix[row * n + column] / matrix[column * n + column];
				for ( int k = column; k < n; k++ ) matrix[row * n + k] -= factor * matrix[column * n + k];
				values[row] -= factor * values[column];
			}
		}

		for ( int column = n - 1; column >= 0; column-- )
		{
			var sum = values[column];
			for ( int k = column + 1; k < n; k++ ) sum -= matrix[column * n + k] * values[k];
			values[column] = sum / matrix[column * n + column];
		}
		return true;
	}
}
