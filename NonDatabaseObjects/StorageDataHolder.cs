using System;
using System.Collections.Generic;
using System.Linq;
using wbm_common.DataObjects;

namespace wbm_common.NonDatabaseObjects
{
    // Storage and pallet hire for one customer at one site. The stock on hand upload, the storage report and the storage
    // charges all use this class, so they always agree. It reads no data itself: the caller fills in the lists.
    //   1. ApplyRates         puts a storage rate on each stock on hand row
    //   2. Calculate          works out one week (Monday to Sunday) from the rows and the rates saved on them
    //   3. CreateTransactions turns that week into transactions
    public class StorageDataHolder
    {
        // Charge code for "do not charge". Also the PublicID of the pallet storage type for locations that are not charged
        public const string NoCharge = "NOCHARGE";
        // RateCode of the $0 rate given to a pallet with no rate
        public const string NoRate = "NORATE";
        // Charge code TransactionCosting in the API already uses for a minimum over a whole transaction
        public const string MinimumCharge = "MINCHG";
        // CustomOptions.PublicID for customers charged on their highest day. Everyone else is Monday's count plus inbound
        public const string PickOfTheWeek = "STORAGE_PICK_OF_WEEK";

        // StorageRateCodeFrom.PublicID: why a row has the rate it has
        public const string From_LocationTypeSize = "LOCTYPE_SIZE";
        public const string From_LocationType = "LOCTYPE";
        public const string From_SiteStandard = "SITE_STANDARD";

        private const int RateType_FlatPerUnit = 2;

        #region Filled in by the caller
        public int CompanyID { get; }
        public int SiteID { get; }
        public int OwnerID { get; }

        public Owner.dbRow Owner_Row { get; set; }
        public string Site_PublicID { get; set; }

        // For the rates
        public List<StorageLookup.dbRow> ListStorageLookup { get; set; } = new List<StorageLookup.dbRow>();
        public List<StorageRateCodeFrom.dbRow> ListStorageRateCodeFrom { get; set; } = new List<StorageRateCodeFrom.dbRow>();
        public List<Location.dbRow> ListLocation { get; set; } = new List<Location.dbRow>();
        public List<PalletStorageType.dbRow> ListPalletStorageType { get; set; } = new List<PalletStorageType.dbRow>();
        // Rows of the collection GetRateCollectionDefnID gives for each date used
        public List<RateCollection.dbRow> ListRateCollection { get; set; } = new List<RateCollection.dbRow>();
        // ApplyRates only needs the NORATE row; Calculate needs every rate code used and its table rates
        public List<RateCode.dbRow> ListRateCode { get; set; } = new List<RateCode.dbRow>();

        // Also needed for a week
        public List<TableRate.dbRow> ListTableRate { get; set; } = new List<TableRate.dbRow>();
        public List<PalletType.dbRow> ListPalletType { get; set; } = new List<PalletType.dbRow>();
        public List<CustomOptions.dbRow> ListCustomOptions { get; set; } = new List<CustomOptions.dbRow>();
        #endregion

        #region Results
        public DateTime WeekStart { get; private set; }
        public Boolean IsPickOfTheWeek { get; private set; }
        // The day charged for pick of the week; null for Monday plus inbound, or when there is nothing to charge
        public DateTime? PickedDay { get; private set; }

        // One per pallet charged
        public List<StorageLine> ListLine { get; private set; } = new List<StorageLine>();
        // One per rate. The report's summary and the transaction details both come from this
        public List<StorageCharge> ListCharge { get; private set; } = new List<StorageCharge>();
        // One per day with a stock on hand file, to show which day was the highest
        public List<StorageDay> ListDay { get; private set; } = new List<StorageDay>();
        public List<DateTime> ListMissingDay { get; private set; } = new List<DateTime>();
        public List<StorageException> ListException { get; private set; } = new List<StorageException>();

        // True when the charges must not be invoiced until the exceptions are fixed
        public Boolean OnHold { get { return ListException.Any(x => x.HoldsCharge); } }

        public class StorageLine
        {
            public DateTime ChargeDate { get; set; }
            public Boolean IsInbound { get; set; }
            public string PalletNumber { get; set; }
            public int LocationID { get; set; }
            public int StockID { get; set; }
            public int PalletTypeID { get; set; }
            public int PalletHeight { get; set; }
            public Decimal PalletWeight { get; set; }
            public int StorageRateCodeID { get; set; }
            public string StorageRateFrom { get; set; }
            public Decimal StorageAmount { get; set; }
            // 0 when the pallet has no hire
            public int HireRateCodeID { get; set; }
            public Decimal HireAmount { get; set; }

            // Names for the report, filled in by the caller
            public string? Location_PublicLocationID { get; set; }
            public string? Stock_ProductCode { get; set; }
            public string? PalletType_PublicID { get; set; }
            public string? StorageRateChargeCode { get; set; }
            public string? HireRateChargeCode { get; set; }
        }

        public enum ChargeType
        {
            Storage = 1,
            Minimum = 2,
            Hire = 3
        }

        public class StorageCharge
        {
            public ChargeType Type { get; set; }
            // 0, or higher once a price change part way through the week has split it
            public int PricePeriod { get; set; }
            public DateTime ChargeDate { get; set; }
            public int RateCodeID { get; set; }
            public string RateChargeCode { get; set; }
            public string Description { get; set; }
            public int Quantity { get; set; }
            public Decimal Rate { get; set; }
            public Decimal Amount { get; set; }
        }

        public class StorageDay
        {
            public DateTime Day { get; set; }
            public int PalletCount { get; set; }
            public Decimal StorageAmount { get; set; }
        }

        public class StorageException
        {
            public DateTime Date { get; set; }
            public string PalletNumber { get; set; }
            public int LocationID { get; set; }
            public string Problem { get; set; }
            public Boolean HoldsCharge { get; set; }
            // Name for the report, filled in by the caller
            public string? Location_PublicLocationID { get; set; }
        }
        #endregion

        public StorageDataHolder(int CompanyID, int SiteID, int OwnerID)
        {
            this.CompanyID = CompanyID;
            this.SiteID = SiteID;
            this.OwnerID = OwnerID;
        }

        // The database rows this class needs, added by sql/StorageLookup.sql. Empty when they are all there
        public List<string> MissingSetup()
        {
            List<string> Missing = new List<string>();
            foreach (string PublicID in new List<string> { From_LocationTypeSize, From_LocationType, From_SiteStandard, NoCharge, NoRate })
            {
                if (GetStorageRateCodeFromID(PublicID) == 0)
                    Missing.Add("StorageRateCodeFrom " + PublicID);
            }
            if (NoRateCodeID == 0)
                Missing.Add("RateCode " + NoRate);
            return Missing;
        }

        // The customer's rate collection on a date
        public static int GetRateCollectionDefnID(Owner.dbRow Owner_Row, DateTime Date)
        {
            if (Owner_Row.DateOfChange.HasValue && Date >= Owner_Row.DateOfChange.Value && Owner_Row.NewRateCollectionDefnID > 0)
                return Owner_Row.NewRateCollectionDefnID;
            return Owner_Row.CurrentRateCollectionDefnID;
        }

        #region Rates
        // Sets RateCodeID and StorageRateCodeFromID on this customer's rows and lists the ones with a problem in ListException.
        // The caller leaves out rows already invoiced: those never change
        public void ApplyRates(IEnumerable<StockOnHand.dbRow> ListStockOnHand)
        {
            foreach (StockOnHand.dbRow row in ListStockOnHand.Where(IsMine))
            {
                RateMatch Match = FindStorageRate(row);
                row.RateCodeID = Match.RateCodeID;
                row.StorageRateCodeFromID = GetStorageRateCodeFromID(Match.From);
                CheckRate(row);
            }
        }

        private class RateMatch
        {
            public int RateCodeID { get; set; }
            public string From { get; set; }
            public string Problem { get; set; }
        }

        // Works down until something matches: the location's storage type, then the customer's standard rate at the site,
        // then the $0 rate, which is flagged. Within a storage type the pallet takes the smallest line it fits, like a coin sorter
        private RateMatch FindStorageRate(StockOnHand.dbRow row)
        {
            Location.dbRow LocationRow = ListLocation.FirstOrDefault(x => x.ID == row.LocationID);
            int PalletStorageTypeID = LocationRow == null ? 0 : LocationRow.PalletStorageTypeID;
            string StorageType = ListPalletStorageType.FirstOrDefault(x => x.ID == PalletStorageTypeID)?.PublicID ?? "(not set)";

            if (StorageType == NoCharge)
                return new RateMatch { From = NoCharge };

            List<StorageLookup.dbRow> StorageLines = MyLookupLines().Where(x => x.PalletTypeID == 0).ToList();
            StorageLookup.dbRow Line = null;
            string From = "";

            if (PalletStorageTypeID > 0)
            {
                Line = SmallestFit(StorageLines.Where(x => x.PalletStorageTypeID == PalletStorageTypeID), row);
                if (Line != null)
                    From = Line.MaximumHeight > 0 || Line.MaximumWeight > 0 ? From_LocationTypeSize : From_LocationType;
            }
            if (Line == null)
            {
                Line = SmallestFit(StorageLines.Where(x => x.PalletStorageTypeID == 0), row);
                From = From_SiteStandard;
            }
            if (Line == null)
                return NoRateMatch("No storage rate for location type '" + StorageType + "'"
                    + (StorageLines.Any(x => x.PalletStorageTypeID == PalletStorageTypeID) ? " at this pallet's height and weight" : ""));

            if (Line.RateCollectionRateChargeCode == NoCharge)
                return new RateMatch { From = NoCharge };

            int RateCodeID = GetRateCodeID(Line.RateCollectionRateChargeCode, row.StockOnHandDate);
            if (RateCodeID == 0)
                return NoRateMatch("Charge code '" + Line.RateCollectionRateChargeCode + "' is not in the customer's rates");
            return new RateMatch { RateCodeID = RateCodeID, From = From };
        }

        private RateMatch NoRateMatch(string Problem)
        {
            return new RateMatch { RateCodeID = NoRateCodeID, From = NoRate, Problem = Problem };
        }

        private static StorageLookup.dbRow SmallestFit(IEnumerable<StorageLookup.dbRow> Lines, StockOnHand.dbRow row)
        {
            return Lines.Where(x => Fits(x.MaximumHeight, row.PalletHeight) && Fits(x.MaximumWeight, row.PalletWeight))
                .OrderBy(x => x.MaximumHeight == 0 ? int.MaxValue : x.MaximumHeight)
                .ThenBy(x => x.MaximumWeight == 0 ? Decimal.MaxValue : x.MaximumWeight)
                .ThenBy(x => x.ID)
                .FirstOrDefault();
        }

        // A pallet with no height or weight in the file only fits lines with no limit
        private static Boolean Fits(Decimal Maximum, Decimal Actual)
        {
            return Maximum == 0 || (Actual > 0 && Actual <= Maximum);
        }

        // Lists what is wrong with the rate on a row, from the upload or a later run
        private void CheckRate(StockOnHand.dbRow row)
        {
            string From = GetStorageRateFrom(row);
            if (From == NoCharge)
                return;

            if (From == NoRate)
                AddException(row, FindStorageRate(row).Problem ?? "Uploaded before this rate was set up, run the rates again", true);
            else if (From == "" || row.RateCodeID <= 0)
                AddException(row, "No rate has been set on this row, run the rates again", true);
            else
            {
                Location.dbRow LocationRow = ListLocation.FirstOrDefault(x => x.ID == row.LocationID);
                List<StorageLookup.dbRow> TypeLines = MyLookupLines()
                    .Where(x => x.PalletTypeID == 0 && LocationRow != null && x.PalletStorageTypeID == LocationRow.PalletStorageTypeID).ToList();
                if ((row.PalletHeight <= 0 && TypeLines.Any(x => x.MaximumHeight > 0)) || (row.PalletWeight <= 0 && TypeLines.Any(x => x.MaximumWeight > 0)))
                    AddException(row, "No height or weight in the file, so the rate without size limits was used", false);
            }
        }

        private Boolean IsMine(StockOnHand.dbRow row)
        {
            return !row.DeletedFlag && row.OwnerID == OwnerID && row.SiteID == SiteID;
        }

        private IEnumerable<StorageLookup.dbRow> MyLookupLines()
        {
            return ListStorageLookup.Where(x => !x.DeletedFlag && x.OwnerID == OwnerID && x.SiteID == SiteID);
        }

        private int NoRateCodeID
        {
            get { return ListRateCode.FirstOrDefault(x => !x.DeletedFlag && x.RateCode == NoRate)?.ID ?? 0; }
        }

        private int GetStorageRateCodeFromID(string PublicID)
        {
            return ListStorageRateCodeFrom.FirstOrDefault(x => !x.DeletedFlag && x.PublicID == PublicID)?.ID ?? 0;
        }

        private string GetStorageRateFrom(StockOnHand.dbRow row)
        {
            return ListStorageRateCodeFrom.FirstOrDefault(x => x.ID == row.StorageRateCodeFromID)?.PublicID ?? "";
        }

        private int GetRateCodeID(string RateChargeCode, DateTime Date)
        {
            RateCollection.dbRow rc = MyRateCollection(Date).FirstOrDefault(x => x.RateChargeCode == RateChargeCode);
            return rc == null ? 0 : RateCodeIDOnDate(rc, Date);
        }

        private IEnumerable<RateCollection.dbRow> MyRateCollection(DateTime Date)
        {
            int RateCollectionDefnID = GetRateCollectionDefnID(Owner_Row, Date);
            return ListRateCollection.Where(x => !x.DeletedFlag && x.RateCollectionDefnID == RateCollectionDefnID);
        }

        private static int RateCodeIDOnDate(RateCollection.dbRow rc, DateTime Date)
        {
            return rc.DateOfChange.HasValue && Date >= rc.DateOfChange.Value && rc.NewRateCodeID > 0 ? rc.NewRateCodeID : rc.RateCodeID;
        }
        #endregion

        #region Week
        // ListStockOnHand:         this customer's rows at this site for the week, rates already set
        // ListSiteStockOnHandDate: StockOnHandDate of every file loaded for the site in the week, for any customer. It tells a day
        //                          with no file from a day the customer had no stock
        // ListInbound:             pallets received at the site in the week, StockOnHandDate being when. Not used for pick of the week
        public Result<Boolean> Calculate(DateTime WeekStart, List<StockOnHand.dbRow> ListStockOnHand, List<DateTime> ListSiteStockOnHandDate,
            List<StockOnHand.dbRow> ListInbound)
        {
            this.WeekStart = WeekStart.Date;
            IsPickOfTheWeek = ListCustomOptions.Any(x => !x.DeletedFlag && x.PublicID == PickOfTheWeek && x.OwnerID == OwnerID
                && (!x.SiteID.HasValue || x.SiteID.Value == SiteID));
            PickedDay = null;
            ListLine = new List<StorageLine>();
            ListCharge = new List<StorageCharge>();
            ListDay = new List<StorageDay>();
            ListMissingDay = new List<DateTime>();
            ListException = new List<StorageException>();

            if (this.WeekStart.DayOfWeek != DayOfWeek.Monday)
                return Result.Failure<Boolean>("A storage week starts on a Monday, " + this.WeekStart.ToString("dd/MM/yyyy") + " is a " + this.WeekStart.DayOfWeek);
            List<string> Missing = MissingSetup();
            if (Missing.Count > 0)
                return Result.Failure<Boolean>("Not in the database, run sql/StorageLookup.sql: " + string.Join(", ", Missing));
            if (!IsPickOfTheWeek && ListInbound == null)
                return Result.Failure<Boolean>("The pallets received in the week are needed for Monday plus inbound");

            // The first file of each day is used; a second one for the same day adds nothing
            Dictionary<DateTime, DateTime> FirstFile = ListSiteStockOnHandDate.Where(x => x >= this.WeekStart && x < WeekEnd)
                .GroupBy(x => x.Date).ToDictionary(x => x.Key, x => x.Min());
            Dictionary<DateTime, List<StockOnHand.dbRow>> RowsByDay = FirstFile
                .ToDictionary(x => x.Key, x => ListStockOnHand.Where(y => IsMine(y) && y.StockOnHandDate == x.Value).ToList());

            for (DateTime Day = this.WeekStart; Day < WeekEnd; Day = Day.AddDays(1))
            {
                if (FirstFile.ContainsKey(Day))
                    continue;
                ListMissingDay.Add(Day);
                AddException(Day, "", 0, "No stock on hand file for " + Day.ToString("ddd dd/MM/yyyy"), !IsPickOfTheWeek && Day == this.WeekStart);
            }

            if (IsPickOfTheWeek)
                Calculate_PickOfTheWeek(RowsByDay);
            else if (FirstFile.TryGetValue(this.WeekStart, out DateTime MondayCount))
                Calculate_MondayPlusInbound(RowsByDay, MondayCount, ListInbound);

            CreateCharges();
            return Result.Success(true);
        }

        private DateTime WeekEnd { get { return WeekStart.AddDays(7); } }

        // Everything is charged from the day with the highest storage in dollars, the earliest one if days are equal
        private void Calculate_PickOfTheWeek(Dictionary<DateTime, List<StockOnHand.dbRow>> RowsByDay)
        {
            Decimal Highest = -1;
            foreach (DateTime Day in RowsByDay.Keys.OrderBy(x => x))
            {
                // Every day is checked: a pallet with no rate on one day can change which day is the highest
                List<StorageLine> DayLines = MakeLines(RowsByDay[Day]);
                PriceLines(DayLines);
                AddDay(Day, DayLines);

                Decimal DayAmount = DayLines.Sum(x => x.StorageAmount);
                if (DayLines.Count > 0 && DayAmount > Highest)
                {
                    Highest = DayAmount;
                    PickedDay = Day;
                    ListLine = DayLines;
                }
            }
        }

        // Every pallet in Monday's count, plus each pallet received after it and not in it, even if it left again before Sunday
        private void Calculate_MondayPlusInbound(Dictionary<DateTime, List<StockOnHand.dbRow>> RowsByDay, DateTime MondayCount, List<StockOnHand.dbRow> ListInbound)
        {
            List<StockOnHand.dbRow> MondayRows = RowsByDay[WeekStart];
            HashSet<string> Counted = MondayRows.Select(PalletKey).ToHashSet();
            List<StockOnHand.dbRow> LaterRows = RowsByDay.Where(x => x.Key > WeekStart).OrderBy(x => x.Key).SelectMany(x => x.Value).ToList();

            ListLine.AddRange(MakeLines(MondayRows));

            foreach (StockOnHand.dbRow Received in ListInbound.Where(x => IsMine(x) && x.StockOnHandDate > MondayCount && x.StockOnHandDate < WeekEnd)
                .OrderBy(x => x.StockOnHandDate))
            {
                if (string.IsNullOrWhiteSpace(Received.PalletNumber))
                {
                    AddException(Received, "Received with no pallet number, so not charged", true);
                    continue;
                }
                if (!Counted.Add(PalletKey(Received)))
                    continue;

                // Use the pallet as it is in the first file it shows up in; if it left before that, work the rate out from the receipt
                List<StockOnHand.dbRow> PalletRows = LaterRows.Where(x => PalletKey(x) == PalletKey(Received)).ToList();
                if (PalletRows.Count > 0)
                    PalletRows = PalletRows.Where(x => x.StockOnHandDate == PalletRows[0].StockOnHandDate).ToList();
                else
                {
                    ApplyRates(new List<StockOnHand.dbRow> { Received });
                    PalletRows.Add(Received);
                }

                foreach (StorageLine Line in MakeLines(PalletRows))
                {
                    Line.IsInbound = true;
                    Line.ChargeDate = Received.StockOnHandDate;
                    ListLine.Add(Line);
                }
            }

            foreach (StockOnHand.dbRow row in LaterRows)
            {
                if (Counted.Add(PalletKey(row)) && GetStorageRateFrom(row) != NoCharge)
                    AddException(row, "In the stock on hand file but not in Monday's count or the receipts, so not charged", false);
            }

            PriceLines(ListLine);
            foreach (DateTime Day in RowsByDay.Keys.OrderBy(x => x))
                AddDay(Day, ListLine.Where(x => x.ChargeDate.Date == Day).ToList());
        }

        private void AddDay(DateTime Day, List<StorageLine> DayLines)
        {
            ListDay.Add(new StorageDay { Day = Day, PalletCount = DayLines.Count, StorageAmount = DayLines.Sum(x => x.StorageAmount) });
        }

        // Only one pallet can be in a location, so a pallet with no number is known by where it is
        private static string PalletKey(StockOnHand.dbRow row)
        {
            return string.IsNullOrWhiteSpace(row.PalletNumber) ? "LOCATION " + row.LocationID : row.PalletNumber.Trim();
        }

        // One line per pallet: a part pallet is a full pallet, and a pallet with several products is charged once
        private List<StorageLine> MakeLines(List<StockOnHand.dbRow> Rows)
        {
            List<StorageLine> Lines = new List<StorageLine>();
            foreach (IGrouping<string, StockOnHand.dbRow> PalletRows in Rows.GroupBy(PalletKey))
            {
                List<StockOnHand.dbRow> Charged = PalletRows.Where(x => GetStorageRateFrom(x) != NoCharge).OrderBy(x => x.LocationID).ToList();
                if (Charged.Count == 0)
                    continue;

                StockOnHand.dbRow row = Charged[0];
                CheckRate(row);
                if (Charged.Any(x => x.LocationID != row.LocationID || x.RateCodeID != row.RateCodeID))
                    AddException(row, "Pallet is in more than one location or has more than one rate, so charged once at the first", false);

                Lines.Add(new StorageLine
                {
                    ChargeDate = row.StockOnHandDate,
                    PalletNumber = row.PalletNumber,
                    LocationID = row.LocationID,
                    StockID = row.StockID,
                    PalletTypeID = row.PalletTypeID,
                    PalletHeight = row.PalletHeight,
                    PalletWeight = row.PalletWeight,
                    StorageRateCodeID = row.RateCodeID > 0 ? row.RateCodeID : NoRateCodeID,
                    StorageRateFrom = GetStorageRateFrom(row),
                    HireRateCodeID = FindHireRate(row)
                });
            }
            return Lines;
        }

        private int FindHireRate(StockOnHand.dbRow row)
        {
            PalletType.dbRow PalletTypeRow = ListPalletType.FirstOrDefault(x => x.ID == row.PalletTypeID);
            if (PalletTypeRow == null)
            {
                AddException(row, "Pallet type not known, so no hire charged", false);
                return 0;
            }
            if (!PalletTypeRow.ApplyPalletHire)
                return 0;

            StorageLookup.dbRow Line = MyLookupLines().FirstOrDefault(x => x.PalletTypeID == row.PalletTypeID);
            if (Line != null && Line.RateCollectionRateChargeCode == NoCharge)
                return 0;

            int RateCodeID = Line == null ? 0 : GetRateCodeID(Line.RateCollectionRateChargeCode, row.StockOnHandDate);
            if (RateCodeID == 0)
            {
                AddException(row, "No hire rate for pallet type '" + PalletTypeRow.PublicID + "'"
                    + (Line == null ? "" : ", charge code '" + Line.RateCollectionRateChargeCode + "' is not in the customer's rates"), true);
                return NoRateCodeID;
            }
            return RateCodeID;
        }

        private void AddException(StockOnHand.dbRow row, string Problem, Boolean HoldsCharge)
        {
            AddException(row.StockOnHandDate, row.PalletNumber, row.LocationID, Problem, HoldsCharge);
        }

        // Listed once per pallet, not once for every day it has the same problem
        private void AddException(DateTime Date, string PalletNumber, int LocationID, string Problem, Boolean HoldsCharge)
        {
            if (!ListException.Any(x => x.PalletNumber == PalletNumber && x.LocationID == LocationID && x.Problem == Problem))
                ListException.Add(new StorageException { Date = Date, PalletNumber = PalletNumber, LocationID = LocationID, Problem = Problem, HoldsCharge = HoldsCharge });
        }
        #endregion

        #region Prices
        private void PriceLines(List<StorageLine> Lines)
        {
            List<DateTime> ChangeDates = PriceChangeDates(Lines);
            foreach (IGrouping<(int, int), StorageLine> Group in Lines.GroupBy(x => (x.StorageRateCodeID, PricePeriod(x, ChangeDates))))
            {
                Decimal Price = GetPrice(Group.Key.Item1, Group.Count(), Group.Min(x => x.ChargeDate));
                foreach (StorageLine Line in Group)
                    Line.StorageAmount = Price;
            }
            foreach (IGrouping<(int, int), StorageLine> Group in Lines.Where(x => x.HireRateCodeID > 0).GroupBy(x => (x.HireRateCodeID, PricePeriod(x, ChangeDates))))
            {
                Decimal Price = GetPrice(Group.Key.Item1, Group.Count(), Group.Min(x => x.ChargeDate));
                foreach (StorageLine Line in Group)
                    Line.HireAmount = Price;
            }
        }

        // Costing uses one date for a whole transaction, so the week is split where a price in it changes
        private List<DateTime> PriceChangeDates(List<StorageLine> Lines)
        {
            HashSet<int> Used = Lines.Select(x => x.StorageRateCodeID).Concat(Lines.Select(x => x.HireRateCodeID)).ToHashSet();
            return ListRateCode.Where(x => Used.Contains(x.ID)).Select(x => x.DateOfChange)
                .Concat(ListTableRate.Where(x => !x.DeletedFlag && Used.Contains(x.RateID)).Select(x => x.DateOfChange))
                .Where(x => x.HasValue && x.Value > WeekStart && x.Value < WeekEnd)
                .Select(x => x.Value).Distinct().OrderBy(x => x).ToList();
        }

        private static int PricePeriod(StorageLine Line, List<DateTime> ChangeDates)
        {
            return ChangeDates.Count(x => x <= Line.ChargeDate);
        }

        // Storage and hire are a flat price per pallet. Any other sort of rate code is flagged instead of guessed at
        private Decimal GetPrice(int RateCodeID, int Quantity, DateTime Date)
        {
            // Already flagged on the pallet
            if (RateCodeID == NoRateCodeID)
                return 0;

            RateCode.dbRow rc = ListRateCode.FirstOrDefault(x => x.ID == RateCodeID);
            if (rc == null)
            {
                AddException(Date, "", 0, "Rate code ID " + RateCodeID + " was not found", true);
                return 0;
            }

            Boolean IsNew = rc.DateOfChange.HasValue && Date >= rc.DateOfChange.Value;
            if (rc.RateType != RateType_FlatPerUnit || (IsNew ? rc.NewBasic : rc.Basic) != 0 || (IsNew ? rc.NewIncludedUnits : rc.IncludedUnits) != 0)
            {
                AddException(Date, "", 0, "Rate code '" + rc.RateCode + "' is not a flat price per pallet", true);
                return 0;
            }

            // Same rule as Calculate_FlatPerUnit in TransactionCosting
            TableRate.dbRow tr = ListTableRate.Where(x => !x.DeletedFlag && x.RateID == RateCodeID && x.TableBreak >= Quantity).OrderBy(x => x.TableBreak).FirstOrDefault();
            if (tr == null)
            {
                AddException(Date, "", 0, "Rate code '" + rc.RateCode + "' has no price for " + Quantity + " pallets", true);
                return 0;
            }
            return tr.DateOfChange.HasValue && Date >= tr.DateOfChange.Value ? tr.NewTableCharge : tr.TableCharge;
        }

        private void CreateCharges()
        {
            List<DateTime> ChangeDates = PriceChangeDates(ListLine);

            foreach (IGrouping<(int, int), StorageLine> Group in ListLine.GroupBy(x => (PricePeriod(x, ChangeDates), x.StorageRateCodeID)))
                ListCharge.Add(MakeCharge(ChargeType.Storage, Group.Key.Item1, Group.Key.Item2, Group.ToList(), Group.Sum(x => x.StorageAmount)));

            AddMinimumCharge();

            foreach (IGrouping<(int, int), StorageLine> Group in ListLine.Where(x => x.HireRateCodeID > 0).GroupBy(x => (PricePeriod(x, ChangeDates), x.HireRateCodeID)))
                ListCharge.Add(MakeCharge(ChargeType.Hire, Group.Key.Item1, Group.Key.Item2, Group.ToList(), Group.Sum(x => x.HireAmount)));

            ListCharge = ListCharge.OrderBy(x => x.PricePeriod).ThenBy(x => x.Type).ThenBy(x => x.RateChargeCode).ToList();
        }

        private StorageCharge MakeCharge(ChargeType Type, int PricePeriod, int RateCodeID, List<StorageLine> Lines, Decimal Amount)
        {
            StorageCharge Charge = new StorageCharge
            {
                Type = Type,
                PricePeriod = PricePeriod,
                ChargeDate = Lines.Min(x => x.ChargeDate),
                RateCodeID = RateCodeID,
                Quantity = Lines.Count,
                Rate = Amount / Lines.Count,
                Amount = Amount
            };
            if (RateCodeID == NoRateCodeID)
            {
                Charge.RateChargeCode = NoRate;
                Charge.Description = Type == ChargeType.Hire ? "Pallet hire, no rate available" : "Storage, no rate available";
                return Charge;
            }

            // The charge code from the customer's rates, as on orders; the one in StorageLookup first if two share a rate code
            HashSet<string> LookupCodes = MyLookupLines().Select(x => x.RateCollectionRateChargeCode).ToHashSet();
            RateCollection.dbRow rc = MyRateCollection(Charge.ChargeDate).Where(x => RateCodeIDOnDate(x, Charge.ChargeDate) == RateCodeID)
                .OrderByDescending(x => LookupCodes.Contains(x.RateChargeCode)).FirstOrDefault();
            RateCode.dbRow RateCodeRow = ListRateCode.FirstOrDefault(x => x.ID == RateCodeID);
            Charge.RateChargeCode = rc?.RateChargeCode ?? RateCodeRow?.RateCode ?? "";
            Charge.Description = rc?.Description ?? RateCodeRow?.Description ?? "";
            return Charge;
        }

        // One minimum for the customer, site and week, on the storage total without hire. If the storage rates used have
        // different minimums the highest one applies. It tops the storage up to the minimum
        private void AddMinimumCharge()
        {
            List<StorageCharge> StorageCharges = ListCharge.Where(x => x.Type == ChargeType.Storage && x.RateCodeID != NoRateCodeID).ToList();
            if (StorageCharges.Count == 0)
                return;

            Decimal Minimum = 0;
            StorageCharge MinimumFrom = null;
            foreach (StorageCharge Charge in StorageCharges)
            {
                RateCode.dbRow rc = ListRateCode.FirstOrDefault(x => x.ID == Charge.RateCodeID);
                if (rc == null)
                    continue;
                Decimal ChargeMinimum = rc.DateOfChange.HasValue && Charge.ChargeDate >= rc.DateOfChange.Value ? rc.NewMinimumCharge : rc.MinimumCharge;
                if (ChargeMinimum > Minimum)
                {
                    Minimum = ChargeMinimum;
                    MinimumFrom = Charge;
                }
            }

            Decimal TopUp = Minimum - StorageCharges.Sum(x => x.Amount);
            if (TopUp <= 0)
                return;

            ListCharge.Add(new StorageCharge
            {
                Type = ChargeType.Minimum,
                PricePeriod = MinimumFrom.PricePeriod,
                ChargeDate = MinimumFrom.ChargeDate,
                RateCodeID = MinimumFrom.RateCodeID,
                RateChargeCode = MinimumCharge,
                Description = "Minimum storage charge, top up to " + Minimum.ToString("0.00"),
                Quantity = 1,
                Rate = TopUp,
                Amount = TopUp
            });
        }
        #endregion

        #region Transactions
        // Every reference the customer's week can use. Only a price change during the week uses more than the first one
        public static List<string> TransactionReferences(string Site_PublicID, string SourceOwnerID, DateTime WeekStart)
        {
            string First = "STORAGE-" + Site_PublicID + "-" + SourceOwnerID + "-" + WeekStart.ToString("yyyyMMdd");

            // A price can change on each day after the Monday, so there are at most seven
            return Enumerable.Range(1, 7).Select(x => x == 1 ? First : First + "-" + x).ToList();
        }

        // One transaction for the week with one detail per rate, or one per price if a price changed during the week.
        // While OnHold is true they have CanInvoice off, so the invoice run leaves them out
        public List<TransactionHolder> CreateTransactions(string CreatedMethod, int CreatedUserID)
        {
            List<TransactionHolder> ListTransactionHolder = new List<TransactionHolder>();
            DateTime now = DateTime.Now;

            foreach (IGrouping<int, StorageCharge> Period in ListCharge.GroupBy(x => x.PricePeriod).OrderBy(x => x.Key))
            {
                TransactionHeader.dbRow Header = new TransactionHeader.dbRow();
                Header.CompanyID = CompanyID;
                Header.OwnerID = OwnerID;
                Header.SiteID = SiteID;
                Header.TransactionSourceID = 1; // Paperless
                Header.TransactionTypeID = 3; // Storage
                Header.TransactionDateTime = Period.Min(x => x.ChargeDate);
                Header.TransactionReference = TransactionReferences(Site_PublicID, Owner_Row.SourceOwnerID, WeekStart)[ListTransactionHolder.Count];
                Header.Description = "Storage " + WeekStart.ToString("dd/MM/yyyy") + " to " + WeekEnd.AddDays(-1).ToString("dd/MM/yyyy")
                    + (PickedDay.HasValue ? ", highest day " + PickedDay.Value.ToString("ddd dd/MM/yyyy") : ", Monday plus inbound");
                Header.InvoiceHeaderID = 0;
                Header.InvoiceExFuel = Period.Sum(x => x.Amount);
                Header.InvoiceFuel = 0; // no fuel levy on storage
                Header.InvoiceExGST = Header.InvoiceExFuel;
                Header.InvoiceGST = Math.Round(Header.InvoiceExGST * 0.1M, 2);
                Header.ExceptionFlag = ListException.Count > 0;
                Header.CanInvoice = !OnHold;
                Header.CreatedDateTime = now;
                Header.CreatedMethod = CreatedMethod;
                Header.CreatedUserID = CreatedUserID;
                Header.LastAmendedDateTime = now;
                Header.LastAmendedMethod = "";
                Header.LastAmendedUserID = CreatedUserID;

                TransactionHolder Holder = new TransactionHolder();
                Holder.TransactionHeader_Row = Header;
                Holder.ListTransactionDetail = new List<TransactionDetail.dbRow>();
                foreach (StorageCharge Charge in Period)
                    Holder.ListTransactionDetail.Add(MakeTransactionDetail(Header, Charge, Holder.ListTransactionDetail.Count));

                Holder.ListTransactionException = ListException.GroupBy(x => x.Problem).Select(x => new TransactionException.dbRow
                {
                    TransactionExceptionTypeID = 1,
                    Description = x.Count() == 1 ? x.Key : x.Key + " (" + x.Count() + " pallets)",
                    ClearedFlag = false,
                    // Not cleared yet. The API can't read these back if they are empty, and datetime has no year 1
                    ClearedDateTime = new DateTime(1900, 1, 1),
                    ClearedMethod = ""
                }).ToList();

                ListTransactionHolder.Add(Holder);
            }
            return ListTransactionHolder;
        }

        private TransactionDetail.dbRow MakeTransactionDetail(TransactionHeader.dbRow Header, StorageCharge Charge, int SortOrder)
        {
            TransactionDetail.dbRow Detail = new TransactionDetail.dbRow();
            Detail.CompanyID = Header.CompanyID;
            Detail.OwnerID = Header.OwnerID;
            Detail.SiteID = Header.SiteID;
            Detail.TransactionHeaderID = 0;
            Detail.SortOrder = SortOrder;
            Detail.TransactionDateTime = Header.TransactionDateTime;
            Detail.RateCodeID = Charge.RateCodeID;
            Detail.RateCode = Charge.RateChargeCode;
            Detail.ChargeDescription = Charge.Type == ChargeType.Minimum ? "Each" : "Per Pallet Per Week";
            Detail.FullDescription = Charge.Description;
            Detail.Quantity = Charge.Quantity;
            Detail.CalculatedRate = Charge.Rate;
            Detail.CalculatedExtended = Charge.Amount;
            Detail.ActualCustomerRate = Charge.Rate;
            Detail.ActualCustomerExtended = Charge.Amount;
            Detail.ExceptionFlag = Charge.RateChargeCode == NoRate;
            Detail.CreatedDateTime = Header.CreatedDateTime;
            Detail.CreatedMethod = Header.CreatedMethod;
            Detail.CreatedUserID = Header.CreatedUserID;
            Detail.LastAmendedDateTime = Header.LastAmendedDateTime;
            Detail.LastAmendedMethod = Header.LastAmendedMethod;
            Detail.LastAmendedUserID = Header.LastAmendedUserID;
            return Detail;
        }
        #endregion
    }
}
