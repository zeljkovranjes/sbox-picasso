/// <summary>
/// The colours of a weapon's own skin for <c>Weapon.SkinPalette( i )</c>: the whole item's paint, then each part's in
/// the skin's order, and for each its colour, its pattern's second colour, its finish's tint and the colours its motion
/// goes through (its own palette, else the motion's, as <see cref="PicassoSkinAnimator"/> plays them). Each kept once
/// (near colours count as one) into a <see cref="PicassoFxPalette"/>, at most <see cref="PicassoFxCaps.SkinPaletteMost"/>,
/// every channel held to 0..1; texts that aren't colours are left out. Brush strokes are not colours of the skin.
/// </summary>
public sealed class PicassoFxCraftSkinColours
{
	PicassoItemCode _code = new PicassoItemCode();
	PicassoSkinAnimator _animator = new PicassoSkinAnimator();
	PicassoSkinFrame _frame = new PicassoSkinFrame();

	/// <summary>Fills <paramref name="into"/> from <paramref name="look"/> (null: no skin, no colours), finishes found by <paramref name="finishes"/>.</summary>
	public void Gather( PicassoItemLook look, PicassoFxCraftFinishes finishes, PicassoFxPalette into )
	{
		into.Clear();
		if ( look is null ) return;
		Add( look.Whole, finishes, into );
		var parts = look.Parts;
		if ( parts is null ) return;
		for ( int i = 0; i < parts.Count && into.Count < PicassoFxCaps.SkinPaletteMost; i++ ) Add( parts[i], finishes, into );
	}

	void Add( PicassoItemPaint paint, PicassoFxCraftFinishes finishes, PicassoFxPalette into )
	{
		if ( paint is null || !paint.HasLook ) return;
		Hex( paint.Colour, into );
		Hex( paint.PatternColour, into );
		if ( finishes is not null && !string.IsNullOrEmpty( paint.Finish ) ) Hex( finishes.ColourOf( paint.Finish ), into );
		if ( string.IsNullOrEmpty( paint.Motion ) || !_animator.Has( paint.Motion ) ) return;
		_animator.SetPalette( paint.Motion, paint.Palette, _frame );
		for ( int i = 0; i < _frame.PaletteCount; i++ ) into.Add( _frame.PaletteR[i], _frame.PaletteG[i], _frame.PaletteB[i] );
	}

	void Hex( string text, PicassoFxPalette into )
	{
		if ( string.IsNullOrEmpty( text ) ) return;
		var hex = _code.Hex( text );
		if ( hex is null ) return;
		into.Add( _code.Channel( hex, 0 ), _code.Channel( hex, 1 ), _code.Channel( hex, 2 ) );
	}
}
