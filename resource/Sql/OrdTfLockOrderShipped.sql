-- OrdTfLockOrderShipped : read ShippedDate of the order with an update lock (EV-ORD-203, DEC-ORD-78). Zero rows = no such order.
-- The lock keeps a concurrent ship from slipping in between this check and the delete in the same transaction.
SELECT
  ShippedDate
FROM
  Orders WITH (UPDLOCK, ROWLOCK)
WHERE
  OrderID = @OrderID
