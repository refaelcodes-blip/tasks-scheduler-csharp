using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;

namespace TaskControl
{
    public class Data
    {
       // const string userRoot = "HKEY_CURRENT_USER";
      //  const string subkey = "TaskControl";
       // const string keyName = userRoot + "\\" + subkey;

        static public List<TaskData> TasksList = new List<TaskData>();
        static public List<TaskData> HotTasksList = new List<TaskData>();

        public static string Path
        {
            get
            {                
               // string projectPath = Directory.GetParent(Directory.GetCurrentDirectory()).Parent.FullName;
               
               // return projectPath;
#if DEBUG
                return Directory.GetParent(Directory.GetCurrentDirectory()).Parent.FullName;
#else
                //return System.Environment.CurrentDirectory;
                return Directory.GetParent(Directory.GetCurrentDirectory()).Parent.FullName;
#endif
            }
            /*
            set
            {
                Registry.SetValue(keyName, "Path", value);
            }
            */
        }

        public static List<string> ReadMarks()
        {            
            try
            {
                return SqliteOperations.ReadMarks();
            }
            catch(Exception e)
            {
                throw e;
            }
        }

        public static List<TaskData> ReadTasks()
        {            
            try
            {
                TasksList = SqliteOperations.ReadTasks();
                TasksList.Sort();
            }
            catch(Exception e)
            {
                throw e;
            }

            return TasksList;
        }

        public static List<TaskData> AddTask(TaskData taskData)
        {  
            try
            {
                SqliteOperations.InsertTask(taskData.Content, taskData.Label, taskData.Time);
                TasksList = ReadTasks();                
            }
            catch(Exception e)
            {
                throw e;
            }

            return TasksList;
        }

        public static List<string> AddMark(string mark)
        {
            try
            {
                SqliteOperations.InsertLabel(mark);

                return ReadMarks();
            }
            catch(Exception exc)
            {
                throw exc;
            }              
        }

        public static List<string> DeleteMark(string mark)
        {
            try
            {
                SqliteOperations.DeleteLabel(mark);
            }
            catch(Exception exc)
            {
                throw exc;
            }

            return ReadMarks();
        }

        public static List<TaskData> DeleteTask(TaskData task)
        {
            try
            {
                SqliteOperations.DeleteTask(task);
                TasksList = ReadTasks();
            }
            catch(Exception exc)
            {
                throw exc;
            }

            return TasksList;
        }    

        public static List<TaskData> ReadHotTasks()
        {
            DateTime now = DateTime.Now;
            if (TasksList == null)
            {
                HotTasksList = null;
                return HotTasksList;
            }

            HotTasksList = new List<TaskData>(); 

            foreach (TaskData d in TasksList)
            {
                if(d.Time <= now)
                {
                    HotTasksList.Add(d);
                }
            }

            return HotTasksList;
        }

        public static List<TaskData> Sleep(string Content,int min)
        {
            var index = TasksList.FindIndex(i => i.Content == Content);
           // TaskData data = TasksList.ElementAt(index);
          //  data.Time = DateTime.Now.AddMinutes(min);
            TasksList[index].Time = DateTime.Now.AddMinutes(min);
            TasksList.Sort();
            HotTasksList = ReadHotTasks();         
            return TasksList;
        }

        public static List<TaskData> SleepAll( int min)
        {
            HotTasksList = ReadHotTasks();

            foreach(TaskData data in HotTasksList)
            {
                data.Time = DateTime.Now.AddMinutes(min);
            }

            TasksList.Sort();
            HotTasksList = ReadHotTasks();         
            return TasksList;
        }

        public static void UpdateTask(string Content, DateTime oldTime, TaskData curTaskData)
        {
            try
            {
                SqliteOperations.UpdateTask(Content, oldTime, curTaskData);
                TasksList = ReadTasks();
            }
            catch(Exception exc)
            {
                throw exc;
            }
        }

    }
}
