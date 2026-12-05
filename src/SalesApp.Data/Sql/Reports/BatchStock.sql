SELECT bi.Id, bi.ProductTypeId, p.Name AS ProductName, p.Unit, p.PhotoPath,
       bi.ProductionDate, bi.ExpirationDate, bi.Quantity AS Produced,
       COALESCE((SELECT SUM(s.Quantity) FROM Sales s
                 WHERE s.BatchId = bi.Id AND s.SaleDate <= @p0), 0) AS Sold,
       COALESCE((SELECT SUM(w.Quantity) FROM WriteOffs w
                 WHERE w.BatchId = bi.Id AND w.Date <= @p0), 0) AS WrittenOff
FROM ProductItems bi
JOIN ProductTypes p ON p.Id = bi.ProductTypeId
WHERE bi.ProductionDate <= @p0
  AND (bi.ExpirationDate IS NULL OR bi.ExpirationDate = '' OR bi.ExpirationDate >= @p0)
ORDER BY p.Name, bi.ProductionDate, bi.Id;
