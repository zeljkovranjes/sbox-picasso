/// <summary>
/// Text as single-stroke lines: the Hershey "Futura Light" font (A. V. Hershey, U.S. National Bureau of Standards; public
/// domain), printable ASCII from the space on. A word written on one machine is the same lines on every other, with
/// nothing to download. Letters it doesn't have are spaces. Fonts differ only in how wide the line is drawn.
/// </summary>
public sealed class PicassoShapeFont
{
	/// <summary>The fonts, and their line widths as a share of the capital height.</summary>
	public const string Fonts = "Sans Bold Thin";

	// Hershey's coordinates are letters counted from R, y down; a line " R" lifts the pen
	const int Zero = 82;

	/// <summary>A known font's name ("Sans" for anything else).</summary>
	public static string Known( string font )
	{
		if ( font == "Bold" || font == "Thin" ) return font;
		return "Sans";
	}

	/// <summary>How wide a font's lines are, as a share of the capital height (21 font units).</summary>
	public static float Weight( string font )
	{
		if ( font == "Bold" ) return 0.2f;
		if ( font == "Thin" ) return 0.06f;
		return 0.12f;
	}

	List<string> _glyphs;

	/// <summary>
	/// <paramref name="text"/> as polylines in font units (x right from 0, y up with the baseline at -9 and capitals
	/// reaching 12), each a flat x,y list; <paramref name="advance"/> gets the width as its only item.
	/// </summary>
	public List<float[]> Strokes( string text, List<float> advance )
	{
		if ( _glyphs is null ) _glyphs = new List<string>( Table.Split( '\n' ) );
		var strokes = new List<float[]>();
		var cursor = 0f;
		var length = Math.Min( (text ?? "").Length, PicassoShape.MostTextLength );
		for ( var c = 0; c < length; c++ )
		{
			int index = (int)text[c] - 32;
			var glyph = index >= 0 && index < _glyphs.Count ? _glyphs[index] : "";
			if ( glyph.Length < 2 ) glyph = _glyphs[0];
			int left = (int)glyph[0] - Zero;
			int right = (int)glyph[1] - Zero;
			var points = new List<float>();
			for ( var i = 2; i + 1 < glyph.Length; i += 2 )
			{
				if ( glyph[i] == ' ' && glyph[i + 1] == 'R' )
				{
					if ( points.Count >= 4 ) strokes.Add( points.ToArray() );
					points = new List<float>();
					continue;
				}

				points.Add( cursor + (int)glyph[i] - Zero - left );
				points.Add( -( (int)glyph[i + 1] - Zero ) );
			}

			if ( points.Count >= 4 ) strokes.Add( points.ToArray() );
			// A one-point glyph (a full stop) still draws a dot
			else if ( points.Count == 2 ) strokes.Add( new float[] { points[0], points[1], points[0] + 0.01f, points[1] } );
			cursor += right - left;
		}

		advance.Clear();
		advance.Add( cursor );
		return strokes;
	}

	const string Table = """
JZ
MWRFRT RRYQZR[SZRY
JZNFNM RVFVM
H]SBLb RYBRb RLOZO RKUYU


E_\O\N[MZMYNXPVUTXRZP[L[JZIYHWHUISJRQNRMSKSIRGPFNGMIMKNNPQUXWZY[[[\Z\Y
MWRHQGRFSGSIRKQL
KYVBTDRGPKOPOTPYR]T`Vb
KYNBPDRGTKUPUTTYR]P`Nb
JZRLRX RMOWU RWOMU
E_RIR[ RIR[R
NVSWRXQWRVSWSYQ[
E_IR[R
NVRVQWRXSWRV
G][BIb
H\QFNGLJKOKRLWNZQ[S[VZXWYRYOXJVGSFQF
H\NJPISFS[
H\LKLJMHNGPFTFVGWHXJXLWNUQK[Y[
H\MFXFRNUNWOXPYSYUXXVZS[P[MZLYKW
H\UFKTZT RUFU[
H\WFMFLOMNPMSMVNXPYSYUXXVZS[P[MZLYKW
H\XIWGTFRFOGMJLOLTMXOZR[S[VZXXYUYTXQVOSNRNOOMQLT
H\YFO[ RKFYF
H\PFMGLILKMMONSOVPXRYTYWXYWZT[P[MZLYKWKTLRNPQOUNWMXKXIWGTFPF
H\XMWPURRSQSNRLPKMKLLINGQFRFUGWIXMXRWWUZR[P[MZLX
NVROQPRQSPRO RRVQWRXSWRV
NVROQPRQSPRO RSWRXQWRVSWSYQ[

E_IO[O RIU[U

I[LKLJMHNGPFTFVGWHXJXLWNVORQRT RRYQZR[SZRY
E`WNVLTKQKOLNMMPMSNUPVSVUUVS RQKOMNPNSOUPV RWKVSVUXVZV\T]Q]O\L[JYHWGTFQFNGLHJJILHOHRIUJWLYNZQ[T[WZYYZX RXKWSWUXV
I[RFJ[ RRFZ[ RMTWT
G\KFK[ RKFTFWGXHYJYLXNWOTP RKPTPWQXRYTYWXYWZT[K[
H]ZKYIWGUFQFOGMILKKNKSLVMXOZQ[U[WZYXZV
G\KFK[ RKFRFUGWIXKYNYSXVWXUZR[K[
H[LFL[ RLFYF RLPTP RL[Y[
HZLFL[ RLFYF RLPTP
H]ZKYIWGUFQFOGMILKKNKSLVMXOZQ[U[WZYXZVZS RUSZS
G]KFK[ RYFY[ RKPYP
NVRFR[
JZVFVVUYTZR[P[NZMYLVLT
G\KFK[ RYFKT RPOY[
HYLFL[ RL[X[
F^JFJ[ RJFR[ RZFR[ RZFZ[
G]KFK[ RKFY[ RYFY[
G]PFNGLIKKJNJSKVLXNZP[T[VZXXYVZSZNYKXIVGTFPF
G\KFK[ RKFTFWGXHYJYMXOWPTQKQ
G]PFNGLIKKJNJSKVLXNZP[T[VZXXYVZSZNYKXIVGTFPF RSWY]
G\KFK[ RKFTFWGXHYJYLXNWOTPKP RRPY[
H\YIWGTFPFMGKIKKLMMNOOUQWRXSYUYXWZT[P[MZKX
JZRFR[ RKFYF
G]KFKULXNZQ[S[VZXXYUYF
I[JFR[ RZFR[
F^HFM[ RRFM[ RRFW[ R\FW[
H\KFY[ RYFK[
I[JFRPR[ RZFRP
H\YFK[ RKFYF RK[Y[






I\XMX[ RXPVNTMQMONMPLSLUMXOZQ[T[VZXX
H[LFL[ RLPNNPMSMUNWPXSXUWXUZS[P[NZLX
I[XPVNTMQMONMPLSLUMXOZQ[T[VZXX
I\XFX[ RXPVNTMQMONMPLSLUMXOZQ[T[VZXX
I[LSXSXQWOVNTMQMONMPLSLUMXOZQ[T[VZXX
MYWFUFSGRJR[ ROMVM
I\XMX]W`VaTbQbOa RXPVNTMQMONMPLSLUMXOZQ[T[VZXX
I\MFM[ RMQPNRMUMWNXQX[
NVQFRGSFREQF RRMR[
MWRFSGTFSERF RSMS^RaPbNb
IZMFM[ RWMMW RQSX[
NVRFR[
CaGMG[ RGQJNLMOMQNRQR[ RRQUNWMZM\N]Q][
I\MMM[ RMQPNRMUMWNXQX[
I\QMONMPLSLUMXOZQ[T[VZXXYUYSXPVNTMQM
H[LMLb RLPNNPMSMUNWPXSXUWXUZS[P[NZLX
I\XMXb RXPVNTMQMONMPLSLUMXOZQ[T[VZXX
KXOMO[ ROSPPRNTMWM
J[XPWNTMQMNNMPNRPSUTWUXWXXWZT[Q[NZMX
MYRFRWSZU[W[ ROMVM
I\MMMWNZP[S[UZXW RXMX[
JZLMR[ RXMR[
G]JMN[ RRMN[ RRMV[ RZMV[
J[MMX[ RXMM[
JZLMR[ RXMR[P_NaLbKb
J[XMM[ RMMXM RM[X[




""";
}
