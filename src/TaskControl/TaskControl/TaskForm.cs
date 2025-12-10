using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace TaskControl
{
    public partial class TaskForm : Form
    {
        public TaskData taskData;
        public TaskForm(ref TaskData taskdata)
        {
            InitializeComponent();

            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.CustomFormat = "dd-MM-yyyy HH:mm";
            

            taskData = taskdata;
            comboBoxMark.DataSource = SqliteOperations.ReadMarks();

            if(taskData != null)
            {
                dateTimePicker1.Value = taskData.Time;               
                comboBoxMark.SelectedIndex = comboBoxMark.FindStringExact(taskData.Label);
                txtContent.Text = taskData.Content;
            }

            radioButton1.Checked = true;
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void btnOk_Click(object sender, EventArgs e)
        {            
            TaskData newTaskData = new TaskData();
            if (radioButton1.Checked)
            {
                newTaskData = new TaskData();
                newTaskData.Time = dateTimePicker1.Value;
                newTaskData.Label = comboBoxMark.SelectedItem.ToString();
                newTaskData.Content = txtContent.Text;
                try
                {
                    if (taskData == null)
                    {
                        Data.AddTask(newTaskData);
                    }
                    else
                    {                        
                        Data.UpdateTask(taskData.Content, taskData.Time, newTaskData);
                    }
                }
                catch(Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }
            }
            else
            {
                int hour;
                if(!Int32.TryParse(txtHour.Text, out hour))
                {
                    hour = 0;
                }

                int min;
                if (!Int32.TryParse(txtMin.Text, out min))
                {
                    min = 0;
                }

                DateTime now = DateTime.Now;
                DateTime dt = now.AddHours(hour);
                dt = dt.AddMinutes(min);

                newTaskData = new TaskData();
                newTaskData.Time = dt;
                newTaskData.Label = comboBoxMark.SelectedItem.ToString();
                newTaskData.Content = dt.ToString() + "   " +  txtContent.Text;
                try
                {                    
                    if (taskData == null)
                    {
                        Data.AddTask(newTaskData);
                    }
                    else
                    {
                        Data.UpdateTask(taskData.Content, taskData.Time, newTaskData);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }
            }

            Data.TasksList = Data.ReadTasks();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void txtHour_KeyPress(object sender, KeyPressEventArgs e)
        {
            char ch = e.KeyChar;

            if(!Char.IsDigit(ch))
            {
                e.Handled = true;
            }
        }

        private void txtMin_KeyPress(object sender, KeyPressEventArgs e)
        {
            char ch = e.KeyChar;

            if (!Char.IsDigit(ch))
            {
                e.Handled = true;
            }
        }

        private void radioButton2_Click(object sender, EventArgs e)
        {
            int index = comboBoxMark.FindString("TIMER");
            comboBoxMark.SelectedIndex = index;
        }

        private void txtMin_Click(object sender, EventArgs e)
        {
            if (!String.IsNullOrEmpty(txtMin.Text))
            {
                txtMin.SelectionStart = 0;
                txtMin.SelectionLength = txtMin.Text.Length;
            }
        }

        private void txtHour_Click(object sender, EventArgs e)
        {
            if (!String.IsNullOrEmpty(txtHour.Text))
            {
                txtHour.SelectionStart = 0;
                txtHour.SelectionLength = txtHour.Text.Length;
            }
        }
    }
}
