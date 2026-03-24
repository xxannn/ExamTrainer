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
    public partial class ClassStatsWindow : Window
    {
        public class ClassInfo
        {
            public int ClassID { get; set; }
            public string ClassName { get; set; } = "";
        }

        public class SubjectInfo
        {
            public int SubjectID { get; set; }
            public string SubjectName { get; set; } = "";
        }

        public class StudentStat
        {
            public int UserID { get; set; }
            public string FullName { get; set; } = "";
            public int TotalAttempts { get; set; }
            public int CorrectAnswers { get; set; }
            public double Percent { get; set; }
            public string PercentString => $"{Percent:F1}%";
            public string LastAttempt { get; set; } = "Нет данных";
        }

        private int _selectedClassId = 0;
        private int _selectedSubjectId = 0;

        public ClassStatsWindow()
        {
            InitializeComponent();
            LoadClasses();
            LoadSubjects();
        }

        private void LoadClasses()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT ClassID, ClassName FROM Classes ORDER BY ClassName";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    var classes = new List<ClassInfo>();
                    classes.Add(new ClassInfo { ClassID = 0, ClassName = "Все классы" });

                    while (reader.Read())
                    {
                        classes.Add(new ClassInfo
                        {
                            ClassID = reader.GetInt32(0),
                            ClassName = reader.GetString(1) ?? ""
                        });
                    }

                    ClassComboBox.DisplayMemberPath = "ClassName";
                    ClassComboBox.SelectedValuePath = "ClassID";
                    ClassComboBox.ItemsSource = classes;
                    ClassComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки классов: {ex.Message}");
            }
        }

        private void LoadSubjects()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT SubjectID, SubjectName FROM Subjects ORDER BY SubjectName";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    var subjects = new List<SubjectInfo>();
                    subjects.Add(new SubjectInfo { SubjectID = 0, SubjectName = "Все предметы" });

                    while (reader.Read())
                    {
                        subjects.Add(new SubjectInfo
                        {
                            SubjectID = reader.GetInt32(0),
                            SubjectName = reader.GetString(1) ?? ""
                        });
                    }

                    SubjectComboBox.DisplayMemberPath = "SubjectName";
                    SubjectComboBox.SelectedValuePath = "SubjectID";
                    SubjectComboBox.ItemsSource = subjects;
                    SubjectComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки предметов: {ex.Message}");
            }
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
                            u.UserID,
                            u.FullName,
                            COUNT(a.AttemptID) as TotalAttempts,
                            SUM(CASE WHEN a.IsCorrect = 1 THEN 1 ELSE 0 END) as CorrectAnswers,
                            MAX(a.AttemptDate) as LastAttempt
                        FROM Users u
                        LEFT JOIN Attempts a ON u.UserID = a.UserID
                        LEFT JOIN Questions q ON a.QuestionID = q.QuestionID
                        LEFT JOIN Topics t ON q.TopicID = t.TopicID
                        WHERE u.RoleID = 3";

                    if (_selectedClassId > 0)
                    {
                        query += $" AND u.ClassID = {_selectedClassId}";
                    }

                    if (_selectedSubjectId > 0)
                    {
                        query += $" AND t.SubjectID = {_selectedSubjectId}";
                    }

                    query += " GROUP BY u.UserID, u.FullName ORDER BY u.FullName";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    var stats = new List<StudentStat>();
                    int totalAttempts = 0;
                    double totalPercent = 0;
                    int activeCount = 0;

                    while (reader.Read())
                    {
                        var stat = new StudentStat
                        {
                            UserID = reader.GetInt32(0),
                            FullName = reader["FullName"].ToString() ?? "",
                            TotalAttempts = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            CorrectAnswers = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                            LastAttempt = reader.IsDBNull(4) ? "Нет данных" : reader.GetDateTime(4).ToString("dd.MM.yyyy HH:mm")
                        };

                        if (stat.TotalAttempts > 0)
                        {
                            stat.Percent = (double)stat.CorrectAnswers / stat.TotalAttempts * 100;
                            totalAttempts += stat.TotalAttempts;
                            totalPercent += stat.Percent;
                            activeCount++;
                        }
                        else
                        {
                            stat.Percent = 0;
                        }

                        stats.Add(stat);
                    }

                    StudentsGrid.ItemsSource = stats;

                    TotalStudentsText.Text = stats.Count.ToString();
                    TotalAttemptsText.Text = totalAttempts.ToString();

                    if (activeCount > 0)
                    {
                        AveragePercentText.Text = (totalPercent / activeCount).ToString("F1") + "%";
                    }
                    else
                    {
                        AveragePercentText.Text = "0%";
                    }

                    ActiveStudentsText.Text = activeCount.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}");
            }
        }

        private void ClassComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ClassComboBox.SelectedValue != null)
            {
                _selectedClassId = (int)ClassComboBox.SelectedValue;
                LoadStats();
            }
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox.SelectedValue != null)
            {
                _selectedSubjectId = (int)SubjectComboBox.SelectedValue;
                LoadStats();
            }
        }

        private void StudentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Можно добавить детальный просмотр ученика
        }

        private void StudentDetailButton_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is int userId)
            {
                try
                {
                    using (var conn = DatabaseHelper.GetConnection())
                    {
                        conn.Open();
                        string query = "SELECT FullName FROM Users WHERE UserID = @userId";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@userId", userId);
                        string fullName = cmd.ExecuteScalar()?.ToString() ?? "Ученик";

                        ProfileWindow profile = new ProfileWindow(userId, fullName, 3);
                        profile.ShowDialog();

                        LoadStats();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}");
                }
            }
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
