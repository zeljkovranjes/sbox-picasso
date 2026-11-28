/// <summary>
/// Engine-free checks of <see cref="PicassoAvatarClothes"/>: garment names and clothing paths, adoption (new items
/// added once, taken-off ones not), the caps counted apart, normalizing (one avatar entry per key, put-back keys leave
/// the taken-off list, sorted), dropping items a changed avatar no longer has (edited ones kept as yours) and which body
/// groups only taken-off items hide. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAvatarClothesTests
{
	const string Shirt = "models/citizen_clothes/shirt/chef_shirt/chef_shirt.clothing";
	const string Shoes = "models/citizen_clothes/shoes/trainers/trainers.clothing";
	const string Shades = "models/cosmetics/bugulma/teashade_sunglasses/black_teashade.clothing";

	public static List<string> Run()
	{
		var failures = new List<string>();

		if ( PicassoAvatarClothes.NameOf( "Clothing - black_teashade" ) != "black_teashade" ) failures.Add( "A garment's name wasn't read" );
		if ( PicassoAvatarClothes.NameOf( "Picasso cosmetic: Beanie" ) != "" ) failures.Add( "Picasso's own object was taken for a garment" );
		if ( PicassoAvatarClothes.ClothingPathFor( "models/cosmetics/bugulma/teashade_sunglasses/models/black_teashade_m_human.vmdl", "black_teashade" ) != Shades )
			failures.Add( "A workshop garment's clothing path wasn't found beside its models folder" );
		if ( PicassoAvatarClothes.ClothingPathFor( "models/citizen_clothes/underwear/y_front_pants/Models/y_front_pants_m_human.vmdl", "y_front_pants_white" ) != "models/citizen_clothes/underwear/y_front_pants/y_front_pants_white.clothing" )
			failures.Add( "A colour variant's clothing path (by its name, any case of models) was wrong" );
		if ( PicassoAvatarClothes.ClothingBesideModel( "models/citizen_clothes/vest/tactical_vest/models/tactical_vest_army_m_human.vmdl", "tactical_vest_army" ) != "models/citizen_clothes/vest/tactical_vest/models/tactical_vest_army.clothing" )
			failures.Add( "Clothing kept in its models folder wasn't found" );
		if ( PicassoAvatarClothes.ClothingPathFor( "hat.vmdl", "hat" ) != "" ) failures.Add( "A model without a folder gave a path" );

		// Adoption: each new key once, in order; a taken-off one stays off; the avatar cap holds
		var cosmetics = new PicassoCosmetics();
		var mine = new PicassoCosmetic();
		mine.Item = "models/citizen_clothes/hat/beanie/beanie.clothing";
		cosmetics.Worn.Add( mine );
		cosmetics.Removed.Add( Shoes );
		var keys = new List<string> { Shirt, Shoes, Shades };
		if ( !PicassoAvatarClothes.Adopt( cosmetics, keys, 24 ) ) failures.Add( "New avatar items weren't adopted" );
		if ( cosmetics.Worn.Count != 3 || !cosmetics.Worn[1].Avatar || cosmetics.Worn[1].Item != Shirt || cosmetics.Worn[2].Item != Shades )
			failures.Add( "Adopted items aren't the avatar's, in order, without the one taken off" );
		if ( PicassoAvatarClothes.Adopt( cosmetics, keys, 24 ) ) failures.Add( "Adopting again added items" );
		if ( PicassoAvatarClothes.AvatarCount( cosmetics.Worn ) != 2 || PicassoAvatarClothes.OwnCount( cosmetics.Worn ) != 1 ) failures.Add( "Avatar and own counts are wrong" );
		var capped = new PicassoCosmetics();
		PicassoAvatarClothes.Adopt( capped, keys, 1 );
		if ( capped.Worn.Count != 1 ) failures.Add( "The avatar cap wasn't held" );

		// Trim: the caps are counted apart
		var many = new List<PicassoCosmetic>();
		for ( int i = 0; i < 10; i++ ) many.Add( Item( "own" + i, false ) );
		for ( int i = 0; i < 3; i++ ) many.Add( Item( "avatar" + i, true ) );
		PicassoAvatarClothes.Trim( many, 8, 2 );
		if ( PicassoAvatarClothes.OwnCount( many ) != 8 || PicassoAvatarClothes.AvatarCount( many ) != 2 ) failures.Add( "Trim didn't keep 8 own and 2 avatar items" );

		// Normalize: a duplicate of an avatar item is yours; a key worn again leaves the taken-off list; sorted, unique
		var tidy = new PicassoCosmetics();
		tidy.Worn.Add( Item( Shirt, true ) );
		tidy.Worn.Add( Item( Shirt, true ) );
		tidy.Removed.Add( Shoes );
		tidy.Removed.Add( Shirt );
		tidy.Removed.Add( Shades );
		tidy.Removed.Add( Shoes );
		PicassoAvatarClothes.Normalize( tidy, 64 );
		if ( !tidy.Worn[0].Avatar || tidy.Worn[1].Avatar ) failures.Add( "A duplicate avatar entry stayed the avatar's" );
		if ( tidy.Removed.Count != 2 || tidy.Removed[0] != Shoes || tidy.Removed[1] != Shades ) failures.Add( "Taken-off keys weren't unique, sorted and without the worn one: " + string.Join( ",", tidy.Removed ) );
		if ( PicassoAvatarClothes.Normalize( tidy, 64 ) ) failures.Add( "Normalizing again changed something" );
		var old = new PicassoCosmetics();
		old.Removed = null;
		PicassoAvatarClothes.Normalize( old, 64 );
		if ( old.Removed is null ) failures.Add( "A file without a taken-off list wasn't given one" );

		// Drop: an avatar that changed lets go of unedited items it no longer has; an edited one stays, as yours
		var drop = new PicassoCosmetics();
		drop.Worn.Add( Item( Shirt, true ) );
		var moved = Item( Shades, true );
		moved.Up = 0.5f;
		drop.Worn.Add( moved );
		drop.Worn.Add( Item( Shoes, true ) );
		drop.Worn.Add( Item( "models/citizen_clothes/hat/beanie/beanie.clothing", false ) );
		if ( !PicassoAvatarClothes.Drop( drop, new List<string> { Shoes } ) ) failures.Add( "Nothing was dropped" );
		if ( drop.Worn.Count != 3 || drop.Worn[0].Item != Shades || drop.Worn[0].Avatar || !drop.Worn[1].Avatar ) failures.Add( "Drop didn't keep the edited item as yours and the one still on the avatar" );
		if ( !PicassoAvatarClothes.IsEdited( moved ) || PicassoAvatarClothes.IsEdited( Item( Shirt, true ) ) ) failures.Add( "IsEdited is wrong" );

		// Body groups: only those every hiding item of is taken off show, never the head
		var hides = new List<int> { 2, 16, 4 | 1, 16 };
		if ( PicassoAvatarClothes.Uncovered( hides, new List<bool> { true, false, true, false } ) != (2 | 4) ) failures.Add( "Groups only taken-off items hide weren't uncovered (or the head was)" );
		if ( PicassoAvatarClothes.Uncovered( hides, new List<bool> { false, true, false, false } ) != 0 ) failures.Add( "Feet were uncovered though other shoes hide them" );
		return failures;
	}

	static PicassoCosmetic Item( string path, bool avatar )
	{
		var cosmetic = new PicassoCosmetic();
		cosmetic.Item = path;
		cosmetic.Avatar = avatar;
		return cosmetic;
	}
}
