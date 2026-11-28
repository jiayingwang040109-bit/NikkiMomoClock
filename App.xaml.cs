namespace LittleDeliveryFocus;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell())
		{
			Title = "暖暖陪你游",
			Width = 1180,
			Height = 850,
			MinimumWidth = 900,
			MinimumHeight = 700
		};
	}
}