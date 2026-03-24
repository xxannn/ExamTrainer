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
    public partial class SubjectsWindow : Window
    {
        public class SubjectInfo
        {
            public int SubjectID { get; set; }
            public string SubjectName { get; set; } = "";
            public string ExamType { get; set; } = "";
        }

        public SubjectsWindow()
        {
            InitializeComponent();
            LoadSubjects();
        }

        private void LoadSubjects()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT SubjectID, SubjectName, ExamType FROM Subjects ORDER BY SubjectName";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    var subjects = new List<SubjectInfo>();
                    while (reader.Read())
                    {
                        subjects.Add(new SubjectInfo
                        {
                            SubjectID = reader.GetInt32(0),
                            SubjectName = reader.GetString(1) ?? "",
                            ExamType = reader.GetString(2) ?? ""
                        });
                    }

                    SubjectsGrid.ItemsSource = subjects;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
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
