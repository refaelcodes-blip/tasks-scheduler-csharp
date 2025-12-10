using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskControl
{
    public partial class MarksForm : Form
    {
        public MarksForm()
        {
            InitializeComponent();

            listBoxMarks.DataSource = SqliteOperations.ReadMarks();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if(txtMark.Text.Trim() != "")
            {
                try
                {
                    //Data.AddMark(txtMark.Text);
                    listBoxMarks.DataSource = Data.AddMark(txtMark.Text);
                }
                catch(Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }
            }

            txtMark.Text = "";
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                string mark = listBoxMarks.SelectedItem.ToString();
                             
                listBoxMarks.DataSource = Data.DeleteMark(mark); 
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
