using System.ComponentModel.DataAnnotations.Schema;

namespace wbm_common.DataObjects
{
    public class Security_Role_Item
    {
        public class Search : SearchCreatedLast_Base
        {
            public int ID { get; set; }
            public List<int> ListRoleID { get; set; }
            public int ItemID { get; set; }

            public int? AccessLevel { get; set; }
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
            public int RoleID { get; set; }

            public int ItemID { get; set; }
            public int AccessLevel { get; set; }

        }

        public class dbRowExtended : dbRow
        {
            public string? Role_PublicID { get; set; }

            public string? Item_TagID { get; set; }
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

            rtn.RoleID = ext.RoleID;
            rtn.ItemID = ext.ItemID;
            rtn.AccessLevel = ext.AccessLevel;

            return rtn;
        }

    }
}
