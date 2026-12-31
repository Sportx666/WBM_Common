/* Storage and pallet hire rates. Run once on the WarehouseBillingModule database, before the stock on hand import is
   switched on. Safe to run again: it only adds what is missing and changes nothing that is already there.

   Adds: the StorageLookup table
         StorageRateCodeFrom rows  LOCTYPE_SIZE, LOCTYPE, SITE_STANDARD, NOCHARGE, NORATE   (why a pallet has its rate)
         PalletStorageType         NOCHARGE   (give this type to a location that is never charged)
         RateCode                  NORATE     ($0 rate for a pallet with no rate, which also gets flagged)
   Then lists any StockOnHand column the import saves that the table does not have. That list should be empty.

   The rates themselves are not in here. Examples of StorageLookup rows are at the bottom. */

SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON; -- needed for the filtered index, off by default in sqlcmd
BEGIN TRANSACTION;

DECLARE @Now datetime = GETDATE();

IF OBJECT_ID('dbo.StorageLookup', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.StorageLookup
    (
        ID                           int IDENTITY(1,1) NOT NULL CONSTRAINT PK_StorageLookup PRIMARY KEY,
        CompanyID                    int            NOT NULL,
        OwnerID                      int            NOT NULL,
        SiteID                       int            NOT NULL,
        PalletStorageTypeID          int            NOT NULL CONSTRAINT DF_StorageLookup_PalletStorageTypeID DEFAULT 0, -- 0 = the customer's standard rate at the site
        PalletTypeID                 int            NOT NULL CONSTRAINT DF_StorageLookup_PalletTypeID DEFAULT 0,        -- 0 = storage, otherwise hire for this pallet type
        MaximumHeight                int            NOT NULL CONSTRAINT DF_StorageLookup_MaximumHeight DEFAULT 0,       -- mm, 0 = no limit
        MaximumWeight                decimal(18, 2) NOT NULL CONSTRAINT DF_StorageLookup_MaximumWeight DEFAULT 0,       -- kg, 0 = no limit
        RateCollectionRateChargeCode nvarchar(100)  NOT NULL,                                                          -- a charge code in the customer's rates, or NOCHARGE
        CreatedDateTime              datetime       NOT NULL,
        CreatedMethod                nvarchar(100)  NOT NULL,
        CreatedUserID                int            NOT NULL,
        LastAmendedDateTime          datetime       NOT NULL,
        LastAmendedMethod            nvarchar(100)  NOT NULL,
        LastAmendedUserID            int            NOT NULL,
        DeletedFlag                  bit            NOT NULL CONSTRAINT DF_StorageLookup_DeletedFlag DEFAULT 0
    );

    -- Two live lines for the same thing would make the rate a guess
    CREATE UNIQUE INDEX UX_StorageLookup ON dbo.StorageLookup
        (OwnerID, SiteID, PalletTypeID, PalletStorageTypeID, MaximumHeight, MaximumWeight) WHERE DeletedFlag = 0;
END;

INSERT INTO dbo.StorageRateCodeFrom
      (PublicID, Description, SortOrder, CreatedDateTime, CreatedMethod, CreatedUserID, LastAmendedDateTime, LastAmendedMethod, LastAmendedUserID, DeletedFlag)
SELECT v.PublicID, v.Description, v.SortOrder, @Now, 'manual', 0, @Now, 'manual', 0, 0
FROM (VALUES ('LOCTYPE_SIZE',  'Location type, smallest height and weight the pallet fits', 1),
             ('LOCTYPE',       'Location type',                                             2),
             ('SITE_STANDARD', 'Customer standard rate at the site',                        3),
             ('NOCHARGE',      'Not charged',                                               4),
             ('NORATE',        'No rate found',                                             5)) v (PublicID, Description, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.StorageRateCodeFrom x WHERE x.PublicID = v.PublicID AND x.DeletedFlag = 0);

INSERT INTO dbo.PalletStorageType
      (PublicID, Description, SortOrder, CreatedDateTime, CreatedMethod, CreatedUserID, LastAmendedDateTime, LastAmendedMethod, LastAmendedUserID, DeletedFlag)
SELECT 'NOCHARGE', 'Not charged', 99, @Now, 'manual', 0, @Now, 'manual', 0, 0
WHERE NOT EXISTS (SELECT 1 FROM dbo.PalletStorageType WHERE PublicID = 'NOCHARGE' AND DeletedFlag = 0);

-- Flat rate with every unit included and nothing to pay, so any quantity costs $0
INSERT INTO dbo.RateCode
      (RateCode, Description, RateType, MinimumCharge, Basic, IncludedUnits, NewMinimumCharge, NewBasic, NewIncludedUnits,
       CreatedDateTime, CreatedMethod, CreatedUserID, LastAmendedDateTime, LastAmendedMethod, LastAmendedUserID, DeletedFlag, DateOfChange, ApplyFuelLevy)
SELECT 'NORATE', 'No rate available', 2, 0, 0, 999999, 0, 0, 999999, @Now, 'manual', 0, @Now, 'manual', 0, 0, NULL, 0
WHERE NOT EXISTS (SELECT 1 FROM dbo.RateCode WHERE RateCode = 'NORATE' AND DeletedFlag = 0);

COMMIT TRANSACTION;

SELECT v.ColumnName AS StockOnHand_ColumnMissing
FROM (VALUES ('PalletNumber'), ('ZoneProcessingID'), ('Status'), ('UseByDate'), ('LotNumber'), ('PalletWeight'), ('PalletWidth'),
             ('PalletDepth'), ('PalletHeight'), ('PalletTypeID'), ('RateCodeID'), ('StorageRateCodeFromID')) v (ColumnName)
WHERE COL_LENGTH('dbo.StockOnHand', v.ColumnName) IS NULL;

/* Examples: change the IDs and charge codes, then run each customer and site you need.

INSERT INTO dbo.StorageLookup
      (CompanyID, OwnerID, SiteID, PalletStorageTypeID, PalletTypeID, MaximumHeight, MaximumWeight, RateCollectionRateChargeCode,
       CreatedDateTime, CreatedMethod, CreatedUserID, LastAmendedDateTime, LastAmendedMethod, LastAmendedUserID)
VALUES
  -- Dry location: up to 1.8 m and 1000 kg, then anything bigger
  (@CompanyID, @OwnerID, @SiteID, @DryTypeID, 0, 1800, 1000, 'STG_PAL_120_120_180',  GETDATE(), 'manual', 0, GETDATE(), 'manual', 0),
  (@CompanyID, @OwnerID, @SiteID, @DryTypeID, 0,    0,    0, 'STG_PAL_BIGGER',       GETDATE(), 'manual', 0, GETDATE(), 'manual', 0),
  -- The customer's standard rate for any other location type at the site (leave it out to have those flagged)
  (@CompanyID, @OwnerID, @SiteID, 0,          0,    0,    0, 'STG_PAL_STANDARD',     GETDATE(), 'manual', 0, GETDATE(), 'manual', 0),
  -- Hire for CHEP pallets
  (@CompanyID, @OwnerID, @SiteID, 0, @ChepPalletTypeID, 0, 0, 'PALHIRE_CHEPLOS',     GETDATE(), 'manual', 0, GETDATE(), 'manual', 0);

A customer charged on its highest day, instead of Monday plus inbound, needs a CustomOptions row for the customer with
PublicID STORAGE_PICK_OF_WEEK and SiteID NULL (or a SiteID, to have it at that site only). */
