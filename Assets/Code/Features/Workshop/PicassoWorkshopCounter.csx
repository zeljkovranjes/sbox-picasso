/// <summary>A live count of a name's and a description's characters against their limits ("Name 12/32 · Description 40/160").</summary>
public sealed class PicassoWorkshopCounter : Sandbox.UI.Label
{
	Sandbox.UI.TextEntry _name;
	Sandbox.UI.TextEntry _description;
	int _nameMost;
	int _descriptionMost;
	int _nameShown = -1;
	int _descriptionShown = -1;

	public PicassoWorkshopCounter( Sandbox.UI.TextEntry name, Sandbox.UI.TextEntry description, int nameMost, int descriptionMost )
	{
		_name = name;
		_description = description;
		_nameMost = nameMost;
		_descriptionMost = descriptionMost;
		AddClass( "counter" );
	}

	public override void Tick()
	{
		base.Tick();
		var name = (_name.Text ?? "").Length;
		var description = (_description.Text ?? "").Length;
		if ( name == _nameShown && description == _descriptionShown ) return;
		_nameShown = name;
		_descriptionShown = description;
		Text = "Name " + name + "/" + _nameMost + " · Description " + description + "/" + _descriptionMost;
		SetClass( "over", name > _nameMost || description > _descriptionMost );
	}
}
