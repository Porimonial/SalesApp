SELECT ProductTypeId, Quantity, Unit, PricePerUnit, TotalAmount, Comment
FROM OrderItems WHERE OrderId = @p0 ORDER BY Id;
