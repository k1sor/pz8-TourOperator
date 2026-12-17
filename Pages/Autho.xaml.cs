using Sheremetov_Authorization.Models;
using Sheremetov_Authorization.Services;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Sheremetov_Authorization.Pages
{
    /// <summary>
    /// Логика взаимодействия для Autho.xaml
    /// </summary>
    public partial class Autho : Page
    {
        private int failedAttempts;
        private int lockoutSeconds = 30;
        private bool isLocked;
        private DateTime lockoutEnd;
        private DispatcherTimer timer;

        public Autho() : this(null)
        {
        }

        public Autho(string message)
        {
            InitializeComponent();

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Timer_Tick;

            if (!string.IsNullOrWhiteSpace(message))
                ShowMessage(message);
        }

        private bool IsWorkingTime()
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            return now >= new TimeSpan(10, 0, 0) && now < new TimeSpan(19, 0, 1);
        }

        private void btnEnterGuests_Click(object sender, RoutedEventArgs e)
        {
            if (!IsWorkingTime())
            {
                SaveHistory("Гость", false, "Попытка входа в нерабочее время");
                ShowMessage("Доступ запрещен. Рабочее время системы: с 10:00 до 19:00");
                return;
            }

            NavigationService.Navigate(new MainPage(null, null));
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            if (isLocked)
                return;

            HideMessage();

            string login = txtbLogin.Text.Trim();
            string password = GetPassword().Trim();
            string passwordHash = Hash.HashPassword(password);

            LibraryEntities db = LibraryEntities.GetContext();
            User user = db.User
                .FirstOrDefault(x => x.UserLogin == login && x.UserPassword == passwordHash);

            if (user != null)
            {
                // Если до этого была ошибка, проверяем CAPTCHA
                if (failedAttempts > 0 && txtboxCaptcha.Text.Trim() != txtBlockCaptcha.Text)
                {
                    SaveHistory(login, false, "Неверная CAPTCHA");
                    ShowMessage("Неверная CAPTCHA!");
                    RegisterFail();
                    return;
                }

                // Логин, пароль и CAPTCHA проверены — проверяем рабочее время.
                if (!IsWorkingTime())
                {
                    SaveHistory(login, false, "Попытка входа в нерабочее время");
                    ShowMessage("Доступ запрещен. Рабочее время системы: с 10:00 до 19:00");
                    return;
                }

                SaveHistory(login, true, null);

                // После успешного входа начинаем серию ошибок заново
                failedAttempts = 0;
                lockoutSeconds = 30;

                ClearFields();
                HideCaptcha();
                NavigationService.Navigate(new MainPage(user, user.Role.RoleName));
            }
            else
            {
                SaveHistory(login, false, "Неверный логин или пароль");
                ShowMessage("Вы ввели логин или пароль неверно!");
                RegisterFail();
            }
        }

        private void RegisterFail()
        {
            failedAttempts++;

            // После третьей ошибки блокируем форму
            if (failedAttempts >= 3)
            {
                lockoutEnd = DateTime.Now.AddSeconds(lockoutSeconds);
                StartLockout();
                return;
            }

            GenerateCaptcha();
            txtBlockAttempts.Text = "Осталось попыток: " + (3 - failedAttempts);
            txtBlockAttempts.Visibility = Visibility.Visible;

            pswbPassword.Clear();
            txtbPasswordVisible.Clear();
            txtboxCaptcha.Clear();
        }

        private void StartLockout()
        {
            isLocked = true;

            txtBlockAttempts.Visibility = Visibility.Hidden;
            HideMessage();
            txtBlockTimer.Visibility = Visibility.Visible;

            SetControlsEnabled(false);
            pswbPassword.Clear();
            txtbPasswordVisible.Clear();
            txtboxCaptcha.Clear();

            UpdateTimerText();
            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (DateTime.Now >= lockoutEnd)
            {
                StopLockout();
                return;
            }

            UpdateTimerText();
        }

        private void UpdateTimerText()
        {
            int seconds = (int)Math.Ceiling((lockoutEnd - DateTime.Now).TotalSeconds);
            if (seconds < 0)
                seconds = 0;

            txtBlockTimer.Text = "Превышено число попыток. Повторный ввод доступен через: " + seconds + " сек.";
        }

        private void StopLockout()
        {
            timer.Stop();
            isLocked = false;
            failedAttempts = 0;

            // Следующая блокировка будет длиннее: 30 -> 60 -> 180 секунд
            if (lockoutSeconds == 30)
                lockoutSeconds = 60;
            else if (lockoutSeconds == 60)
                lockoutSeconds = 180;

            txtBlockTimer.Visibility = Visibility.Hidden;
            SetControlsEnabled(true);
            HideCaptcha();
            HideMessage();
        }

        private void SetControlsEnabled(bool enabled)
        {
            txtbLogin.IsEnabled = enabled;
            pswbPassword.IsEnabled = enabled;
            txtbPasswordVisible.IsEnabled = enabled;
            chbShowPassword.IsEnabled = enabled;
            txtboxCaptcha.IsEnabled = enabled;
            btnEnter.IsEnabled = enabled;
            btnRefreshCaptcha.IsEnabled = enabled;
        }

        private void btnRefreshCaptcha_Click(object sender, RoutedEventArgs e)
        {
            if (isLocked)
                return;

            GenerateCaptcha();
            txtboxCaptcha.Clear();
        }

        private void GenerateCaptcha()
        {
            spCaptcha.Visibility = Visibility.Visible;
            txtboxCaptcha.Visibility = Visibility.Visible;
            txtBlockCaptcha.Text = CaptchaGenerator.GenerateCaptchaText(6);
        }

        private void HideCaptcha()
        {
            spCaptcha.Visibility = Visibility.Hidden;
            txtboxCaptcha.Visibility = Visibility.Hidden;
            txtBlockAttempts.Visibility = Visibility.Hidden;
        }

        private void ShowMessage(string text)
        {
            txtBlockMessage.Text = text;
            txtBlockMessage.Visibility = Visibility.Visible;
        }

        private void HideMessage()
        {
            txtBlockMessage.Visibility = Visibility.Hidden;
        }

        private void ClearFields()
        {
            txtbLogin.Clear();
            pswbPassword.Clear();
            txtbPasswordVisible.Clear();
            txtboxCaptcha.Clear();
            chbShowPassword.IsChecked = false;
        }

        private string GetPassword()
        {
            if (chbShowPassword.IsChecked == true)
                return txtbPasswordVisible.Text;

            return pswbPassword.Password;
        }

        private void chbShowPassword_Checked(object sender, RoutedEventArgs e)
        {
            txtbPasswordVisible.Text = pswbPassword.Password;
            pswbPassword.Visibility = Visibility.Collapsed;
            txtbPasswordVisible.Visibility = Visibility.Visible;
        }

        private void chbShowPassword_Unchecked(object sender, RoutedEventArgs e)
        {
            pswbPassword.Password = txtbPasswordVisible.Text;
            txtbPasswordVisible.Visibility = Visibility.Collapsed;
            pswbPassword.Visibility = Visibility.Visible;
        }

        private void SaveHistory(string login, bool isSuccess, string failReason)
        {
            LibraryEntities db = LibraryEntities.GetContext();

            LoginHistory history = new LoginHistory();
            history.UserLogin = login;
            history.AttemptTime = DateTime.Now;
            history.IsSuccess = isSuccess;
            history.FailReason = failReason;

            db.LoginHistory.Add(history);
            db.SaveChanges();
        }

    }
}
