-- DaoCustomers_S1_Insert
-- 2026/12/9 日立 太郎
INSERT INTO 
  [Customers]
    (
      [CustomerID],
      [CompanyName],
      [ContactName],
      [ContactTitle],
      [Address],
      [City],
      [Region],
      [PostalCode],
      [Country],
      [Phone],
      [Fax],
      [RowVersion]
    )
VALUES
    (
      @CustomerID,
      @CompanyName,
      @ContactName,
      @ContactTitle,
      @Address,
      @City,
      @Region,
      @PostalCode,
      @Country,
      @Phone,
      @Fax,
      RowVersion + 1
    )
