namespace LittleDeliveryFocus;

public sealed class DeliveryFocusSession(
	int durationSeconds,
	string eventTitle,
	string eventImage,
	string completionImage,
	int restIntervalSeconds,
	int restDurationSeconds,
	string restImage = "rest_1.png")
{
	private DateTimeOffset _endTime;
	private DateTimeOffset _restEndTime;
	private double _elapsedFocusSeconds;

	public event EventHandler? Changed;

	public int DurationSeconds { get; } = durationSeconds;
	public string EventTitle { get; } = eventTitle;
	public string EventImage { get; } = eventImage;
	public string CompletionImage { get; } = completionImage;
	public string RestImage { get; } = restImage;
	public int RestIntervalSeconds { get; } = restIntervalSeconds;
	public int RestDurationSeconds { get; } = restDurationSeconds;
	public int RemainingSeconds { get; private set; } = durationSeconds;
	public int RestRemainingSeconds { get; private set; }
	public bool IsRunning { get; private set; }
	public bool IsResting { get; private set; }
	public bool IsCompleted { get; private set; }
	public double Progress => 1 - (double)RemainingSeconds / DurationSeconds;

	public void Start()
	{
		if (IsRunning || IsCompleted || RemainingSeconds <= 0)
		{
			return;
		}

		if (IsResting)
		{
			_restEndTime = DateTimeOffset.UtcNow.AddSeconds(RestRemainingSeconds);
		}
		else
		{
			_endTime = DateTimeOffset.UtcNow.AddSeconds(RemainingSeconds);
		}
		IsRunning = true;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public void Pause()
	{
		if (!IsRunning)
		{
			return;
		}

		if (IsResting)
		{
			RestRemainingSeconds = Math.Max(0, (int)Math.Ceiling((_restEndTime - DateTimeOffset.UtcNow).TotalSeconds));
		}
		else
		{
			UpdateRemainingTime();
		}
		IsRunning = false;
		IsCompleted = RemainingSeconds == 0;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public void Reset()
	{
		IsRunning = false;
		IsResting = false;
		IsCompleted = false;
		RemainingSeconds = DurationSeconds;
		RestRemainingSeconds = 0;
		_elapsedFocusSeconds = 0;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public void Tick()
	{
		if (!IsRunning)
		{
			return;
		}

		var previousRemainingSeconds = RemainingSeconds;
		var previousRestRemainingSeconds = RestRemainingSeconds;

		if (IsResting)
		{
			RestRemainingSeconds = Math.Max(0, (int)Math.Ceiling((_restEndTime - DateTimeOffset.UtcNow).TotalSeconds));
			if (RestRemainingSeconds == 0)
			{
				IsResting = false;
				_endTime = DateTimeOffset.UtcNow.AddSeconds(RemainingSeconds);
			}
		}
		else
		{
			UpdateRemainingTime();
			_elapsedFocusSeconds += 0.25;

			if (RemainingSeconds == 0)
			{
				IsRunning = false;
				IsCompleted = true;
			}
			else if (RestIntervalSeconds > 0 && _elapsedFocusSeconds >= RestIntervalSeconds)
			{
				_elapsedFocusSeconds = 0;
				IsResting = true;
				RestRemainingSeconds = RestDurationSeconds;
				_restEndTime = DateTimeOffset.UtcNow.AddSeconds(RestRemainingSeconds);
			}
		}

		if (RemainingSeconds != previousRemainingSeconds ||
		    RestRemainingSeconds != previousRestRemainingSeconds ||
		    IsCompleted)
		{
			Changed?.Invoke(this, EventArgs.Empty);
		}
	}

	private void UpdateRemainingTime()
	{
		RemainingSeconds = Math.Max(0, (int)Math.Ceiling((_endTime - DateTimeOffset.UtcNow).TotalSeconds));
	}
}
