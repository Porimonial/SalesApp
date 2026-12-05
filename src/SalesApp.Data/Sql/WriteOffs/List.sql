SELECT w.Id, w.Date, w.ProductTypeId, p.Name AS ProductName, w.BatchId,
       bi.ProductionDate, w.Quantity, w.Unit, w.Comment
FROM WriteOffs w
JOIN ProductTypes p ON p.Id = w.ProductTypeId
LEFT JOIN ProductItems bi ON bi.Id = w.BatchId
ORDER BY w.Date DESC, w.Id DESC;
