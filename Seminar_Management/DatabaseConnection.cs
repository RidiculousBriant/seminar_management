using MySql.Data.MySqlClient;
using System;
using System.Windows.Forms;

namespace Seminar_Management
{
    public class DatabaseConnection
    {
        private string connectionString =
            "Server=localhost;" +
            "Port=3306;" +
            "Database=seminar_management;" +
            "Uid=root;" +
            "Pwd=;";

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(connectionString);
        }

        public bool TestConnection()
        {
            try
            {
                using (MySqlConnection conn = GetConnection())
                {
                    conn.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Connection Failed: " + ex.Message);
                return false;
            }
        }
    }
}
