/// <summary>
/// The body part an effect script is on, read from the joints it names (<c>Joint.LeftHand</c>, ...) without running
/// it: the part they all share ("hands"), "torso" when it names none (an effect's joint starts at the chest), or "" when
/// they are on several parts. Lower case, as the workshop filters by. An old-syntax script is read as its upgrade.
/// </summary>
public sealed class PicassoEffectParts
{
	PicassoFxJoints _joints = new PicassoFxJoints();
	PicassoFxMigration _migration = new PicassoFxMigration();

	public string Of( string source )
	{
		source = source ?? "";
		if ( PicassoFxMigration.IsOld( source ) ) source = _migration.Upgrade( source ) ?? source;

		// Tolerant: a script with a mistake still names its joints
		var lexer = new PicassoFxLexer();
		lexer.Tolerant = true;
		lexer.Read( source );

		var tokens = lexer.Tokens;
		var part = "";
		for ( int i = 0; i + 2 < tokens.Count; i++ )
		{
			if ( tokens[i].Kind != PicassoFxToken.Name || tokens[i].Value != "Joint" || !tokens[i + 1].Is( "." ) ) continue;
			var joint = _joints.Names.IndexOf( tokens[i + 2].Value );
			if ( joint < 0 ) continue;
			var named = _joints.Part( joint );
			if ( part == "" ) part = named;
			else if ( part != named ) return "";
		}

		return (part == "" ? _joints.Part( PicassoFxJoints.Chest ) : part).ToLowerInvariant();
	}
}
