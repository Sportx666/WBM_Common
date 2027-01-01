using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace wbm_common.Paperless_DB_DataObjects
{
    // A pallet as it was when it was received. Only the columns the storage charges need
    [Table("WBM_PALLET_DW_ASATINSERT")]
    public class InboundPallet
    {
        [Key]
        public string KEYID { get; set; }
        [Column("SITE.NO")]
        public string? SITE_NO { get; set; }
        public string? PAL_NO { get; set; }
        public string? PROD_NO { get; set; }
        public string? CUR_POSITION { get; set; }
        public decimal? PAL_WEIGHT { get; set; }
        public decimal? PAL_HEIGHT { get; set; }
        // Receipt number, which starts with the customer's code
        public string? SUPP_ORD_NO { get; set; }
        public DateTime? DATE_RECV { get; set; }
        public TimeSpan? TIME_RECV { get; set; }
        public string? PAL_TYPE { get; set; }
    }
}
