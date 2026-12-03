/// <summary>
/// Slider rows for body dials (<see cref="PicassoBodyDial"/>), in the Body dock and in a part's panel: each shows the
/// size as a percent of the model's own (100% at rest, double-click resets), writes your look as it drags and saves
/// once it settles. Changes made elsewhere (a handle dragged on the body, a preset, the other panel) show on the
/// sliders at the next <see cref="Sync"/>.
/// </summary>
public sealed class PicassoBodyDialRows
{
	PicassoLookSystem _looks;
	List<PicassoBodyDial> _dials = new List<PicassoBodyDial>();
	List<PicassoSlider> _sliders = new List<PicassoSlider>();
	// The amount each slider last showed or wrote
	List<float> _seen = new List<float>();

	public PicassoBodyDialRows( PicassoLookSystem looks )
	{
		_looks = looks;
	}

	/// <summary>Adds <paramref name="dial"/>'s row to <paramref name="section"/>.</summary>
	public PicassoPropertyRow Add( PicassoPropertySection section, PicassoBodyDial dial )
	{
		var row = section.Add( new PicassoPropertyRow( dial.Label, "body" ) );
		var slider = row.AddSlider();
		slider.Min = (1f - dial.Reach) * 100f;
		slider.Max = (1f + dial.Reach) * 100f;
		slider.Default = 100f;
		slider.Decimals = 0;
		slider.Unit = "%";
		var amount = _looks.Look.BodyAmount( dial.Name );
		slider.Set( dial.Factor( amount ) * 100f, false );

		var index = _sliders.Count;
		_dials.Add( dial );
		_sliders.Add( slider );
		_seen.Add( amount );
		System.Action<float> set = percent =>
		{
			var to = (percent / 100f - 1f) / dial.Reach;
			_looks.Look.SetBodyAmount( dial.Name, to );
			_seen[index] = _looks.Look.BodyAmount( dial.Name );
			_looks.SaveSoon();
		};
		slider.Changed = set;
		return row;
	}

	/// <summary>Shows on each slider what your look has now, where something else changed it.</summary>
	public void Sync()
	{
		var look = _looks.Look;
		for ( int i = 0; i < _sliders.Count; i++ )
		{
			var amount = look.BodyAmount( _dials[i].Name );
			if ( amount == _seen[i] ) continue;
			_seen[i] = amount;
			_sliders[i].Set( _dials[i].Factor( amount ) * 100f, false );
		}
	}
}
