using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestTaskPKK.Models
{
    public class ResponsibleStat
    {
        public string FullName { get; set; }
        public int RkkCount { get; set; }
        public int AppealCount { get; set; }

        public int Total => RkkCount + AppealCount;

        public string LastName()
        {
            if (string.IsNullOrWhiteSpace(FullName))
                return string.Empty;

            return FullName.Split(' ')[0];
        }
    }
}
