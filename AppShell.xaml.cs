namespace LittleDeliveryFocus;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(FocusPage), typeof(FocusPage));
		Routing.RegisterRoute(nameof(HistoryPage), typeof(HistoryPage));
	}
}
