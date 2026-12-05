SELECT bi.Id, bi.ProductionDate, bi.Quantity AS Produced,
       COALESCE((SELECT SUM(s.Quantity) FROM Sales s
                 WHERE s.BatchId = bi.Id AND s.SaleDate <= @p2), 0) AS Sold,
       COALESCE((SELECT SUM(w.Quantity) FROM WriteOffs w
                 WHERE w.BatchId = bi.Id AND w.Date <= @p2), 0) AS WrittenOff
FROM ProductItems bi
WHERE bi.ProductTypeId = @p0 AND bi.ProductionDate <= @p1
  AND (bi.ExpirationDate IS NULL OR bi.ExpirationDate = '' OR bi.ExpirationDate >= @p1)
ORDER BY bi.ProductionDate, bi.Id;
