using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;

namespace LittleDeliveryFocus;

public partial class MainPage : ContentPage
{
	private readonly List<EventCard> _eventCards = [];
	private readonly EventChoice[] _events =
	[
		new("努力学习", "event5.png", "快和暖暖一起去上课吧"),
		new("努力工作", "event1.png", "要努力工作呀"),
		new("认真锻炼", "event4.png", "学习之余也不要忘记锻炼呀"),
		new("暖喵送货", "event2.png", "暖喵送货中"),
		new("一起兜风", "event2.png", "上车！暖学长带你兜风"),
		new("采购军需", "event3.png", "和暖暖一起努力！拿下镇店之宝！")
	];

	private EventChoice _selectedEvent;
	private DeliveryFocusSession? _activeSession;

	public MainPage()
	{
		InitializeComponent();
		_selectedEvent = _events[0];
		CreateEventCards();
		ThemeSwitch.IsToggled = Preferences.Default.Get("NightTheme", false);
		ApplyTextTheme(ThemeSwitch.IsToggled ? Colors.Black : Colors.White);
		ThemeLabel.Text = ThemeSwitch.IsToggled ? "茜尔梅斯" : "西西亚";
	}

	private void CreateEventCards()
	{
		for (var index = 0; index < _events.Length; index++)
		{
			var choice = _events[index];
			var card = new Border
			{
				HeightRequest = 82,
				Padding = 10,
				BackgroundColor = Color.FromArgb("#FBCB67"),
				Stroke = Color.FromArgb("#FBCB67"),
				StrokeThickness = 0,
				StrokeShape = new RoundRectangle { CornerRadius = 18 },
				Content = new Grid
				{
					ColumnDefinitions =
					{
						new ColumnDefinition(GridLength.Star),
						new ColumnDefinition(new GridLength(54))
					},
					Children =
					{
						new VerticalStackLayout
						{
							VerticalOptions = LayoutOptions.Center,
							Spacing = 4,
							Children =
							{
								new Label { Text = choice.Title, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#2A2630") },
								new Label { Text = choice.Message, FontSize = 10, TextColor = Color.FromArgb("#8A7E80"), LineBreakMode = LineBreakMode.TailTruncation }
							}
						}.WithGridColumn(0),
						new Image { Source = choice.Image, HeightRequest = 58, WidthRequest = 54, Aspect = Aspect.AspectFit }.WithGridColumn(1)
					}
				}
			};
			var tap = new TapGestureRecognizer();
			tap.Tapped += (_, _) => SelectEvent(choice, card);
			card.GestureRecognizers.Add(tap);
			_eventCards.Add(new EventCard(card, choice));
			EventGrid.Add(card, index % 2, index / 2);
		}
	}

	private void SelectEvent(EventChoice choice, Border selectedCard)
	{
		_selectedEvent = choice;
		EventNameEntry.Text = choice.Title;
		FocusImage.Source = choice.Image;
		foreach (var item in _eventCards)
		{
			var active = ReferenceEquals(item.Card, selectedCard);
			item.Card.BackgroundColor = Color.FromArgb("#FBCB67");
			item.Card.Stroke = Color.FromArgb("#FBCB67");
			item.Card.StrokeThickness = 0;
		}
	}

	private async void OnHistoryClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync(nameof(HistoryPage));
	}

	private async void OnStartClicked(object? sender, EventArgs e)
	{
		if (!TryGetMinutes(DurationEntry.Text, out var durationMinutes) ||
		    !TryGetMinutes(RestEntry.Text, out var restMinutes) ||
		    !TryGetMinutes(RestDurationEntry.Text, out var restDurationMinutes))
		{
			await DisplayAlertAsync("请检查时长", "请输入有效的专注时长和休息间隔。", "知道了");
			return;
		}

		var eventTitle = string.IsNullOrWhiteSpace(EventNameEntry.Text)
			? _selectedEvent.Title
			: EventNameEntry.Text.Trim();
		var session = new DeliveryFocusSession(
			durationMinutes * 60,
			eventTitle,
			_selectedEvent.Image,
			Random.Shared.Next(2) == 0 ? "complete_1.png" : "complete_2.png",
			restMinutes * 60,
			restDurationMinutes * 60,
			Random.Shared.Next(2) == 0 ? "rest_1.png" : "music.png");

		if (_activeSession is not null)
		{
			_activeSession.Changed -= OnSessionChanged;
		}
		_activeSession = session;
		_activeSession.Changed += OnSessionChanged;
		await Shell.Current.GoToAsync(
			nameof(FocusPage),
			true,
			new Dictionary<string, object> { ["Session"] = session });
	}

	private void OnSessionChanged(object? sender, EventArgs e)
	{
		if (sender is not DeliveryFocusSession session)
		{
			return;
		}
		TaskProgress.Progress = session.Progress;
		if (session.IsCompleted)
		{
			SaveHistory(session);
		}
	}

	private static bool TryGetMinutes(string? text, out int minutes)
	{
		return int.TryParse(text, out minutes) && minutes >= 1;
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

		if (!entries.Any(x => x.CompletedAt.Date == DateTimeOffset.Now.Date &&
		                      x.EventTitle == session.EventTitle &&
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

	private void OnThemeToggled(object? sender, ToggledEventArgs e)
	{
		ApplyTextTheme(e.Value ? Colors.Black : Colors.White);
		ThemeLabel.Text = e.Value ? "茜尔梅斯" : "西西亚";
		RootPage.BackgroundColor = Color.FromArgb("#F6BCC0");
		Preferences.Default.Set("NightTheme", e.Value);
	}

	private void ApplyTextTheme(Color textColor)
	{
		ThemeLabel.TextColor = textColor;
		foreach (var label in FindLabels(RootPage))
		{
			label.TextColor = textColor;
		}
		foreach (var button in FindButtons(RootPage))
		{
			button.TextColor = textColor;
		}
		foreach (var entry in FindEntries(RootPage))
		{
			entry.TextColor = textColor;
		}
	}

	private static IEnumerable<Label> FindLabels(Element element)
	{
		foreach (var child in element.LogicalChildren)
		{
			if (child is Label label)
			{
				yield return label;
			}
			foreach (var nested in FindLabels(child))
			{
				yield return nested;
			}
		}
	}

	private static IEnumerable<Button> FindButtons(Element element)
	{
		foreach (var child in element.LogicalChildren)
		{
			if (child is Button button)
			{
				yield return button;
			}
			foreach (var nested in FindButtons(child))
			{
				yield return nested;
			}
		}
	}

	private static IEnumerable<Entry> FindEntries(Element element)
	{
		foreach (var child in element.LogicalChildren)
		{
			if (child is Entry entry)
			{
				yield return entry;
			}
			foreach (var nested in FindEntries(child))
			{
				yield return nested;
			}
		}
	}

	private sealed record EventChoice(string Title, string Image, string Message);
	private sealed record EventCard(Border Card, EventChoice Choice);
}

internal static class VisualElementExtensions
{
	public static T WithGridColumn<T>(this T element, int column) where T : View
	{
		Grid.SetColumn(element, column);
		return element;
	}
}
