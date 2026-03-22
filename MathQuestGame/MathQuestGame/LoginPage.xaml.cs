namespace MathQuestGame;

using System.Text;
using System.Text.Json;

public partial class LoginPage : ContentPage
{
	public LoginPage()
	{
		InitializeComponent();
	}

	private async void OnLoginClicked(object sender, EventArgs e)
	{
		await ProcessAuth("http://127.0.0.1:3000/api/login");
	}

	private async void OnRegisterClicked(object sender, EventArgs e)
	{
		await ProcessAuth("http://127.0.0.1:3000/api/register");
	}

	private async Task ProcessAuth(string url)
	{
		string username = UsernameEntry.Text;
		string password = PasswordEntry.Text;

		if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
		{
			await DisplayAlert("Стоп", "Будь ласка, введіть логін та пароль!", "OK");
			return;
		}

		try
		{
			using HttpClient client = new HttpClient();

			var userData = new { username = username, password = password };
			string json = JsonSerializer.Serialize(userData);
			var content = new StringContent(json, Encoding.UTF8, "application/json");

			HttpResponseMessage response = await client.PostAsync(url, content);
			string responseString = await response.Content.ReadAsStringAsync();

			//if (!responseString.StartsWith("{"))
			//{
			//	await DisplayAlert("Що насправді каже сервер:", responseString, "OK");
			//	return;
			//}

			var result = JsonSerializer.Deserialize<AuthResponse>(responseString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

			if (response.IsSuccessStatusCode)
			{
				if (result != null)
				{
					Preferences.Default.Set("UserId", result.UserId);
				}

				await DisplayAlert("Успіх!", result?.Message ?? "Вхід виконано!", "Поїхали!");
				Application.Current.MainPage = new NavigationPage(new MainPage());
			}
			else
			{
				string errorMsg = result != null ? result.Message : "Неправильний логін або пароль";
				await DisplayAlert("Помилка", errorMsg, "Спробувати ще");
			}
		}
		catch (Exception ex)
		{
			await DisplayAlert("Технічна помилка", ex.Message, "OK");
		}
	}

	public class AuthResponse
	{
		public string Status { get; set; }
		public string Message { get; set; }
		public int UserId { get; set; }
	}
}