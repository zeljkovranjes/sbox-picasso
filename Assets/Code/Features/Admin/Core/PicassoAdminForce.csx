/// <summary>
/// What the host set on a player's character (or on everyone's, <see cref="Player"/> ""): a model to wear in place
/// of theirs (<see cref="ModelSource"/> … , "" source when the model isn't set) and the parts of their appearance the
/// host set for them (<see cref="Look"/>, <see cref="Cosmetics"/>, <see cref="Paint"/>, <see cref="Effects"/>: the
/// host writes those sections in place of theirs). It lasts until the player leaves or the host reverts it, and is
/// never saved: the player's own choices come back as they were. Their menu shows it, disabled, with
/// <see cref="Words"/>. Synced to everyone (small: the parts' content goes through the player's own appearance
/// object). Engine-free.
/// </summary>
public sealed class PicassoAdminForce
{
	/// <summary>The player's Steam id; "" for everyone (the host excepted).</summary>
	public string Player { get; set; } = "";

	/// <summary>Their connection id when it was set ("" for everyone): it ends when that connection does.</summary>
	public string Connection { get; set; } = "";

	/// <summary>Their name (to list it by).</summary>
	public string Name { get; set; } = "";

	/// <summary>Why, in the host's words ("" for none).</summary>
	public string Reason { get; set; } = "";

	/// <summary>Who set it (the host's name) and when (UTC ticks).</summary>
	public string By { get; set; } = "";
	public long Since { get; set; }

	/// <summary>The model to wear: <c>PicassoModelChoice</c>'s Source ("" when the model isn't set), Ident, Model, Kind and Title.</summary>
	public string ModelSource { get; set; } = "";
	public string ModelIdent { get; set; } = "";
	public string ModelPath { get; set; } = "";
	public string ModelKind { get; set; } = "";
	public string ModelTitle { get; set; } = "";

	/// <summary>The parts of their appearance the host set (look, cosmetics, paint, effects).</summary>
	public bool Look { get; set; }
	public bool Cosmetics { get; set; }
	public bool Paint { get; set; }
	public bool Effects { get; set; }

	/// <summary>Whether it is for everyone.</summary>
	public bool Everyone => (Player ?? "") == "";

	/// <summary>Whether a model is set.</summary>
	public bool HasModel => (ModelSource ?? "") != "";

	/// <summary>Whether part <paramref name="section"/> (0 look, 1 cosmetics, 2 paint, 3 effects) is set.</summary>
	public bool Sets( int section )
	{
		switch ( section )
		{
			case 0: return Look;
			case 1: return Cosmetics;
			case 2: return Paint;
			case 3: return Effects;
		}
		return false;
	}

	/// <summary>Sets part <paramref name="section"/> (see <see cref="Sets"/>) on or off.</summary>
	public void Set( int section, bool on )
	{
		switch ( section )
		{
			case 0: Look = on; return;
			case 1: Cosmetics = on; return;
			case 2: Paint = on; return;
			case 3: Effects = on; return;
		}
	}

	/// <summary>Whether anything at all is set (an empty force is dropped).</summary>
	public bool Any => HasModel || Look || Cosmetics || Paint || Effects;

	/// <summary>The line the player reads: "The server owner set your character: &lt;reason&gt;".</summary>
	public string Words => "The server owner set your character" + ((Reason ?? "") != "" ? ": " + Reason : ".");

	/// <summary>What is set, in a few words ("Model Alyx, look, paint cleared").</summary>
	public string Summary()
	{
		var words = HasModel ? "Model " + ((ModelTitle ?? "") != "" ? ModelTitle : ModelPath) : "";
		if ( Look ) words += (words == "" ? "" : ", ") + "look";
		if ( Cosmetics ) words += (words == "" ? "" : ", ") + "cosmetics";
		if ( Paint ) words += (words == "" ? "" : ", ") + "paint";
		if ( Effects ) words += (words == "" ? "" : ", ") + "effects";
		return words == "" ? "Nothing" : words;
	}

	/// <summary>Whether the model fields name a model a player may be made to wear (strict, like a ban's key).</summary>
	public bool ModelValid()
	{
		var source = ModelSource ?? "";
		if ( source == "" ) return true;
		var path = (ModelPath ?? "").ToLowerInvariant();
		var ident = (ModelIdent ?? "").ToLowerInvariant();
		var kind = ModelKind ?? "";
		if ( kind != "" && kind != "Human" && kind != "Animal" && kind != "Bird" ) return false;
		if ( source == PicassoAdminModelRules.SourceWorkshop ) return PicassoAdminModelRule.IsPackage( ident ) && (path == "" || PicassoAdminModelRule.IsModelPath( path ));
		if ( source == PicassoAdminModelRules.SourceMount ) return ident == "" && path.StartsWith( "mount://" ) && PicassoAdminModelRule.IsModelPath( path );
		if ( source == PicassoAdminModelRules.SourceModel ) return ident == "" && !path.StartsWith( "mount://" ) && PicassoAdminModelRule.IsModelPath( path );
		return false;
	}

	/// <summary>Clears the model fields.</summary>
	public void ClearModel()
	{
		ModelSource = "";
		ModelIdent = "";
		ModelPath = "";
		ModelKind = "";
		ModelTitle = "";
	}
}
