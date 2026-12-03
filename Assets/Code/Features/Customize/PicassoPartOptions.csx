/// <summary>
/// What a part's panel can edit on the player's current model, read from the model itself so any player model
/// works: its body groups with two or more looks that show the part (each in the panel of the part that owns it, see
/// <see cref="PicassoCalloutParts.OwnerOf"/>; a choice that hides a part is never offered, see
/// <see cref="PicassoBodyChoices"/>), its skins, and its face morphs. A part with none of these has nothing to
/// adjust, and its callout is dimmed.
/// </summary>
public sealed class PicassoPartOptions
{
	PicassoCalloutParts _parts;
	PicassoFaceSliders _faces = new PicassoFaceSliders();
	PicassoBodyChoices _choices = new PicassoBodyChoices();

	public PicassoPartOptions( PicassoCalloutParts parts )
	{
		_parts = parts;
	}

	/// <summary>
	/// Parts the worn model shows no callout for (none of their points): the body groups they would own go to the part
	/// that takes the rest (the Torso), so every group stays in reach.
	/// </summary>
	public List<string> Absent { get; private set; } = new List<string>();

	/// <summary>Which body-group choices may be offered: never one that hides its part.</summary>
	public PicassoBodyChoices Choices => _choices;

	/// <summary>The names of the model's body groups the part edits, in the model's order.</summary>
	public List<string> BodyGroups( PicassoCalloutPart part, Model model )
	{
		var groups = new List<string>();
		foreach ( var group in model.BodyParts )
		{
			// Its looks, and None when it has a choice hiding the part: two of those make something to pick
			var looks = 0;
			var none = 0;
			foreach ( var choice in group.Choices )
			{
				if ( _choices.Shows( choice.Name ) ) looks++;
				else none = 1;
			}

			if ( looks + none >= 2 && Owner( group.Name ) == part.Name ) groups.Add( group.Name );
		}
		return groups;
	}

	// The part whose panel holds a group: its own, or the one taking the rest when its own has no callout here
	string Owner( string group )
	{
		var owner = _parts.OwnerOf( group );
		if ( !Absent.Contains( owner ) ) return owner;
		foreach ( var part in _parts.All )
			if ( part.TakesOtherGroups ) return part.Name;
		return owner;
	}

	/// <summary>Whether the part shows the skin tone, and the model has more than one.</summary>
	public bool HasSkin( PicassoCalloutPart part, Model model ) => part.EditsSkin && model.MaterialGroupCount >= 2;

	/// <summary>The part's face sliders on this body: none unless the part edits the face and the model has morphs.</summary>
	public List<PicassoFaceSlider> Face( PicassoCalloutPart part, SkinnedModelRenderer body )
	{
		var names = part.EditsFace ? body.Morphs.Names : null;
		return names is null ? new List<PicassoFaceSlider>() : _faces.For( names );
	}

	/// <summary>Whether the part has anything to adjust on this body.</summary>
	public bool Editable( PicassoCalloutPart part, SkinnedModelRenderer body )
	{
		var model = body.Model;
		if ( part.EditsEyes ) return PicassoEyesView.Supports( body );
		return part.Paint != "" || BodyGroups( part, model ).Count > 0 || HasSkin( part, model ) || Face( part, body ).Count > 0;
	}

	/// <summary>The face slider grouping, for its region order.</summary>
	public PicassoFaceSliders Faces => _faces;
}
