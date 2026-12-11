using System;
using System.Collections.Generic;
using System.Text;

namespace Amino_Post_GR_DP_LiveSales.Models
{
    public class jsonModel
    {
        public string company { get; set; }
        public string branch { get; set; }
        public string userid { get; set; }
        public string jwt { get; set; }
        public string reftype { get; set; }
        public string originsystem { get; set; }
        public List<string> grdocno { get; set; } = new List<string>();
        public List<grHeader> goodsreceipts { get; set; } = new List<grHeader>();

    }
}
