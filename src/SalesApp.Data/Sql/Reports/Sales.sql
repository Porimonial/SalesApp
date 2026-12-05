SELECT s.Id, s.SaleDate, p.Name AS ProductName, s.Unit, s.Quantity,
       pr.PricePerUnit, s.TotalAmount, c.FullName AS CustomerName, c.Messenger,
       bi.ProductionDate, s.Comment
FROM Sales s
JOIN ProductTypes p ON p.Id = s.ProductTypeId
JOIN Customers c ON c.Id = s.CustomerId
JOIN Prices pr ON pr.Id = s.PriceId
LEFT JOIN ProductItems bi ON bi.Id = s.BatchId
WHERE s.SaleDate <= @p0
ORDER BY s.SaleDate DESC, s.Id DESC;
