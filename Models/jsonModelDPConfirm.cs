using System;
using System.Collections.Generic;
using System.Text;

namespace Amino_Post_GR_DP_LiveSales.Models
{
    public class jsonModelDPConfirm
    {
        public string company { get; set; }
        public string branch { get; set; }
        public string userid { get; set; }
        public string jwt { get; set; }
        public string type { get; set; }
        public string reftype { get; set; }
        public string refno { get; set; }
        public DateTime? confirmdate { get; set; }
        public string plateno { get; set; }
        public List<DPConfirmDetails> details { get; set; } = new List<DPConfirmDetails>();
    }
}
