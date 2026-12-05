SELECT oi.ProductTypeId, COALESCE(SUM(oi.Quantity), 0) AS ReservedQuantity
FROM OrderItems oi
JOIN Orders o ON o.Id = oi.OrderId
WHERE o.Status = 'reserved' AND (@p0 IS NULL OR o.Id <> @p0)
GROUP BY oi.ProductTypeId;
