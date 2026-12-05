INSERT INTO Customers (FullName, Messenger)
SELECT @name, @messenger
WHERE NOT EXISTS (SELECT 1 FROM Customers WHERE FullName = @name);
