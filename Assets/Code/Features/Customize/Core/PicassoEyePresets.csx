/// <summary>
/// The built-in eye designs, each a name (in game terms, at most 48 characters, unique in any case), a group for the
/// Eyes panel's grid, and its appearance code: <c>Look.Eye…</c> lines only (see /tmp/Customize-r12b/EYE-API.md and the
/// code window's reference). Applied through the appearance reader (<see cref="PicassoEyeDesigns.Read"/>), so "Edit as
/// code" shows exactly these lines. Shapes are our own, drawn by Picasso's eye shader; the designs were traced from the
/// owner's reference sheet and authored by the EyeArt agent (/tmp/EyeArt). Engine-free.
/// </summary>
public static class PicassoEyePresets
{
	/// <summary>How many designs there are.</summary>
	public static int Count() => 67;

	/// <summary>Design <paramref name="index"/>'s name ("" past the list).</summary>
	public static string NameOf( int index )
	{
		switch ( index )
		{
			case 0: return "Sharingan (one tomoe)";
			case 1: return "Sharingan (two tomoe)";
			case 2: return "Sharingan (three tomoe)";
			case 3: return "Mangekyō Sharingan (Sasuke)";
			case 4: return "Mangekyō Sharingan (Itachi)";
			case 5: return "Eternal Mangekyō Sharingan (Sasuke)";
			case 6: return "Mangekyō Sharingan (Shisui)";
			case 7: return "Mangekyō Sharingan (Kakashi)";
			case 8: return "Mangekyō Sharingan (Baru)";
			case 9: return "Mangekyō Sharingan (Naka)";
			case 10: return "Mangekyō Sharingan (Naori)";
			case 11: return "Mangekyō Sharingan (Madara)";
			case 12: return "Mangekyō Sharingan (Izuna)";
			case 13: return "Eternal Mangekyō Sharingan (Madara)";
			case 14: return "Mangekyō Sharingan (Indra)";
			case 15: return "Mangekyō Sharingan (Fugaku)";
			case 16: return "Mangekyō Sharingan (Rai)";
			case 17: return "Sharingan (Reanimation)";
			case 18: return "Sharingan (Izanagi)";
			case 19: return "Blinded Eye (Izanami)";
			case 20: return "Rinnegan (Urashiki)";
			case 21: return "Rinne Sharingan";
			case 22: return "Rinnegan";
			case 23: return "Rinnegan (Sasuke)";
			case 24: return "Sage Mode (Naruto)";
			case 25: return "Nine-Tails Sage Mode";
			case 26: return "Nine-Tails Chakra Mode";
			case 27: return "Byakugan";
			case 28: return "One-Tail (Shukaku)";
			case 29: return "Snake Eye (Orochimaru)";
			case 30: return "Kakuzu's Eye";
			case 31: return "Sage Mode (Jiraiya)";
			case 32: return "Jōgan (Boruto)";
			case 33: return "Tenseigan";
			case 34: return "Ranmaru's Eye";
			case 35: return "Ketsuryūgan";
			case 36: return "Yome's Eye";
			case 37: return "Shion's Eye";
			case 38: return "Sage Mode (Mitsuki)";
			case 39: return "Kisame's Eye";
			case 40: return "Mangekyō Sharingan (Shin)";
			case 41: return "Curse Mark (Sasuke)";
			case 42: return "Golden Byakugan";
			case 43: return "Golden Rinnegan";
			case 44: return "Blue Rinnegan";
			case 45: return "Red Rinnegan";
			case 46: return "Mangekyō Sharingan (Sarada)";
			case 47: return "Rinnegan (Momoshiki)";
			case 48: return "Rinnegan (Momoshiki, golden)";
			case 49: return "Rinnegan (Urashiki, blue)";
			case 50: return "Rinnegan (Urashiki, six tomoe)";
			case 51: return "Byakugan (Momoshiki)";
			case 52: return "Byakugan (Hyūga)";
			case 53: return "Jōgan (bright)";
			case 54: return "Tenseigan (Toneri)";
			case 55: return "Ketsuryūgan (Chinoike)";
			case 56: return "Mangekyō Sharingan (Storm Connections)";
			case 57: return "Baryon Mode (Naruto)";
			case 58: return "Natural brown";
			case 59: return "Natural blue";
			case 60: return "Natural green";
			case 61: return "Natural hazel";
			case 62: return "Natural grey";
			case 63: return "Heterochromia (brown and blue)";
			case 64: return "Cyan glow";
			case 65: return "Mangekyō Sharingan (Itachi, spinning)";
			case 66: return "Sharingan awakening (to Mangekyō)";
		}
		return "";
	}

	/// <summary>Design <paramref name="index"/>'s group in the grid: "Sharingan", "Mangekyō", "Rinnegan", "Sage", "Beast", "Byakugan", "Other", "Boruto", "Natural".</summary>
	public static string GroupOf( int index )
	{
		switch ( index )
		{
			case 0: return "Sharingan";
			case 1: return "Sharingan";
			case 2: return "Sharingan";
			case 3: return "Mangekyō";
			case 4: return "Mangekyō";
			case 5: return "Mangekyō";
			case 6: return "Mangekyō";
			case 7: return "Mangekyō";
			case 8: return "Mangekyō";
			case 9: return "Mangekyō";
			case 10: return "Mangekyō";
			case 11: return "Mangekyō";
			case 12: return "Mangekyō";
			case 13: return "Mangekyō";
			case 14: return "Mangekyō";
			case 15: return "Mangekyō";
			case 16: return "Mangekyō";
			case 17: return "Sharingan";
			case 18: return "Sharingan";
			case 19: return "Sharingan";
			case 20: return "Rinnegan";
			case 21: return "Rinnegan";
			case 22: return "Rinnegan";
			case 23: return "Rinnegan";
			case 24: return "Sage";
			case 25: return "Sage";
			case 26: return "Beast";
			case 27: return "Byakugan";
			case 28: return "Beast";
			case 29: return "Other";
			case 30: return "Other";
			case 31: return "Sage";
			case 32: return "Boruto";
			case 33: return "Other";
			case 34: return "Other";
			case 35: return "Other";
			case 36: return "Boruto";
			case 37: return "Other";
			case 38: return "Boruto";
			case 39: return "Beast";
			case 40: return "Mangekyō";
			case 41: return "Other";
			case 42: return "Byakugan";
			case 43: return "Rinnegan";
			case 44: return "Rinnegan";
			case 45: return "Rinnegan";
			case 46: return "Mangekyō";
			case 47: return "Rinnegan";
			case 48: return "Rinnegan";
			case 49: return "Rinnegan";
			case 50: return "Rinnegan";
			case 51: return "Byakugan";
			case 52: return "Byakugan";
			case 53: return "Boruto";
			case 54: return "Other";
			case 55: return "Other";
			case 56: return "Mangekyō";
			case 57: return "Beast";
			case 58: return "Natural";
			case 59: return "Natural";
			case 60: return "Natural";
			case 61: return "Natural";
			case 62: return "Natural";
			case 63: return "Natural";
			case 64: return "Natural";
			case 65: return "Mangekyō";
			case 66: return "Sharingan";
		}
		return "";
	}

	/// <summary>Design <paramref name="index"/>'s appearance code ("" past the list).</summary>
	public static string CodeOf( int index )
	{
		switch ( index )
		{
			case 0: return "Look.EyeIris( \"#e42b3d\", \"#e42b3d\", 0, 1, 0 );\nLook.EyeLimbal( \"#34050b\", 0.065, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.515, \"#34050b\", 0.047 );\nLook.EyeLayer( \"dot\", 1, 0, 0.153, \"#34050b\" );\nLook.EyeLayer( \"tomoe\", 1, 0.513, 0.295, \"#34050b\", 0, 100, 1, 0.7, 9.25 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 1: return "Look.EyeIris( \"#e42d43\", \"#e42d43\", 0, 1, 0 );\nLook.EyeLimbal( \"#2e050d\", 0.03, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.55, \"#2e050d\", 0.065 );\nLook.EyeLayer( \"dot\", 1, 0, 0.126, \"#2e050d\" );\nLook.EyeLayer( \"tomoe\", 1, 0.58, 0.24, \"#2e050d\", 0, 105, 0.15, 0.5, 53.5 );\nLook.EyeLayer( \"tomoe\", 1, 0.482, 0.285, \"#2e050d\", 0, 100, 0.525, 0.5, -126.75 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 2: return "Look.EyeIris( \"#e42b40\", \"#e42b40\", 0, 1, 0 );\nLook.EyeLimbal( \"#28060d\", 0.04, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.555, \"#28060d\", 0.08 );\nLook.EyeLayer( \"dot\", 1, 0, 0.104, \"#28060d\" );\nLook.EyeLayer( \"tomoe\", 1, 0.648, 0.325, \"#28060d\", 0, 160, -0.537, 1, 90.5 );\nLook.EyeMirror();\nLook.EyeLayer( \"tomoe\", 1, 0.505, 0.3, \"#28060d\", 0, 70, 0.65, 1, 182.5 );\nLook.EyeLayer( \"tomoe\", 1, 0.512, 0.34, \"#28060d\", 0, 90, 1, 0.6, -62 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 3: return "Look.EyeIris( \"#251014\", \"#251014\", 0, 1, 0 );\nLook.EyeLimbal( \"#251014\", 0.08, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"almond\", 1, 0, 0.948, \"#d82f3d\", 0, 0, 0, 0.64, 90 );\nLook.EyeLayer( \"almond\", 1, 0, 0.955, \"#d82f3d\", 0, 0, 0, 0.61, 210 );\nLook.EyeLayer( \"almond\", 1, 0, 0.948, \"#d82f3d\", 0, 0, 0, 0.6, 330 );\nLook.EyeLayer( \"almond\", 1, 0, 0.948, \"#251014\", 0.03, 0, 0, 0.64, 90 );\nLook.EyeLayer( \"almond\", 1, 0, 0.955, \"#251014\", 0.03, 0, 0, 0.61, 210 );\nLook.EyeLayer( \"almond\", 1, 0, 0.948, \"#251014\", 0.03, 0, 0, 0.6, 330 );\nLook.EyeLayer( \"ring\", 1, 0, 0.325, \"#251014\", 0.03 );\nLook.EyeLayer( \"dot\", 1, 0, 0.148, \"#251014\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 4: return "Look.EyeIris( \"#db1e25\", \"#db1e25\", 0, 1, 0 );\nLook.EyeLimbal( \"#2a0a0c\", 0.075, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"hook\", 3, 0.08, 0.838, \"#2a0a0c\", 0, -15, -0.4, 1.075, 90 );\nLook.EyeLayer( \"dot\", 1, 0, 0.34, \"#2a0a0c\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.124, \"#db1e25\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 5: return "Look.EyeIris( \"#320b12\", \"#320b12\", 0, 1, 0 );\nLook.EyeLimbal( \"#320b12\", 0.08, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"almond\", 1, 0, 0.985, \"#d7212a\", 0, -1.25, 0, 0.61, 90 );\nLook.EyeLayer( \"almond\", 1, 0, 0.981, \"#d7212a\", 0, 0, 0, 0.595, 210 );\nLook.EyeLayer( \"almond\", 1, 0, 0.963, \"#d7212a\", 0, 0, 0, 0.61, 330 );\nLook.EyeLayer( \"almond\", 1, 0, 0.985, \"#320b12\", 0.042, -1.25, 0, 0.61, 90 );\nLook.EyeLayer( \"almond\", 1, 0, 0.981, \"#320b12\", 0.042, 0, 0, 0.595, 210 );\nLook.EyeLayer( \"almond\", 1, 0, 0.963, \"#320b12\", 0.042, 0, 0, 0.61, 330 );\nLook.EyeLayer( \"hook\", 3, 0, 0.863, \"#320b12\", 0, -30, -0.75, 0.362, 80 );\nLook.EyeMirror();\nLook.EyeLayer( \"dot\", 1, 0, 0.095, \"#d7212a\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.025, \"#320b12\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 6: return "Look.EyeIris( \"#dd2029\", \"#dd2029\", 0, 1, 0 );\nLook.EyeLimbal( \"#30090d\", 0.075, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"shuriken\", 1, 0, 0.99, \"#30090d\", 0, 0, 0.35, 0, 37 );\nLook.EyeMirror();\nLook.EyeLayer( \"dot\", 1, 0, 0.5, \"#30090d\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.21, \"#dd2029\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.09, \"#30090d\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 7: return "Look.EyeIris( \"#d01b22\", \"#d01b22\", 0, 1, 0 );\nLook.EyeLimbal( \"#2b0c12\", 0.075, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"hook\", 3, 0, 1, \"#2b0c12\", 0, -15, -0.75, 2.962, 80 );\nLook.EyeLayer( \"dot\", 1, 0, 0.39, \"#2b0c12\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.18, \"#d01b22\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 8: return "Look.EyeIris( \"#160809\", \"#160809\", 0, 1, 0 );\nLook.EyeLimbal( \"#160809\", 0.12, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.895, \"#e72125\" );\nLook.EyeLayer( \"triangle\", 1, 0, 0.94, \"#160809\", 0.039, 0, 0.25, 0, 89.375 );\nLook.EyeLayer( \"arc\", 3, 0, 0.855, \"#160809\", 0.3, 0, 0, 28, 62 );\nLook.EyeLayer( \"dot\", 1, 0, 0.18, \"#160809\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 9: return "Look.EyeIris( \"#120708\", \"#120708\", 0, 1, 0 );\nLook.EyeLimbal( \"#120708\", 0.08, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"hook\", 3, 0.31, 0.825, \"#ec2c3a\", 0, 15, 0.175, 2.087, 87.5 );\nLook.EyeLayer( \"dot\", 1, 0, 0.599, \"#ec2c3a\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.14, \"#120708\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 10: return "Look.EyeIris( \"#0d0406\", \"#0d0406\", 0, 1, 0 );\nLook.EyeLimbal( \"#0d0406\", 0.08, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"dot\", 3, 0.38, 0.56, \"#de2229\", 0, 0, 0, 0, 90.5 );\nLook.EyeLayer( \"dot\", 1, 0, 0.65, \"#de2229\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.65, \"#0d0406\", 0.01 );\nLook.EyeLayer( \"rays\", 1, 0, 0.95, \"#0d0406\", 0.154, 0, 0, 3, 30 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 11: return "Look.EyeIris( \"#d41f25\", \"#d41f25\", 0, 1, 0 );\nLook.EyeLimbal( \"#1e0306\", 0.075, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"arc\", 3, 0.396, 0.31, \"#1e0306\", 0.147, 3.75, 0, 82.5, 146 );\nLook.EyeLayer( \"circle\", 3, 0.667, 0.103, \"#1e0306\", 0.142, 0, 0, 0, 64 );\nLook.EyeLayer( \"ring\", 1, 0, 0.175, \"#1e0306\", 0.05 );\nLook.EyeLayer( \"dot\", 1, 0, 0.151, \"#1e0306\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 12: return "Look.EyeIris( \"#e12731\", \"#e12731\", 0, 1, 0 );\nLook.EyeLimbal( \"#1c0a0a\", 0.073, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.605, \"#1c0a0a\" );\nLook.EyeLayer( \"rays\", 1, 0, 1, \"#1c0a0a\", 0.43, 0, 0, 3, 90 );\nLook.EyeLayer( \"dot\", 1, 0, 0.115, \"#e12731\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 13: return "Look.EyeIris( \"#de3145\", \"#de3145\", 0, 1, 0 );\nLook.EyeLimbal( \"#100406\", 0.094, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"bar\", 3, 0.68, 0.35, \"#100406\", 0, 0, 0.05, 0, 105.75 );\nLook.EyeLayer( \"arc\", 3, 0.498, 0.303, \"#100406\", 0.288, 7.5, 0, 56.25, 28 );\nLook.EyeLayer( \"ring\", 1, 0, 0.175, \"#100406\", 0.05 );\nLook.EyeLayer( \"dot\", 3, 0.665, 0.099, \"#de3145\", 0, 0, 0, 0, 66 );\nLook.EyeLayer( \"circle\", 3, 0.665, 0.099, \"#100406\", 0.144, 0, 0, 0, 66 );\nLook.EyeLayer( \"dot\", 1, 0, 0.152, \"#100406\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 14: return "Look.EyeIris( \"#d61c24\", \"#d61c24\", 0, 1, 0 );\nLook.EyeLimbal( \"#30040a\", 0.105, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"spiral\", 1, 0, 0.846, \"#30040a\", 0.05, 0, 0, 2.438, -160 );\nLook.EyeLayer( \"dot\", 1, 0, 0.122, \"#30040a\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 15: return "Look.EyeIris( \"#d11e2a\", \"#d11e2a\", 0, 1, 0 );\nLook.EyeLimbal( \"#230306\", 0.103, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"hook\", 3, 0.5, 0.512, \"#230306\", 0, 43.125, 0.85, 0.55, 43.75 );\nLook.EyeLayer( \"circle\", 3, 0.05, 0.107, \"#230306\", 0.086, 0, 0, 0, 115.5 );\nLook.EyeLayer( \"dot\", 3, 0.42, 0.118, \"#230306\", 0, 0, 0, 0, -121.25 );\nLook.EyeLayer( \"dot\", 1, 0, 0.124, \"#230306\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 16: return "Look.EyeIris( \"#d81b22\", \"#d81b22\", 0, 1, 0 );\nLook.EyeLimbal( \"#150204\", 0.082, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"hook\", 6, 0.31, 0.3, \"#150204\", 0, 41.25, -0.9, 0.25, 67.5 );\nLook.EyeLayer( \"arc\", 6, 0.38, 0.593, \"#150204\", 0.091, 18.75, 0, 122.5, 88.5 );\nLook.EyeLayer( \"ring\", 1, 0, 0.37, \"#150204\", 0.029 );\nLook.EyeLayer( \"dot\", 1, 0, 0.154, \"#150204\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 17: return "Look.EyeIris( \"#ea222a\", \"#ea222a\", 0, 1, 0 );\nLook.EyeLimbal( \"#0a0507\", 0.1, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#2b2729\", \"paint\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.51, \"#0a0507\", 0.026 );\nLook.EyeLayer( \"dot\", 1, 0, 0.095, \"#0a0507\" );\nLook.EyeLayer( \"tomoe\", 1, 0.53, 0.12, \"#0a0507\", 0, 155, -0.6, 0.6, 93.5 );\nLook.EyeMirror();\nLook.EyeLayer( \"tomoe\", 1, 0.477, 0.285, \"#0a0507\", 0, 160, 0.688, 0.425, 176 );\nLook.EyeMirror();\nLook.EyeLayer( \"tomoe\", 1, 0.485, 0.275, \"#0a0507\", 0, 145, 0.9, 0.65, -64.5 );\nLook.EyeMirror();\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 18: return "Look.EyeIris( \"#f0c0d0\", \"#e07590\", 0.625, 0.975, 0 );\nLook.EyeLimbal( \"#720c21\", 0.062, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.527, \"#720c21\", 0.036 );\nLook.EyeLayer( \"ring\", 1, 0, 0.09, \"#720c21\", 0.06 );\nLook.EyeLayer( \"dot\", 1, 0, 0.114, \"#720c21\" );\nLook.EyeLayer( \"tomoe\", 1, 0.557, 0.295, \"#720c21\", 0, 87.5, 0.75, 0.6, 163.25 );\nLook.EyeLayer( \"tomoe\", 1, 0.557, 0.315, \"#720c21\", 0, 92.5, 0.775, 0.5, 25.5 );\nLook.EyeLayer( \"tomoe\", 1, 0.527, 0.275, \"#720c21\", 0, 70, 0.775, 0.55, -87 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 19: return "Look.EyeIris( \"#cfe4ee\", \"#cfe4ee\", 0, 1, 0 );\nLook.EyeLimbal( \"#9fadb3\", 0.18, 0.3 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#2a2f31\", \"paint\" );\nLook.EyeLayer( \"line\", 1, 0.485, 0.095, \"#08080a\", 0.028, -90, 0, 0, -45 );\nLook.EyeLayer( \"line\", 1, 0.305, 0.207, \"#08080a\", 0.028, -90, 0, 0, -45 );\nLook.EyeLayer( \"line\", 1, 0.14, 0.388, \"#08080a\", 0.028, -90, 0, 0, -45 );\nLook.EyeLayer( \"line\", 1, 0.02, 0.5, \"#08080a\", 0.028, -90, 0, 0, -45 );\nLook.EyeLayer( \"line\", 1, 0, 0.485, \"#08080a\", 0.028, 90, 0, 0, -45 );\nLook.EyeLayer( \"line\", 1, 0.275, 0.2, \"#08080a\", 0.028, 90, 0, 0, -45 );\nLook.EyeLayer( \"line\", 1, 0.285, 0.2, \"#08080a\", 0.028, 90, 0, 0, -45 );\nLook.EyeLayer( \"line\", 1, 0.455, 0.08, \"#08080a\", 0.028, 90, 0, 0, -45 );\nLook.EyeLayer( \"diamond\", 1, 0, 0.271, \"#08080a\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 20: return "Look.EyeIris( \"#d0e0ee\", \"#e52c42\", 0, 0.1, 0 );\nLook.EyeLimbal( \"#e52c42\", 0.04, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.298, \"#33050c\", 0.069 );\nLook.EyeLayer( \"ring\", 1, 0, 0.622, \"#33050c\", 0.049 );\nLook.EyeLayer( \"ring\", 1, 0, 0.921, \"#33050c\", 0.035 );\nLook.EyeLayer( \"tomoe\", 3, 0.298, 0.125, \"#33050c\", 0, 40, -1, 0.225, 95 );\nLook.EyeLayer( \"tomoe\", 3, 0.622, 0.215, \"#33050c\", 0, 190, -1, 0.95, 140 );\nLook.EyeLayer( \"dot\", 1, 0, 0.056, \"#33050c\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 21: return "Look.EyeIris( \"#f24763\", \"#e12746\", 0.95, 1, 0 );\nLook.EyeLimbal( \"#e12746\", 0.01, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.32, \"#2f060f\", 0.024 );\nLook.EyeLayer( \"ring\", 1, 0, 0.562, \"#2f060f\", 0.03 );\nLook.EyeLayer( \"ring\", 1, 0, 0.795, \"#2f060f\", 0.016 );\nLook.EyeLayer( \"tomoe\", 3, 0.32, 0.12, \"#2f060f\", 0, 45, 0, 0.64, 105 );\nLook.EyeLayer( \"tomoe\", 3, 0.562, 0.132, \"#2f060f\", 0, 56.25, -0.1, 0.52, 156.25 );\nLook.EyeLayer( \"tomoe\", 3, 0.795, 0.178, \"#2f060f\", 0, 82.5, 0.4, 0.4, 90 );\nLook.EyeLayer( \"dot\", 1, 0, 0.105, \"#2f060f\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 22: return "Look.EyeIris( \"#9a5cc0\", \"#8446a6\", 0, 1, 0 );\nLook.EyeLimbal( \"#8446a6\", 0, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.16, \"#140c2b\", 0.032 );\nLook.EyeLayer( \"ring\", 1, 0, 0.295, \"#140c2b\", 0.035 );\nLook.EyeLayer( \"ring\", 1, 0, 0.435, \"#140c2b\", 0.035 );\nLook.EyeLayer( \"ring\", 1, 0, 0.7, \"#140c2b\", 0.037 );\nLook.EyeLayer( \"ring\", 1, 0, 0.84, \"#140c2b\", 0.038 );\nLook.EyeLayer( \"ring\", 1, 0, 0.97, \"#140c2b\", 0.004 );\nLook.EyeLayer( \"dot\", 1, 0, 0.042, \"#140c2b\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 23: return "Look.EyeIris( \"#8460bc\", \"#53379e\", 0.575, 1, 0 );\nLook.EyeLimbal( \"#53379e\", 0.02, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.168, \"#090820\", 0.028 );\nLook.EyeLayer( \"ring\", 1, 0, 0.315, \"#090820\", 0.032 );\nLook.EyeLayer( \"ring\", 1, 0, 0.46, \"#090820\", 0.02 );\nLook.EyeLayer( \"ring\", 1, 0, 0.58, \"#090820\", 0.026 );\nLook.EyeLayer( \"ring\", 1, 0, 0.85, \"#090820\", 0.005 );\nLook.EyeLayer( \"ring\", 1, 0, 0.97, \"#090820\", 0.004 );\nLook.EyeLayer( \"tomoe\", 6, 0.168, 0.096, \"#090820\", 0, 135, -0.35, 0.68, 80 );\nLook.EyeLayer( \"dot\", 1, 0, 0.026, \"#090820\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 24: return "Look.EyeIris( \"#d9dab2\", \"#d1a24d\", 0.263, 1, 0 );\nLook.EyeLimbal( \"#0d0a07\", 0.08, 0.2 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"line\", 1, 0, 0.325, \"#0d0a07\", 0.305 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 25: return "Look.EyeIris( \"#e18e3e\", \"#e18e3e\", 0, 1, 0 );\nLook.EyeLimbal( \"#0c0505\", 0.135, 0.975 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"line\", 1, 0, 0.485, \"#8e2112\", 0.175, 90 );\nLook.EyeLayer( \"line\", 1, 0, 0.375, \"#8e2112\", 0.301 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 26: return "Look.EyeIris( \"#d5445f\", \"#8c132b\", 0.25, 0.85, 0 );\nLook.EyeLimbal( \"#090204\", 0.095, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"almond\", 1, 0, 0.872, \"#090204\", 0, 0, 0, 0.36, 90 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 27: return "Look.EyeIris( \"#8fa0a3\", \"#8fa0a3\", 0, 1, 0 );\nLook.EyeLimbal( \"#17191a\", 0.06, 0 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"rays\", 1, 0, 0.785, \"#17191a\", 0.02, 0, 0, 22, 7.5 );\nLook.EyeLayer( \"dot\", 1, 0, 0.57, \"#8fa0a3\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.231, \"#17191a\", 0.055 );\nLook.EyeLayer( \"dot\", 1, 0, 0.193, \"#bad0d2\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 28: return "Look.EyeIris( \"#d4b356\", \"#d4b356\", 0, 1, 0 );\nLook.EyeLimbal( \"#060403\", 0, 0.3 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#060403\", \"paint\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.67, \"#060403\", 0.095 );\nLook.EyeLayer( \"star\", 1, 0, 0.495, \"#060403\", 0, 0, 0, 4, 90 );\nLook.EyeLayer( \"tomoe\", 4, 0.645, 0.169, \"#060403\", 0, 200, -0.938, 0.575, 45 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 29: return "Look.EyeIris( \"#bda47d\", \"#864253\", 0, 0.625, 0 );\nLook.EyeLimbal( \"#080604\", 0.095, 0.025 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"almond\", 1, 0, 0.985, \"#080604\", 0, 0, 0, 0.311, 90 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 30: return "Look.EyeIris( \"#4cbfb4\", \"#2b896a\", 0.588, 0.9, 0 );\nLook.EyeLimbal( \"#080d0a\", 0.09, 0.475 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#e14c66\", \"paint\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 31: return "Look.EyeIris( \"#bcd1da\", \"#8a8a8e\", 0.45, 0.9, 0 );\nLook.EyeLimbal( \"#060405\", 0.06, 0.225 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"line\", 1, 0, 0.35, \"#060405\", 0.485 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 32: return "Look.EyeIris( \"#aec4cc\", \"#aec4cc\", 0, 1, 0 );\nLook.EyeLimbal( \"#222527\", 0.055, 1 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#222527\", \"paint\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.395, \"#85a1af\", 0.23 );\nLook.EyeLayer( \"ring\", 1, 0, 0.232, \"#090a0d\", 0.02 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 33: return "Look.EyeIris( \"#3ba2d1\", \"#0c409e\", 0.675, 1, 0 );\nLook.EyeLimbal( \"#060d2f\", 0.1, 0.5 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"rays\", 1, 0, 0.415, \"#66c6e3\", 0.123, 0, 0, 11, 32.5 );\nLook.EyeLayer( \"hexagon\", 1, 0, 0.25, \"#060d2f\", 0, 28.75 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 34: return "Look.EyeIris( \"#9c0509\", \"#580104\", 0.512, 0.85, 0 );\nLook.EyeLimbal( \"#140102\", 0.22, 0.85 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"rays\", 1, 0, 0.61, \"#ff5050aa\", 0.005, 0, 0, 20, -2 );\nLook.EyeLayer( \"dot\", 1, 0, 0.178, \"#140102\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 35: return "Look.EyeIris( \"#020001\", \"#020001\", 0, 1, 0 );\nLook.EyeLimbal( \"#020001\", 0.06, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#860710\", \"paint\" );\nLook.EyeLayer( \"bar\", 1, 0, 0.52, \"#cd161b\", 0, 0, 0.15 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 36: return "Look.EyeIris( \"#e15c2a\", \"#e15c2a\", 0, 1, 0 );\nLook.EyeLimbal( \"#050202\", 0.085, 0.975 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"arc\", 1, 0, 0.765, \"#d3c58c\", 0.5, 0, 0, 83, -90 );\nLook.EyeLayer( \"dot\", 1, 0, 0.524, \"#050202\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 37: return "Look.EyeIris( \"#5431c1\", \"#21107c\", 0.512, 1, 0 );\nLook.EyeLimbal( \"#070335\", 0.07, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"flower\", 1, 0, 0.845, \"#070335\", 0.005, 0, 0, 12, -3.75 );\nLook.EyeLayer( \"star\", 1, 0, 1, \"#070335\", 0.018, 0, 0, 14, 18.75 );\nLook.EyeLayer( \"dot\", 1, 0, 0.1, \"#8862d7\" );\nLook.EyeLayer( \"rays\", 1, 0, 0.1, \"#070335\", 0.035, 0, 0, 18, -4 );\nLook.EyeLayer( \"ring\", 1, 0, 0.1, \"#070335\", 0.031 );\nLook.EyeLayer( \"ring\", 1, 0, 0.308, \"#070335\", 0.073 );\nLook.EyeLayer( \"dot\", 1, 0, 0.125, \"#070335\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 38: return "Look.EyeIris( \"#c6caae\", \"#c6caae\", 0, 1, 0 );\nLook.EyeLimbal( \"#080807\", 0.07, 0.025 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.61, \"#d09e3d\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 39: return "Look.EyeIris( \"#b2cbd3\", \"#738585\", 0.05, 0.6, 0 );\nLook.EyeLimbal( \"#010202\", 0.345, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#010202\", \"paint\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.127, \"#010202\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 40: return "Look.EyeIris( \"#ba1113\", \"#ba1113\", 0, 1, 0 );\nLook.EyeLimbal( \"#050102\", 0.083, 0.262 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.565, \"#050102\" );\nLook.EyeLayer( \"triangle\", 1, 0, 0.745, \"#050102\", 0, 0, 0.45, 0, 90 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 41: return "Look.EyeIris( \"#d0a958\", \"#d0a958\", 0, 1, 0 );\nLook.EyeLimbal( \"#090203\", 0.03, 0 );\nLook.EyePupil( \"none\" );\nLook.EyeWhite( \"#050505\", \"paint\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.522, \"#090203\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 42: return "Look.EyeIris( \"#e3aa4e\", \"#aa421d\", 0.5, 1, 0 );\nLook.EyeLimbal( \"#160a09\", 0.075, 0 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.358, \"#160a09\", 0.009 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 43: return "Look.EyeIris( \"#e7883e\", \"#bc5d29\", 0.05, 0.85, 0 );\nLook.EyeLimbal( \"#bc5d29\", 0.04, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.171, \"#23100b\", 0.03 );\nLook.EyeLayer( \"ring\", 1, 0, 0.43, \"#23100b\", 0.016 );\nLook.EyeLayer( \"ring\", 1, 0, 0.789, \"#23100b\", 0.067 );\nLook.EyeLayer( \"ring\", 1, 0, 0.928, \"#23100b\", 0.021 );\nLook.EyeLayer( \"dot\", 1, 0, 0.024, \"#23100b\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 44: return "Look.EyeIris( \"#2683c8\", \"#052660\", 0.65, 1, 0 );\nLook.EyeLimbal( \"#052660\", 0.04, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.258, \"#aee4f7\", 0.009 );\nLook.EyeLayer( \"ring\", 1, 0, 0.686, \"#aee4f7\", 0.046 );\nLook.EyeLayer( \"ring\", 1, 0, 0.925, \"#aee4f7\", 0.016 );\nLook.EyeLayer( \"dot\", 1, 0, 0.02, \"#aee4f7\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 45: return "Look.EyeIris( \"#d83b52\", \"#ae1025\", 0, 1, 0 );\nLook.EyeLimbal( \"#ae1025\", 0.04, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.277, \"#2e050a\", 0.073 );\nLook.EyeLayer( \"ring\", 1, 0, 0.677, \"#2e050a\", 0.079 );\nLook.EyeLayer( \"ring\", 1, 0, 0.928, \"#2e050a\", 0.01 );\nLook.EyeLayer( \"ring\", 1, 0, 0.277, \"#f5d5dd\", 0.034 );\nLook.EyeLayer( \"ring\", 1, 0, 0.677, \"#f5d5dd\", 0.047 );\nLook.EyeLayer( \"ring\", 1, 0, 0.928, \"#f5d5dd\", 0.004 );\nLook.EyeLayer( \"dot\", 1, 0, 0.062, \"#2e050a\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 46: return "Look.EyeIris( \"#ac0000\", \"#ac0000\", 0, 1, 0 );\nLook.EyeLimbal( \"#080000\", 0.099, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"almond\", 8, 0.462, 0.375, \"#080000\", 0, 0, 0, 0.83, 90 );\nLook.EyeLayer( \"dot\", 1, 0, 0.512, \"#ac0000\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.204, \"#080000\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 47: return "Look.EyeIris( \"#b60000\", \"#6c0000\", 1, 1, 0 );\nLook.EyeLimbal( \"#6c0000\", 0.01, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.15, \"#180000\", 0.026 );\nLook.EyeLayer( \"ring\", 1, 0, 0.271, \"#180000\", 0.026 );\nLook.EyeLayer( \"ring\", 1, 0, 0.427, \"#180000\", 0.026 );\nLook.EyeLayer( \"ring\", 1, 0, 0.571, \"#180000\", 0.026 );\nLook.EyeLayer( \"ring\", 1, 0, 0.719, \"#180000\", 0.027 );\nLook.EyeLayer( \"ring\", 1, 0, 0.86, \"#180000\", 0.025 );\nLook.EyeLayer( \"dot\", 1, 0, 0.034, \"#180000\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 48: return "Look.EyeIris( \"#f5d266\", \"#deb344\", 0.95, 1, 0 );\nLook.EyeLimbal( \"#deb344\", 0.03, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.153, \"#35290d\", 0.032 );\nLook.EyeLayer( \"ring\", 1, 0, 0.278, \"#35290d\", 0.035 );\nLook.EyeLayer( \"ring\", 1, 0, 0.432, \"#35290d\", 0.035 );\nLook.EyeLayer( \"ring\", 1, 0, 0.58, \"#35290d\", 0.035 );\nLook.EyeLayer( \"ring\", 1, 0, 0.703, \"#35290d\", 0.005 );\nLook.EyeLayer( \"ring\", 1, 0, 0.732, \"#35290d\", 0.032 );\nLook.EyeLayer( \"ring\", 1, 0, 0.871, \"#35290d\", 0.032 );\nLook.EyeLayer( \"dot\", 1, 0, 0.034, \"#35290d\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 49: return "Look.EyeIris( \"#959fca\", \"#838eba\", 0.775, 1, 0 );\nLook.EyeLimbal( \"#838eba\", 0.02, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.155, \"#0f1117\", 0.038 );\nLook.EyeLayer( \"ring\", 1, 0, 0.272, \"#0f1117\", 0.029 );\nLook.EyeLayer( \"ring\", 1, 0, 0.431, \"#0f1117\", 0.026 );\nLook.EyeLayer( \"ring\", 1, 0, 0.58, \"#0f1117\", 0.03 );\nLook.EyeLayer( \"ring\", 1, 0, 0.728, \"#0f1117\", 0.03 );\nLook.EyeLayer( \"ring\", 1, 0, 0.88, \"#0f1117\", 0.03 );\nLook.EyeLayer( \"dot\", 1, 0, 0.068, \"#0f1117\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 50: return "Look.EyeIris( \"#b60000\", \"#650000\", 1, 1, 0 );\nLook.EyeLimbal( \"#650000\", 0.01, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.165, \"#100000\", 0.035 );\nLook.EyeLayer( \"ring\", 1, 0, 0.306, \"#100000\", 0.044 );\nLook.EyeLayer( \"ring\", 1, 0, 0.463, \"#100000\", 0.021 );\nLook.EyeLayer( \"ring\", 1, 0, 0.58, \"#100000\", 0.029 );\nLook.EyeLayer( \"ring\", 1, 0, 0.721, \"#100000\", 0.029 );\nLook.EyeLayer( \"ring\", 1, 0, 0.86, \"#100000\", 0.028 );\nLook.EyeLayer( \"tomoe\", 6, 0.165, 0.082, \"#100000\", 0, 90, -0.65, 0.82, 102.5 );\nLook.EyeLayer( \"dot\", 1, 0, 0.026, \"#100000\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 51: return "Look.EyeIris( \"#f6d468\", \"#dbad3d\", 0.475, 0.975, 0 );\nLook.EyeLimbal( \"#0b0903\", 0.067, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"arc\", 4, 0, 0.26, \"#0b0903\", 0.03, 0, 0, 74, 57 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 52: return "Look.EyeIris( \"#f3f1f9\", \"#dbd4e9\", 0.5, 1, 0 );\nLook.EyeLimbal( \"#0c0c0d\", 0.065, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"arc\", 4, 0, 0.265, \"#0c0c0d\", 0.025, 0, 0, 77, 57 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 53: return "Look.EyeIris( \"#9eb9c2\", \"#e5f4f7\", 0.2, 0.5, 0 );\nLook.EyeLimbal( \"#070808\", 0.101, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.2, \"#cae4eb\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 54: return "Look.EyeIris( \"#eef1e2\", \"#a0c1d2\", 0.525, 0.825, 0 );\nLook.EyeLimbal( \"#090c0d\", 0.094, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"flower\", 1, 0, 0.73, \"#eef1e2\", 0, 0, 0, 12, 0 );\nLook.EyeLayer( \"dot\", 1, 0, 0.205, \"#5188a2\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 55: return "Look.EyeIris( \"#c35b67\", \"#c35b67\", 0, 1, 0 );\nLook.EyeLimbal( \"#19090e\", 0.195, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.49, \"#7b282d\" );\nLook.EyeLayer( \"line\", 1, 0, 0.225, \"#b071e9\", 0.19 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 56: return "Look.EyeIris( \"#ab0000\", \"#ab0000\", 0, 1, 0 );\nLook.EyeLimbal( \"#050000\", 0.102, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"hook\", 3, 0.545, 0.85, \"#050000\", 0, -1.875, -0.875, 3, 91.25 );\nLook.EyeLayer( \"dot\", 1, 0, 0.126, \"#050000\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 57: return "Look.EyeIris( \"#e8283c\", \"#7a0818\", 0.25, 1, 0 );\nLook.EyeLimbal( \"#1a0306\", 0.1, 0.2 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"almond\", 1, 0, 0.95, \"#0c0406\", 0, 0, 0, 0.16, 90 );\nLook.EyeLayer( \"ring\", 1, 0, 0.62, \"#ff6a5a66\", 0.02 );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 58: return "Look.EyeIris( \"#6b4423\", \"#3d2513\", 0.15, 1, 1 );\nLook.EyeShine( 0.2, 0.6, 50 );";
			case 59: return "Look.EyeIris( \"#4f86c6\", \"#24477a\", 0.2, 1, 1 );\nLook.EyeLimbal( \"#14253f\", 0.09, 0.5 );\nLook.EyeShine( 0.2, 0.6, 50 );";
			case 60: return "Look.EyeIris( \"#5f8f4e\", \"#2f5230\", 0.2, 1, 1 );\nLook.EyeLimbal( \"#1a2a14\", 0.09, 0.5 );\nLook.EyeShine( 0.2, 0.6, 50 );";
			case 61: return "Look.EyeIris( \"#8a6a2c\", \"#4e6a3a\", 0.25, 0.9, 1 );\nLook.EyeLimbal( \"#2a2412\", 0.09, 0.5 );\nLook.EyeShine( 0.2, 0.6, 50 );";
			case 62: return "Look.EyeIris( \"#a4adb4\", \"#5f6a72\", 0.2, 1, 1 );\nLook.EyeLimbal( \"#2a3036\", 0.09, 0.5 );\nLook.EyeShine( 0.2, 0.6, 50 );";
			case 63: return "Look.EyeIris( \"#6b4423\", \"#3d2513\", 0.15, 1, 1 );\nLook.EyeShine( 0.2, 0.6, 50 );\nLook.EyeSide( \"right\" );\nLook.EyeIris( \"#4f86c6\", \"#24477a\", 0.2, 1, 1 );\nLook.EyeLimbal( \"#14253f\", 0.09, 0.5 );\nLook.EyeShine( 0.2, 0.6, 50 );";
			case 64: return "Look.EyeIris( \"#7ff6ff\", \"#08a6c8\", 0.1, 1, 0.3 );\nLook.EyeLimbal( \"#04506a\", 0.08, 0.4 );\nLook.EyePupil( \"round\", 0.8, \"#02222c\" );\nLook.EyeGlow( \"#20d8ff\", 0.15 );\nLook.EyeShine( 0.25, 0.8, 50 );";
			case 65: return "Look.EyeIris( \"#db1e25\", \"#db1e25\", 0, 1, 0 );\nLook.EyeLimbal( \"#2a0a0c\", 0.075, 0.05 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"hook\", 3, 0.08, 0.838, \"#2a0a0c\", 0, -15, -0.4, 1.075, 90 );\nLook.EyeMotion( 40 );\nLook.EyeLayer( \"dot\", 1, 0, 0.34, \"#2a0a0c\" );\nLook.EyeLayer( \"dot\", 1, 0, 0.124, \"#db1e25\" );\nLook.EyeShine( 0.3, 0.7, 50 );";
			case 66: return "Look.EyeIris( \"#e42b40\", \"#e42b40\", 0, 1, 0 );\nLook.EyeLimbal( \"#28060d\", 0.04, 0.1 );\nLook.EyePupil( \"none\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.555, \"#28060d\", 0.08 );\nLook.EyeLayer( \"dot\", 1, 0, 0.104, \"#28060d\" );\nLook.EyeLayer( \"tomoe\", 1, 0.648, 0.325, \"#28060d\", 0, 160, -0.537, 1, 90.5 );\nLook.EyeMirror();\nLook.EyeLayer( \"tomoe\", 1, 0.505, 0.3, \"#28060d\", 0, 70, 0.65, 1, 182.5 );\nLook.EyeLayer( \"tomoe\", 1, 0.512, 0.34, \"#28060d\", 0, 90, 1, 0.6, -62 );\nLook.EyeShine( 0.3, 0.7, 50 );\nLook.EyeAnim( \"Mangekyō Sharingan (Itachi)\", 2, 1.2, \"loop\" );";
		}
		return "";
	}

	/// <summary>The design called <paramref name="name"/> (any case, spaces at the ends ignored), or -1.</summary>
	public static int IndexOf( string name )
	{
		var wanted = (name ?? "").Trim();
		if ( wanted == "" || wanted.Length > 48 ) return -1;
		for ( int i = 0; i < Count(); i++ )
			if ( string.Equals( NameOf( i ), wanted, StringComparison.OrdinalIgnoreCase ) ) return i;
		return -1;
	}

	/// <summary>Whether <paramref name="name"/> names a built-in design.</summary>
	public static bool Has( string name ) => IndexOf( name ) >= 0;

	/// <summary>Every design's name, in order.</summary>
	public static List<string> Names()
	{
		var names = new List<string>();
		for ( int i = 0; i < Count(); i++ ) names.Add( NameOf( i ) );
		return names;
	}
}
