INSERT INTO Sales (SaleDate, ProductTypeId, Quantity, Unit, CustomerId, PriceId, TotalAmount, BatchId)
SELECT @date, pt.Id, @quantity, pt.Unit, c.Id, pr.Id, @amount, NULL
FROM ProductTypes pt
JOIN Customers c ON c.FullName = @customer
JOIN Prices pr ON pr.ProductTypeId = pt.Id AND pr.Date = @priceDate
WHERE pt.Name = @product
  AND NOT EXISTS (
      SELECT 1 FROM Sales s
      WHERE s.SaleDate = @date AND s.ProductTypeId = pt.Id
        AND s.Quantity = @quantity AND s.CustomerId = c.Id
  )
LIMIT 1;
