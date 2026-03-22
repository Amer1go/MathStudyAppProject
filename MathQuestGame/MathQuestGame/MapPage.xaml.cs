using System.Text.Json;

namespace MathQuestGame
{
    public partial class MapPage : ContentPage
    {
        public MapPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadUserProgress();
        }

        private async Task LoadUserProgress()
        {
            try
            {
                using HttpClient client = new HttpClient();
                int myUserId = Preferences.Default.Get("UserId", 1);
                string url = $"http://127.0.0.1:3000/api/progress/{myUserId}";

                string response = await client.GetStringAsync(url);
                var progressData = JsonSerializer.Deserialize<List<LevelProgress>>(response, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                int highestUnlockedLevel = 1;

                if (progressData != null)
                {
                    foreach (var prog in progressData)
                    {
                        int level = prog.TopicId;
                        int stars = prog.StarsEarned;

                        SetLevelState(level, true, true, stars);

                        if (level >= highestUnlockedLevel)
                        {
                            highestUnlockedLevel = level + 1;
                        }
                    }
                }

                if (highestUnlockedLevel <= 5)
                {
                    SetLevelState(highestUnlockedLevel, true, false, 0);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка завантаження карти: {ex.Message}");
            }
        }

        private void SetLevelState(int level, bool isEnabled, bool isCompleted, int stars)
        {
            Button btn = (Button)this.FindByName($"BtnLevel{level}");
            VisualElement container = (VisualElement)this.FindByName($"ContainerLevel{level}");

            Label star1 = (Label)this.FindByName($"Star1Level{level}");
            Label star2 = (Label)this.FindByName($"Star2Level{level}");
            Label star3 = (Label)this.FindByName($"Star3Level{level}");

            if (btn != null && container != null && star1 != null && star2 != null && star3 != null)
            {
                btn.IsEnabled = isEnabled;

                // Кольори для зірок
                Color filledStarColor = Color.FromArgb("#FFC107"); 
                Color emptyStarColor = Color.FromArgb("#CCCCCC");  

                if (isCompleted)
                {
                    container.Opacity = 1.0;
                    btn.BackgroundColor = Color.FromArgb("#58CC02"); 
                    btn.TextColor = Colors.White;

                    star1.Text = stars >= 1 ? "⭐" : "☆";
                    star1.TextColor = stars >= 1 ? filledStarColor : emptyStarColor;

                    star2.Text = stars >= 2 ? "⭐" : "☆";
                    star2.TextColor = stars >= 2 ? filledStarColor : emptyStarColor;

                    star3.Text = stars >= 3 ? "⭐" : "☆";
                    star3.TextColor = stars >= 3 ? filledStarColor : emptyStarColor;
                }
                else if (isEnabled)
                {
                    // РІВЕНЬ ВІДКРИТО, АЛЕ НЕ ПРОЙДЕНО: Фіолетова кнопка, яскравий контейнер
                    container.Opacity = 1.0;
                    btn.BackgroundColor = Color.FromArgb("#CE82FF"); 
                    btn.TextColor = Colors.White;

                    // Усі зірки порожні сірі
                    star1.Text = "☆"; star1.TextColor = emptyStarColor;
                    star2.Text = "☆"; star2.TextColor = emptyStarColor;
                    star3.Text = "☆"; star3.TextColor = emptyStarColor;
                }
                else
                {
                    // РІВЕНЬ ЗАБЛОКОВАНО: Сіра кнопка, напівпрозорий контейнер
                    container.Opacity = 0.5;
                    btn.BackgroundColor = Color.FromArgb("#E0E0E0"); 
                    btn.TextColor = Color.FromArgb("#A0A0A0");       

                    // Усі зірки порожні сірі
                    star1.Text = "☆"; star1.TextColor = emptyStarColor;
                    star2.Text = "☆"; star2.TextColor = emptyStarColor;
                    star3.Text = "☆"; star3.TextColor = emptyStarColor;
                }
            }
        }

        private async void OnLevelClicked(object sender, EventArgs e)
        {
            Button clickedBtn = (Button)sender;
            int levelNumber = int.Parse(clickedBtn.Text);

            await clickedBtn.ScaleTo(0.9, 50);
            await clickedBtn.ScaleTo(1.0, 50);

            await Navigation.PushAsync(new GamePage(levelNumber));
        }
    }

    public class LevelProgress
    {
        public int TopicId { get; set; }
        public int StarsEarned { get; set; }
    }
}