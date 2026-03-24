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
using System.Windows.Shapes;
using ExamTrainer.Data;

namespace ExamTrainer
{
    public partial class ProfileWindow : Window
    {
        private int _userId;
        private string _userName;
        private int _roleId;

        public class TopicStat
        {
            public string TopicName { get; set; } = "";
            public int Correct { get; set; }
            public int Total { get; set; }
            public double Percent { get; set; }
        }

        public ProfileWindow(int userId, string userName, int roleId)
        {
            InitializeComponent();
            _userId = userId;
            _userName = userName;
            _roleId = roleId;

            UserNameText.Text = userName;
            UserRoleText.Text = roleId == 1 ? "Администратор" : (roleId == 2 ? "Учитель" : "Ученик");

            LoadStats();
            LoadTopicStats();
        }

        private void LoadStats()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        SELECT 
                            COUNT(*) as TotalAttempts,
                            SUM(CASE WHEN IsCorrect = 1 THEN 1 ELSE 0 END) as CorrectAnswers
                        FROM Attempts 
                        WHERE UserID = @userId";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@userId", _userId);

                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        int total = reader.GetInt32(0);
                        int correct = reader.GetInt32(1);
                        double percent = total > 0 ? (double)correct / total * 100 : 0;

                        TotalAttemptsText.Text = total.ToString();
                        CorrectAnswersText.Text = correct.ToString();
                        PercentText.Text = percent.ToString("F1") + "%";
                    }
                    reader.Close();

                    query = @"
                        SELECT 
                            s.SubjectName,
                            COUNT(*) as Total,
                            SUM(CASE WHEN a.IsCorrect = 1 THEN 1 ELSE 0 END) as Correct
                        FROM Attempts a
                        JOIN Questions q ON a.QuestionID = q.QuestionID
                        JOIN Topics t ON q.TopicID = t.TopicID
                        JOIN Subjects s ON t.SubjectID = s.SubjectID
                        WHERE a.UserID = @userId
                        GROUP BY s.SubjectName";

                    cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@userId", _userId);

                    reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        string subject = reader.GetString(0);
                        int total = reader.GetInt32(1);
                        int correct = reader.GetInt32(2);
                        double percent = (double)correct / total * 100;

                        Border card = CreateStatCard(subject, total, correct, percent);
                        SubjectsPanel.Children.Add(card);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}");
            }
        }

        private void LoadTopicStats()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        SELECT 
                            t.TopicName,
                            COUNT(*) as Total,
                            SUM(CASE WHEN a.IsCorrect = 1 THEN 1 ELSE 0 END) as Correct
                        FROM Attempts a
                        JOIN Questions q ON a.QuestionID = q.QuestionID
                        JOIN Topics t ON q.TopicID = t.TopicID
                        WHERE a.UserID = @userId
                        GROUP BY t.TopicName
                        ORDER BY (SUM(CASE WHEN a.IsCorrect = 1 THEN 1 ELSE 0 END) * 1.0 / COUNT(*))";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@userId", _userId);

                    SqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        string topic = reader.GetString(0);
                        int total = reader.GetInt32(1);
                        int correct = reader.GetInt32(2);
                        double percent = (double)correct / total * 100;

                        var stack = new StackPanel { Margin = new Thickness(0, 5, 0, 5) };

                        stack.Children.Add(new TextBlock
                        {
                            Text = $"{topic} — {percent:F1}% ({correct}/{total})",
                            FontSize = 14,
                            Foreground = percent < 50 ? System.Windows.Media.Brushes.Red :
                                        percent < 70 ? System.Windows.Media.Brushes.Orange :
                                        System.Windows.Media.Brushes.Green
                        });

                        var progressBar = new ProgressBar
                        {
                            Minimum = 0,
                            Maximum = 100,
                            Value = percent,
                            Height = 8,
                            Margin = new Thickness(0, 3, 0, 0),
                            Foreground = percent < 50 ? System.Windows.Media.Brushes.Red :
                                        percent < 70 ? System.Windows.Media.Brushes.Orange :
                                        System.Windows.Media.Brushes.Green
                        };
                        stack.Children.Add(progressBar);

                        TopicsPanel.Children.Add(stack);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тем: {ex.Message}");
            }
        }

        private Border CreateStatCard(string subject, int total, int correct, double percent)
        {
            var border = new Border
            {
                BorderBrush = System.Windows.Media.Brushes.LightGray,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(15),
                Margin = new Thickness(0, 5, 0, 5)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var iconText = new TextBlock
            {
                Text = subject switch
                {
                    "Математика" => "📐",
                    "Русский язык" => "📝",
                    "Информатика" => "💻",
                    "Физика" => "⚡",
                    "Химия" => "🧪",
                    _ => "📚"
                },
                FontSize = 32,
                Margin = new Thickness(0, 0, 15, 0)
            };
            Grid.SetColumn(iconText, 0);
            grid.Children.Add(iconText);

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = subject,
                FontSize = 16,
                FontWeight = FontWeights.Bold
            });
            stack.Children.Add(new TextBlock
            {
                Text = $"Правильно: {correct} из {total} ({percent:F1}%)",
                FontSize = 14,
                Foreground = percent < 50 ? System.Windows.Media.Brushes.Red :
                            percent < 70 ? System.Windows.Media.Brushes.Orange :
                            System.Windows.Media.Brushes.Green
            });

            Grid.SetColumn(stack, 1);
            grid.Children.Add(stack);
            border.Child = grid;

            return border;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                this.DragMove();
        }
    }
}


