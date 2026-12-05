SELECT ProductTypeId, PricePerUnit, Date FROM Prices WHERE Date <= @p0
ORDER BY Date DESC, Id DESC;
