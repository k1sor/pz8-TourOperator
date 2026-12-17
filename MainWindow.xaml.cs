using System;
using System.Windows;
using System.Windows.Threading;
using Sheremetov_Authorization.Pages;

namespace Sheremetov_Authorization
{
    /// <summary>
    /// Главное окно приложения: шапка с логотипом и кнопкой «Назад»,
    /// фрейм для отображения страниц
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            FrmMain.Navigate(new Autho());
        }

        /// <summary>
        /// Открывает страницу авторизации и очищает историю переходов,
        /// чтобы после выхода нельзя было вернуться к странице пользователя.
        /// </summary>
        public void ShowAuthPage(string message)
        {
            FrmMain.Navigate(new Autho(message));

            Dispatcher.BeginInvoke(new Action(() =>
            {
                while (FrmMain.CanGoBack)
                    FrmMain.RemoveBackEntry();

                btnBack.Visibility = Visibility.Hidden;
            }), DispatcherPriority.ContextIdle);
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            FrmMain.GoBack();
        }

        /// <summary>
        /// Кнопка «Назад» видна только тогда, когда есть куда возвращаться
        /// </summary>
        private void FrmMain_ContentRendered(object sender, EventArgs e)
        {
            if (FrmMain.CanGoBack)
                btnBack.Visibility = Visibility.Visible;
            else
                btnBack.Visibility = Visibility.Hidden;
        }
    }
}
