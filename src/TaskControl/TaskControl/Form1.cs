using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace TaskControl
{
    public partial class TasksForm : Form
    {
        TaskData curTaskData;
        WMPLib.WindowsMediaPlayer wplayer;
        public TasksForm()
        {
            //   this.ShowInTaskbar = false;
            //var projectPath = Directory.GetParent(Directory.GetCurrentDirectory()).Parent.FullName;
            // string filePath = Path.Combine(projectPath, "Resources");
            //MessageBox.Show(projectPath);
            InitializeComponent();
            // SqliteOperations.test();
            Data.ReadTasks();
            Data.ReadMarks();
            /*
            try
            {
                SqliteOperations.CreateDataBase();
                SqliteOperations.CreateTasksTbl();
                SqliteOperations.CreateMarksTbl();

                foreach(string item in Data.MarksList)
                {
                    SqliteOperations.InsertLabel(item);
                }

                foreach (TaskData item in Data.TasksList)
                {
                    SqliteOperations.InsertTask(item.Content,item.Label,item.Time);
                }
            }
            catch(Exception exc)
            {
                MessageBox.Show(exc.Message);
            }
            */
            this.dataGridViewTasks.DefaultCellStyle.Font = new Font("Tahoma", 10);

            UpdateGridViewTasks();
        }

        private void newToolStripMenuItem_Click(object sender, EventArgs e)
        {
            TaskData taskdata = null;
            TaskForm taskForm = new TaskForm(ref taskdata);
            try
            {
                DialogResult = taskForm.ShowDialog();
                if (DialogResult == DialogResult.OK)
                {
                    UpdateGridViewTasks();
                    SetTimer();
                }
            }
            catch (Exception exc)
            {
                MessageBox.Show(exc.Message);
            }
        }

        public void UpdateGridViewTasks()
        {
            Data.TasksList = Data.ReadTasks();
            if (Data.TasksList == null) return;
            DataTable dt = new DataTable();
            dt.Columns.Add(new DataColumn("DATE TIME", typeof(DateTime)));

            dt.Columns.Add(new DataColumn("CATEGORY", typeof(string)));
            dt.Columns.Add(new DataColumn("DESCRIPTION", typeof(string)));

            foreach (TaskData d in Data.TasksList)
            {
                var val = d;
                DataRow workRow = dt.NewRow();
                workRow["DATE TIME"] = d.Time;
                //    workRow["Completion date"] = d.Until;
                workRow["CATEGORY"] = d.Label;
                workRow["DESCRIPTION"] = d.Content;

                dt.Rows.Add(workRow);

            }
            dataGridViewTasks.DataSource = dt;

            dataGridViewTasks.Columns[0].Width = 150;
            dataGridViewTasks.Columns[1].Width = 200;
            dataGridViewTasks.Columns[2].Width = 1000;

            dataGridViewTasks.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            dataGridViewTasks.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            dataGridViewTasks.Columns[2].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            dataGridViewTasks.Columns[0].DefaultCellStyle.Format = "dd-MM-yyyy HH:mm";

            ColorGridView();
            ColorExpired();
        }

        private void menuStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }

        private void marksToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MarksForm marksForm = new MarksForm();
            marksForm.ShowDialog();
        }

        private void dataGridViewTasks_SelectionChanged(object sender, EventArgs e)
        {
            int index;
            curTaskData = null;
            if (dataGridViewTasks.CurrentCell != null)
            {
                index = dataGridViewTasks.CurrentCell.RowIndex;
                dataGridViewTasks.Rows[index].Selected = true;

                if (index == dataGridViewTasks.Rows.Count - 1)
                {
                    curTaskData = null;
                }
                else
                {
                    curTaskData = new TaskData();

                    curTaskData.Time = (DateTime)dataGridViewTasks.SelectedRows[0].Cells[0].Value;
                    curTaskData.Label = (string)dataGridViewTasks.SelectedRows[0].Cells[1].Value;
                    curTaskData.Content = (string)dataGridViewTasks.SelectedRows[0].Cells[2].Value;

                }
            }
        }

        private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (curTaskData != null)
            {
                {
                    try
                    {
                        Data.DeleteTask(curTaskData);

                        UpdateGridViewTasks();
                        SetTimer();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.ToString());
                    }
                }
            }
        }

        private void editToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Edit();
        }

        protected void Edit()
        {
            if (curTaskData != null)
            {
                TaskData taskdata = curTaskData;
                TaskForm taskForm = new TaskForm(ref taskdata);
                DialogResult = taskForm.ShowDialog();
                if (DialogResult == DialogResult.OK)
                {
                    UpdateGridViewTasks();
                    SetTimer();
                }
            }
        }

        private void ColorExpired()
        {
            TaskData taskdata;
            DateTime now = DateTime.Now;
            foreach (DataGridViewRow row in dataGridViewTasks.Rows)
            {
                if (row.Index < dataGridViewTasks.RowCount - 1)
                {
                    taskdata = new TaskData();
                    taskdata.Time = (DateTime)row.Cells[0].Value;
                    taskdata.Label = (string)row.Cells[1].Value;
                    taskdata.Content = (string)row.Cells[2].Value;

                    if (taskdata.Time < now)
                    {
                        row.Cells[0].Style.BackColor = Color.Fuchsia;// Yellow;// Orange;
                    }
                    else
                    {
                        row.Cells[0].Style.BackColor = Color.MistyRose;
                    }
                }
            }
        }

        private void ColorGridView()
        {
            DateTime now = DateTime.Now;
            foreach (DataGridViewRow row in dataGridViewTasks.Rows)
            {
                if (row.Index < dataGridViewTasks.RowCount - 1)
                {
                    row.Cells[0].Style.BackColor = Color.MistyRose;
                    row.Cells[1].Style.BackColor = Color.Cornsilk;
                    row.Cells[2].Style.BackColor = Color.AntiqueWhite;
                }
            }
        }

        private void TasksForm_Load(object sender, EventArgs e)
        {
            UpdateGridViewTasks();
            SetTimer();
        }

        private void dataGridViewTasks_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            ColorExpired();
        }


        private void TasksForm_SizeChanged(object sender, EventArgs e)
        {

            TaskControl.BalloonTipTitle = "Minimize to Tray App";
            TaskControl.BalloonTipText = "You have successfully minimized your form.";

            if (FormWindowState.Minimized == this.WindowState)
            {
                TaskControl.Icon = SqlTaskControl.Properties.Resources.Icon1;

                TaskControl.Visible = true;
                TaskControl.ShowBalloonTip(500);
                this.Hide();
                TaskControl.Visible = true;
                this.ShowInTaskbar = true;
            }
            else if (FormWindowState.Normal == this.WindowState)
            {
                TaskControl.Visible = false;
            }

        }

        private void TaskControl_DoubleClick(object sender, EventArgs e)
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
        }

        private void TasksForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (Data.TasksList != null && Data.TasksList.Count > 0)
            {
                // Data.WriteTasks();
            }
        }

        protected void SetTimer()
        {
            timer1.Stop();

            if (Data.TasksList == null || Data.TasksList.Count == 0)
            {
                return;
            }

            TaskData hotdata = null;
            DateTime now = DateTime.Now;


            foreach (TaskData d in Data.TasksList)
            {
                if (d.Time <= now)
                {
                    hotdata = d;
                    timer1.Interval = 1000;
                    timer1.Start();
                    return;
                }
                else
                {
                    TimeSpan span = d.Time - now;
                    if (span.TotalMilliseconds > int.MaxValue)
                        span = TimeSpan.FromMilliseconds(int.MaxValue - 1);

                    timer1.Interval = (int)span.TotalMilliseconds;
                    timer1.Start();
                    return;
                }
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            timer1.Stop();

            var projectPath = Directory.GetParent(Directory.GetCurrentDirectory()).Parent.FullName;
            string filePath = Path.Combine(projectPath, "Resources");

            wplayer = new WMPLib.WindowsMediaPlayer();
            var x = Data.Path;
            //string mp3 = Data.Path + @"\Sound.mp3";
            string mp3 = filePath + @"\Sound.mp3";
            wplayer.URL = mp3;
            wplayer.controls.play();

            Hot hot = new Hot();// this);
            hot.ShowDialog();

            Data.TasksList = Data.ReadTasks();
            UpdateGridViewTasks();

            wplayer.controls.stop();

            SetTimer();
        }

        private void fileToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void dataGridViewTasks_DoubleClick(object sender, EventArgs e)
        {
            Edit();
        }

        private void hTMLToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                // 1) Read & sort tasks
                Data.TasksList = Data.ReadTasks();
                var tasks = Data.TasksList ?? new List<TaskData>();
                tasks.Sort();

                // 2) Local helpers (C# 7.3: no 'static' local functions; no switch expressions)
                string Html(string s)
                {
                    return WebUtility.HtmlEncode(s ?? string.Empty);
                }

                string FormatWhen(DateTime dt)
                {
                    return dt.ToString("dd-MM-yyyy HH:mm", CultureInfo.InvariantCulture);
                }

                string HebrewDow(DateTime d)
                {
                    // Sunday..Saturday
                    switch (d.DayOfWeek)
                    {
                        case DayOfWeek.Sunday: return "Sunday";
                        case DayOfWeek.Monday: return "Monday";
                        case DayOfWeek.Tuesday: return "Tuesday";
                        case DayOfWeek.Wednesday: return "Wednesday";
                        case DayOfWeek.Thursday: return "Thursday";
                        case DayOfWeek.Friday: return "Friday";
                        case DayOfWeek.Saturday: return "Saturday";
                        default: return "";
                    }
                }

                // 3) Compute uniform column widths (in ch) across all days
                int widthWhen = 10; // minimal baseline
                foreach (var t in tasks)
                {
                    int len = FormatWhen(t.Time).Length;
                    if (len + 1 > widthWhen) widthWhen = len + 1;
                }

                int widthCat = 18;  // minimal baseline
                foreach (var t in tasks)
                {
                    string s = t.Label ?? string.Empty;
                    int len = s.Length;
                    if (len + 1 > widthCat) widthCat = len + 1;
                }

                // 4) Group dates (unique & ordered)
                var dates = tasks.Select(t => t.Time.Date).Distinct().OrderBy(d => d).ToList();

                // 5) Build HTML
                var sb = new StringBuilder();
                sb.AppendLine("<!DOCTYPE html>");
                sb.AppendLine("<html lang=\"he\" dir=\"ltr\">");
                sb.AppendLine("<head>");
                sb.AppendLine("<meta charset=\"utf-8\" />");
                sb.AppendLine("<title>משימות — תצוגה מרוכזת</title>");
                sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
                sb.AppendLine("<style>");
                sb.AppendLine($":root {{ --w-when: {widthWhen}ch; --w-cat: {widthCat}ch; }}");
                sb.AppendLine("body { font-family: system-ui, -apple-system, Segoe UI, Roboto, Arial, sans-serif; " +
                              "margin: 24px; line-height: 1.45; direction: ltr; text-align: left; }");
                sb.AppendLine("h2 { margin: 28px 0 8px; text-align: center; }");
                sb.AppendLine("table { border-collapse: collapse; width: 100%; table-layout: fixed; }");
                sb.AppendLine("th, td { border: 1px solid #ddd; padding: 8px 10px; vertical-align: top; }");
                sb.AppendLine("th { text-align: left; background: #f6f6f6; }");
                sb.AppendLine("tr:nth-child(even) td { background: #fafafa; }");
                sb.AppendLine(".muted { color: #666; font-size: 12px; margin-bottom: 16px; }");
                // TOC
                sb.AppendLine(".toc { margin-bottom: 16px; } .toc-title { font-weight: 600; margin: 0 0 6px; }");
                sb.AppendLine(".toc-list { list-style: none; padding: 0; margin: 0; display: flex; flex-wrap: wrap; gap: 8px; }");
                sb.AppendLine(".toc-list a { text-decoration: none; border: 1px solid #ddd; padding: 4px 8px; border-radius: 6px; }");
                sb.AppendLine(".toc-list a:hover { background: #f6f6f6; }");
                // Column widths / wrapping
                sb.AppendLine("col.c-when { width: var(--w-when); } col.c-cat { width: var(--w-cat); } col.c-content { width: auto; }");
                sb.AppendLine("td.when, th.when, td.cat, th.cat { white-space: nowrap; } td.content, th.content { white-space: normal; }");
                sb.AppendLine("</style>");
                sb.AppendLine("</head>");
                sb.AppendLine("<body>");
                sb.AppendLine("<div class=\"muted\">מופק באזור זמן Asia/Jerusalem</div>");

                // 6) Top index (TOC) — links show ONLY the date (YYYY-MM-DD)
                sb.AppendLine("<nav class=\"toc\"><div class=\"toc-title\">Dates</div><ul class=\"toc-list\">");
                foreach (var d in dates)
                {
                    sb.AppendLine(string.Format("  <li><a href=\"#d-{0}\">{0}</a></li>", d.ToString("yyyy-MM-dd")));
                }
                sb.AppendLine("</ul></nav>");

                // 7) Sections by date — header shows weekday + date
                foreach (var d in dates)
                {
                    string header = HebrewDow(d) + ", " + d.ToString("yyyy-MM-dd");
                    sb.AppendLine(string.Format("<h2 id=\"d-{0}\">{1}</h2>", d.ToString("yyyy-MM-dd"), Html(header)));
                    sb.AppendLine("<table>");
                    sb.AppendLine("<colgroup><col class=\"c-when\"><col class=\"c-cat\"><col class=\"c-content\"></colgroup>");
                    sb.AppendLine("<thead><tr><th class=\"when\">when</th><th class=\"cat\">category</th><th class=\"content\">content</th></tr></thead>");
                    sb.AppendLine("<tbody>");

                    foreach (var t in tasks)
                    {
                        if (t.Time.Date != d) continue;
                        string whenStr = FormatWhen(t.Time);
                        string cat = t.Label ?? string.Empty;
                        string cont = t.Content ?? string.Empty;

                        sb.AppendLine("<tr>" +
                                      "<td class=\"when\">" + Html(whenStr) + "</td>" +
                                      "<td class=\"cat\">" + Html(cat) + "</td>" +
                                      "<td class=\"content\">" + Html(cont) + "</td>" +
                                      "</tr>");
                    }

                    sb.AppendLine("</tbody></table>");
                }

                sb.AppendLine("</body></html>");

                // 8) Save next to the .exe and open
                string outPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TaskControl_structured.html");
                File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                Process.Start(new ProcessStartInfo(outPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.ToString(), "HTML export", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
