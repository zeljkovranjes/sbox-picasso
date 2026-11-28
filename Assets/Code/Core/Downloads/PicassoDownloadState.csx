/// <summary>Where a <see cref="PicassoDownloadTicket"/> stands in its <see cref="PicassoDownloadGate"/>.</summary>
public enum PicassoDownloadState
{
	/// <summary>In the gate's short queue, waiting for a free slot.</summary>
	Waiting,
	/// <summary>Holding a slot: it may download now.</summary>
	Running,
	/// <summary>Finished, or cancelled: its slot is free (it still counts toward the rate limit).</summary>
	Released,
	/// <summary>Never let in (<see cref="PicassoDownloadTicket.Reason"/> says why).</summary>
	Refused,
}
