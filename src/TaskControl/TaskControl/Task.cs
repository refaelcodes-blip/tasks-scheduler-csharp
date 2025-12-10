using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskControl
{
    [Serializable]
    public class TaskData:IComparable<TaskData>
    {       
        public string Content { get; set; }
        public string Label { get; set; }
        public DateTime Time { get; set; }

        public int CompareTo(TaskData other)
        {
            if(this.Time  < other.Time )
            {
                return -1;
            }
            else if (this.Time > other.Time)
            {
                return 1;
            }
            else
            {
                return 0;
            }
        }
    }
}
