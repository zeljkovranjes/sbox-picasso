/// <summary>
/// Engine-free checks of <see cref="PicassoLinks"/> over the server's own data (<see cref="PicassoLinkWords"/>), with the
/// same lists as the server's unit tests (test/unit.test.ts, "refuses every kind of address" and "keeps ordinary
/// text"): every address and disguise flagged, ordinary text that only looks like one kept, code read as code, and no
/// preset or example effect flagged. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoLinksTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var words = new PicassoLinkWords();
		if ( words.LookFrom.Length != words.LookTo.Length ) failures.Add( "Links: LookFrom and LookTo differ in length" );
		if ( words.LeetFrom.Length != words.LeetTo.Length ) failures.Add( "Links: LeetFrom and LeetTo differ in length" );
		var check = new PicassoLinks( words );

		foreach ( var text in new string[] {
			"visit http://example.com", "https://x.y", "ftp://files.host", "steam://run/123", "hxxp://evil", "http : //example", "//example.com/x", "www.example.org", "www.mysite.it",
			"example.com", "Example.Com", "EXAMPLE.COM", "discord.gg/abc", "join discord.gg", "discord gg/abc", "discord gg / abc", "bit.ly/xyz", "t.me/user", "wa.me/123", "youtu.be/abc", "x.com", "go to x.com now",
			"foo.xyz", "ex-ample.co.uk", "mysite.it/page", "a.b.it", "my.site:8080", "163.com",
			"192.168.0.1", "my ip 8.8.8.8 ok", "2001:db8:85a3:0:0:8a2e:370:7334", "fe80::1ff:fe23", "mail me a@b.it", "me@gmail.com", "mailto:x", "name(at)example(dot)org",
			"example dot com", "EXAMPLE DOT NET", "example d0t com", "example[.]com", "example(.)com", "example{dot}com", "example(dot)com", "example (dot) com", "example [ . ] com",
			"e x a m p l e . c o m", "h t t p s : / / x . y", "example . com", "example .com", "example.c0m",
			"ｅｘａｍｐｌｅ．ｃｏｍ", "example。com", "example｡com", "example·com", "example•com", "visit example․com", "exa\u200Bmple.c\u200Bom", "e\u00ADxample.com",
			"ехаmрlе.соm", "ᴇxᴀᴍᴘʟᴇ.ᴄᴏᴍ", "𝐞𝐱𝐚𝐦𝐩𝐥𝐞.𝐜𝐨𝐦", "ⓔⓧⓐⓜⓟⓛⓔ.ⓒⓞⓜ", "examplé.cöm", "пример.рф", "例子。中国" } )
		{
			if ( !check.Flags( text ) ) failures.Add( "Links: “" + text + "” wasn't flagged" );
		}

		foreach ( var text in new string[] {
			"v1.0", "version 2.1.3", "3.14", "rated 4.5/5", "1.5gb", "3.5mm jack", "0.4f", "Mr.Smith", "e.g. this", "i.e. that", "gold.rush", "skin.It rocks", "this.is great",
			"Great skin. Love it", "Nice job. Co-op is fun", "Done. Info below", "U.S.A.", "a.m. and p.m.", "St.Louis", "No.1", "Ph.D", "10/10 would buy", "EU/NA servers", "gg wp",
			"12:30:45", "it's 5.So good", "file.png", "models/citizen/citizen.vmdl", "the point is", "a dot on the map", "Wait... what", "lol @ that", "skin.Me too", "ok.so cool",
			"@Bob nice", "Café crème", "这个很好看。真的", "fan art", "dot dot dot", "", "   " } )
		{
			if ( check.Flags( text ) ) failures.Add( "Links: “" + text + "” was flagged" );
		}

		foreach ( var code in new string[] {
			"// a glow on the chest\nvar glow = Sprite( Joint.Head ); /* made once */", "skips: // to the end", "glow.Size = 0.4f * layer.Size;", "if ( shot.is ) x.to( 1 ); hit.at = 2;",
			"math.int( 3 )", "a = b . c;", "x::y", "life.name" } )
		{
			if ( check.FlagsCode( code ) ) failures.Add( "Links: code “" + code + "” was flagged" );
		}
		foreach ( var code in new string[] { "sprite( \"https://evil.example/x.png\" );", "// see example.com", "var u = \"www.evil.it\";", "sprite( \"evil.gg/x\" );", "x = \"192.168.1.1\";", "Texture( \"//cdn.evil.net/a\" );" } )
		{
			if ( !check.FlagsCode( code ) ) failures.Add( "Links: code “" + code + "” wasn't flagged" );
		}

		// Every effect players start from reads as code with no address in it
		foreach ( var preset in new PicassoEffectPresets().All )
			if ( check.FlagsCode( preset.Source ) || check.Flags( preset.Name ) ) failures.Add( "Links: the preset “" + preset.Name + "” was flagged" );
		var examples = new PicassoEffectExamples();
		for ( int i = 0; i < examples.Sources.Count; i++ )
			if ( check.FlagsCode( examples.Sources[i] ) ) failures.Add( "Links: the example “" + examples.Names[i] + "” was flagged" );

		// An item as JSON: escapes read as what they stand for, ordinary paths kept
		if ( !check.FlagsItem( "{\"Picture\":\"evil\\u002ecom\"}" ) ) failures.Add( "Links: an escaped dot in an item wasn't flagged" );
		if ( !check.FlagsItem( "{\"Cosmetics\":[{\"Item\":\"//cdn.evil.net/hat.vmdl\"}]}" ) ) failures.Add( "Links: a remote path in an item wasn't flagged" );
		if ( check.FlagsItem( "{\"Name\":\"Halo\",\"Model\":\"models/citizen/citizen.vmdl\",\"Cosmetics\":[{\"Item\":\"models/hat_red.clothing\"}],\"Effects\":\"{\\\"Effects\\\":[{\\\"Name\\\":\\\"Glow\\\",\\\"Source\\\":\\\"var g = Sprite( Joint.Head ); g.Size = 0.4f;\\\"}]}\"}" ) )
			failures.Add( "Links: an ordinary outfit item was flagged" );
		return failures;
	}
}
