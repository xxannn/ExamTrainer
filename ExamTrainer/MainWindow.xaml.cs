using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ExamTrainer
{
    public partial class MainWindow : Window
    {
        private int _userId;
        private string _fullName;
        private int _roleId;

        public class SubjectItem
        {
            public string Name { get; set; } = "";
            public string Icon { get; set; } = "";
            public int SubjectId { get; set; }
        }

        public MainWindow(int userId, string fullName, int roleId)
        {
            InitializeComponent();
            _userId = userId;
            _fullName = fullName;
            _roleId = roleId;

            GreetingText.Text = $"С возвращением, {fullName}!";
            LoadSubjects();
            SetupButtonsByRole();
        }

        private void LoadSubjects()
        {
            var subjects = new List<SubjectItem>
            {
                new SubjectItem { Name = "Математика", Icon = "📐", SubjectId = 1 },
                new SubjectItem { Name = "Русский язык", Icon = "📝", SubjectId = 2 },
                new SubjectItem { Name = "Информатика", Icon = "💻", SubjectId = 3 },
                new SubjectItem { Name = "Физика", Icon = "⚡", SubjectId = 4 },
                new SubjectItem { Name = "Химия", Icon = "🧪", SubjectId = 5 },
                new SubjectItem { Name = "Биология", Icon = "🧬", SubjectId = 6 },
                new SubjectItem { Name = "История", Icon = "📜", SubjectId = 7 },
                new SubjectItem { Name = "Обществознание", Icon = "🏛️", SubjectId = 8 }
            };

            SubjectsListBox.ItemsSource = subjects;
        }

        private void SetupButtonsByRole()
        {
            int columnIndex = 2;

            if (_roleId == 1 || _roleId == 2)
            {
                Button addQuestionBtn = new Button
                {
                    Content = "➕ Добавить вопрос",
                    Background = System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Foreground = System.Windows.Media.Brushes.Green,
                    FontSize = 14,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Margin = new Thickness(10, 5, 10, 0)
                };
                addQuestionBtn.Click += AddQuestionButton_Click;
                addQuestionBtn.SetValue(Grid.ColumnProperty, columnIndex++);
                TopGrid.Children.Add(addQuestionBtn);
            }

            if (_roleId == 2)
            {
                Button classStatsBtn = new Button
                {
                    Content = "📊 Статистика класса",
                    Background = System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Foreground = System.Windows.Media.Brushes.Blue,
                    FontSize = 14,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Margin = new Thickness(10, 5, 10, 0)
                };
                classStatsBtn.Click += ClassStatsButton_Click;
                classStatsBtn.SetValue(Grid.ColumnProperty, columnIndex++);
                TopGrid.Children.Add(classStatsBtn);
            }

            if (_roleId == 1)
            {
                Button adminBtn = new Button
                {
                    Content = "⚙️ Админка",
                    Background = System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Foreground = System.Windows.Media.Brushes.Red,
                    FontSize = 14,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Margin = new Thickness(10, 5, 10, 0)
                };
                adminBtn.Click += AdminButton_Click;
                adminBtn.SetValue(Grid.ColumnProperty, columnIndex++);
                TopGrid.Children.Add(adminBtn);
            }

            LogoutButton.SetValue(Grid.ColumnProperty, columnIndex);
        }

        private void AddQuestionButton_Click(object sender, RoutedEventArgs e)
        {
            AddQuestionWindow addWindow = new AddQuestionWindow(_userId, _roleId);
            addWindow.ShowDialog();
        }

        private void ClassStatsButton_Click(object sender, RoutedEventArgs e)
        {
            ClassStatsWindow statsWindow = new ClassStatsWindow();
            statsWindow.ShowDialog();
        }

        private void AdminButton_Click(object sender, RoutedEventArgs e)
        {
            AdminWindow adminWindow = new AdminWindow();
            adminWindow.ShowDialog();
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            ProfileWindow profileWindow = new ProfileWindow(_userId, _fullName, _roleId);
            profileWindow.ShowDialog();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Выйти из системы?", "Подтверждение",
                                         MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }

        private void SubjectsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectsListBox.SelectedItem is SubjectItem selectedSubject)
            {
                TrainWindow trainWindow = new TrainWindow(_userId, selectedSubject.SubjectId, selectedSubject.Name, _roleId);
                trainWindow.ShowDialog();
                SubjectsListBox.SelectedItem = null;
            }
        }
    }
}

