UPDATE Orders
SET OrderDate = @p1, CustomerId = @p2, Comment = @p3, TotalAmount = @p4
WHERE Id = @p0 AND Status = 'reserved';
