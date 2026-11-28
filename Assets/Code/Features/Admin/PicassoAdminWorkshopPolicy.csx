/// <summary>
/// The server rules as the workshop host asks them (<see cref="PicassoWorkshopPolicy"/>): publishing, voting,
/// reporting and fetching items as the host allows each player, the publishing rate, blocked shares and authors, and
/// the report thresholds from the admin page.
/// </summary>
public sealed class PicassoAdminWorkshopPolicy : PicassoWorkshopPolicy
{
	PicassoServerRulesSystem _rules;

	public PicassoAdminWorkshopPolicy( PicassoServerRulesSystem rules )
	{
		_rules = rules;
	}

	public override string Refusal( string what, Connection caller )
	{
		switch ( what )
		{
			case "publish": return _rules.Refusal( PicassoAdminCapability.Publish, caller );
			case "vote": return _rules.Refusal( PicassoAdminCapability.Vote, caller );
			case "report": return _rules.Refusal( PicassoAdminCapability.Report, caller );
			case "items": return _rules.Refusal( PicassoAdminCapability.WorkshopItems, caller );
		}
		return "";
	}

	public override string PublishRefusal( Connection caller ) => _rules.PublishRefusal( caller );

	public override bool ShareBlocked( string kind, string fingerprint, string author ) => _rules.ShareBlocked( kind, fingerprint, author );

	public override int ReportsToHold() => _rules.Rules.ReportsToUnlist;

	public override double HeldHours() => _rules.Rules.HeldHours;

	public override int Version() => _rules.Version;

	public override string CloudUrl() => _rules.Rules.CloudUrl;

	public override int MostShares() => _rules.Rules.WorkshopMost;
}
