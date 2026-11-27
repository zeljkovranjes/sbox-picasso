return Game.Scripting.Run<string>( @"
var sc = Game.ActiveScene;
var wp = sc.GetSystem<PicassoWeaponSystem>();
var w = sc.GetSystem<PicassoWorkshopSystem>();
var phys = ""weapons/physgun/w_physgun.vmdl"";
var o = """";
for ( int i = 0; i < wp.SkinCount( phys ); i++ ) if ( wp.SkinEffects( phys, i ).Contains( ""Ember hands"" ) ) { wp.DetachEffect( phys, i, ""Ember hands"" ); o += ""detached from skin "" + i + ""; ""; }
var ids = new List<string>();
foreach ( var s in w.Host.Library.Shares ) if ( s.Name.StartsWith( ""WSTEST"" ) ) ids.Add( s.Id );
foreach ( var id in ids ) w.HostRemove( id );
return o + ""removed "" + ids.Count + "" test shares; left "" + w.Host.Library.Shares.Count;
" );
