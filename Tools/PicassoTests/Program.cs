using System.Reflection;
using Breen;

// Runs Picasso's engine-free tests with Breen alone (no engine): loads every .csx under Assets/Code/Core/**,
// Assets/Code/Features/*/Core/** and Tests/** into one script module, then calls each test class's
// `public static List<string> Run()` (a Tests/<Feature>/<Name>Tests.csx file declares class <Name>Tests) and prints the
// failures it returns.
// Names resolve as in s&box minus the engine: Breen's DefaultResolver plus the intrinsic math types s&box gives every
// script (Vector3, Color, Rotation, MathX, ...) from Sandbox.System.dll. A file that names anything else (GameObject,
// Json, Panel, ...) doesn't compile here and is left out: a Features/*/Core file left out counts as a problem, since
// a feature's Core must stay engine-free. Exit code 0 only when that holds and every test passes.
// Sandbox.System.dll is found through PICASSO_SANDBOX_MANAGED (its folder), else the usual s&box install and checkout.

// Instructions a test may run: tests drive whole interpreters, far past a game frame's budget
const int Budget = 2_000_000_000;

var root = FindRoot( Directory.GetCurrentDirectory() );
if ( root is null )
{
	Console.WriteLine( "Run this inside the addon (no picasso.sbproj found above the current folder)." );
	return 2;
}

var sandboxSystem = FindSandboxSystem();
if ( sandboxSystem is null )
{
	Console.WriteLine( "Sandbox.System.dll not found: set PICASSO_SANDBOX_MANAGED to s&box's bin/managed folder." );
	return 2;
}

var code = Path.Combine( root, "Assets", "Code" );
var files = new List<string>();
AddAll( files, Path.Combine( code, "Core" ) );
var features = Path.Combine( code, "Features" );
var featureCores = new List<string>();
if ( Directory.Exists( features ) )
	foreach ( var feature in Directory.GetDirectories( features ).OrderBy( x => x, StringComparer.Ordinal ) )
		AddAll( featureCores, Path.Combine( feature, "Core" ) );
files.AddRange( featureCores );
var tests = new List<string>();
AddAll( tests, Path.Combine( root, "Tests" ) );
files.AddRange( tests );

var resolver = new PicassoTestResolver( sandboxSystem );
var extensions = new List<Type> { typeof( Enumerable ) };
foreach ( var name in new[] { "Sandbox.SandboxSystemExtensions", "MathX" } )
{
	var type = sandboxSystem.GetType( name );
	if ( type is not null ) extensions.Add( type );
}

var system = new ScriptSystem( new ScriptSystemOptions { Resolver = resolver, ExtensionTypes = extensions } );
var dropped = new Dictionary<string, string>();
ScriptModule module = null;

// Leave out the files that don't compile until the rest does (a file may fail only because one it uses was left out)
for ( int round = 0; round <= files.Count; round++ )
{
	module?.Dispose();
	module = new ScriptModule( system, Budget, null, null, new ScriptAssemblyOptions { Name = "picasso_tests" }, "picasso_tests" );
	var changes = files.Where( f => !dropped.ContainsKey( f ) ).Select( f => ScriptFileChange.Add( ScriptDocument.Parse( File.ReadAllText( f ), f ) ) ).ToList();
	string thrown = null;
	string thrownFile = null;
	try
	{
		module.ApplyBatch( changes, default );
	}
	catch ( Exception e )
	{
		// A compile error throws before any diagnostics exist; its script frame names the file to leave out
		var frame = ScriptStackTrace.GetFrames( e ).FirstOrDefault( x => files.Contains( x.FilePath ) );
		thrownFile = frame?.FilePath;
		thrown = frame is null ? e.Message : $"({frame.Line},{frame.Column}): {(e as ScriptException)?.Code} {e.Message}";
	}

	var broken = module.Diagnostics.Where( d => d.Severity == Severity.Error && d.FilePath is not null ).GroupBy( d => d.FilePath ).ToList();
	if ( broken.Count == 0 )
	{
		if ( thrown is null ) break;
		if ( thrownFile is null || dropped.ContainsKey( thrownFile ) )
		{
			Console.WriteLine( "Loading failed: " + thrown );
			return 2;
		}

		dropped[thrownFile] = thrown;
		continue;
	}

	foreach ( var file in broken )
	{
		var first = file.First();
		dropped[file.Key] = $"({first.Line},{first.Column}): {first.Code} {first.Message}";
	}
}

var problems = 0;
foreach ( var pair in dropped.OrderBy( x => x.Key, StringComparer.Ordinal ) )
{
	var counts = featureCores.Contains( pair.Key ) || tests.Contains( pair.Key );
	if ( counts ) problems++;
	Console.WriteLine( $"{(counts ? "NOT ENGINE-FREE" : "left out")} {Path.GetRelativePath( root, pair.Key )}{pair.Value}" );
}

// Breen turns each script method into IL the first time it runs, one at a time: most of a run's time. Compile them all
// on spare cores meanwhile (a method a test reaches first is compiled by the test, the same Lazy, once).
var warming = new CancellationTokenSource();
var bodies = MethodBodies( module );
var warmup = Task.Run( () => WarmMethods( bodies, warming.Token ) );

foreach ( var test in tests )
{
	var name = Path.GetFileNameWithoutExtension( test );
	if ( !name.EndsWith( "Tests" ) ) continue;
	if ( dropped.ContainsKey( test ) )
	{
		Console.WriteLine( $"FAIL {name}: didn't compile" );
		continue;
	}

	var started = System.Diagnostics.Stopwatch.StartNew();
	try
	{
		var report = module.Run<string>( $"var f = {name}.Run();\nreturn f.Count + \"\\n\" + string.Join( \"\\n\", f );", null, Budget );
		var lines = report.Split( '\n' );
		var count = int.Parse( lines[0] );
		if ( count == 0 )
		{
			Console.WriteLine( $"pass {name} ({started.ElapsedMilliseconds} ms)" );
			continue;
		}

		problems++;
		Console.WriteLine( $"FAIL {name}: {count} failure(s)" );
		foreach ( var line in lines.Skip( 1 ) ) Console.WriteLine( "    " + line );
	}
	catch ( Exception e )
	{
		problems++;
		Console.WriteLine( $"FAIL {name}: {e.Message}" );
	}
}

warming.Cancel();
warmup.Wait();
Console.WriteLine( problems == 0 ? "All passed." : $"{problems} problem(s)." );
return problems == 0 ? 0 : 1;

static string FindRoot( string from )
{
	for ( var dir = new DirectoryInfo( from ); dir is not null; dir = dir.Parent )
		if ( File.Exists( Path.Combine( dir.FullName, "picasso.sbproj" ) ) ) return dir.FullName;
	return null;
}

// Every method body factory of the module's IL cache, read before any test runs (running a test adds to the cache).
// Reaches into Breen's private cache, so it gives up quietly if a Breen version names it differently: the tests then
// compile as they go.
static List<object> MethodBodies( ScriptModule module )
{
	const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
	var factories = new List<object>();
	var cache = typeof( ScriptModule ).GetField( "compilationCache", flags )?.GetValue( module );
	if ( cache?.GetType().GetField( "bodies", flags )?.GetValue( cache ) is not System.Collections.IDictionary bodies ) return factories;
	foreach ( var body in bodies.Values )
		if ( body.GetType().GetProperty( "Factory" )?.GetValue( body ) is { } factory ) factories.Add( factory );
	return factories.Distinct().ToList();
}

// Compiles the bodies on up to 8 threads (Breen's own WarmupAsync uses one)
static void WarmMethods( List<object> factories, CancellationToken token )
{
	try
	{
		var threads = Math.Clamp( Environment.ProcessorCount - 2, 1, 8 );
		Parallel.ForEach( factories, new ParallelOptions { MaxDegreeOfParallelism = threads, CancellationToken = token }, factory =>
		{
			// A body that fails to compile reports it when a test calls it
			try { factory.GetType().GetProperty( "Value" ).GetValue( factory ); } catch ( TargetInvocationException ) { }
		} );
	}
	catch ( OperationCanceledException ) { }
}

static Assembly FindSandboxSystem()
{
	var home = Environment.GetFolderPath( Environment.SpecialFolder.UserProfile );
	var folders = new[]
	{
		Environment.GetEnvironmentVariable( "PICASSO_SANDBOX_MANAGED" ),
		"/mnt/projects/sbox/sbox-public/game/bin/managed",
		Path.Combine( home, ".local/share/Steam/steamapps/common/sbox/bin/managed" ),
		@"C:\Program Files (x86)\Steam\steamapps\common\sbox\bin\managed",
	};

	foreach ( var folder in folders )
	{
		if ( string.IsNullOrEmpty( folder ) ) continue;
		var path = Path.Combine( folder, "Sandbox.System.dll" );
		if ( !File.Exists( path ) ) continue;
		AppDomain.CurrentDomain.AssemblyResolve += ( s, e ) =>
		{
			var wanted = Path.Combine( folder, new AssemblyName( e.Name ).Name + ".dll" );
			return File.Exists( wanted ) ? Assembly.LoadFrom( wanted ) : null;
		};
		return Assembly.LoadFrom( path );
	}

	return null;
}

static void AddAll( List<string> into, string folder )
{
	if ( !Directory.Exists( folder ) ) return;
	into.AddRange( Directory.GetFiles( folder, "*.csx", SearchOption.AllDirectories ).OrderBy( x => x, StringComparer.Ordinal ) );
}

/// <summary>Breen's default names plus s&box's intrinsic math types (TypeLibrary.IntrinsicTypes) from Sandbox.System.</summary>
sealed class PicassoTestResolver : IResolver
{
	readonly DefaultResolver _default = new DefaultResolver();
	readonly Dictionary<string, Type> _types = new Dictionary<string, Type>();

	public PicassoTestResolver( Assembly sandboxSystem )
	{
		var intrinsic = new[]
		{
			"Vector2", "Vector3", "Vector4", "Vector2Int", "Vector3Int", "Rotation", "Angles", "Transform", "Color", "Color32",
			"ColorHsv", "Gradient", "Curve", "BBox", "Ray", "Line", "Sphere", "Capsule", "Frustum", "Rect", "RectInt", "Rect3D",
			"Margin", "RangedFloat", "CurveRange", "Length", "MathX", "RealTimeSince", "RealTimeUntil",
		};

		foreach ( var name in intrinsic )
		{
			var type = sandboxSystem.GetType( name ) ?? sandboxSystem.GetType( "Sandbox." + name );
			if ( type is null ) continue;
			_types[name] = type;
			_types[type.FullName.Replace( '+', '.' )] = type;
		}
	}

	// Bare names the way s&box's implicit usings find them (System, System.Collections.Generic, System.Linq)
	public Type ResolveType( string name )
	{
		if ( _types.TryGetValue( name, out var type ) ) return type;
		type = _default.ResolveType( name );
		if ( type is not null || name.Contains( '.' ) ) return type;
		return _default.ResolveType( "System." + name ) ?? _default.ResolveType( "System.Collections.Generic." + name ) ?? _default.ResolveType( "System.Linq." + name );
	}

	public void GetMembers( Type type, List<MemberInfo> members )
	{
		if ( type.Assembly.GetName().Name == "Sandbox.System" )
		{
			members.AddRange( type.GetMembers( BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static ).Where( m => m.MemberType != MemberTypes.NestedType ) );
			return;
		}

		_default.GetMembers( type, members );
	}
}
