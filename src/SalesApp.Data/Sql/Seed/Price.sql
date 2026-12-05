INSERT INTO Prices (ProductTypeId, PricePerUnit, Date)
SELECT Id, @price, @date FROM ProductTypes
WHERE Name = @name
  AND NOT EXISTS (
      SELECT 1 FROM Prices pr JOIN ProductTypes pt ON pt.Id = pr.ProductTypeId
      WHERE pt.Name = @name AND pr.Date = @date
  );
