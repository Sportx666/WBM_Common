using System;
using System.Collections.Generic;

namespace wbm_common.NonDatabaseObjects
{
    // What to run: one site, for whole weeks. The same request is used for the storage report, its Excel file, the storage charges
    // and setting the rates again
    public class StorageRun
    {
        public int SiteID { get; set; }

        // Empty for every customer with stock or storage rates at the site
        public List<int> ListOwnerID { get; set; } = new List<int>();

        // A Monday
        public DateTime DateFrom { get; set; }

        // A Sunday
        public DateTime DateTo { get; set; }

        // For the charges: leave a week alone if it already has charges. The Monday run uses this, so it never undoes changes made since
        public Boolean OnlyIfNotCharged { get; set; }

        public string CalledFrom { get; set; }

        public DateTime ChangedTime { get; set; } = DateTime.Now;

        public List<Tuple<string, string>> ValidationErrors { get; set; }

        private const int MaximumWeeks = 6;

        public Boolean IsValid()
        {
            ValidationErrors = new List<Tuple<string, string>>();

            if (SiteID <= 0)
                ValidationErrors.Add(new Tuple<string, string>("SiteID", "A site must be specified."));

            if (DateFrom.Date != DateFrom || DateFrom.DayOfWeek != DayOfWeek.Monday)
                ValidationErrors.Add(new Tuple<string, string>("DateFrom", "Must be a Monday, with no time."));

            if (DateTo.Date != DateTo || DateTo.DayOfWeek != DayOfWeek.Sunday)
                ValidationErrors.Add(new Tuple<string, string>("DateTo", "Must be a Sunday, with no time."));

            if (DateTo < DateFrom)
                ValidationErrors.Add(new Tuple<string, string>("DateTo", "Must be after DateFrom."));
            else if ((DateTo - DateFrom).TotalDays > MaximumWeeks * 7)
                ValidationErrors.Add(new Tuple<string, string>("DateTo", "At most " + MaximumWeeks + " weeks can be run at once."));

            return ValidationErrors.Count == 0;
        }

        public List<DateTime> Weeks()
        {
            List<DateTime> ListWeekStart = new List<DateTime>();
            for (DateTime Week = DateFrom; Week <= DateTo; Week = Week.AddDays(7))
                ListWeekStart.Add(Week);

            return ListWeekStart;
        }
    }

    // One customer, for one week
    public class StorageRunResult
    {
        public enum StatusType
        {
            Calculated = 0,         // worked out, nothing saved
            Created = 1,
            Updated = 2,
            Unchanged = 3,
            AlreadyInvoiced = 4,    // invoiced charges are never changed
            AlreadyCharged = 5,     // left alone because of OnlyIfNotCharged
            NothingToCharge = 6,
            NotCharged = 7,         // there is a problem to fix first, see ListException
            NotSetUp = 8,           // the customer has no lines in StorageLookup for the site
            Failed = 9
        }

        public StatusType Status { get; set; }

        // In words, for the screen and the log
        public string Message { get; set; }

        public int SiteID { get; set; }
        public string? Site_PublicID { get; set; }
        public int OwnerID { get; set; }
        public string? Owner_SourceOwnerID { get; set; }
        public string? Owner_Name { get; set; }
        public DateTime WeekStart { get; set; }
        public Boolean IsPickOfTheWeek { get; set; }
        public DateTime? PickedDay { get; set; }

        // The charges are saved but left out of invoices until the exceptions are fixed
        public Boolean OnHold { get; set; }

        // Only when setting the rates again
        public int RatesChanged { get; set; }

        public List<string> ListTransactionReference { get; set; } = new List<string>();

        public List<StorageDataHolder.StorageLine> ListLine { get; set; } = new List<StorageDataHolder.StorageLine>();
        public List<StorageDataHolder.StorageCharge> ListCharge { get; set; } = new List<StorageDataHolder.StorageCharge>();
        public List<StorageDataHolder.StorageDay> ListDay { get; set; } = new List<StorageDataHolder.StorageDay>();
        public List<StorageDataHolder.StorageException> ListException { get; set; } = new List<StorageDataHolder.StorageException>();
    }
}
