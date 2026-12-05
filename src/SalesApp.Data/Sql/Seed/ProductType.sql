INSERT INTO ProductTypes (Name, Unit, Kbju, Recipe, PhotoPath)
SELECT @name, @unit, @kbju, @recipe, ''
WHERE NOT EXISTS (SELECT 1 FROM ProductTypes WHERE Name = @name);
