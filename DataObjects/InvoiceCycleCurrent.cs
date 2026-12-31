using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net;
using System.Text;
using wbm_common.Utility;

namespace wbm_common.DataObjects
{
    public class InvoiceCycleCurrent : ChangeTracking
    {
        public class Search : SearchCreatedLast_Base
        {
            public List<int> ListCompanyID { get; set; }
            public List<int> ListInvoiceCycleID { get; set; }

            public DateTime? CurrentPeriodEnding_from { get; set; }
            public DateTime? CurrentPeriodEnding_to { get; set; }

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
                    if (!DataObjectValidator.DateMinMax("CurrentPeriodEnding", CurrentPeriodEnding_from, CurrentPeriodEnding_to, out ListLocalValidationErrors))
                    {
                        rtnVal = false;
                        ValidationErrors.AddRange(ListLocalValidationErrors);
                    }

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
                sb.Append(@"SELECT InvoiceCycleCurrent.*,
                            InvoiceCycle.PublicID AS InvoiceCycle_PublicID,
                            Company.ShortName AS Company_ShortName,
                            Security_User.PublicID as Created_UserPublicID
                    FROM InvoiceCycleCurrent 
                        LEFT JOIN InvoiceCycle ON InvoiceCycleCurrent.InvoiceCycleID = InvoiceCycle.ID
                        LEFT JOIN Company ON InvoiceCycleCurrent.CompanyID = Company.ID
                        LEFT JOIN Security_User on InvoiceCycleCurrent.CreatedUserID = Security_User.ID
                    WHERE 1=1");

                string generateSQL = null;
                List<SqlParameter> generateListParamater = null;

                if (DataObjectSQLGenerator.ListCompanyID(ListCompanyID, out generateSQL, out generateListParamater, "InvoiceCycleCurrent."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListInvoiceCycleID(ListInvoiceCycleID, out generateSQL, out generateListParamater, "InvoiceCycleCurrent."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.Date_FromTo("CurrentPeriodEnding", CurrentPeriodEnding_from, CurrentPeriodEnding_to, out generateSQL, out generateListParamater, "InvoiceCycleCurrent."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (BaseGenerateSqlQuery("InvoiceCycleCurrent", out generateSQL, out generateListParamater))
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
            [Range(1, int.MaxValue, ErrorMessage = "InvoiceCycleID is required")]
            public int InvoiceCycleID { get; set; }
            [Required(ErrorMessage = "CurrentPeriodEnding is required")]
            public DateTime CurrentPeriodEnding { get; set; }
        }

        public class dbRowExtended : dbRow
        {
            public string? Company_ShortName { get; set; }
            public string? InvoiceCycle_PublicID { get; set; }
            public string? Created_UserPublicID { get; set; }

        }

        public dbRowExtended dbRowExtended_instance { get; set; }

        public class SearchResult
        {
            public List<dbRow> ListResult { get; set; }
        }
        [JsonIgnore]
        public static readonly List<string> MyRequiredList = new List<string> { "CompanyID", "InvoiceCycleID", "CurrentPeriodEnding" };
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
                        new ChangeTrackerData("InvoiceCycleID", "Invoice Cycle ID"),
                        new ChangeTrackerData("CurrentPeriodEnding", "Current Period Ending")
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
            rtn.CurrentPeriodEnding = ext.CurrentPeriodEnding;
            rtn.InvoiceCycleID = ext.InvoiceCycleID;

            return rtn;
        }

    }
}
