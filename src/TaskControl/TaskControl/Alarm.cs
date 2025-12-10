using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Entity.Migrations.Model;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskControl
{
    public partial class Hot : Form
    {   

        DateTime oldTime;
        public Hot()
        {
            InitializeComponent();

            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.CustomFormat = "dd-MM-yyyy HH:mm";
            oldTime = dateTimePicker1.Value;
        }

        protected void UpdategvHotTasks()
        {
            Data.TasksList = Data.ReadTasks();
            if (Data.ReadHotTasks() == null)
            {
                return;
            }
            DataTable dt = new DataTable();

            dt.Columns.Add(new DataColumn("Content", typeof(string)));

            foreach (TaskData d in Data.HotTasksList)
            {
                var val = d;
                DataRow workRow = dt.NewRow();

                workRow["Content"] = d.Content;

                dt.Rows.Add(workRow);

            }
            gvHotTasks.DataSource = dt;

            gvHotTasks.Columns[0].Width = 1000;

            if (Data.HotTasksList.Count == 0)
            {
                this.Close();
            }
        }

        private void Hot_Load(object sender, EventArgs e)
        {
            try
            {
                UpdategvHotTasks();

                if (Data.HotTasksList == null)
                {
                    new Thread(new ThreadStart(delegate
                    {
                        MessageBox.Show
                        (
                          "Hot_Load  Data.HotTasksList == null",
                          "Message",
                          MessageBoxButtons.OK,
                          MessageBoxIcon.Warning
                        );
                    })).Start();
                    this.Close();
                }

                foreach (DataGridViewRow row in gvHotTasks.Rows)
                {
                    row.DefaultCellStyle.BackColor = Color.MistyRose;
                }

                SetTimer();                
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

        private void deleteToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            int index = gvHotTasks.CurrentCell.RowIndex;

            string Content = (string)gvHotTasks.Rows[index].Cells[0].Value;
            DateTime dt = dateTimePicker1.Value;

            if (Content != null)
            {
                try
                {
                    SqliteOperations.DeleteTask(Content, dt);
                    Data.TasksList = Data.ReadTasks();
                }
                catch(Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }

                UpdategvHotTasks();
            }

            if (Data.ReadHotTasks().Count == 0)
            {
                this.Close();
            }
        }    

        private void btnOk_Click(object sender, EventArgs e)
        {
            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.CustomFormat = "dd-MM-yyyy HH:mm";
            DateTime Time = dateTimePicker1.Value;
            int index = gvHotTasks.CurrentCell.RowIndex;

            string Content = (string)gvHotTasks.Rows[index].Cells[0].Value;

            index = Data.TasksList.FindIndex(i => i.Content == Content);

            TaskData curTaskData = new TaskData();
            curTaskData = Data.TasksList.ElementAt(index);

            curTaskData.Time = dateTimePicker1.Value;
            curTaskData.Content = txtContent.Text;

            try
            {               
                Data.UpdateTask(Content, oldTime, curTaskData);
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }

            UpdategvHotTasks();

            if (Data.ReadHotTasks().Count == 0)
            {
                this.Close();
            }
        }



        private void editToolStripMenuItem_Click(object sender, EventArgs e)
        {
            label1.Visible = true;
            dateTimePicker1.Visible = true;
            btnOk.Visible = true;

            int index = gvHotTasks.CurrentCell.RowIndex;

            if (index == gvHotTasks.RowCount - 1 || index < 0)
            {
                return;
            }

            string Content = (string)gvHotTasks.Rows[index].Cells[0].Value;

            index = Data.TasksList.FindIndex(i => i.Content == Content);

            TaskData curTaskData = new TaskData();
            curTaskData = Data.TasksList.ElementAt(index);
            dateTimePicker1.Value = curTaskData.Time;

        }

        private void dataGridViewTasks_SelectionChanged(object sender, EventArgs e)
        {
            if (gvHotTasks.CurrentCell == null) return;
            int index = gvHotTasks.CurrentCell.RowIndex;

            if (index == gvHotTasks.RowCount - 1 || index < 0)
            {
                return;
            }

            string Content = (string)gvHotTasks.Rows[index].Cells[0].Value;

            index = Data.TasksList.FindIndex(i => i.Content == Content);

            if (index < 0) return;

            TaskData curTaskData = new TaskData();
            curTaskData = Data.TasksList.ElementAt(index);
            dateTimePicker1.Value = curTaskData.Time;
            txtContent.Text = curTaskData.Content;
            oldTime = curTaskData.Time;
        }

        private void minToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Sleep(15);
            this.Close();

        }

        private void Sleep(int min)
        {
            if (gvHotTasks.CurrentCell == null) return;
            int index = gvHotTasks.CurrentCell.RowIndex;

            if (index == gvHotTasks.RowCount - 1 || index < 0)
            {
                return;
            }

            string Content = (string)gvHotTasks.Rows[index].Cells[0].Value;

            Data.Sleep(Content, min);

            UpdategvHotTasks();
            SetTimer();
        }

        private void minToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Sleep(30);

        }

        private void minToolStripMenuItem2_Click(object sender, EventArgs e)
        {
            Sleep(45);
        }

        private void hourToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Sleep(60);
        }

        private void minToolStripMenuItem3_Click(object sender, EventArgs e)
        {
            Data.SleepAll(15);
            UpdategvHotTasks();
            SetTimer();
        }

        private void minToolStripMenuItem4_Click(object sender, EventArgs e)
        {
            Data.SleepAll(30);
            UpdategvHotTasks();
            SetTimer();
        }

        private void minToolStripMenuItem5_Click(object sender, EventArgs e)
        {
            Data.SleepAll(45);
            UpdategvHotTasks();
            SetTimer();
        }

        private void hourToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Data.SleepAll(60);
            UpdategvHotTasks();
            SetTimer();
        }

        protected void SetTimer()
        {
            timer1.Stop();

            if (Data.HotTasksList == null || Data.HotTasksList.Count == 0)
            {
                return;
            }

            DateTime now = DateTime.Now;

            foreach (TaskData d in Data.TasksList)
            {
                if (d.Time > now)
                {
                    TimeSpan span = d.Time - now;
                    if (span.TotalMilliseconds <= 0)
                    {
                        span = new TimeSpan(0, 0, 1);
                    }
                    else if (span.TotalMilliseconds > int.MaxValue)
                    {
                        span = new TimeSpan(0, 0, 0, 0, int.MaxValue);
                    }
                    timer1.Interval = (int)span.TotalMilliseconds;
                    timer1.Start();
                    return;
                }
            }
        }
        private void timer1_Tick(object sender, EventArgs e)
        {
            SetTimer();
            UpdategvHotTasks();            
        }

        private void aCCEPTToolStripMenuItem_Click(object sender, EventArgs e)
        {
            btnOk_Click(sender, e);
        }
    }
}
