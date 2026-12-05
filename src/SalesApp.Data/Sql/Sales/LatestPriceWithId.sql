SELECT Id, PricePerUnit FROM Prices
WHERE ProductTypeId = @p0 AND Date <= @p1
ORDER BY Date DESC, Id DESC LIMIT 1;
