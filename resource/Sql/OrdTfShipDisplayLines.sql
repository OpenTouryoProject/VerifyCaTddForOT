-- OrdTfShipDisplayLines : order lines for the stock breakdown of the ship dialog (EV-ORD-401 step 5-4, DEC-ORD-77)
-- Products is an outer join: a line whose product is not in the product master is also returned (Missing = 1). The stock check / decrease / increase
-- use OrdTfShipStockLines.sql (inner join), so such a line is not a target of them.
-- Order: lines with a product name first (name ascending), then lines without a product (ProductID ascending) (DEC-ORD-75)
SELECT
  od.ProductID,
  p.ProductName,
  od.Quantity,
  p.UnitsInStock,
  CASE WHEN p.ProductID IS NULL THEN 1 ELSE 0 END AS Missing
FROM
  [Order Details] od
  LEFT JOIN Products p ON p.ProductID = od.ProductID
WHERE
  od.OrderID = @OrderID
ORDER BY
  CASE WHEN p.ProductID IS NULL THEN 1 ELSE 0 END ASC, p.ProductName ASC, od.ProductID ASC
