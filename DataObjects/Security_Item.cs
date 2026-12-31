using System.ComponentModel.DataAnnotations.Schema;

namespace wbm_common.DataObjects
{
    public class Security_Item
    {
        public class Search : SearchCreatedLast_Base
        {
            public List<int> ListItemCategoryID { get; set; }

            public string TagID { get; set; }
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
            public int ItemCategoryID { get; set; }

            public string TagID { get; set; }
        }

        public class dbRowExtended : dbRow
        {
            public string ItemCategory_PublicID { get; set; }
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

            rtn.ItemCategoryID = ext.ItemCategoryID;
            rtn.TagID = ext.TagID;

            return rtn;
        }

    }
}
