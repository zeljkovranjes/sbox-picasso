return Game.Scripting.Run<string>( @"
var sc = Game.ActiveScene;
var w = sc.GetSystem<PicassoWorkshopSystem>();
var e = sc.GetSystem<PicassoEffectsSystem>();
var a = w.Apply;
w.Policy = new PicassoWorkshopPolicy();
var phys = ""weapons/physgun/w_physgun.vmdl"";
PicassoShare Named( string name ) { var q = new PicassoShareQuery(); q.WithUnlisted = true; foreach ( var x in w.Find( q ) ) if ( x.Name == name ) return x; return null; }
var s = """";
// 1 duplicate: the effect's script again, as a weapon effect, renamed
w.Publish( ""weapon-effect"", """", phys, """", ""WSTEST Copy"", """", e.ExportEffect( 0 ) );
s += ""dup effect->weapon-effect: "" + w.Answer + ""\n"";
// 2 profanity
w.Publish( ""effect"", """", """", """", ""f u c k glow"", """", e.ExportEffect( 2 ) );
s += ""profanity: "" + w.Answer + ""\n"";
// client-side size cap
w.Publish( ""effect"", """", """", """", ""WSTEST Big"", """", ""{\""Name\"":\""x\"",\""Source\"":\"""" + new string( 'a', 33000 ) + ""\""}"" );
s += ""too big (client): "" + w.Answer + ""\n"";
// 3 host-side: a 140 KB message
w.Host.Publish( sc.GetAllComponents<PicassoWorkshopNet>().First(), new string( 'x', 200 * 1024 ), Connection.Local );
s += ""too big (host): "" + w.Answer + ""\n"";
var eff = Named( ""WSTEST Effect"" );
// 4 edit with profanity, refused
w.Edit( eff.Id, ""Shit halo"", ""fine"" );
s += ""edit profane: "" + w.Answer + "" name now "" + Named( ""WSTEST Effect"" )?.Name + ""\n"";
// 5 edit ok
w.Edit( eff.Id, ""WSTEST Effect Renamed"", ""New words here"" );
s += ""edit: "" + w.Answer + "" desc="" + w.Share( eff.Id ).Description + ""\n"";
// 6 unpublish
w.Unpublish( eff.Id );
var un = w.Share( eff.Id );
s += ""unpublish: "" + w.Answer + "" listed="" + (un is null ? ""gone"" : un.IsListed().ToString()) + "" hidden="" + (un?.Hidden) + ""\n"";
var q2 = new PicassoShareQuery();
s += ""public find count="" + w.Find( q2 ).Count + "" (with unlisted "" + Named( ""WSTEST Effect Renamed"" )?.Hidden + "")\n"";
// 7: rate limit
w.Republish( eff.Id );
s += ""7th change: "" + w.Answer + ""\n"";
// own vote and report refused
var skin = Named( ""WSTEST Skin"" );
w.Vote( skin.Id, 1 );
s += ""own vote: "" + w.Answer + "" ups="" + w.Share( skin.Id ).Ups + ""\n"";
w.Report( skin.Id, ""spam"" );
s += ""own report: "" + w.Answer + ""\n"";
w.Vote( eff.Id, 1 );
s += ""vote unlisted: answer="" + w.Answer + "" ups="" + w.Share( eff.Id ).Ups + ""\n"";
return s;
" );
