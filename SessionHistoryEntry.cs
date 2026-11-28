namespace LittleDeliveryFocus;

public sealed class SessionHistoryEntry
{
	public string Id { get; set; } = Guid.NewGuid().ToString("N");
	public string EventTitle { get; set; } = "";
	public string EventImage { get; set; } = "";
	public DateTimeOffset CompletedAt { get; set; }
	public int DurationSeconds { get; set; }

	public string DateText => CompletedAt.ToLocalTime().ToString("yyyy年M月d日");
	public string TimeText => CompletedAt.ToLocalTime().ToString("HH:mm");
}
