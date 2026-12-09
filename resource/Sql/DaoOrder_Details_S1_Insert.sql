-- DaoOrder_Details_S1_Insert
-- 2026/12/9 日立 太郎
INSERT INTO 
  [Order Details]
    (
      [OrderID],
      [ProductID],
      [UnitPrice],
      [Quantity],
      [Discount],
      [RowVersion]
    )
VALUES
    (
      @OrderID,
      @ProductID,
      @UnitPrice,
      @Quantity,
      @Discount,
      RowVersion + 1
    )
