using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using wbm_common.Utility;

namespace wbm_common.DataObjects
{
    public class FuelLevyRate : ChangeTracking
    {
        public class Search : SearchCreatedLast_Base
        {
            public Decimal? FuelLevyRateMin { get; set; }
            public Decimal? FuelLevyRateMax { get; set; }

            public List<int> ListFuelLevyDefnID { get; set; }

            public DateTime? DateOfChange_from { get; set; }
            public DateTime? DateOfChange_to { get; set; }
            // do we want to have date of change to min and max and same for from?

            public enum SearchModeType
            {
                Undefined = 0,
                SingleID = 1,
                AllRecords = 2,
                ListFuelLevyDefnID = 3
            }

            public SearchModeType SearchMode { get; set; } = SearchModeType.Undefined;
            public void SetSearchMode()
            {
                if (ID > 0)
                {
                    SearchMode = SearchModeType.SingleID;
                }
                else if (ListFuelLevyDefnID != null && ListFuelLevyDefnID.Count() > 0)
                {
                    SearchMode = SearchModeType.ListFuelLevyDefnID;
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
                else if (SearchMode == SearchModeType.ListFuelLevyDefnID)
                {
                    if (ListFuelLevyDefnID == null || ListFuelLevyDefnID.Count() == 0)
                    {
                        rtnVal = false;
                        ValidationErrors.Add(new Tuple<string, string>("FuelLevyDefnID", "FuelLevyDefnID must be populated."));
                    }
                }
                else
                {
                    // Validate each field as required

                    if (!DataObjectValidator.DateMinMax("DateOfChange", DateOfChange_from, DateOfChange_to, out ListLocalValidationErrors))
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
                sb.Append(@"SELECT FuelLevyRate.*,
                                 FuelLevyDefn.PublicID as FuelLevyDefnID_PublicID
                            FROM FuelLevyRate
                                 LEFT JOIN FuelLevyDefn  on FuelLevyDefn.ID = FuelLevyRate.FuelLevyDefnID
                            WHERE 1=1");

                string generateSQL = null;
                List<SqlParameter> generateListParamater = null;


                if (DataObjectSQLGenerator.Decimal_MinMax("FuelLevyRate", FuelLevyRateMin, FuelLevyRateMax, out generateSQL, out generateListParamater, "FuelLevyRate."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.ListIntID("FuelLevyDefnID", ListFuelLevyDefnID, out generateSQL, out generateListParamater, "FuelLevyRate."))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (DataObjectSQLGenerator.Date_FromTo("DateOfChange", DateOfChange_from, DateOfChange_to, out generateSQL, out generateListParamater))
                {
                    sb.Append(generateSQL);
                    if (generateListParamater != null)
                        ListSqlParameter.AddRange(generateListParamater);
                }

                if (BaseGenerateSqlQuery("FuelLevyRate", out generateSQL, out generateListParamater))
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
            [Range(1, int.MaxValue, ErrorMessage = "FuelLevyDefnID is required")]
            public int FuelLevyDefnID { get; set; }
            public DateTime? DateFrom { get; set; }
            public DateTime? DateTo { get; set; }
            [Required(ErrorMessage = "FuelLevyRate is required")]
            public Decimal FuelLevyRate { get; set; }
        }

        public class dbRowExtended : dbRow
        {
            public string? FuelLevyDefnID_PublicID { get; set; }

        }
        public dbRowExtended dbRowExtended_instance { get; set; }


        public class SearchResult
        {
            public List<dbRow> ListResult { get; set; }
        }
        [JsonIgnore]
        public static readonly List<string> MyRequiredList = new List<string> { "FuelLevyDefnID", "FuelLevyRate" };
        private static List<ChangeTrackerData> _ListChangeTrackerData;

        public static List<ChangeTrackerData> ListChangeTrackerData
        {
            get
            {
                if (_ListChangeTrackerData == null)
                {
                    _ListChangeTrackerData = new List<ChangeTrackerData>()
                    {
                        new ChangeTrackerData("FuelLevyDefnID", "Fuel Levy Defn ID"),
                        new ChangeTrackerData("DateFrom", "Date From"),
                        new ChangeTrackerData("DateTo", "Date To"),
                        new ChangeTrackerData("FuelLevyRate", "Fuel Levy Rate", true)
                    };
                }
                return _ListChangeTrackerData;
            }
        }
        public static dbRow CastExtendedAsdbRow(dbRowExtended ext)
        {
            dbRowCreatedLast_Base rtnsub = dbRowCreatedLast_Base.CastExtendedAsdbRow(ext, new dbRowExtended());
            dbRow rtn = (dbRow)rtnsub;

            rtn.FuelLevyDefnID = ext.FuelLevyDefnID;
            rtn.DateFrom = ext.DateFrom;
            rtn.DateTo = ext.DateTo;
            rtn.FuelLevyRate = ext.FuelLevyRate;

            return rtn;
        }


    }
}
