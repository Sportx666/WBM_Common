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
    // Which rate a customer pays for storage or pallet hire at a site.
    //   Storage lines: PalletTypeID is 0. PalletStorageTypeID is the location's storage type, 0 is the customer's standard
    //                  rate at the site for any other location type. MaximumHeight (mm) and MaximumWeight (kg) are the
    //                  largest pallet the line takes, 0 means no limit.
    //   Hire lines:    PalletTypeID is the pallet type and the other three are 0.
    // RateCollectionRateChargeCode is a charge code in the customer's rates, or NOCHARGE.
    // StorageDataHolder picks the line.
    public class StorageLookup : ChangeTracking
    {
        public class Search : SearchCreatedLast_Base
        {
            public List<int> ListCompanyID { get; set; }
            public List<int> ListOwnerID { get; set; }
            public List<int> ListSiteID { get; set; }
            public List<int> ListPalletStorageTypeID { get; set; }
            public List<int> ListPalletTypeID { get; set; }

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

                    if (!BaseIsValid(out List<Tuple<string, string>> ListLocalValidationErrors))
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
                sb.Append(@"SELECT StorageLookup.*,
                            Site.PublicID AS Site_PublicID,
                            Company.ShortName AS Company_ShortName,
                            Owner.Name AS Owner_Name,
                            PalletStorageType.PublicID AS PalletStorageType_PublicID,
                            PalletType.PublicID AS PalletType_PublicID,
                           Security_User.PublicID as Created_UserPublicID
                    FROM StorageLookup 
                        LEFT JOIN Site ON StorageLookup.SiteID = Site.ID
                        LEFT JOIN Company ON StorageLookup.CompanyID = Company.ID
                        LEFT JOIN Owner ON StorageLookup.OwnerID = Owner.ID
                        LEFT JOIN PalletStorageType ON StorageLookup.PalletStorageTypeID = PalletStorageType.ID
                        LEFT JOIN PalletType ON StorageLookup.PalletTypeID = PalletType.ID
                        LEFT JOIN Security_User on StorageLookup.CreatedUserID = Security_User.ID
                    WHERE 1=1");

                string generateSQL = null;
                List<SqlParameter> generateListParamater = null;

                if (DataObjectSQLGenerator.ListCompanyID(ListCompanyID, out generateSQL, out generateListParamater, "StorageLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListOwnerID(ListOwnerID, out generateSQL, out generateListParamater, "StorageLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListSiteID(ListSiteID, out generateSQL, out generateListParamater, "StorageLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListPalletStorageTypeID(ListPalletStorageTypeID, out generateSQL, out generateListParamater, "StorageLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListIntID("PalletTypeID", ListPalletTypeID, out generateSQL, out generateListParamater, "StorageLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (BaseGenerateSqlQuery("StorageLookup", out generateSQL, out generateListParamater))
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
            [Range(1, int.MaxValue, ErrorMessage = "OwnerID is required")]
            public int OwnerID { get; set; }
            [Range(1, int.MaxValue, ErrorMessage = "SiteID is required")]
            public int SiteID { get; set; }
            public int PalletStorageTypeID { get; set; }
            public int PalletTypeID { get; set; }
            public int MaximumHeight { get; set; }
            public Decimal MaximumWeight { get; set; }
            [Required(AllowEmptyStrings = false, ErrorMessage = "RateCollectionRateChargeCode is required")]
            public string RateCollectionRateChargeCode { get; set; }
        }

        public class dbRowExtended : dbRow
        {
            public string? Company_ShortName { get; set; }
            public string? Owner_Name { get; set; }
            public string? Site_PublicID { get; set; }
            public string? PalletStorageType_PublicID { get; set; }
            public string? PalletType_PublicID { get; set; }
            public string? Created_UserPublicID { get; set; }

        }
        public dbRowExtended dbRowExtended_instance { get; set; }

        public class SearchResult
        {
            public List<dbRow> ListResult { get; set; }
        }
        [JsonIgnore]
        public static readonly List<string> MyRequiredList = new List<string> { "CompanyID", "SiteID", "OwnerID", "RateCollectionRateChargeCode" };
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
                        new ChangeTrackerData("OwnerID", "Owner ID"),
                        new ChangeTrackerData("SiteID", "Site ID"),
                        new ChangeTrackerData("PalletStorageTypeID", "Pallet Storage Type ID"),
                        new ChangeTrackerData("PalletTypeID", "Pallet Type ID"),
                        new ChangeTrackerData("MaximumHeight", "Maximum Height"),
                        new ChangeTrackerData("MaximumWeight", "Maximum Weight", true),
                        new ChangeTrackerData("RateCollectionRateChargeCode", "Rate Collection Rate Charge Code")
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
            rtn.MaximumHeight = ext.MaximumHeight;
            rtn.MaximumWeight = ext.MaximumWeight;
            rtn.OwnerID = ext.OwnerID;
            rtn.PalletStorageTypeID = ext.PalletStorageTypeID;
            rtn.PalletTypeID = ext.PalletTypeID;
            rtn.RateCollectionRateChargeCode = ext.RateCollectionRateChargeCode;
            rtn.SiteID = ext.SiteID;

            return rtn;
        }

    }
}
