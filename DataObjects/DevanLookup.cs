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
    public class DevanLookup : ChangeTracking
    {
        public class Search : SearchCreatedLast_Base
        {
            public List<int> ListCompanyID { get; set; }
            public List<int> ListOwnerID { get; set; }
            public List<int> ListSiteID { get; set; }
            public List<int> ListContainerSizeID { get; set; }

            public List<int> ListContainerUnLoadTypeID { get; set; }

            public int? MaximumSKUCount_min { get; set; }

            public int? MaximumSKUCount_max { get; set; }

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

                    if (!DataObjectValidator.IntMinMax("MaximumSKUCount", MaximumSKUCount_min, MaximumSKUCount_max, out List<Tuple<string, string>> ListLocalValidationErrors))
                    {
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
                sb.Append(@"SELECT DevanLookup.*,
                            Site.PublicID AS Site_PublicID,
                            Company.ShortName AS Company_ShortName,
                            Owner.Name AS Owner_Name,
                            ContainerSize.PublicID AS ContainerSize_PublicID,
                            ContainerUnLoadType.PublicID as ContainerUnloadType_PublicID,
                           Security_User.PublicID as Created_UserPublicID
                    FROM DevanLookup 
                        LEFT JOIN Site ON DevanLookup.SiteID = Site.ID
                        LEFT JOIN Company ON DevanLookup.CompanyID = Company.ID
                        LEFT JOIN Owner ON DevanLookup.OwnerID = Owner.ID
                        LEFT JOIN ContainerSize ON DevanLookup.ContainerSizeID = ContainerSize.ID
                        LEFT JOIN ContainerUnLoadType on DevanLookup.ContainerUnLoadTypeID = ContainerUnLoadType.ID
                        LEFT JOIN Security_User on DevanLookup.CreatedUserID = Security_User.ID
                    WHERE 1=1");

                string generateSQL = null;
                List<SqlParameter> generateListParamater = null;

                if (DataObjectSQLGenerator.ListCompanyID(ListCompanyID, out generateSQL, out generateListParamater, "DevanLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListOwnerID(ListOwnerID, out generateSQL, out generateListParamater, "DevanLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListSiteID(ListSiteID, out generateSQL, out generateListParamater, "DevanLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListContainerSizeID(ListContainerSizeID, out generateSQL, out generateListParamater, "DevanLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListContainerUnLoadTypeID(ListContainerUnLoadTypeID, out generateSQL, out generateListParamater, "DevanLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.Int_MinMax("MaximumSKUCount", MaximumSKUCount_min, MaximumSKUCount_max, out generateSQL, out generateListParamater, "DevanLookup."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (BaseGenerateSqlQuery("DevanLookup", out generateSQL, out generateListParamater))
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
            [Range(1, int.MaxValue, ErrorMessage = "ContainerSizeID is required")]
            public int ContainerSizeID { get; set; }
            [Range(1, int.MaxValue, ErrorMessage = "ContainerUnLoadTypeID is required")]
            public int ContainerUnLoadTypeID { get; set; }
            [Range(1, int.MaxValue, ErrorMessage = "MaximumSKUCount is required")]
            public int MaximumSKUCount { get; set; }
            [Required(AllowEmptyStrings = false, ErrorMessage = "RateCollectionRateChargeCode is required")]
            public string RateCollectionRateChargeCode { get; set; }
        }

        public class dbRowExtended : dbRow
        {
            public string? Company_ShortName { get; set; }
            public string? Owner_Name { get; set; }
            public string? Site_PublicID { get; set; }
            public string? ContainerSize_PublicID { get; set; }
            public string? ContainerUnLoadType_PublicID { get; set; }
            public string? Created_UserPublicID { get; set; }

        }
        public dbRowExtended dbRowExtended_instance { get; set; }

        public class SearchResult
        {
            public List<dbRow> ListResult { get; set; }
        }
        [JsonIgnore]
        public static readonly List<string> MyRequiredList = new List<string> { "CompanyID", "SiteID", "OwnerID", "ContainerSizeID", "ContainerUnLoadTypeID", "MaximumSKUCount", "RateCollectionRateChargeCode" };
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
                        new ChangeTrackerData("ContainerSizeID", "Container Size ID"),
                        new ChangeTrackerData("ContainerUnLoadTypeID", "Container UnLoad Type ID"),
                        new ChangeTrackerData("MaximumSKUCount", "Maximum SKU Count"),
                        new ChangeTrackerData("RateCollectionRateChargeCode", "Rate Collection Rate Chargecode")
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
            rtn.ContainerSizeID = ext.ContainerSizeID;
            rtn.ContainerUnLoadTypeID = ext.ContainerUnLoadTypeID;
            rtn.MaximumSKUCount = ext.MaximumSKUCount;
            rtn.OwnerID = ext.OwnerID;
            rtn.RateCollectionRateChargeCode = ext.RateCollectionRateChargeCode;
            rtn.SiteID = ext.SiteID;

            return rtn;
        }

    }
}
