using System;
using System.Collections.Generic;
using System.Text;

namespace Amino_Post_GR_DP_LiveSales.Models
{
    public class grHeader
    {
        public DateOnly docdate { get; set; }
        public string systemrefno { get; set; }
        public string movementtype { get; set; }
        public string remarks { get; set; }
        public string itemcode { get; set; }
        public double quantity { get; set; }
        public string whscode { get; set; }
        public string drcode { get; set; }
        public string projcode { get; set; }
        public double itemcost { get; set; }
        public string sbnids { get; set; }
        public int sbncnt { get; set; } = 0;
        public string itemremarks { get; set; }
    }
}
