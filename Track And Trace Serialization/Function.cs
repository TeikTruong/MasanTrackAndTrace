using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Data.SqlClient; // Thư viện SQL

namespace TrackAndTrace
{
    public class proceduceParameter
    {
        public String Name { get; set; }

        public Object Value { get; set; }
    }

    public class Functions
    {
        public bool IsConnectionStringValid(string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    // Mở và đóng kết nối để kiểm tra tính hợp lệ
                    connection.Open();
                    connection.Close();
                }
                return true; // Kết nối thành công
            }
            catch (SqlException)
            {
                return false; // Kết nối thất bại
            }
        }

        public void Sql_NonRetVal(string connectionString, string sqlCommandText, proceduceParameter[] parameters)
        {
            try
            {
                using (SqlConnection sql_conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(sqlCommandText, sql_conn))
                    {
                        if (parameters != null)
                        {
                            foreach (proceduceParameter para in parameters)
                            {
                                cmd.Parameters.AddWithValue(para.Name, para.Value ?? DBNull.Value);
                            }
                        }

                        sql_conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch
            {
                throw;
            }
        }

        public DataTable Sql_RetVal(string connectionString, string sqlCommandText, proceduceParameter[] parameters)
        {
            try
            {
                using (SqlConnection sql_conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(sqlCommandText, sql_conn))
                    {
                        if (parameters != null)
                        {
                            foreach (proceduceParameter para in parameters)
                            {
                                cmd.Parameters.AddWithValue(para.Name, para.Value ?? DBNull.Value);
                            }
                        }

                        sql_conn.Open();

                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            DataTable dt = new DataTable();
                            dt.Load(dr);
                            return dt;
                        }
                    }
                }
            }
            catch
            {
                throw; // ném exception ra ngoài để caller xử lý
            }
        }
        public DataTable SQL_InsertReport(string connectionString, string sqltable, string plant, string starttime, 
            string stoptime, string linename, string prodcode, string prodname, string lot, int total, int ok, int nr, 
            string digitcode, int wrong, string startby, string stopby, string version)
        {
            proceduceParameter[] Insert_para = new proceduceParameter[15];
            string sqlcommandtext = "";
            for (int i = 0; i < Insert_para.Length; i++)
            {
                Insert_para[i] = new proceduceParameter();
            }
            Insert_para[0].Name = "plant";
            Insert_para[0].Value = plant;
            Insert_para[1].Name = "starttime";
            Insert_para[1].Value = starttime;
            Insert_para[2].Name = "endtime";
            Insert_para[2].Value = stoptime;
            Insert_para[3].Name = "line";
            Insert_para[3].Value = linename;
            Insert_para[4].Name = "productcode";
            Insert_para[4].Value = prodcode;
            Insert_para[5].Name = "productname";
            Insert_para[5].Value = prodname;
            Insert_para[6].Name = "lot";
            Insert_para[6].Value = lot;
            Insert_para[7].Name = "total";
            Insert_para[7].Value = total;
            Insert_para[8].Name = "ok";
            Insert_para[8].Value = ok;
            Insert_para[9].Name = "nr";
            Insert_para[9].Value = nr;
            Insert_para[10].Name = "digitCode";
            Insert_para[10].Value = digitcode;
            Insert_para[11].Name = "wr";
            Insert_para[11].Value = wrong;
            Insert_para[12].Name = "startby";
            Insert_para[12].Value = startby;
            Insert_para[13].Name = "endby";
            Insert_para[13].Value = stopby;
            Insert_para[14].Name = "version";
            Insert_para[14].Value = version;
            string columnNames = string.Join(", ", Insert_para.Select(p => p.Name));
            string parameterNames = string.Join(", ", Insert_para.Select(k => "@" + k.Name));
            sqlcommandtext = $@"INSERT INTO {sqltable} ({columnNames}) VALUES ({parameterNames});
                                    DECLARE @newId INT = SCOPE_IDENTITY();
                                    INSERT INTO ProcessData (id) VALUES (@newId);
                                    SELECT @newId AS id;";
            return Sql_RetVal(connectionString, sqlcommandtext, Insert_para);
        }
        public void SQL_UpdateReport(string connectionString, string sqltable, int id, string StopTime, int wr, int nr, int ok, int Total, string StopBy)
        {
            proceduceParameter[] Insert_para = new proceduceParameter[6];
            for (int i = 0; i < Insert_para.Length; i++)
            {
                Insert_para[i] = new proceduceParameter();
            }
            Insert_para[0].Name = "endtime";
            Insert_para[0].Value = StopTime;
            Insert_para[1].Name = "total";
            Insert_para[1].Value = Total;
            Insert_para[2].Name = "ok";
            Insert_para[2].Value = ok;
            Insert_para[3].Name = "nr";
            Insert_para[3].Value = nr;
            Insert_para[4].Name = "wr";
            Insert_para[4].Value = wr;
            Insert_para[5].Name = "endby";
            Insert_para[5].Value = StopBy;
            string sqlcommandtext = $"UPDATE {sqltable} SET";

            if (Insert_para != null && Insert_para.Length > 0)
            {
                List<string> conditionStrings = new List<string>();
                foreach (proceduceParameter parameter in Insert_para)
                {
                    conditionStrings.Add($"{parameter.Name} = @{parameter.Name}");
                }

                string conditionstring = string.Join(", ", conditionStrings);
                sqlcommandtext += $" {conditionstring} WHERE ID = {id.ToString()}";
            }
            Sql_NonRetVal(connectionString, sqlcommandtext, Insert_para);
        }
    
       
    }
    public static class AuditTrail
    {
        public static void Log(string sqltable_name,
                                        string Action, string Message, string username, string sqlName)

        {

            string sql = " INSERT INTO " + sqltable_name + " (Username, Action, Message) VALUES (@Username, @Action, @Message)";
            string sqldelete = "DELETE FROM " + sqltable_name + " WHERE Timestamp < DATEADD(month, -6, GETDATE())";
            using (SqlConnection sql_conn = new SqlConnection(sqlName))
            {
                sql_conn.Open();
                using (SqlCommand cmddelete = new SqlCommand(sqldelete, sql_conn))
                {
                    cmddelete.ExecuteNonQuery();
                }
                using (SqlCommand cmd = new SqlCommand(sql, sql_conn))
                {
                    cmd.Parameters.AddWithValue("@Username", username);
                    cmd.Parameters.AddWithValue("@Action", Action);
                    cmd.Parameters.AddWithValue("@Message", Message);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}