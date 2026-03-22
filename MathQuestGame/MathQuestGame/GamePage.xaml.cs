using System.Linq.Expressions;
using System.Text.Json;

namespace MathQuestGame
{
    public partial class GamePage : ContentPage
    {
        int hearts = 5;
        int currentLevelNumber = 1;
        int currentQuestionIndex = 0;
        int timeLeft = 30;

        string currentCorrectAnswer = "";
        List<QuestionData> levelQuestions = new();
        IDispatcherTimer timer;

        public GamePage(int levelNumber)
        {
            InitializeComponent();
            currentLevelNumber = levelNumber;

            timer = Dispatcher.CreateTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += OnTimerTick;

            LoadLevelFromDb(levelNumber);
        }

        private async void LoadLevelFromDb(int levelNumber)
        {
            try
            {
                using HttpClient client = new HttpClient();
                string url = $"http://127.0.0.1:3000/api/level?number={levelNumber}";

                string response = await client.GetStringAsync(url);
                var levelData = JsonSerializer.Deserialize<LevelResponse>(response, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (levelData != null && levelData.Questions.Count > 0)
                {
                    levelQuestions = levelData.Questions;
                    ShowNextQuestion();
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Технічна помилка", ex.Message, "OK");
            }
        }

        private async void ShowNextQuestion()
        {
            if (currentQuestionIndex >= levelQuestions.Count)
            {
                timer.Stop();

                int finalStars = 3;
                if (hearts == 5) finalStars = 3;         
                else if (hearts >= 3) finalStars = 2;    
                else finalStars = 1;                     

                await DisplayAlert("Перемога!", $"Ти пройшов рівень!\nЗароблено зірок: {finalStars} з 3 ⭐", "Супер");

                await SaveProgressToDb(finalStars);
                await Navigation.PopAsync();
                return;
            }

            var q = levelQuestions[currentQuestionIndex];
            currentCorrectAnswer = q.CorrectAnswer;

            TaskLabel.Text = q.TaskText;
            ProgressLabel.Text = $"{currentQuestionIndex + 1}/{levelQuestions.Count}";

            List<string> allAnswers = new List<string>(q.WrongAnswers);
            allAnswers.Add(q.CorrectAnswer);

            var shuffledAnswers = allAnswers.OrderBy(x => Guid.NewGuid()).ToList();

            Btn1.Text = shuffledAnswers[0];
            Btn2.Text = shuffledAnswers[1];
            Btn3.Text = shuffledAnswers[2];
            Btn4.Text = shuffledAnswers[3];

            ResetButtonColors();

            timeLeft = 30;
            TimerLabel.Text = timeLeft.ToString();
            timer.Start();
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            timeLeft--;
            TimerLabel.Text = timeLeft.ToString();

            if (timeLeft <= 0)
            {
                timer.Stop();
                _ = TakeDamage("Час вийшов!");
            }
        }

        private async void OnAnswerClicked(object sender, EventArgs e)
        {
            timer.Stop();
            Button clickedButton = (Button)sender;
            string answer = clickedButton.Text;

            await clickedButton.ScaleTo(0.9, 50);
            await clickedButton.ScaleTo(1.0, 50);

            if (answer == currentCorrectAnswer)
            {
                clickedButton.BackgroundColor = Color.FromArgb("#58CC02");
                clickedButton.TextColor = Colors.White;

                await Task.Delay(500);
                currentQuestionIndex++;
                ShowNextQuestion();
            }
            else
            {

                clickedButton.BackgroundColor = Color.FromArgb("#FF4B4B");
                clickedButton.TextColor = Colors.White;
                await TakeDamage("Неправильна відповідь!");
            }
        }

        // ЛОГІКА ВТРАТИ ЖИТТЯ
        private async Task TakeDamage(string reason)
        {
            hearts--;
            HeartsLabel.Text = hearts.ToString();

            if (hearts <= 0)
            {
                // ПРОГРАШ
                timer.Stop();
                await DisplayAlert("Гру закінчено", $"{reason}\nУ тебе закінчилися життя.", "Вийти");
                await Navigation.PopAsync(); // Виходимо на карту БЕЗ збереження
            }
            else
            {
                await DisplayAlert("Помилка", $"{reason}\nЗалишилось життів: {hearts}", "Спробувати ще");

                ResetButtonColors();
                timeLeft = 30;
                TimerLabel.Text = timeLeft.ToString();
                timer.Start();
            }
        }

        private async Task SaveProgressToDb(int earnedStars)
        {
            try
            {
                using HttpClient client = new HttpClient();
                string url = "http://127.0.0.1:3000/api/progress";

                var progressData = new
                {
                    userId = Preferences.Default.Get("UserId", 1),
                    level = currentLevelNumber,
                    stars = earnedStars
                };

                string json = JsonSerializer.Serialize(progressData);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                HttpResponseMessage response = await client.PostAsync(url, content);

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Помилка збереження прогрессу на сервері.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не вдалося зберегти прогрес: {ex.Message}");
            }
        }

        private void ResetButtonColors()
        {
            Btn1.BackgroundColor = Colors.White; Btn1.TextColor = Color.FromArgb("#1CB0F6");
            Btn2.BackgroundColor = Colors.White; Btn2.TextColor = Color.FromArgb("#1CB0F6");
            Btn3.BackgroundColor = Colors.White; Btn3.TextColor = Color.FromArgb("#1CB0F6");
            Btn4.BackgroundColor = Colors.White; Btn4.TextColor = Color.FromArgb("#1CB0F6");
        }
    }

    public class LevelResponse
    {
        public int Level { get; set; }
        public int TotalQuestions { get; set; }
        public List<QuestionData> Questions { get; set; }
    }

    public class QuestionData
    {
        public string TaskText { get; set; }
        public string CorrectAnswer { get; set; }
        public List<string> WrongAnswers { get; set; }
    }
}