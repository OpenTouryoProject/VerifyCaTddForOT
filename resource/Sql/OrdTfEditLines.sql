-- OrdTfEditLines : order lines with products for edit (EV-ORD-301 step 3-4). Discount is converted to decimal
-- Products is an outer join: a line whose product is not in the product master is also returned (DEC-ORD-76). Missing = 1 for it.
-- Order: lines with a product name first (name ascending), then lines without a product (ProductID ascending) (DEC-ORD-75)
SELECT
  od.ProductID,
  p.ProductName,
  p.Discontinued,
  p.UnitsInStock,
  od.UnitPrice,
  CAST(od.Discount AS decimal(5, 4)) AS Discount,
  od.Quantity,
  od.RowVersion,
  CASE WHEN p.ProductID IS NULL THEN 1 ELSE 0 END AS Missing
FROM
  [Order Details] od
  LEFT JOIN Products p ON p.ProductID = od.ProductID
WHERE
  od.OrderID = @OrderID
ORDER BY
  CASE WHEN p.ProductID IS NULL THEN 1 ELSE 0 END ASC, p.ProductName ASC, od.ProductID ASC
