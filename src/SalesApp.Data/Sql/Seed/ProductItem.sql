INSERT INTO ProductItems (ProductTypeId, Unit, Quantity, ProductionDate, ExpirationDate)
SELECT Id, 'штуки', @quantity, @production, @expiration FROM ProductTypes WHERE Name = @name;
