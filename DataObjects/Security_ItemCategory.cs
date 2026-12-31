using static wbm_common.DataObjects.TransactionSource.Search;

namespace wbm_common.DataObjects
{
    public class Security_ItemCategory
    {
        public class Search : SearchCreatedLast_Base
        {
            public int ID { get; set; }

            public string PublicID { get; set; }

            public string Description { get; set; }
            public enum SearchModeType
            {
                AllRecords = 2,
                ListID = 3
            }
            public SearchModeType SearchMode { get; set; }
            public void SetSearchMode()
            {
                if (ListID != null && ListID.Count > 0)
                {
                    SearchMode = SearchModeType.ListID;
                }
                else
                    SearchMode = SearchModeType.AllRecords;
            }

        }

        public class dbRow : dbRowCreatedLast_Base
        {
            public string PublicID { get; set; }
            public string Description { get; set; }
        }

        public class dbRowExtended : dbRow
        {
            public string? Created_UserPublicID { get; set; }

        }
        public dbRowExtended dbRowExtended_instance { get; set; }


        public class SearchResult
        {
            public List<dbRow> ListResult { get; set; }
        }

        public static dbRow CastExtendedAsdbRow(dbRowExtended ext)
        {
            dbRowCreatedLast_Base rtnsub = dbRowCreatedLast_Base.CastExtendedAsdbRow(ext, new dbRowExtended());
            dbRow rtn = (dbRow)rtnsub;

            rtn.Description = ext.Description;
            rtn.PublicID = ext.PublicID;

            return rtn;
        }

    }
}
