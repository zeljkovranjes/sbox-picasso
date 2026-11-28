/// <summary>One download asked of a <see cref="PicassoDownloadGate"/>: wait while <see cref="Waiting"/>, download once <see cref="Running"/>, then release it.</summary>
public sealed class PicassoDownloadTicket
{
	public PicassoDownloadTicket( string key, PicassoDownloadState state, string reason )
	{
		Key = key ?? "";
		State = state;
		Reason = reason ?? "";
	}

	/// <summary>What is downloaded (a package ident).</summary>
	public string Key { get; private set; }

	public PicassoDownloadState State { get; set; }

	/// <summary>Why it was refused ("" otherwise).</summary>
	public string Reason { get; private set; }

	public bool Waiting => State == PicassoDownloadState.Waiting;
	public bool Running => State == PicassoDownloadState.Running;
	public bool Refused => State == PicassoDownloadState.Refused;
}
