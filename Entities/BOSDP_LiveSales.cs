using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Amino_Post_GR_DP_LiveSales.Entities
{
    public class BOSDP_LiveSales
    {
        [Key]
        public long ID { get; set; }
        public string? DOCSERIES { get; set; }
        public DateTime? DOCDATE { get; set; }
        public DateTime? TAXDATE { get; set; }
        public DateTime? DOCDUEDATE { get; set; }
        public string? REMARKS { get; set; }
        public string? REFERENCE2 { get; set; }
        public string? MOVEMENTTYPE { get; set; }
        public string? ITEMCODE { get; set; }
        public double QUANTITY { get; set; }
        public double UNITPRICE { get; set; }
        public double? LINETOTAL { get; set; }
        public string? WHSCODE { get; set; }
        public double ITEMCOST { get; set; }
        public string? DRCODE { get; set; }
        public string? PROJCODE { get; set; }
        public string? UOM { get; set; }
        public double SECQTY { get; set; }
        public string? SECUOM { get; set; }
        public string? WANO { get; set; }
        public string? AMINOREFNO { get; set; }
        public string? STSTYPE { get; set; }
        public string? STSDOCNO { get; set; }
        public bool? ISSENT { get; set; } = false;
        public bool? ISERROR { get; set; } = false;
        public bool? ISPOSTEDCSV { get; set; } = false;
        public string? ERRORMESSAGE { get; set; }
        public bool? ISRERUN { get; set; } = false;
        public DateTime? RERUNAT { get; set; }
        public int? RERUNATTEMPT { get; set; } = 0;
        public bool? ISCANCELLED { get; set; } = false;
        public string? CANCELLEDBY { get; set; }
        public DateTime? CANCELLEDAT { get; set; }
        public DateTime? SENTAT { get; set; }
        public DateTime? POSTEDCSVAT { get; set; }
        public string? CANCELLATIONREMARKS { get; set; }
        public string? FILENAME { get; set; }
        public string? BOSITEMCODE { get; set; }
        public string? BOSFRMWHSCODE { get; set; }
        public string? BOSTOWHSCODE { get; set; }
        public string? TRTYPE { get; set; }
        public string? ITEMDESC { get; set; }
        public double FARMHDS { get; set; }
        public double FARMKGS { get; set; }
        public string? FROMMAINWHSCODE { get; set; }
        public string? FROMWHSCODE { get; set; }
        public string? FROMPROFITCENTER { get; set; }
        public string? TOWHSCODE { get; set; }
        public string? TOPROFITCENTER { get; set; }
        public string? IO { get; set; }
        public double PLANTHDS { get; set; }
        public double PLANTKGS { get; set; }
        public double DOAHDS { get; set; }
        public double DOAKGS { get; set; }
        public double DAAHDS { get; set; }
        public double DAAKGS { get; set; }
        public double UBHDS { get; set; }
        public double UBKGS { get; set; }
        public double SBHDS { get; set; }
        public double SBKGS { get; set; }
        public double SEHDS { get; set; }
        public double SEKGS { get; set; }
        public double COOPS { get; set; }
        public double UNIFORMITY { get; set; }
        public double FORECAST { get; set; }
        public string? AMINOITEMCODE { get; set; }
        public string? AMINOFROMWHSCODE { get; set; }
        public string? AMINOTOWHSCODE { get; set; }
        public string? AMINOIO { get; set; }
        public bool? ISGRCREATED { get; set; } = false;
        public bool? ISGRPOSTED { get; set; } = false;
        public bool? ISDPCONFIRM { get; set; } = false;
        public string? GRDOCNO { get; set; }
        public string? DPCONFIRMNO { get; set; }
        public string? PLATENO { get; set; }
        public DateTime? HAULDATE { get; set; }
    }
}
