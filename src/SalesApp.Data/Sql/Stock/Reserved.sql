SELECT COALESCE(SUM(oi.Quantity), 0)
FROM OrderItems oi
JOIN Orders o ON o.Id = oi.OrderId
WHERE oi.ProductTypeId = @p0 AND o.Status = 'reserved' AND (@p1 IS NULL OR o.Id <> @p1);
