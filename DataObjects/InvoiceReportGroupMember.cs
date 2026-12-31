using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace wbm_common.DataObjects
{
    public class InvoiceReportGroupMember : ChangeTracking
    {
        public class Search : SearchCreatedLast_Base
        {

            public string RateCollectionChargeCode{ get; set; }

            public enum SearchModeType
            {
                Undefined = 0,
                SingleID = 1,
                AllRecords = 2,
                ListID = 3
            }

            public SearchModeType SearchMode { get; set; } = SearchModeType.Undefined;

            public void SetSearchMode()
            {
                if (ID > 0)
                {
                    SearchMode = SearchModeType.SingleID;
                }
                else if (ListID != null && ListID.Count > 0)
                {
                    SearchMode = SearchModeType.ListID;
                }
                else
                    SearchMode = SearchModeType.Undefined;
            }

            public System.Boolean IsValid()
            {
                ValidationErrors = new List<Tuple<string, string>>();

                System.Boolean rtnVal = true; // assume valid
                if (SearchMode == SearchModeType.AllRecords)
                {
                    // all records - no mandatory fields
                }
                else if (SearchMode == SearchModeType.SingleID)
                {
                    if (ID <= 0)
                    {
                        rtnVal = false;
                        ValidationErrors.Add(new Tuple<string, string>("ID", "Single ID must be specified."));
                    }
                }
                else if (SearchMode == SearchModeType.ListID)
                {
                    if (ListID == null || ListID.Count == 0)
                    {
                        rtnVal = false;
                        ValidationErrors.Add(new Tuple<string, string>("ListID", "ListID must be populated."));
                    }
                }
                else
                {
                    // Validate each field as required

                    if (!BaseIsValid(out ListLocalValidationErrors))
                    {
                        ValidationErrors.AddRange(ListLocalValidationErrors);
                    }
                }

                if (ValidationErrors.Count > 0)
                {
                    rtnVal = false;
                }

                return rtnVal;
            }

            public void GenerateSqlQuery()
            {
                ListSqlParameter = new List<SqlParameter>();

                StringBuilder sb = new StringBuilder();
                sb.Append(@"SELECT InvoiceReportGroupMember.*,
                            InvoiceReportGroupDefn.PublicID as InvoiceReportGroupDefn_PublicID,
                            InvoiceReportGroup.PublicID as InvoiceReportGroup_PublicID
                    FROM InvoiceReportGroupMember 
                        LEFT JOIN InvoiceReportGroupDefn ON InvoiceReportGroupMember.InvoiceReportGroupDefnID = InvoiceReportGroupDefn.ID
                        LEFT JOIN InvoiceReportGroup ON InvoiceReportGroupMember.InvoiceReportGroupID = InvoiceReportGroup.ID
                    WHERE 1=1");

                string generateSQL = null;
                List<SqlParameter> generateListParamater = null;

                if (!string.IsNullOrEmpty(RateCollectionChargeCode))
                {
                    sb.Append(" AND InvoiceReportGroupMember.RateCollectionChargeCode like '%' + @RateCollectionChargeCode + '%'");
                    ListSqlParameter.Add(new SqlParameter("@RateCollectionChargeCode", RateCollectionChargeCode));
                }

                if (BaseGenerateSqlQuery("InvoiceReportGroupMember",out generateSQL, out generateListParamater))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                SqlQuery = sb.ToString();
            }
        }

        public dbRow dbRow_instance { get; set; }
        public class dbRow : dbRowCreatedLast_Base
        {
            [Range(1, int.MaxValue, ErrorMessage = "CompanyID is required")]
            public int CompanyID { get; set; }
            [Range(1, int.MaxValue, ErrorMessage = "InvoiceReportGroupDefnID is required")]
            public int InvoiceReportGroupDefnID { get; set; }
            [Range(1, int.MaxValue, ErrorMessage = "InvoiceReportGroupID is required")]
            public int InvoiceReportGroupID { get; set; }
            [Required(AllowEmptyStrings = false, ErrorMessage = "RateCollectionChargeCode is required")]
            public string RateCollectionChargeCode { get; set; }
        }
        public class dbRowExtended : dbRow
        {
            public string? InvoiceReportGroupDefn_PublicID { get; set; }
            public string? InvoiceReportGroup_PublicID { get; set; }
        }

        public dbRowExtended dbRowExtended_instance { get; set; }

        public class SearchResult
        {
            public List<dbRow> ListResult { get; set; }
        }
        [JsonIgnore]
        public static readonly List<string> MyRequiredList = new List<string> { "CompanyID", "InvoiceReportGroupDefnID", "InvoiceReportGroupID", "RateCollectionChargeCode"};
        private static List<ChangeTrackerData> _ListChangeTrackerData;

        public static List<ChangeTrackerData> ListChangeTrackerData
        {
            get
            {
                if (_ListChangeTrackerData == null)
                {
                    _ListChangeTrackerData = new List<ChangeTrackerData>()
                    {
                        new ChangeTrackerData("CompanyID", "Company ID"),
                        new ChangeTrackerData("InvoiceReportGroupDefnID", "Invoice Report Group Defn ID"),
                        new ChangeTrackerData("InvoiceReportGroupID", "Invoice Report Group ID"),
                        new ChangeTrackerData("RateCollectionChargeCode", "Charge Code")
                    };
                }
                return _ListChangeTrackerData;
            }
        }

        public static dbRow CastExtendedAsdbRow(dbRowExtended ext)
        {
            dbRowCreatedLast_Base rtnsub = dbRowCreatedLast_Base.CastExtendedAsdbRow(ext, new dbRowExtended());
            dbRow rtn = (dbRow)rtnsub;

            rtn.CompanyID = ext.CompanyID;
            rtn.InvoiceReportGroupDefnID = ext.InvoiceReportGroupDefnID;
            rtn.InvoiceReportGroupID = ext.InvoiceReportGroupID;
            rtn.RateCollectionChargeCode = ext.RateCollectionChargeCode;

            return rtn;
        }

    }
}
