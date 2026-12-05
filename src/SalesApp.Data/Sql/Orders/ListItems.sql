SELECT oi.Id, oi.OrderId, oi.ProductTypeId, p.Name AS ProductName, oi.Quantity, oi.Unit,
       oi.PricePerUnit, oi.TotalAmount, oi.Comment
FROM OrderItems oi
JOIN ProductTypes p ON p.Id = oi.ProductTypeId
ORDER BY oi.Id;
