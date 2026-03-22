namespace MathQuestGame
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        private async void OnPlayClicked(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            await btn.ScaleTo(0.9, 50);
            await btn.ScaleTo(1.0, 50);

            await Navigation.PushAsync(new MapPage());
        }
    }
}