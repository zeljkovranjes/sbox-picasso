/// <summary>
/// The Effects page's "Shaders" part of the folded "Advanced" section for the open effect, under its own sub-heading
/// (its rows join that section's): a row for each sprite and trail layer its script makes
/// (by the layer's name), each with a dropdown of Default (the standard particle sprite, what effects always used)
/// and Picasso's ten stock shaders by short name, and a preview picture of the picked one (its summary as tooltip).
/// No code needed, yet the code is the truth: picking writes the layer's <c>layer.Shader = Shader.X;</c> line into
/// the script (<see cref="PicassoFxShaderPicks"/>; Default takes it out), so the choice saves, travels and publishes
/// with the effect; a worn effect restarts with it, one not worn shows on you as a preview. A layer whose shader the
/// code sets some other way says so and leaves it to the code.
/// </summary>
public sealed class PicassoEffectsShaders : Sandbox.UI.Panel
{
	PicassoEffectsSystem _effects;
	PicassoCodeEditor _editor;
	PicassoPropertySection _section;
	Sandbox.UI.Label _none;

	string _id = "";
	string _shownSource;
	string _shownLayers;
	bool _filling;
	bool _previewing;
	List<PicassoFxShaderPick> _picks = new List<PicassoFxShaderPick>();
	List<PicassoDropdown> _dropdowns = new List<PicassoDropdown>();
	List<Sandbox.UI.Panel> _previews = new List<Sandbox.UI.Panel>();
	List<PicassoPropertyRow> _rows = new List<PicassoPropertyRow>();

	public PicassoEffectsShaders( PicassoEffectsSystem effects, PicassoCodeEditor editor, PicassoPropertySection section )
	{
		_effects = effects;
		_editor = editor;
		_section = section;
		AddClass( "fx-shaders" );
		AddChild( new Sandbox.UI.Label( "Shaders" ) ).AddClass( "fx-subhead" );
		_none = AddChild( new Sandbox.UI.Label( "Its code makes no sprites or trails to shade." ) );
		_none.AddClass( "plays-note" );
	}

	/// <summary>Shows the picker for library effect <paramref name="id"/> ("" for none: hidden, its preview stopped).</summary>
	public void Use( string id )
	{
		id = id ?? "";
		SetClass( "hidden", id == "" );
		if ( id == _id ) return;
		if ( _previewing )
		{
			_effects.StopPreview();
			_previewing = false;
		}
		_id = id;
		_shownSource = null;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _id == "" ) return;
		var index = _effects.Library.IndexOf( _id );
		if ( index < 0 ) return;
		var source = _effects.EffectSource( index );
		if ( source != _shownSource ) Fill( source );
	}

	// The rows follow the script: rebuilt when its layers change, set from it every time it changes
	void Fill( string source )
	{
		_shownSource = source;
		_picks = PicassoFxShaderPicks.Read( source );
		var layers = "";
		foreach ( var pick in _picks ) layers += pick.Kind + " " + pick.Layer + "\n";
		if ( layers != _shownLayers )
		{
			_shownLayers = layers;
			Build();
		}

		_filling = true;
		for ( int i = 0; i < _picks.Count; i++ )
		{
			var pick = _picks[i];
			_dropdowns[i].Set( pick.Shader.ToString(), false );
			_dropdowns[i].SetClass( "hidden", pick.SetInCode );
			Preview( _previews[i], pick.Shader );
			_rows[i].SetHint( pick.SetInCode ? "Set in the code" : PicassoFxShaders.Summary( pick.Shader ) );
		}
		_filling = false;
	}

	void Build()
	{
		foreach ( var row in _rows )
		{
			_section.Rows.Remove( row );
			row.Delete();
		}
		_rows.Clear();
		_dropdowns.Clear();
		_previews.Clear();
		_none.SetClass( "hidden", _picks.Count > 0 );

		foreach ( var pick in _picks )
		{
			var layer = pick.Layer;
			var row = AddChild( new PicassoPropertyRow( layer, "fx-shader" ) );
			_section.Rows.Add( row );
			row.Tooltip = $"{layer} ({pick.Kind.ToLowerInvariant()} layer)";
			var preview = new Sandbox.UI.Panel();
			preview.AddClass( "fx-shader-preview" );
			preview.TooltipClass = "picasso-tooltip";
			row.AddControl( preview );
			var dropdown = row.AddDropdown();
			for ( int id = 0; id < PicassoFxShaders.Count; id++ ) dropdown.Add( id.ToString(), PicassoFxShaders.ShortName( id ) );
			dropdown.Default = PicassoFxShaders.Default.ToString();
			dropdown.Changed = value => Picked( layer, value );
			_rows.Add( row );
			_dropdowns.Add( dropdown );
			_previews.Add( preview );
		}
	}

	static void Preview( Sandbox.UI.Panel preview, int shader )
	{
		preview.Style.SetBackgroundImage( PicassoFxShaders.PreviewOf( shader ) );
		preview.Tooltip = PicassoFxShaders.ShortName( shader ) + ": " + PicassoFxShaders.Summary( shader );
	}

	// Writes the picked shader into the effect's script (through the code editor when it has the effect open)
	void Picked( string layer, string value )
	{
		if ( _filling ) return;
		var shader = -1;
		for ( int id = 0; id < PicassoFxShaders.Count; id++ ) if ( id.ToString() == value ) shader = id;
		if ( shader < 0 ) return;
		var index = _effects.Library.IndexOf( _id );
		if ( index < 0 ) return;

		// The code open on it: what was typed is kept first (the code window doesn't save until asked)
		var editing = _effects.Editing == _id && _editor.IsOpen;
		if ( editing )
		{
			_editor.Save();
			_editor.Close();
		}

		index = _effects.Library.IndexOf( _id );
		var source = _effects.EffectSource( index );
		var written = PicassoFxShaderPicks.Write( source, layer, shader );
		if ( written != source )
		{
			_effects.SetSource( index, written );
			if ( !_effects.IsWorn( index ) )
			{
				_effects.ShowPreview( written );
				_previewing = true;
			}
		}

		if ( editing ) _editor.Open( index );
	}
}
