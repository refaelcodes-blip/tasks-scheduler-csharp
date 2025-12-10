using System.Data;
using System;
using System.Data.SQLite;
using System.IO;
using System.Collections.Generic;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TaskbarClock;
using System.Windows.Forms;
using System.Globalization;

namespace TaskControl
{
    // public  class SqlOperation
    //{
    internal static class SqliteOperations
    {
        //static string db = Data.Path + "\\TaskControl.db";
        //static string connection = "Data Source=" + db + "; Version=3;";
        static string projectPath = Data.Path;//Directory.GetParent(Directory.GetCurrentDirectory()).Parent.FullName;
        static string filePath = Path.Combine(projectPath, "Resources");
        
        static string db = projectPath + "\\TaskControl.db";
        static string connection = "Data Source=" + db + "; Version=3;";
        public static void CreateDataBase()
        {
            if (!File.Exists(db))
            {
                try
                {
                    SQLiteConnection.CreateFile(db);
                }
                catch (Exception exc)
                {
                    throw exc;
                }
            }
        }

        public static void CreateTasksTbl()
        {
            string qry = @"CREATE TABLE ""TasksTbl"" (
	                     ""Content""	TEXT NOT NULL,
	                     ""Label""	TEXT NOT NULL,
	                     ""Time""	TEXT NOT NULL,
	                     PRIMARY KEY(""Content"",""Label"",""Time"")
	                     );";
            using (SQLiteConnection con = new SQLiteConnection(connection))
            using (SQLiteCommand command = con.CreateCommand())
            {
                try
                {
                    con.Open();
                    command.CommandText = "SELECT name FROM sqlite_master WHERE name='TasksTbl'";
                    var name = command.ExecuteScalar();

                    // check account table exist or not 
                    // if exist do nothing 
                    if (name != null && name.ToString() == "TasksTbl")
                        return;
                    // acount table not exist, create table and insert 
                    command.CommandText = qry;
                    command.ExecuteNonQuery();
                }
                catch (Exception exc)
                {
                    throw exc;
                }
            }
        }

        public static void CreateMarksTbl()
        {
            string qry = @"CREATE TABLE ""MarksTbl"" (	
	                      ""Label""	TEXT NOT NULL,	
	                      PRIMARY KEY(""Label"")
	                      );";
            using (SQLiteConnection con = new SQLiteConnection(connection))
            using (SQLiteCommand command = con.CreateCommand())
            {
                try
                {
                    con.Open();
                    command.CommandText = "SELECT name FROM sqlite_master WHERE name='MarksTbl'";
                    var name = command.ExecuteScalar();

                    // check account table exist or not 
                    // if exist do nothing 
                    if (name != null && name.ToString() == "MarksTbl")
                        return;
                    // acount table not exist, create table and insert 
                    command.CommandText = qry;
                    command.ExecuteNonQuery();
                }
                catch (Exception exc)
                {
                    throw exc;
                }
            }
        }

        public static void InsertTask(string Content, string Label, DateTime Time)
        {
            string sTime = Time.ToString("dd-MM-yyyy HH:mm");
            Content=Content.Replace("'", "_");
            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Close();
                dbConnection.Open();
                using (var transaction = dbConnection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SQLiteCommand(dbConnection))
                        {

                            command.CommandText = "INSERT INTO TasksTbl (Content,Label,Time) VALUES (@Content,@Label,@Time)";
                            command.Parameters.Add("@Content", DbType.String, Content.Length).Value = Content;
                            command.Parameters.Add("@Label", DbType.String, Label.Length).Value = Label;
                            command.Parameters.Add("@Time", DbType.String, sTime.Length).Value = sTime;
                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }
        public static void InsertLabel(string Label)
        {
            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Close();
                dbConnection.Open();
                using (var transaction = dbConnection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SQLiteCommand(dbConnection))
                        {
                            command.CommandText = "INSERT INTO MarksTbl (Label) VALUES (@Label)";
                            command.Parameters.Add("@Label", DbType.String, Label.Length).Value = Label;

                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        public static void UpdateTask(string Content,DateTime oldTime,TaskData td)
        {
            td.Content = td.Content.Replace("'", "_");
            string sTime = td.Time.ToString("dd-MM-yyyy HH:mm");
            string soldTime = oldTime.ToString("dd-MM-yyyy HH:mm");
            td.Content = td.Content.Replace('\'','#');
            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Close();
                dbConnection.Open();
                using (var transaction = dbConnection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SQLiteCommand(dbConnection))
                        {
                            string qry = string.Format("UPDATE TasksTbl SET Content='{0}',Label='{1}',Time='{2}' WHERE Content='{3}' AND Time = '{4}'", td.Content,td.Label,sTime, Content, soldTime);
                            command.CommandText = qry;

                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }            
        }

        public static List<TaskData> ReadTasks()
        {
            List<TaskData> list = new List<TaskData>();
           

            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Open();

                using (var command = new SQLiteCommand(dbConnection))
                {
                    command.CommandText = "SELECT * FROM TasksTbl";

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            TaskData d = new TaskData();
                            if (reader["Content"] != null && !Convert.IsDBNull(reader["Content"]))
                            {
                                d.Content = (string)reader["Content"];
                            }

                            if (reader["Label"] != null && !Convert.IsDBNull(reader["Label"]))
                            {
                                d.Label = (string)reader["Label"];
                            }

                            string sTime = null;

                            if (reader["Time"] != null && !Convert.IsDBNull(reader["Time"]))
                            {
                                sTime = (string)reader["Time"];
                            }

                            DateTime parsedTime;

                            if (DateTime.TryParseExact(sTime, "dd-MM-yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out  parsedTime))
                            {
                                d.Time = parsedTime;
                            }
                            else if (DateTime.TryParseExact(sTime, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out  parsedTime))
                            {
                                d.Time = parsedTime;
                            }
                            else
                            {
                                throw new FormatException($"Invalid time format: {sTime}. Expected format: dd-MM-yyyy HH:mm");
                            }

                            list.Add(d);
                        }
                    }

                    return list;
                }

            }
        }

        public static List<string> ReadMarks()
        {
            List<string> list = new List<string>();

            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Open();

                using (var command = new SQLiteCommand(dbConnection))
                {
                    command.CommandText = "SELECT * FROM MarksTbl";

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string d = null;
                            if (reader["Label"] != null && !Convert.IsDBNull(reader["Label"]))
                            {
                                d = (string)reader["Label"];
                            }

                            list.Add(d);
                        }
                    }

                    return list;
                }
            }
        }

        public static void DeleteLabel(string Label)
        {
            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Close();
                dbConnection.Open();
                using (var transaction = dbConnection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SQLiteCommand(dbConnection))
                        {
                            command.CommandText = string.Format("DELETE FROM MarksTbl WHERE Label='{0}'",Label);
                           // command.Parameters.Add("@Label", DbType.String, Label.Length).Value = Label;

                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        public static void DeleteTask(TaskData td)
        {
            string sTime = td.Time.ToString("dd-MM-yyyy HH:mm");
            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Close();
                dbConnection.Open();
                using (var transaction = dbConnection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SQLiteCommand(dbConnection))
                        {
                            command.CommandText = string.Format("DELETE FROM TasksTbl WHERE Content = '{0}' AND Label='{1}' AND Time = '{2}'", td.Content,td.Label,sTime);
                           // command.CommandText = string.Format("DELETE FROM TasksTbl WHERE Content = '{0}'  AND Time = '{1}'", td.Content, sTime);

                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        public static void DeleteTask(string Content,DateTime dt)
        {
            string sTime = dt.ToString("dd-MM-yyyy HH:mm");
            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Close();
                dbConnection.Open();
                using (var transaction = dbConnection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SQLiteCommand(dbConnection))
                        {
                            command.CommandText = string.Format("DELETE FROM TasksTbl WHERE Content = '{0}' AND Time = '{1}'", Content, sTime);

                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        public static void test()
        {
            //string sTime = td.Time.ToString("dd-MM-yyyy HH:mm");
            //string soldTime = oldTime.ToString("dd-MM-yyyy HH:mm");
            // td.Content = td.Content.Replace('\'', '#');
            string Content = @"עמידר  סעדיה גאון 22  קומה 10  ""מגער""  חוזה, צילום תעודת זהות, אישור מביטוח לאומי ,30 שקל    fax:03-624-08-58    mgar23@mgar.co.il לחדש את זכאות";
            using (var dbConnection = new SQLiteConnection(connection, true))
            {
                dbConnection.Close();
                dbConnection.Open();
                using (var transaction = dbConnection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SQLiteCommand(dbConnection))
                        {
                            string qry = string.Format("UPDATE TasksTbl SET Content='{0}'WHERE Time = '{1}'", Content, "25-03-2027 09:56");
                            command.CommandText = qry;

                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }
    }
}

