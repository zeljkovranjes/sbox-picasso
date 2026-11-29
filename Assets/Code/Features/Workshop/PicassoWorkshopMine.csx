/// <summary>
/// The Workshop's Mine tab, owned by <see cref="PicassoWorkshopPage"/>, in folding sections: what you published here
/// (cards, unpublished and held ones too), the outfits kept for this character (keep what you wear now, wear, publish,
/// forget), your effects (publish as an effect or for weapons), your weapon skins, cosmetic skins and finishes
/// (publish), and, while the server links computers, your linked computers (how many wait, and the way to them).
/// Publishing opens the wizard on that thing; while the workshop is offline every publish icon is off with
/// the reason, and the rest (keep, wear, delete) works as ever.
/// </summary>
public sealed class PicassoWorkshopMine
{
	PicassoWorkshopPage _page;
	PicassoWorkshopSystem _workshop;
	PicassoOutfitSystem _outfits;
	PicassoEffectsSystem _effects;
	PicassoWorkshopApply _apply;
	Sandbox.UI.Panel _list;
	int _left;
	bool _more;

	public PicassoWorkshopMine( PicassoWorkshopPage page, PicassoWorkshopSystem workshop, PicassoOutfitSystem outfits, PicassoEffectsSystem effects )
	{
		_page = page;
		_workshop = workshop;
		_outfits = outfits;
		_effects = effects;
		_apply = workshop.Apply;
	}

	/// <summary>
	/// Fills <paramref name="list"/> with the tab's sections, at most <paramref name="most"/> published cards (the page
	/// loads more as you scroll near the end); true when there are more.
	/// </summary>
	public bool Show( Sandbox.UI.Panel list, int most )
	{
		_list = list;
		_left = most;
		_more = false;
		if ( !_workshop.Online ) Note( list, _workshop.OfflineReason + ": publishing waits until it's back. Everything of yours below still works." );
		ShowPublished();
		ShowOutfits();
		ShowEffects();
		ShowSkins( "Weapon skins", PicassoShareRules.SkinKind, _apply.WeaponsUnavailable, _apply.SkinnedWeapons() );
		ShowSkins( "Cosmetic skins", PicassoShareRules.CosmeticSkinKind, _apply.CosmeticsUnavailable, _apply.SkinnedCosmetics() );
		ShowFinishes();
		ShowComputers();
		return _more;
	}

	// Everything you published here, unpublished and held ones too, each opening its item page
	void ShowPublished()
	{
		var query = new PicassoShareQuery();
		query.Author = _workshop.Me;
		query.WithUnlisted = true;
		var found = _workshop.Find( query );
		var section = Section( "Published by you", found.Count, true );
		if ( found.Count == 0 )
		{
			Note( section, _workshop.Online ? "Nothing yet: publish one of your things below, or press Publish." : "Nothing heard yet: your shares show here once the workshop is back." );
			return;
		}
		var grid = section.AddChild<Sandbox.UI.Panel>( "ws-grid" );
		foreach ( var share in found )
		{
			if ( _left <= 0 )
			{
				_more = true;
				return;
			}
			_left--;
			_page.Card( grid, share );
		}
	}

	void ShowOutfits()
	{
		var kept = _outfits.Outfits;
		var section = Section( "Outfits for this character", kept.Count, true );
		var keep = section.AddChild<Sandbox.UI.Panel>( "mine-row" );
		var text = keep.AddChild<Sandbox.UI.Panel>( "mine-text" );
		text.AddChild( new Sandbox.UI.Label( "What you wear now" ) ).AddClass( "mine-name" );
		text.AddChild( new Sandbox.UI.Label( "Look, cosmetics, effects and paint" ) ).AddClass( "mine-note" );
		var actions = keep.AddChild<Sandbox.UI.Panel>( "mine-actions" );
		System.Action keepNow = KeepNow;
		actions.AddChild( new PicassoIconButton( "save", "Keep it as an outfit", "", keepNow ) ).SetEnabled( _outfits.CanKeep, "This character keeps 40 outfits at most" );
		System.Action publishNow = () => _page.OpenPublish( PicassoShareRules.OutfitKind, "now" );
		Publish( actions, "upload", "Publish it", publishNow );

		for ( int i = 0; i < kept.Count; i++ )
		{
			var index = i;
			var outfit = kept[i];
			var row = Row( section, outfit.Name, PicassoWorkshopCard.Age( outfit.Created ) );
			System.Action wear = () =>
			{
				_outfits.Wear( _outfits.Outfits[index] );
				_workshop.Tell( "Wearing “" + outfit.Name + "”." );
			};
			row.AddChild( new PicassoIconButton( "check", "Wear it", "", wear ) );
			System.Action publish = () => _page.OpenPublish( PicassoShareRules.OutfitKind, "kept:" + index );
			Publish( row, "upload", "Publish it", publish );
			System.Action forget = () =>
			{
				System.Action sure = () =>
				{
					_outfits.Delete( index );
					_page.ShowAgain();
				};
				PicassoModal.Confirm( _page, "Delete “" + outfit.Name + "”?", "This outfit leaves this character for good. What you wear now stays.", "Delete", sure );
			};
			row.AddChild( new PicassoIconButton( "delete", "Delete it", "", forget ) );
		}
	}

	// Your effects (every character's: effects are for anyone), each to publish as an effect or for weapons
	void ShowEffects()
	{
		var section = Section( "Effects", _effects.EffectCount, false );
		if ( _effects.EffectCount == 0 ) Note( section, "No effects yet. Make one in Effects." );
		for ( int i = 0; i < _effects.EffectCount; i++ )
		{
			var index = i;
			var part = _effects.EffectPart( i );
			var row = Row( section, _effects.EffectName( i ), part == "" ? "Any part" : part );
			System.Action publish = () => _page.OpenPublish( PicassoShareRules.EffectKind, index.ToString() );
			Publish( row, "upload", "Publish as an effect", publish );
			System.Action forWeapons = () => _page.OpenPublish( PicassoShareRules.WeaponEffectKind, index.ToString() );
			Publish( row, "weapon", "Publish for weapons", forWeapons );
		}
	}

	void ShowSkins( string title, string kind, string none, List<string> targets )
	{
		var count = 0;
		foreach ( var target in targets ) count += _apply.SkinCount( target );
		var section = Section( title, count, false );
		if ( count == 0 )
		{
			Note( section, none );
			return;
		}
		foreach ( var target in targets )
		{
			var key = target;
			for ( int i = 0; i < _apply.SkinCount( key ); i++ )
			{
				var choice = key + "|" + i;
				var row = Row( section, _apply.SkinName( key, i ), _apply.TargetName( key ) );
				System.Action publish = () => _page.OpenPublish( kind, choice );
				Publish( row, "upload", "Publish it", publish );
			}
		}
	}

	void ShowFinishes()
	{
		var count = _apply.HasWeapons ? _apply.FinishCount() : 0;
		var section = Section( "Finishes", count, false );
		if ( count == 0 ) Note( section, _apply.FinishesUnavailable );
		for ( int i = 0; i < count; i++ )
		{
			var choice = i.ToString();
			var row = Row( section, _apply.FinishName( i ), "" );
			System.Action publish = () => _page.OpenPublish( PicassoShareRules.FinishKind, choice );
			Publish( row, "upload", "Publish it", publish );
		}
	}

	// Your workshop account's computers, while the server asks to approve a new one (else there's nothing to do there)
	void ShowComputers()
	{
		if ( !_workshop.CloudLinking ) return;
		var waiting = _workshop.CloudPendingDevices;
		var section = Section( "Linked computers", waiting, waiting > 0 );
		var row = Row( section, "Your linked computers", waiting > 0 ? waiting + " waiting for approval" : "Every computer you play on, and new ones to approve" );
		System.Action open = _page.OpenDevices;
		var button = row.AddChild( new PicassoButton( "Open", "secondary", open ) );
		button.SetEnabled( _workshop.Online, _workshop.OfflineReason );
	}

	void KeepNow()
	{
		var outfit = _outfits.Keep( "Outfit " + (_outfits.Outfits.Count + 1) );
		_workshop.Tell( outfit is null ? "No more outfits can be kept for this character." : "Kept “" + outfit.Name + "”." );
		_page.ShowAgain();
	}

	// A folding section with its count (open or folded as you left it); returns where its rows go
	Sandbox.UI.Panel Section( string title, int count, bool open )
	{
		var section = _list.AddChild( new PicassoPropertySection( title, open ) );
		return section.Content;
	}

	// A row with a name and a note; returns where its icon buttons go
	static Sandbox.UI.Panel Row( Sandbox.UI.Panel parent, string name, string note )
	{
		var row = parent.AddChild<Sandbox.UI.Panel>( "mine-row" );
		var text = row.AddChild<Sandbox.UI.Panel>( "mine-text" );
		var label = text.AddChild( new Sandbox.UI.Label( name ) );
		// Cut with an ellipsis when long: PicassoTooltip shows the whole on hover
		label.AddClass( "mine-name" );
		if ( note != "" ) text.AddChild( new Sandbox.UI.Label( note ) ).AddClass( "mine-note" );
		return row.AddChild<Sandbox.UI.Panel>( "mine-actions" );
	}

	static void Note( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "ws-note" );

	// A publish icon: off with the reason while the workshop is offline
	void Publish( Sandbox.UI.Panel parent, string icon, string name, System.Action action )
	{
		var button = parent.AddChild( new PicassoIconButton( icon, name, "", action ) );
		button.SetEnabled( _workshop.Online, _workshop.OfflineReason );
	}
}
