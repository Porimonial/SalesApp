CREATE TABLE IF NOT EXISTS ProductTypes (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE,
    Unit TEXT NOT NULL DEFAULT 'штуки',
    Kbju TEXT NOT NULL DEFAULT '',
    Recipe TEXT NOT NULL DEFAULT '',
    PhotoPath TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS ProductItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductTypeId INTEGER NOT NULL REFERENCES ProductTypes(Id),
    Unit TEXT NOT NULL DEFAULT 'штуки',
    Quantity INTEGER NOT NULL CHECK (Quantity > 0),
    ProductionDate TEXT NOT NULL,
    ExpirationDate TEXT
);

CREATE TABLE IF NOT EXISTS Customers (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName TEXT NOT NULL,
    Messenger TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS Prices (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductTypeId INTEGER NOT NULL REFERENCES ProductTypes(Id),
    PricePerUnit REAL NOT NULL CHECK (PricePerUnit >= 0),
    Date TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Sales (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleDate TEXT NOT NULL,
    ProductTypeId INTEGER NOT NULL REFERENCES ProductTypes(Id),
    Quantity INTEGER NOT NULL CHECK (Quantity > 0),
    Unit TEXT NOT NULL DEFAULT 'штуки',
    CustomerId INTEGER NOT NULL REFERENCES Customers(Id),
    PriceId INTEGER NOT NULL REFERENCES Prices(Id),
    TotalAmount REAL NOT NULL,
    BatchId INTEGER REFERENCES ProductItems(Id),
    Comment TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS RecipeOptions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductTypeId INTEGER NOT NULL REFERENCES ProductTypes(Id),
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS IngredientExpenses (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Date TEXT NOT NULL,
    Name TEXT NOT NULL,
    Quantity REAL,
    Unit TEXT,
    Amount REAL NOT NULL,
    PhotoPath TEXT NOT NULL DEFAULT ''
);

-- Заказ резервирует остатки, но не попадает в выручку до нажатия «Готово».
CREATE TABLE IF NOT EXISTS Orders (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderDate TEXT NOT NULL,
    CustomerId INTEGER NOT NULL REFERENCES Customers(Id),
    Comment TEXT NOT NULL DEFAULT '',
    TotalAmount REAL NOT NULL DEFAULT 0,
    Status TEXT NOT NULL DEFAULT 'reserved',
    CompletedDate TEXT
);

CREATE TABLE IF NOT EXISTS OrderItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId INTEGER NOT NULL REFERENCES Orders(Id) ON DELETE CASCADE,
    ProductTypeId INTEGER NOT NULL REFERENCES ProductTypes(Id),
    Quantity INTEGER NOT NULL CHECK (Quantity > 0),
    Unit TEXT NOT NULL DEFAULT 'штуки',
    PricePerUnit REAL NOT NULL,
    TotalAmount REAL NOT NULL,
    Comment TEXT NOT NULL DEFAULT ''
);

-- Списание без продаж: уменьшает остаток, но не создаёт доход.
CREATE TABLE IF NOT EXISTS WriteOffs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Date TEXT NOT NULL,
    ProductTypeId INTEGER NOT NULL REFERENCES ProductTypes(Id),
    BatchId INTEGER REFERENCES ProductItems(Id),
    Quantity INTEGER NOT NULL CHECK (Quantity > 0),
    Unit TEXT NOT NULL DEFAULT 'штуки',
    Comment TEXT NOT NULL DEFAULT ''
);

CREATE INDEX IF NOT EXISTS IX_ProductItems_TypeDate ON ProductItems(ProductTypeId, ProductionDate);
CREATE INDEX IF NOT EXISTS IX_Sales_Date ON Sales(SaleDate);
CREATE INDEX IF NOT EXISTS IX_Sales_Batch ON Sales(BatchId);
CREATE INDEX IF NOT EXISTS IX_Prices_TypeDate ON Prices(ProductTypeId, Date);
CREATE INDEX IF NOT EXISTS IX_Orders_Status ON Orders(Status);
CREATE INDEX IF NOT EXISTS IX_OrderItems_Order ON OrderItems(OrderId);
CREATE INDEX IF NOT EXISTS IX_OrderItems_Product ON OrderItems(ProductTypeId);
CREATE INDEX IF NOT EXISTS IX_WriteOffs_Date ON WriteOffs(Date);
CREATE INDEX IF NOT EXISTS IX_WriteOffs_Batch ON WriteOffs(BatchId);
