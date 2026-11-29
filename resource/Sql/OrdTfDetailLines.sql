-- OrdTfDetailLines : order lines with products (EV-ORD-201 step 3, EV-ORD-501 step 3). Discount is converted to decimal (real is not used for amounts)
-- Products is an outer join: a line whose product is not in the product master is also returned (DEC-ORD-24, DEC-ORD-66). Missing = 1 for it.
-- Order: lines with a product name first (name ascending), then lines without a product (ProductID ascending) (DEC-ORD-75)
SELECT
  od.ProductID,
  p.ProductName,
  p.Discontinued,
  p.UnitsInStock,
  od.UnitPrice,
  CAST(od.Discount AS decimal(5, 4)) AS Discount,
  od.Quantity,
  CASE WHEN p.ProductID IS NULL THEN 1 ELSE 0 END AS Missing
FROM
  [Order Details] od
  LEFT JOIN Products p ON p.ProductID = od.ProductID
WHERE
  od.OrderID = @OrderID
ORDER BY
  CASE WHEN p.ProductID IS NULL THEN 1 ELSE 0 END ASC, p.ProductName ASC, od.ProductID ASC
