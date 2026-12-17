using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Sheremetov_Authorization.Models;

namespace Sheremetov_Authorization.Pages
{
    /// <summary>
    /// Логика взаимодействия для MainPage.xaml
    /// </summary>
    public partial class MainPage : Page
    {
        private readonly User _user;
        private readonly string _role;
        private readonly DispatcherTimer _timer;

        public MainPage(User user, string role)
        {
            InitializeComponent();

            _user = user;
            _role = role ?? "Гость";

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;

            UpdateInterface();
            _timer.Start();
        }

        private string GetFullName()
        {
            return string.Join(" ", new[] { _user.LastName, _user.FirstName, _user.Patronymic }
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim()));
        }

        private string GetGreeting(TimeSpan now)
        {
            if (now < new TimeSpan(12, 1, 0))
                return "Доброе утро";
            if (now < new TimeSpan(17, 1, 0))
                return "Добрый день";
            return "Добрый вечер";
        }

        private void UpdateInterface()
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            string greeting = GetGreeting(now);

            if (_user == null)
            {
                txtGreeting.Text = greeting + "!";
                txtFullName.Text = "Пользователь: Гость";
            }
            else
            {
                string fullName = GetFullName();
                txtGreeting.Text = greeting + ", " + fullName + "!";
                txtFullName.Text = "ФИО: " + fullName;
            }

            txtRole.Text = "Роль: " + _role;
            txtTime.Text = "Текущее время: " + now.ToString(@"hh\:mm\:ss");

            TimeSpan left = new TimeSpan(19, 0, 0) - now;
            if (left < TimeSpan.Zero)
                left = TimeSpan.Zero;
            txtLeft.Text = "До конца рабочего дня: " + left.ToString(@"hh\:mm\:ss");
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (DateTime.Now.TimeOfDay >= new TimeSpan(19, 0, 1))
            {
                _timer.Stop();
                MainWindow window = (MainWindow)Window.GetWindow(this);
                window.ShowAuthPage("Рабочий день окончен. Сеанс завершен");
                return;
            }

            UpdateInterface();
        }

        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            MainWindow window = (MainWindow)Window.GetWindow(this);
            window.ShowAuthPage(null);
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
        }
    }
}
