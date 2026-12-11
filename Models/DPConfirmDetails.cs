using System;
using System.Collections.Generic;
using System.Text;

namespace Amino_Post_GR_DP_LiveSales.Models
{
    public class DPConfirmDetails
    {
        public string docno { get; set; }
        public string itemcode { get; set; }
        public string itemdesc { get; set; }
        public DateTime? hauldate { get; set; }
        public double farmhd { get; set; }
        public double farmkg { get; set; }
        public double unitprice { get; set; }
        public string farmcode { get; set; }
        public string houseno { get; set; }
        public string projcode { get; set; }
        public string plantcode { get; set; }
        public double planthd { get; set; }
        public double plantkg { get; set; }
        public double doahd { get; set; }
        public double doakg { get; set; }
        public double daahd { get; set; }
        public double daakg { get; set; }
        public double unhanghd { get; set; }
        public double unhangkg { get; set; }
        public double smallhd { get; set; }
        public double smallkg { get; set; }
        public double sehd { get; set; }
        public double sekg { get; set; }
        public double coop { get; set; }
        public double uniformity { get; set; }
        public double forecast { get; set; }
    }
}
