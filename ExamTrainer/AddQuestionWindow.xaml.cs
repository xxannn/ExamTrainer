using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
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
    public partial class AddQuestionWindow : Window
    {
        private int _userId;
        private int _roleId;
        private List<OptionControl> _optionControls = new List<OptionControl>();

        public class SubjectItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
        }

        public class TopicItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
        }

        public AddQuestionWindow(int userId, int roleId)
        {
            InitializeComponent();
            _userId = userId;
            _roleId = roleId;

            LoadSubjects();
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

                    var subjects = new List<SubjectItem>();
                    while (reader.Read())
                    {
                        subjects.Add(new SubjectItem
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1)
                        });
                    }

                    SubjectComboBox.DisplayMemberPath = "Name";
                    SubjectComboBox.SelectedValuePath = "Id";
                    SubjectComboBox.ItemsSource = subjects;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки предметов: {ex.Message}");
            }
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox.SelectedItem is SubjectItem selectedSubject)
            {
                LoadTopics(selectedSubject.Id);
            }
        }

        private void LoadTopics(int subjectId)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT TopicID, TopicName FROM Topics WHERE SubjectID = @subjectId ORDER BY TopicName";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@subjectId", subjectId);
                    SqlDataReader reader = cmd.ExecuteReader();

                    var topics = new List<TopicItem>();
                    while (reader.Read())
                    {
                        topics.Add(new TopicItem
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1)
                        });
                    }

                    TopicComboBox.DisplayMemberPath = "Name";
                    TopicComboBox.SelectedValuePath = "Id";
                    TopicComboBox.ItemsSource = topics;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тем: {ex.Message}");
            }
        }

        private void AddOptionButton_Click(object sender, RoutedEventArgs e)
        {
            var optionControl = new OptionControl();
            optionControl.Margin = new Thickness(0, 3, 0, 3);
            _optionControls.Add(optionControl);
            OptionsPanel.Children.Add(optionControl);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверка заполнения
            if (SubjectComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите предмет");
                return;
            }

            if (TopicComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите тему");
                return;
            }

            if (string.IsNullOrWhiteSpace(QuestionTextBox.Text))
            {
                MessageBox.Show("Введите текст вопроса");
                return;
            }

            int difficulty = DifficultyComboBox.SelectedIndex + 1;
            string questionType = "Один выбор";

            if (TypeComboBox.SelectedItem is ComboBoxItem typeItem)
            {
                questionType = typeItem.Content?.ToString() ?? "Один выбор";
            }

            // Для типа "Один выбор" проверяем наличие вариантов
            if (questionType == "Один выбор" && _optionControls.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы один вариант ответа");
                return;
            }

            // Для типа "Один выбор" проверяем, что есть правильный ответ
            if (questionType == "Один выбор")
            {
                bool hasCorrect = false;
                foreach (var opt in _optionControls)
                {
                    if (opt.IsCorrect)
                    {
                        hasCorrect = true;
                        break;
                    }
                }

                if (!hasCorrect)
                {
                    MessageBox.Show("Отметьте правильный ответ (*)");
                    return;
                }
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // Сохраняем вопрос
                    string query = @"
                        INSERT INTO Questions (QuestionText, QuestionType, DifficultyLevel, TopicID, Explanation, CreatedBy, CreatedDate)
                        VALUES (@text, @type, @difficulty, @topicId, @explanation, @userId, GETDATE());
                        SELECT SCOPE_IDENTITY();";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@text", QuestionTextBox.Text);
                    cmd.Parameters.AddWithValue("@type", questionType);
                    cmd.Parameters.AddWithValue("@difficulty", difficulty);
                    cmd.Parameters.AddWithValue("@topicId", (int)TopicComboBox.SelectedValue);
                    cmd.Parameters.AddWithValue("@explanation", ExplanationTextBox.Text);
                    cmd.Parameters.AddWithValue("@userId", _userId);

                    int questionId = Convert.ToInt32(cmd.ExecuteScalar());

                    // Сохраняем варианты ответов
                    if (questionType == "Один выбор")
                    {
                        foreach (var opt in _optionControls)
                        {
                            if (!string.IsNullOrWhiteSpace(opt.OptionText))
                            {
                                string optQuery = @"
                                    INSERT INTO AnswerOptions (AnswerText, IsCorrect, QuestionID)
                                    VALUES (@text, @isCorrect, @questionId)";

                                SqlCommand optCmd = new SqlCommand(optQuery, conn);
                                optCmd.Parameters.AddWithValue("@text", opt.OptionText);
                                optCmd.Parameters.AddWithValue("@isCorrect", opt.IsCorrect);
                                optCmd.Parameters.AddWithValue("@questionId", questionId);
                                optCmd.ExecuteNonQuery();
                            }
                        }
                    }

                    MessageBox.Show("Вопрос успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                this.DragMove();
        }
    }

    // Вспомогательный контрол для варианта ответа
    public class OptionControl : StackPanel
    {
        private TextBox _textBox;
        private CheckBox _checkBox;

        public string OptionText => _textBox.Text;
        public bool IsCorrect => _checkBox.IsChecked == true;

        public OptionControl()
        {
            Orientation = Orientation.Horizontal;

            _checkBox = new CheckBox
            {
                Content = "*",
                ToolTip = "Правильный ответ",
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            _textBox = new TextBox
            {
                MinWidth = 300,
                Height = 30,
                Padding = new Thickness(5)
            };

            Children.Add(_checkBox);
            Children.Add(_textBox);
        }
    }
}