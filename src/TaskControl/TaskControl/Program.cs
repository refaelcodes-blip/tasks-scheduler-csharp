using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskControl
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
                      
            if (!IsSingleInstance())
            {
                MessageBox.Show("TaskControl is already running!", "Multiple Instances");
                return;
            }

            if (!Init())
            {
                return;
            }
            Application.Run(new TasksForm());
        }

        private static Mutex _mutex;

        private static bool IsSingleInstance()
        {
            _mutex = new Mutex(false, "SqlTaskControl");

            // keep the mutex reference alive until the normal 
            //termination of the program
            GC.KeepAlive(_mutex);

            try
            {
                return _mutex.WaitOne(0, false);
            }
            catch (AbandonedMutexException)
            {
                // if one thread acquires a Mutex object 
                //that another thread has abandoned 
                //by exiting without releasing it

                _mutex.ReleaseMutex();
                return _mutex.WaitOne(0, false);
            }
        }


        private static bool Init()
        {
            string path = Data.Path;
           // MessageBox.Show(Data.Path);
            if (!File.Exists(path+ "\\TaskControl.db"))
            {
                MessageBox.Show("TaskControl.db not exists");
            }
            //MessageBox.Show(path);
            if (path == null || path == "")
            {
                FolderBrowserDialog dlg = new FolderBrowserDialog();
                dlg.Description = "Select the data folder";
                dlg.Tag = "";
                DialogResult dlgres = dlg.ShowDialog();
                if (dlgres == DialogResult.OK)
                {
                    string folder = dlg.SelectedPath;
                    path = folder;
                }
                else
                {
                    path = null;
                }

                if (path == null || path == "")
                {
                    MessageBox.Show("Did not choosed data folder");
                    return false;
                }

                //Data.Path = path + "\\TaskConrol";
            }

            DirectoryInfo di = Directory.CreateDirectory(Data.Path);

            if (!Directory.Exists(Data.Path))
            {
                MessageBox.Show("Does not exist data folder");
                return false;
            }

            return true;
        }
    }
}
