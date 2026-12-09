-- DaoProducts_S1_Insert
-- 2026/12/9 日立 太郎
INSERT INTO 
  [Products]
    (
      [ProductID],
      [ProductName],
      [SupplierID],
      [CategoryID],
      [QuantityPerUnit],
      [UnitPrice],
      [UnitsInStock],
      [UnitsOnOrder],
      [ReorderLevel],
      [Discontinued],
      [RowVersion]
    )
VALUES
    (
      @ProductID,
      @ProductName,
      @SupplierID,
      @CategoryID,
      @QuantityPerUnit,
      @UnitPrice,
      @UnitsInStock,
      @UnitsOnOrder,
      @ReorderLevel,
      @Discontinued,
      RowVersion + 1
    )
