using System.Text.Json;

namespace LittleDeliveryFocus;

public partial class HistoryPage : ContentPage
{
	private enum HistoryPeriod { Day, Week, Month }
	private HistoryPeriod _period = HistoryPeriod.Day;
	private readonly List<SessionHistoryEntry> _entries = [];

	public HistoryPage()
	{
		InitializeComponent();
		LoadEntries();
		UpdatePeriod();
	}

	private void LoadEntries()
	{
		_entries.Clear();
		var json = Preferences.Default.Get("FocusHistory", "");
		if (!string.IsNullOrWhiteSpace(json))
		{
			try
			{
				var saved = JsonSerializer.Deserialize<List<SessionHistoryEntry>>(json);
				if (saved is not null)
				{
					_entries.AddRange(saved);
				}
			}
			catch
			{
				_entries.Clear();
			}
		}
	}

	private async void OnBackClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync("..");
	}

	private void OnDayClicked(object? sender, EventArgs e)
	{
		_period = HistoryPeriod.Day;
		UpdatePeriod();
	}

	private void OnWeekClicked(object? sender, EventArgs e)
	{
		_period = HistoryPeriod.Week;
		UpdatePeriod();
	}

	private void OnMonthClicked(object? sender, EventArgs e)
	{
		_period = HistoryPeriod.Month;
		UpdatePeriod();
	}

	private void UpdatePeriod()
	{
		var now = DateTimeOffset.Now;
		IEnumerable<SessionHistoryEntry> filtered = _period switch
		{
			HistoryPeriod.Week => _entries.Where(x => x.CompletedAt.ToLocalTime().Date >= now.Date.AddDays(-6)),
			HistoryPeriod.Month => _entries.Where(x =>
				x.CompletedAt.Year == now.Year && x.CompletedAt.Month == now.Month),
			_ => _entries.Where(x => x.CompletedAt.ToLocalTime().Date == now.Date)
		};

		var list = filtered.OrderByDescending(x => x.CompletedAt).ToList();
		HistoryCollection.ItemsSource = list;
		TotalCount.Text = list.Count.ToString();
		TotalMinutes.Text = ((list.Sum(x => x.DurationSeconds) + 59) / 60).ToString();
		PeriodLabel.Text = _period switch
		{
			HistoryPeriod.Week => "近7天",
			HistoryPeriod.Month => "本月",
			_ => "今天"
		};

		var active = Color.FromArgb("#FFFFFF");
		var inactive = Color.FromArgb("#FBD5D8");
		DayButton.BackgroundColor = _period == HistoryPeriod.Day ? active : inactive;
		WeekButton.BackgroundColor = _period == HistoryPeriod.Week ? active : inactive;
		MonthButton.BackgroundColor = _period == HistoryPeriod.Month ? active : inactive;
	}
}
