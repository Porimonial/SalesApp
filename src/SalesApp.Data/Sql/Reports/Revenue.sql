SELECT COALESCE(SUM(TotalAmount), 0) FROM Sales WHERE SaleDate <= @p0;
