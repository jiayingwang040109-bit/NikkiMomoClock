using System.Text.Json;
using Microsoft.Maui.Layouts;

namespace LittleDeliveryFocus;

public partial class FocusPage : ContentPage, IQueryAttributable
{
	private readonly IDispatcherTimer _timer;
	private DeliveryFocusSession? _session;
	private bool _historySaved;
	private double _trackProgress;

	public FocusPage()
	{
		InitializeComponent();
		_timer = Dispatcher.CreateTimer();
		_timer.Interval = TimeSpan.FromMilliseconds(250);
		_timer.Tick += OnTimerTick;
		EventTrack.SizeChanged += (_, _) => UpdateTrackPosition();
		ApplyTheme(Preferences.Default.Get("NightTheme", false));
	}

	private void ApplyTheme(bool isNight)
	{
		var textColor = isNight ? Colors.Black : Colors.White;
		BackgroundColor = Color.FromArgb("#F6BCC0");
		foreach (var label in LogicalLabels(this))
		{
			label.TextColor = textColor;
		}
		StateButton.TextColor = isNight ? Colors.Black : Colors.White;
	}

	private static IEnumerable<Label> LogicalLabels(Element element)
	{
		foreach (var child in element.LogicalChildren)
		{
			if (child is Label label)
			{
				yield return label;
			}
			foreach (var nested in LogicalLabels(child))
			{
				yield return nested;
			}
		}
	}

	private void UpdateTrackPosition()
	{
		if (EventTrack.Width <= 118)
		{
			return;
		}
		var availableWidth = EventTrack.Width - 72 - TrackImageFrame.Width;
		TrackImageFrame.Margin = new Thickness(36 + availableWidth * _trackProgress, 0, 0, 0);
	}

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (!query.TryGetValue("Session", out var value) || value is not DeliveryFocusSession session)
		{
			throw new InvalidOperationException("无法打开专注页面：专注任务信息缺失。");
		}

		if (_session is not null)
		{
			_session.Changed -= OnSessionChanged;
		}
		_session = session;
		_historySaved = false;
		_session.Changed += OnSessionChanged;
		EventTitleLabel.Text = _session.EventTitle;
		OnSessionChanged(_session, EventArgs.Empty);
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (_session is null)
		{
			throw new InvalidOperationException("无法打开专注页面：专注任务尚未载入。");
		}
		if (!_session.IsCompleted)
		{
			_session.Start();
			_timer.Start();
		}
	}

	protected override void OnDisappearing()
	{
		_timer.Stop();
		_session?.Pause();
		base.OnDisappearing();
	}

	private async void OnBackClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync("..");
	}

	private void OnStartClicked(object? sender, EventArgs e)
	{
		if (_session is null)
		{
			return;
		}
		if (_session.IsCompleted)
		{
			_session.Reset();
			PetalOverlay.IsVisible = false;
			_timer.Start();
			return;
		}

		if (_session.IsRunning)
		{
			_session.Pause();
			_timer.Stop();
		}
		else
		{
			_session.Start();
			if (_session.IsRunning)
			{
				_timer.Start();
			}
		}
	}

	private void OnTimerTick(object? sender, EventArgs e)
	{
		_session?.Tick();
	}

	private async void OnSessionChanged(object? sender, EventArgs e)
	{
		if (_session is null)
		{
			return;
		}

		var remaining = TimeSpan.FromSeconds(_session.IsResting
			? _session.RestRemainingSeconds
			: _session.RemainingSeconds);
		ClockLabel.Text = remaining.TotalHours >= 1
			? $"{(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}"
			: $"{remaining.Minutes:00}:{remaining.Seconds:00}";
		TaskProgress.Progress = Math.Clamp(_session.Progress, 0, 1);
		_trackProgress = Math.Clamp(_session.Progress, 0, 1);
		ProgressLine.Progress = _trackProgress;
		UpdateTrackPosition();

		if (_session.IsCompleted)
		{
			StateImage.Source = _session.CompletionImage;
			MessageLabel.Text = "太棒啦，我们完成了";
			StateLabel.Text = "暖喵认可了你的努力";
			StateButton.Text = "再来一次";
			_timer.Stop();
			if (!_historySaved)
			{
				_historySaved = true;
				SaveHistory(_session);
				await StartPetalCelebration();
			}
		}
		else if (_session.IsResting)
		{
			StateImage.Source = _session.RestImage;
			MessageLabel.Text = "闭上眼睛，一起听歌吧";
			StateLabel.Text = "休息中 · 专注进度暂停";
			StateButton.Text = _session.IsRunning ? "暂停休息" : "继续休息";
		}
		else
		{
			StateImage.Source = _session.EventImage;
			MessageLabel.Text = _session.EventTitle switch
			{
				"努力学习" => "快和暖暖一起去上课吧",
				"努力工作" => "要努力工作呀",
				"认真锻炼" => "学习之余也不要忘记锻炼呀",
				"暖喵送货" => "暖喵送货中",
				"一起兜风" => "上车！暖学长带你兜风",
				_ => "和暖暖一起努力！拿下镇店之宝！"
			};
			StateLabel.Text = _session.IsRunning ? "正在专注" : "专注已暂停";
			StateButton.Text = _session.IsRunning ? "暂停专注" : "继续专注";
		}
	}

	private async Task StartPetalCelebration()
	{
		PetalOverlay.Children.Clear();
		PetalOverlay.IsVisible = true;
		var random = Random.Shared;
		for (var i = 0; i < 18; i++)
		{
			var petal = new Label
			{
				Text = i % 2 == 0 ? "❀" : "✿",
				FontSize = random.Next(18, 32),
				Opacity = 0.9
			};
			AbsoluteLayout.SetLayoutBounds(petal, new Rect(random.NextDouble(), -0.1, 36, 36));
			AbsoluteLayout.SetLayoutFlags(petal, AbsoluteLayoutFlags.PositionProportional);
			PetalOverlay.Children.Add(petal);
			var distance = 1.15 + random.NextDouble() * 0.25;
			_ = petal.TranslateToAsync(random.Next(-40, 41), 900 * distance, (uint)(2600 + i * 70),
				Easing.SinIn);
		}
		await Task.Delay(400);
	}

	private static void SaveHistory(DeliveryFocusSession session)
	{
		var json = Preferences.Default.Get("FocusHistory", "");
		var entries = new List<SessionHistoryEntry>();
		if (!string.IsNullOrWhiteSpace(json))
		{
			try
			{
				entries = JsonSerializer.Deserialize<List<SessionHistoryEntry>>(json) ?? [];
			}
			catch
			{
				entries = [];
			}
		}

		if (!entries.Any(x => x.EventTitle == session.EventTitle &&
		                      x.DurationSeconds == session.DurationSeconds &&
		                      (DateTimeOffset.Now - x.CompletedAt).TotalMinutes < 2))
		{
			entries.Insert(0, new SessionHistoryEntry
			{
				EventTitle = session.EventTitle,
				EventImage = session.CompletionImage,
				CompletedAt = DateTimeOffset.Now,
				DurationSeconds = session.DurationSeconds
			});
			Preferences.Default.Set("FocusHistory", JsonSerializer.Serialize(entries));
		}
	}
}
