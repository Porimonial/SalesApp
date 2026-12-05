INSERT INTO RecipeOptions (ProductTypeId, Name, Description)
SELECT Id, @name, 'Из файла Data 20261129.xlsx' FROM ProductTypes
WHERE Name = @product
  AND NOT EXISTS (
      SELECT 1 FROM RecipeOptions ro JOIN ProductTypes pt ON pt.Id = ro.ProductTypeId
      WHERE pt.Name = @product AND ro.Name = @name
  );
