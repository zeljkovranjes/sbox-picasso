/// <summary>
/// A <see cref="PicassoUserPicker"/> fed by the cloud workshop's staff autocomplete
/// (<see cref="PicassoWorkshopSystem.UsersSuggest"/>): asks for the typed prefix, and hands the picker the answer once
/// its version moves (nothing is made on other frames). Used to find a user, to grant a moderator and to message
/// someone.
/// </summary>
public sealed class PicassoModerationUserField : Sandbox.UI.Panel
{
	PicassoWorkshopSystem _workshop;
	int _seen = -1;

	public PicassoUserPicker Picker { get; private set; }

	public PicassoModerationUserField( PicassoWorkshopSystem workshop, string placeholder )
	{
		_workshop = workshop;
		AddClass( "mod-user-field" );
		Picker = AddChild( new PicassoUserPicker( placeholder ) );
		System.Action<string> asked = prefix =>
		{
			if ( _workshop is not null ) _workshop.UsersSuggest( prefix );
		};
		Picker.Asked = asked;
		if ( _workshop is not null ) _seen = _workshop.SuggestionsVersion;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _workshop is null || _workshop.SuggestionsVersion == _seen ) return;
		_seen = _workshop.SuggestionsVersion;
		var users = new List<PicassoUserSuggestion>();
		foreach ( var hit in _workshop.Suggestions )
		{
			var user = new PicassoUserSuggestion();
			user.SteamId = hit.SteamId;
			user.Name = hit.Name;
			user.Avatar = hit.Avatar;
			user.Role = hit.Role;
			users.Add( user );
		}
		Picker.Show( _workshop.SuggestionsFor, users, _workshop.SuggestionsError ?? "" );
	}
}
