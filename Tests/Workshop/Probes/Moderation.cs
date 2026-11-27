// Moderation and upkeep on the host: republish, the hold rule, the author's first edit clearing reports, auto-delete
// after the held hours, names kept current, delete. Every share named "WSTEST …".
string Run( string body ) => Game.Scripting.Run<string>( @"
var sc = Game.ActiveScene;
var w = sc.GetSystem<PicassoWorkshopSystem>();
var net = sc.GetAllComponents<PicassoWorkshopNet>().First();
var lib = w.Host.Library;
PicassoShare Named( string name ) { foreach ( var x in lib.Shares ) if ( x.Name.StartsWith( name ) ) return x; return null; }
" + body );
for ( int tries = 0; tries < 90; tries++ )
{
	string ok;
	try { ok = Game.Scripting.Run<string>( "return ( Game.ActiveScene is not null && Game.ActiveScene.GetAllComponents<PicassoWorkshopNet>().Any() && Game.ActiveScene.GetSystem<PicassoWorkshopSystem>().Host.Library.Ready ).ToString();" ); } catch ( System.Exception ) { ok = "False"; }
	if ( ok == "True" ) break;
	await Task.Delay( 1000 );
}
await Task.Delay( 2000 );
var log = "";
// 1 publish again what phase B unpublished
log += Run( @"var s = Named( ""WSTEST Effect"" ); w.Republish( s.Id ); return ""republish: "" + w.Answer + "" listed="" + s.IsListed() + "" in listing="" + (w.Share( s.Id ) is not null && w.Share( s.Id ).IsListed());" ) + "\n";
// 2 five reporters hold it (the tally's rule, as Moderation.Report applies it)
log += Run( @"var s = Named( ""WSTEST Finish"" );
for ( int i = 0; i < 5; i++ ) lib.Tally.Report( s, ""7656119900000000"" + i, ""spam"", System.DateTime.UtcNow.Ticks );
var hold = lib.Tally.ShouldHold( s.Id, w.Policy.ReportsToHold() );
if ( hold ) { s.Held = true; s.HeldSeconds = 0; net.Unlisted( s.Id ); }
var q = new PicassoShareQuery();
var seen = false; foreach ( var x in w.Find( q ) ) if ( x.Id == s.Id ) seen = true;
return ""hold: reports="" + s.Reported + "" policy="" + w.Policy.ReportsToHold() + "" held="" + s.Held + "" public listing shows it="" + seen + "" moderation lists it="" + w.HostModeration().Exists( x => x.Id == s.Id ) + "" reasons="" + w.HostReportReasons( s.Id );" ) + "\n";
await Task.Delay( 35000 );
// 3 the author's first edit clears the reports and lists it again
log += Run( @"var s = Named( ""WSTEST Finish"" ); w.Edit( s.Id, ""WSTEST Finish"", ""Lava, edited"" ); return ""edit held: "" + w.Answer + "" held="" + s.Held + "" reports="" + s.Reported + "" cleared once="" + s.ReportsCleared;" ) + "\n";
// 4 held for the policy's hours: deleted by the host's upkeep
log += Run( @"var s = Named( ""WSTEST Cosmetic"" ); s.Held = true; s.HeldSeconds = w.Policy.HeldHours() * 3600.0;
w.Host.Moderation.Tick( net, w.Policy, RealTime.Now + 60.0 );
return ""auto-delete after "" + w.Policy.HeldHours() + ""h: still there="" + (Named( ""WSTEST Cosmetic"" ) is not null) + "" in listing="" + (w.Share( s.Id ) is not null);" ) + "\n";
// 5 names follow the Steam name
log += Run( @"var s = Named( ""WSTEST Skin"" ); s.AuthorName = ""Old name""; return ""renamed to Old name"";" ) + "\n";
await Task.Delay( 12000 );
log += Run( @"var s = Named( ""WSTEST Skin"" ); return ""name now: "" + s.AuthorName + "" (connection "" + Connection.Local.DisplayName + "") listing: "" + w.Share( s.Id ).AuthorName;" ) + "\n";
// 6 the host's restore and remove
log += Run( @"var s = Named( ""WSTEST Weapon effect"" ); s.Held = true; w.HostRestore( s.Id ); var a = ""restore: held="" + s.Held; w.HostRemove( s.Id ); return a + "" remove: gone="" + (Named( ""WSTEST Weapon effect"" ) is null) + "" listing="" + (w.Share( s.Id ) is null);" ) + "\n";
return log;
