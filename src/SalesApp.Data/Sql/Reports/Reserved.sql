SELECT COALESCE(SUM(oi.Quantity), 0)
FROM OrderItems oi JOIN Orders o ON o.Id = oi.OrderId
WHERE o.Status = 'reserved';
