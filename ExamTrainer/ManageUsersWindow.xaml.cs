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
    public partial class ManageUsersWindow : Window
    {
        private List<UserInfo> _allUsers = new List<UserInfo>();
        private List<UserInfo> _filteredUsers = new List<UserInfo>();

        public class UserInfo
        {
            public int UserID { get; set; }
            public string FullName { get; set; } = "";
            public string Login { get; set; } = "";
            public string PasswordHash { get; set; } = "";
            public int RoleID { get; set; }
            public string RoleName { get; set; } = "";
            public int? ClassID { get; set; }
            public string ClassName { get; set; } = "";
            public bool IsActive { get; set; }
        }

        public ManageUsersWindow()
        {
            InitializeComponent();
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            u.UserID, u.FullName, u.Login, u.PasswordHash, u.RoleID, u.IsActive,
                            r.RoleName,
                            u.ClassID,
                            c.ClassName
                        FROM Users u
                        LEFT JOIN Roles r ON u.RoleID = r.RoleID
                        LEFT JOIN Classes c ON u.ClassID = c.ClassID
                        ORDER BY u.UserID";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    _allUsers.Clear();
                    while (reader.Read())
                    {
                        _allUsers.Add(new UserInfo
                        {
                            UserID = reader.GetInt32(0),
                            FullName = reader.GetString(1) ?? "",
                            Login = reader.GetString(2) ?? "",
                            PasswordHash = reader.GetString(3) ?? "",
                            RoleID = reader.GetInt32(4),
                            IsActive = reader.GetBoolean(5),
                            RoleName = reader.GetString(6) ?? "",
                            ClassID = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                            ClassName = reader.IsDBNull(8) ? "" : reader.GetString(8) ?? ""
                        });
                    }

                    UpdateStats();
                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}");
            }
        }

        private void UpdateStats()
        {
            int total = _allUsers.Count;
            int admins = _allUsers.FindAll(u => u.RoleID == 1).Count;
            int teachers = _allUsers.FindAll(u => u.RoleID == 2).Count;
            int students = _allUsers.FindAll(u => u.RoleID == 3).Count;

            TotalUsersText.Text = $"Всего: {total}";
            AdminsCountText.Text = $"Админов: {admins}";
            TeachersCountText.Text = $"Учителей: {teachers}";
            StudentsCountText.Text = $"Учеников: {students}";
        }

        private void ApplyFilters()
        {
            _filteredUsers = new List<UserInfo>(_allUsers);

            // Фильтр по роли
            if (RoleFilterCombo.SelectedItem is ComboBoxItem roleItem)
            {
                string roleFilter = roleItem.Content.ToString() ?? "";
                if (roleFilter == "Администраторы")
                    _filteredUsers = _filteredUsers.FindAll(u => u.RoleID == 1);
                else if (roleFilter == "Учителя")
                    _filteredUsers = _filteredUsers.FindAll(u => u.RoleID == 2);
                else if (roleFilter == "Ученики")
                    _filteredUsers = _filteredUsers.FindAll(u => u.RoleID == 3);
            }

            // Фильтр по поиску
            string search = SearchBox.Text.ToLower();
            if (!string.IsNullOrWhiteSpace(search))
            {
                _filteredUsers = _filteredUsers.FindAll(u =>
                    u.FullName.ToLower().Contains(search) ||
                    u.Login.ToLower().Contains(search));
            }

            // Обновляем DataGrid
            if (UsersGrid != null)
            {
                UsersGrid.ItemsSource = null;
                UsersGrid.ItemsSource = _filteredUsers;
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void RoleFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Здесь будет добавление пользователя", "Инфо");
        }

        private void EditUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is int userId)
            {
                MessageBox.Show($"Редактирование пользователя ID: {userId}", "Инфо");
            }
        }

        private void ToggleActiveButton_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is int userId)
            {
                try
                {
                    using (var conn = DatabaseHelper.GetConnection())
                    {
                        conn.Open();
                        string query = "UPDATE Users SET IsActive = ~IsActive WHERE UserID = @userId";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.ExecuteNonQuery();
                    }
                    LoadUsers();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}");
                }
            }
        }

        private void DeleteUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is int userId)
            {
                var result = MessageBox.Show("Удалить пользователя?", "Подтверждение",
                                             MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var conn = DatabaseHelper.GetConnection())
                        {
                            conn.Open();
                            string query = "DELETE FROM Users WHERE UserID = @userId";
                            SqlCommand cmd = new SqlCommand(query, conn);
                            cmd.Parameters.AddWithValue("@userId", userId);
                            cmd.ExecuteNonQuery();
                        }
                        LoadUsers();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}");
                    }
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
