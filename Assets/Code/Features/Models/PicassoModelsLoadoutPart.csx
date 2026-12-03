/// <summary>
/// The player model in a loadout (see Features/Loadouts): the worn <see cref="PicassoModelChoice"/> as JSON, "" for
/// Original. Goes on first (Order 0) with the switch transition; the loadout's look, cosmetics and paint wait while it
/// loads (Busy) and then go on the new character. Register once from PicassoModelsSystem's first Update:
/// <c>Scene.GetSystem&lt;PicassoLoadoutSystem&gt;()?.Register( new PicassoModelsLoadoutPart() );</c>
/// </summary>
public sealed class PicassoModelsLoadoutPart : PicassoLoadoutPart
{
	public override string Key() => "model";
	public override string Title() => "Player model";
	public override string Icon() => "/ui/badges/models.svg";
	public override int Order() => 0;

	public override string Export( Scene scene )
	{
		var models = scene.GetSystem<PicassoModelsSystem>();
		if ( models is null || models.Worn is null || models.Worn.IsOriginal ) return "";
		return Json.Serialize( models.Worn );
	}

	public override string Apply( Scene scene, string text )
	{
		var models = scene.GetSystem<PicassoModelsSystem>();
		if ( models is null ) return "";
		if ( (text ?? "") == "" )
		{
			if ( models.Worn is not null && !models.Worn.IsOriginal ) models.Original();
			return models.LastError ?? "";
		}
		PicassoModelChoice choice = null;
		try
		{
			choice = Json.Deserialize<PicassoModelChoice>( text );
		}
		catch ( Exception )
		{
			choice = null;
		}
		if ( choice is null || !PicassoModelChoice.Valid( choice ) ) return "The player model in this loadout couldn't be read: left as it is.";
		// A path saved by an earlier version, as it is called today
		if ( choice.Source != PicassoModelChoice.Workshop && (choice.Model ?? "") != "" )
		{
			var now = models.CurrentPath( choice.Model );
			if ( now == "" ) return $"Player model {choice.Title} left out: its game no longer has it";
			choice.Model = now;
		}
		if ( choice.Same( models.Worn ) ) return "";
		var entry = new PicassoModelEntry();
		entry.Source = choice.Source;
		entry.Ident = choice.Ident;
		entry.Model = choice.Model;
		entry.Title = choice.Title;
		entry.Kind = choice.Kind;
		models.Use( entry );
		var why = models.LastError ?? "";
		return why == "" ? "" : $"Player model {choice.Title} left out: {why}";
	}

	public override bool Busy( Scene scene )
	{
		var models = scene.GetSystem<PicassoModelsSystem>();
		return models is not null && (models.Pending is not null || models.Transition.Playing);
	}

	public override string Describe( string text )
	{
		if ( (text ?? "") == "" ) return "Original model";
		try
		{
			var choice = Json.Deserialize<PicassoModelChoice>( text );
			return choice is null || (choice.Title ?? "") == "" ? "Player model" : choice.Title;
		}
		catch ( Exception )
		{
			return "Player model";
		}
	}
}
