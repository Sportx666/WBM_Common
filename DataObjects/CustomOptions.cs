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
    public class CustomOptions : ChangeTracking
    {
        public class Search : SearchCreatedLast_Base
        {
            public List<int> ListCompanyID { get; set; }
            public List<int> ListCategoryID { get; set; }
            public List<int> ListOwnerID { get; set; }
            public List<int> ListSiteID { get; set; }
            public List<int> ListCarrierID { get; set; }
            public List<int> ListStockID { get; set; }

            public enum SearchModeType
            {
                Undefined = 0,
                SingleID = 1,
                AllRecords = 2,
                AllForCompany = 3,
                AllForOwner = 4,
                AllNoExtended = 5,
                ListID = 6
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
                else if (SearchMode == SearchModeType.AllForCompany)
                {
                    if (ListCompanyID == null || ListCompanyID.Count != 1)
                    if (ID <= 0)
                    {
                        rtnVal = false;
                        ValidationErrors.Add(new Tuple<string, string>("CompanyID", "Single CompanyID must be specified."));
                    }
                }
                else if (SearchMode == SearchModeType.AllForCompany)
                {
                    if (ListOwnerID == null || ListOwnerID.Count != 1)
                        if (ID <= 0)
                        {
                            rtnVal = false;
                            ValidationErrors.Add(new Tuple<string, string>("OwnerID", "Single OwnerID must be specified."));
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
                sb.Append(@"SELECT CustomOptions.*,
                            Company.ShortName AS Company_ShortName,
                            Category.PublicID AS Category_PublicID,
                            Site.PublicID AS Site_PublicID,
                            Owner.Name AS Owner_Name,
                            Carreir.PublicID AS Carrier_PublicID,
                            Stock.ProductCode AS Stock_ProductCode,
                           Security_User.PublicID as Created_UserPublicID
                    FROM CustomOptions 
                        LEFT JOIN Company ON CustomOptions.CompanyID = Company.ID
                        LEFT JOIN Category ON CustomOptions.CategoryID = CustomCategory.ID
                        LEFT JOIN Site ON CustomOptions.SiteID = Site.ID
                        LEFT JOIN Owner ON CustomOptions.OwnerID = Owner.ID
                        LEFT JOIN Carrier ON CustomOptions.CarrierID = Carrier.ID
                        LEFT JOIN Stock ON CustomOptions.StockID = Stock.ID
                        LEFT JOIN Security_User on CustomOptions.CreatedUserID = Security_User.ID
                    WHERE 1=1");

                string generateSQL = null;
                List<SqlParameter> generateListParamater = null;

                if (DataObjectSQLGenerator.ListCompanyID(ListCompanyID, out generateSQL, out generateListParamater, "CustomOptions."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListCarrierID(ListCarrierID, out generateSQL, out generateListParamater, "CustomOptions."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListCategoryID(ListCategoryID, out generateSQL, out generateListParamater, "CustomOptions."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListOwnerID(ListOwnerID, out generateSQL, out generateListParamater, "CustomOptions."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListSiteID(ListSiteID, out generateSQL, out generateListParamater, "CustomOptions."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListStockID(ListStockID, out generateSQL, out generateListParamater, "CustomOptions."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (BaseGenerateSqlQuery("CustomOptions", out generateSQL, out generateListParamater))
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

            [Required(AllowEmptyStrings = false, ErrorMessage = "ID is required")]
            public string PublicID { get; set; }

            [Range(1, int.MaxValue, ErrorMessage = "CategoryID is required")]
            public int CategoryID { get; set; }

            [Range(0, int.MaxValue, ErrorMessage = "SortOrder is required")]

            public int SortOrder { get; set; }
            public int? SiteID { get; set; }

            public int? OwnerID { get; set; }
            public int? CarrierID { get; set; }
            public int? StockID { get; set; }

            public int? int_1 {  get; set; }

            public int? int_2 {  get; set; }

            public decimal? decimal_1 { get; set; }  

            public decimal? decimal_2 { get; set; }

            public Boolean? boolean_1 { get; set; }

            public Boolean? boolean_2 { get; set; }

            public string? string_1 { get; set; }

            public string? string_2 { get; set; }
        }

        public class dbRowExtended : dbRow
        {
            public string? Company_ShortName { get; set; }
            public string? Category_PublicID { get; set; }
            public string? Owner_Name { get; set; }
            public string? Site_PublicID { get; set; }
            public string? Carrier_PublicID { get; set; }
            public string? Stock_ProductCode { get; set; }
            public string? Created_UserPublicID { get; set; }

            public static dbRowExtended CastFromdbRow(dbRow s)
            {
                dbRowExtended r = new dbRowExtended();
                r.ID = s.ID;
                r.CompanyID = s.CompanyID;
                r.PublicID = s.PublicID;
                r.CategoryID = s.CategoryID;
                r.SortOrder = s.SortOrder;
                if (s.OwnerID != null)
                    r.OwnerID = s.OwnerID;

                if (s.SiteID != null)
                    r.SiteID = s.SiteID;

                if (s.CarrierID != null)
                    r.CarrierID = s.CarrierID;

                if (s.StockID != null)
                    r.StockID = s.StockID;

                if (s.int_1.HasValue)
                    r.int_1 = s.int_1.Value;

                if (s.int_2.HasValue)
                    r.int_2 = s.int_2.Value;

                if (s.decimal_1.HasValue) 
                    r.decimal_1 = s.decimal_1.Value;

                if (s.decimal_2.HasValue)
                    r.decimal_2 = s.decimal_2.Value;

                if (s.boolean_1.HasValue)
                    r.boolean_1 = s.boolean_1.Value;

                if (s.boolean_2.HasValue)
                   r.boolean_2 = s.boolean_2.Value;

                if (s.string_1 != null)
                    r.string_1 = s.string_1;

                if (s.string_2 != null)
                    r.string_2 = s.string_2;

                r.DeletedFlag = s.DeletedFlag;

                r.CreatedDateTime = s.CreatedDateTime;
                r.CreatedMethod = s.CreatedMethod;
                r.CreatedUserID = s.CreatedUserID;

                r.LastAmendedDateTime = s.LastAmendedDateTime;
                r.LastAmendedMethod = s.LastAmendedMethod;
                r.LastAmendedUserID = s.LastAmendedUserID;

                return r;
            }

        }
        public dbRowExtended dbRowExtended_instance { get; set; }

        public class SearchResult
        {
            public List<dbRow> ListResult { get; set; }
        }
        [JsonIgnore]
        public static readonly List<string> MyRequiredList = new List<string> { "CompanyID",  "PublicID", "CategoryID", "SortOrder" };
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
                        new ChangeTrackerData("PublicID", "ID"),
                        new ChangeTrackerData("CategoryID", "Category"),
                        new ChangeTrackerData("SortOrder", "Sort Order"),
                        new ChangeTrackerData("SiteID", "Site ID"),
                        new ChangeTrackerData("OwnerID", "Owner ID"),
                        new ChangeTrackerData("CarrierID", "Carrier ID"),
                        new ChangeTrackerData("StockID", "Stock ID"),
                        new ChangeTrackerData("int_1", "integer 1"),
                        new ChangeTrackerData("int_2", "integer 2"),
                        new ChangeTrackerData("decimal_1", "decimal 1"),
                        new ChangeTrackerData("decimal_2", "decimal 2"),
                        new ChangeTrackerData("boolean_1", "boolean 1"),
                        new ChangeTrackerData("boolean_2", "boolean 2"),
                        new ChangeTrackerData("string_1", "string 1"),
                        new ChangeTrackerData("string_2", "string 2")
                    };
                }
                return _ListChangeTrackerData;
            }
        }
        public static dbRow CastExtendedAsdbRow(dbRowExtended ext)
        {
            dbRowCreatedLast_Base rtnsub = dbRowCreatedLast_Base.CastExtendedAsdbRow(ext, new dbRowExtended());
            dbRow rtn = (dbRow)rtnsub;

            rtn.boolean_1 = ext.boolean_1;
            rtn.boolean_2 = ext.boolean_2;
            rtn.CarrierID = ext.CarrierID;
            rtn.CategoryID = ext.CategoryID;
            rtn.CompanyID = ext.CompanyID;
            rtn.decimal_1 = ext.decimal_1;
            rtn.decimal_2 = ext.decimal_2;
            rtn.int_1 = ext.int_1;
            rtn.int_2 = ext.int_2;
            rtn.OwnerID = ext.OwnerID;
            rtn.SiteID = ext.SiteID;
            rtn.StockID = ext.StockID;
            rtn.string_1 = ext.string_1;
            rtn.string_2 = ext.string_2;
            rtn.PublicID = ext.PublicID;
            rtn.SortOrder = ext.SortOrder;

            return rtn;
        }

    }
}
