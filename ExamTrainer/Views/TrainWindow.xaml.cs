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
    public partial class TrainWindow : Window
    {
        private int _userId;
        private int _subjectId;
        private string _subjectName;
        private int _roleId;
        private int _currentDifficulty = 3;
        private int _currentQuestionId;
        private string _correctAnswer = "";
        private int _currentTopicId;

        public class AnswerOption
        {
            public string Text { get; set; }
            public bool IsCorrect { get; set; }
        }

        public TrainWindow(int userId, int subjectId, string subjectName, int roleId)
        {
            InitializeComponent();
            _userId = userId;
            _subjectId = subjectId;
            _subjectName = subjectName;
            _roleId = roleId;

            SubjectTopicText.Text = $"{subjectName} / Тренировка";

            // Загружаем средний уровень сложности по предмету
            LoadUserLevel();

            LoadNextQuestion();
        }

        private void LoadNextQuestion()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // Получаем вопрос подходящей сложности, который еще не отвечен сегодня
                    string query = @"
                        SELECT TOP 1 q.QuestionID, q.QuestionText, q.QuestionType, t.TopicID, t.TopicName
                        FROM Questions q
                        INNER JOIN Topics t ON q.TopicID = t.TopicID
                        WHERE t.SubjectID = @subjectId 
                          AND q.DifficultyLevel = @difficulty
                          AND q.QuestionID NOT IN (
                              SELECT QuestionID FROM Attempts 
                              WHERE UserID = @userId AND AttemptDate > DATEADD(day, -1, GETDATE())
                          )
                        ORDER BY NEWID()";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@userId", _userId);
                    cmd.Parameters.AddWithValue("@subjectId", _subjectId);
                    cmd.Parameters.AddWithValue("@difficulty", _currentDifficulty);

                    SqlDataReader reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        _currentQuestionId = reader.GetInt32(0);
                        QuestionText.Text = reader.GetString(1);
                        _currentTopicId = reader.GetInt32(3);
                        string topicName = reader.GetString(4);
                        SubjectTopicText.Text = $"{_subjectName} / {topicName}";

                        reader.Close();
                        LoadAnswerOptions();
                    }
                    else
                    {
                        reader.Close();
                        // Если нет вопросов текущей сложности, берем любой
                        query = @"
                            SELECT TOP 1 q.QuestionID, q.QuestionText, q.QuestionType, t.TopicID, t.TopicName
                            FROM Questions q
                            INNER JOIN Topics t ON q.TopicID = t.TopicID
                            WHERE t.SubjectID = @subjectId 
                            ORDER BY NEWID()";

                        cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@subjectId", _subjectId);

                        reader = cmd.ExecuteReader();

                        if (reader.Read())
                        {
                            _currentQuestionId = reader.GetInt32(0);
                            QuestionText.Text = reader.GetString(1);
                            _currentTopicId = reader.GetInt32(3);
                            string topicName = reader.GetString(4);
                            SubjectTopicText.Text = $"{_subjectName} / {topicName}";

                            reader.Close();
                            LoadAnswerOptions();
                        }
                        else
                        {
                            MessageBox.Show("Нет доступных вопросов по этому предмету");
                            this.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки вопроса: {ex.Message}");
            }
        }

        private void LoadAnswerOptions()
        {
            try
            {
                AnswersPanel.Children.Clear();

                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT AnswerText, IsCorrect FROM AnswerOptions WHERE QuestionID = @questionId";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@questionId", _currentQuestionId);

                    SqlDataReader reader = cmd.ExecuteReader();

                    var options = new List<AnswerOption>();
                    while (reader.Read())
                    {
                        options.Add(new AnswerOption
                        {
                            Text = reader.GetString(0),
                            IsCorrect = reader.GetBoolean(1)
                        });

                        if (reader.GetBoolean(1))
                            _correctAnswer = reader.GetString(0);
                    }
                    reader.Close();

                    // Создаем RadioButton для каждого варианта
                    foreach (var option in options)
                    {
                        var radioButton = new RadioButton
                        {
                            Content = option.Text,
                            Margin = new Thickness(0, 8, 0, 8),
                            FontSize = 14,
                            GroupName = "Answers",
                            Tag = option.IsCorrect
                        };
                        AnswersPanel.Children.Add(radioButton);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки вариантов: {ex.Message}");
            }
        }

        private void AnswerButton_Click(object sender, RoutedEventArgs e)
        {
            RadioButton selected = null;
            foreach (RadioButton rb in AnswersPanel.Children)
            {
                if (rb.IsChecked == true)
                {
                    selected = rb;
                    break;
                }
            }

            if (selected == null)
            {
                ResultText.Text = "Выберите ответ!";
                ResultText.Foreground = System.Windows.Media.Brushes.Orange;
                ResultText.Visibility = Visibility.Visible;
                return;
            }

            bool isCorrect = (bool)selected.Tag;
            string userAnswer = selected.Content.ToString() ?? "";

            // Сохраняем попытку
            SaveAttempt(isCorrect, userAnswer);

            if (isCorrect)
            {
                ResultText.Text = "✅ Правильно!";
                ResultText.Foreground = System.Windows.Media.Brushes.Green;

                if (_currentDifficulty < 5)
                    _currentDifficulty++;
            }
            else
            {
                ResultText.Text = $"❌ Неправильно! Правильный ответ: {_correctAnswer}";
                ResultText.Foreground = System.Windows.Media.Brushes.Red;

                if (_currentDifficulty > 1)
                    _currentDifficulty--;
            }

            ResultText.Visibility = Visibility.Visible;
            DifficultyText.Text = $"{_currentDifficulty} / 5";

            // Загружаем следующий вопрос через 2 секунды
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(2);
            timer.Tick += (s, args) =>
            {
                timer.Stop();
                ResultText.Visibility = Visibility.Collapsed;
                LoadNextQuestion();
            };
            timer.Start();
        }

        private void SaveAttempt(bool isCorrect, string userAnswer)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        INSERT INTO Attempts (UserID, QuestionID, UserAnswer, IsCorrect, AttemptDate)
                        VALUES (@userId, @questionId, @userAnswer, @isCorrect, GETDATE())";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@userId", _userId);
                    cmd.Parameters.AddWithValue("@questionId", _currentQuestionId);
                    cmd.Parameters.AddWithValue("@userAnswer", userAnswer);
                    cmd.Parameters.AddWithValue("@isCorrect", isCorrect);

                    cmd.ExecuteNonQuery();

                    // Обновляем уровень знаний в KnowledgeLevel
                    UpdateKnowledgeLevel(isCorrect);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}");
            }
        }

        private void UpdateKnowledgeLevel(bool isCorrect)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // Проверяем, есть ли запись
                    string checkQuery = "SELECT COUNT(*) FROM KnowledgeLevel WHERE UserID = @userId AND TopicID = @topicId";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@userId", _userId);
                    checkCmd.Parameters.AddWithValue("@topicId", _currentTopicId);

                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists == 0)
                    {
                        // Создаем новую запись
                        string insertQuery = @"
                    INSERT INTO KnowledgeLevel (UserID, TopicID, CurrentLevel, CorrectCount, TotalAttempts, LastUpdated)
                    VALUES (@userId, @topicId, @currentLevel, @correctCount, 1, GETDATE())";

                        SqlCommand insertCmd = new SqlCommand(insertQuery, conn);
                        insertCmd.Parameters.AddWithValue("@userId", _userId);
                        insertCmd.Parameters.AddWithValue("@topicId", _currentTopicId);
                        insertCmd.Parameters.AddWithValue("@currentLevel", _currentDifficulty);
                        insertCmd.Parameters.AddWithValue("@correctCount", isCorrect ? 1 : 0);
                        insertCmd.ExecuteNonQuery();
                    }
                    else
                    {
                        // Обновляем существующую
                        string updateQuery = @"
                    UPDATE KnowledgeLevel 
                    SET CorrectCount = CorrectCount + @correctInc,
                        TotalAttempts = TotalAttempts + 1,
                        LastUpdated = GETDATE(),
                        CurrentLevel = @newLevel
                    WHERE UserID = @userId AND TopicID = @topicId";

                        SqlCommand updateCmd = new SqlCommand(updateQuery, conn);
                        updateCmd.Parameters.AddWithValue("@userId", _userId);
                        updateCmd.Parameters.AddWithValue("@topicId", _currentTopicId);
                        updateCmd.Parameters.AddWithValue("@correctInc", isCorrect ? 1 : 0);
                        updateCmd.Parameters.AddWithValue("@newLevel", _currentDifficulty);
                        updateCmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления уровня: {ex.Message}");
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

        private void LoadUserLevel()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // Получаем средний уровень сложности по всем темам предмета
                    string query = @"
                SELECT AVG(CAST(kl.CurrentLevel AS FLOAT))
                FROM KnowledgeLevel kl
                JOIN Topics t ON kl.TopicID = t.TopicID
                WHERE kl.UserID = @userId AND t.SubjectID = @subjectId";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@userId", _userId);
                    cmd.Parameters.AddWithValue("@subjectId", _subjectId);

                    object result = cmd.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        _currentDifficulty = (int)Math.Round((double)result);
                        if (_currentDifficulty < 1) _currentDifficulty = 1;
                        if (_currentDifficulty > 5) _currentDifficulty = 5;
                    }
                    else
                    {
                        _currentDifficulty = 3; // По умолчанию
                    }

                    DifficultyText.Text = $"{_currentDifficulty} / 5";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки уровня: {ex.Message}");
                _currentDifficulty = 3;
            }
        }
    }
}

