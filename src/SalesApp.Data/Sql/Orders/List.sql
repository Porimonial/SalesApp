SELECT o.Id, o.OrderDate, o.CustomerId, o.Comment, o.TotalAmount, o.Status, o.CompletedDate,
       c.FullName AS CustomerName, c.Messenger
FROM Orders o
JOIN Customers c ON c.Id = o.CustomerId
ORDER BY o.OrderDate DESC, o.Id DESC;
