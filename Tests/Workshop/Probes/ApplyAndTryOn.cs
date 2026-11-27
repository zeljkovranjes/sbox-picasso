// Apply/try-on through the real page, each action finished by the page's own Tick (the game loop)
string Run( string body ) => Game.Scripting.Run<string>( @"
PicassoMenu menu = null;
foreach ( var go in Game.ActiveScene.GetAllObjects( false ) ) { var m = go.GetComponent<PicassoMenu>( true ); if ( m is not null ) menu = m; }
if ( menu is null ) { var screen = new GameObject( true, ""Picasso Menu"" ); screen.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked; screen.NetworkMode = NetworkMode.Never; screen.AddComponent<ScreenPanel>(); menu = screen.AddComponent<PicassoMenu>(); return ""created""; }
menu.GameObject.Enabled = true;
var page = menu.Panel is null ? null : menu.Panel.Descendants.OfType<PicassoWorkshopPage>().FirstOrDefault();
if ( page is null && menu.Panel is not null ) { menu.PickSection( ""workshop"" ); return ""opened""; }
if ( page is null ) return ""no panel"";
var sc = Game.ActiveScene;
var w = sc.GetSystem<PicassoWorkshopSystem>();
var e = sc.GetSystem<PicassoEffectsSystem>();
var look = sc.GetSystem<PicassoLookSystem>(); var dress = sc.GetSystem<PicassoDresserSystem>(); var paint = sc.GetSystem<PicassoBodyPaintSystem>(); var wp = sc.GetSystem<PicassoWeaponSystem>();
var q = new PicassoShareQuery(); q.WithUnlisted = true;
var shares = w.Find( q );
" + body + @"
" );
for ( int tries = 0; tries < 90; tries++ )
{
	string ok;
	try { ok = Game.Scripting.Run<string>( "return ( Game.ActiveScene is not null && Game.ActiveScene.GetAllComponents<PicassoWorkshopNet>().Any() && Game.ActiveScene.GetSystem<PicassoWorkshopSystem>().Host.Library.Ready ).ToString();" ); } catch ( System.Exception ) { ok = "False"; }
	if ( ok == "True" ) break;
	await Task.Delay( 1000 );
}
await Task.Delay( 2000 );
var log = "";
for ( int tries = 0; tries < 20; tries++ )
{
	string r;
	try { r = Run( "return \"page\";" ); } catch ( System.Exception x ) { r = x.Message; }
	if ( r == "page" ) break;
	await Task.Delay( 700 );
}
await Task.Delay( 1000 );
log += Run( "return \"before: effects=\" + e.EffectCount + \" physActive=\" + wp.ActiveSkin( \"weapons/physgun/w_physgun.vmdl\" ) + \" outfits=\" + sc.GetSystem<PicassoOutfitSystem>().Outfits.Count;" ) + "\n";
var worn = Run( "var x = \"\"; for ( int i = 0; i < e.EffectCount; i++ ) if ( e.IsWorn( i ) ) x += i + \",\"; return x;" );
var physActive = Run( "return wp.ActiveSkin( \"weapons/physgun/w_physgun.vmdl\" ).ToString();" );
var outfitsBefore = Run( "return sc.GetSystem<PicassoOutfitSystem>().Outfits.Count.ToString();" );
var effectsBefore = Run( "return e.EffectCount.ToString();" );
log += "worn=" + worn + " active=" + physActive + "\n";
var kinds = new[] { "outfit", "effect", "weapon-effect", "skin", "cosmetic-skin", "finish" };
foreach ( var kind in kinds )
{
	foreach ( var action in new[] { "preview", "preview", "add", "remove", "fork" } )
	{
		Run( "foreach ( var s in shares ) if ( s.Kind == \"" + kind + "\" ) page.Act( s, \"" + action + "\" ); return \"\";" );
		await Task.Delay( 700 );
		log += kind + " " + action + ": " + Run( "return w.Answer + \"  [look=\" + look.IsTryingOn + \" dress=\" + dress.IsTryingOn + \" paint=\" + paint.IsTryingOn + \" fxOutfit=\" + e.IsTryingOnOutfit + \" fxPreview=\" + (e.Preview is not null) + \"]\";" ) + "\n";
	}
}
log += Run( "return \"after: effects=\" + e.EffectCount + \" physActive=\" + wp.ActiveSkin( \"weapons/physgun/w_physgun.vmdl\" ) + \" physSkins=\" + wp.SkinCount( \"weapons/physgun/w_physgun.vmdl\" ) + \" beanie=\" + wp.SkinCount( \"models/citizen_clothes/hat/beanie/beanie.clothing\" ) + \" finishes=\" + wp.FinishCount + \" outfits=\" + sc.GetSystem<PicassoOutfitSystem>().Outfits.Count;" ) + "\n";
// put everything back: stop trying on, kept outfits, the beanie skin, worn effects, the active skin, effects added
log += Run( @"page.Pick( null );
var o = sc.GetSystem<PicassoOutfitSystem>();
while ( o.Outfits.Count > " + outfitsBefore + @" ) o.Delete( o.Outfits.Count - 1 );
var beanie = ""models/citizen_clothes/hat/beanie/beanie.clothing"";
while ( wp.SkinCount( beanie ) > 0 ) wp.DeleteSkin( beanie, 0 );
wp.UseSkin( ""weapons/physgun/w_physgun.vmdl"", " + physActive + @" );
var wornBefore = """ + worn + @""";
for ( int i = 0; i < e.EffectCount; i++ ) { var was = wornBefore.Contains( i + "","" ); if ( was && !e.IsWorn( i ) ) e.Wear( i ); if ( !was && e.IsWorn( i ) ) e.TakeOff( i ); }
return ""restored: effects="" + e.EffectCount + "" (before " + effectsBefore + @") outfits="" + o.Outfits.Count + "" active="" + wp.ActiveSkin( ""weapons/physgun/w_physgun.vmdl"" );" ) + "\n";
return log;
