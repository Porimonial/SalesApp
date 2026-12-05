using System;

namespace SalesApp.Data
{
    /// <summary>
    /// Данные, перенесённые из файла «Data 20261129.xlsx».
    /// Используются только при первом создании БД: повторный запуск не дублирует записи.
    /// </summary>
    public static class SeedData
    {
        public sealed class Product
        {
            public string Name;
            public string Unit;
            public string Kbju;
            public string Recipe;
            public decimal Price;
            public string[] Options;
        }

        public sealed class Sale
        {
            public string Date;
            public string ProductName;
            public int Quantity;
            public string CustomerName;
            public string Messenger;
        }

        public sealed class Stock
        {
            public string ProductName;
            public int Quantity;
            public string ProductionDate;
            public string ExpirationDate;
        }

        private const string Cooking =
            "Способ приготовления: без разморозки жарить на хорошо разогретой сковороде с двух сторон до румяности, " +
            "затем оставить под крышкой на слабом огне на несколько минут.\n" +
            "Срок годности: 3 месяца с даты изготовления.";

        public static readonly Product[] Products =
        {
            new Product
            {
                Name = "Классика",
                Unit = "штуки",
                Price = 50m,
                Options = new[] { "без сахара", "на обезжиренном твороге" },
                Kbju = "Вес 1 шт.: 60 г.\nКБЖУ на 100 г: 166,0 ккал - 15,2/6,7/10,9\nКБЖУ на 1 сырник 60 г: 100,0 ккал - 9,1/4,0/6,5",
                Recipe =
                    "Состав: творог 5%, рисовая мука, яичный желток, манная крупа, сахар, соль, ванилин.\n" +
                    "Рецепт «Классические и с начинками» (количество на 6/12/18/24 сырника):\n" +
                    "Творог 300/600/900/1200 г; желток 20/60/90/120 г; манка 14/28/42/56 г; мука 13/27/40/54 г; " +
                    "сахар 10/20/31/40 г; соль 1,9/3,7/5,6/7,4 г; ванилин.\n" +
                    "КБЖУ ингредиентов на 100 г: творог 16/5/3 (121 ккал), желток 16,2/31,2/1 (354 ккал), " +
                    "манка 10,3/1/70,6 (333 ккал), мука 5,95/1,42/80,13 (366 ккал), сахар 99,8 углеводов (399 ккал).\n" +
                    Cooking
            },
            new Product
            {
                Name = "Тыква и апельсин",
                Unit = "штуки",
                Price = 55m,
                Options = new[] { "без сахара", "на обезжиренном твороге" },
                Kbju = "Вес 1 шт.: 60 г.\nКБЖУ на 100 г: 160,0 ккал - 12,2/5,2/14,7\nКБЖУ на 1 сырник 60 г: 96,0 ккал - 7,3/3,1/8,8",
                Recipe =
                    "Состав: творог 5%, тыквенное пюре, рисовая мука, яичный желток, манная крупа, сахар, цедра апельсина, соль.\n" +
                    "Рецепт «С тыквой» (количество на 6/12/18/24 сырника):\n" +
                    "Творог 300/600/900/1200 г; тыквенное пюре 75/150/225/300 г; желток 30/60/90/120 г; " +
                    "сахар 10/20/30/40 г; мука 40/80/120/160 г; манка 25/50/75/100 г; " +
                    "цедра апельсина 2,5/5/7,5/10 г; соль 1,9/3,7/5,6/7,4 г; ванилин.\n" +
                    "КБЖУ ингредиентов на 100 г: тыквенное пюре 1,2/0,1/4,9 (26 ккал), цедра апельсина 1,5/0,2/25 (97 ккал).\n" +
                    Cooking
            },
            new Product
            {
                Name = "Мак и лимон",
                Unit = "штуки",
                Price = 55m,
                Options = new[] { "без сахара", "на обезжиренном твороге" },
                Kbju = "Вес 1 шт.: 60 г.\nКБЖУ на 100 г: 177,0 ккал - 12,1/6,5/16,2\nКБЖУ на 1 сырник 60 г: 106,0 ккал - 7,3/3,9/9,7",
                Recipe =
                    "Состав: творог 5%, сок лимона, рисовая мука, яичный желток, манная крупа, мак, сахар, цедра лимона, соль.\n" +
                    "Рецепт «С лимоном и маком» (количество на 6/12 сырников):\n" +
                    "Творог 300/600 г; мука 40/80 г; желток 30/60 г; манка 25/50 г; сахар 17,5/35 г; " +
                    "сок лимона 1/2 лимона / 1 лимон (60 г); мак 1 ст.л / 2 ст.л (15 г); " +
                    "цедра 1/2 лимона / 1 лимон (9 г); куркума 1/2 ч.л / 1 ч.л (2 г); соль 1,7/3,7 г.\n" +
                    "КБЖУ ингредиентов на 100 г: сок лимона 0,35/0,24/6,9 (22 ккал), мак 17,5/47,5/14,5 (556 ккал), " +
                    "цедра 1,5/0,3/16 (47 ккал).\n" +
                    Cooking
            },
            new Product
            {
                Name = "Молочный шоколад",
                Unit = "штуки",
                Price = 60m,
                Options = new[]
                {
                    "без сахара",
                    "на обезжиренном твороге",
                    "шоколад на выбор (молочный, темный, белый и т.д.)"
                },
                Kbju = "Вес 1 шт.: 60 г.\nКБЖУ на 100 г: 173,0 ккал - 14,9/7,2/11,5\nКБЖУ на 1 сырник 60 г: 104,0 ккал - 8,9/4,3/6,9",
                Recipe =
                    "Состав: творог 5%, рисовая мука, яичный желток, манная крупа, молочный шоколад, сахар, соль.\n" +
                    "Рецепт «С шоколадом»: шоколад 7 г; творог 300 г; желток 30 г; манка 14 г; мука 13 г; сахар 10 г; " +
                    "соль 1,9 г; ванилин.\n" +
                    "Варианты ингредиентов (КБЖУ на 100 г): шоколад 6,5/36/52 (570 ккал), " +
                    "шоколад без сахара 5,5/37/51 (500 ккал), шоколад горький без сахара 8,5/41/28 (520 ккал), " +
                    "малина с сахаром 0,8/0,4/31,6 (140 ккал), вишня с сахаром 0,8/0,1/35,8 (148 ккал).\n" +
                    "Вариант с вишнёй: творог 300 г; желток 30 г; манка 14 г; мука 13 г; сахар 10 г; соль 1,9 г; вишня с сахаром 7 г.\n" +
                    Cooking
            },
            new Product
            {
                Name = "Вишня",
                Unit = "штуки",
                Price = 60m,
                Options = new[] { "без сахара", "на обезжиренном твороге" },
                Kbju = "Вес 1 шт.: 60 г.\nКБЖУ на 100 г: 169,0 ккал - 15,1/6,7/12,3\nКБЖУ на 1 сырник 60 г: 101,0 ккал - 9,1/4,0/7,4",
                Recipe =
                    "Состав: творог 5%, рисовая мука, яичный желток, манная крупа, сахар, вишня без косточки, " +
                    "загуститель (пектин), соль.\n" +
                    "Рецепт на основе классического теста с добавлением вишни с сахаром 7 г на порцию.\n" +
                    "КБЖУ вишни с сахаром на 100 г: 0,8/0,1/35,8 (148 ккал).\n" +
                    Cooking
            },
            new Product
            {
                Name = "Малина",
                Unit = "штуки",
                Price = 60m,
                Options = new[] { "без сахара", "на обезжиренном твороге" },
                Kbju = "Вес 1 шт.: 60 г.\nКБЖУ на 100 г: 169,0 ккал - 15,1/6,7/12,2\nКБЖУ на 1 сырник 60 г: 101,0 ккал - 9,1/4,0/7,3",
                Recipe =
                    "Состав: творог 5%, рисовая мука, яичный желток, манная крупа, сахар, протертая малина, " +
                    "загуститель (пектин), соль.\n" +
                    "Рецепт на основе классического теста с добавлением малины с сахаром 7 г на порцию.\n" +
                    "КБЖУ малины с сахаром на 100 г: 0,8/0,4/31,6 (140 ккал).\n" +
                    Cooking
            }
        };

        public static readonly Sale[] Sales =
        {
            new Sale { Date = "2026-11-03", ProductName = "Классика", Quantity = 16, CustomerName = "Лена Я., Маша Н." },
            new Sale { Date = "2026-11-05", ProductName = "Классика", Quantity = 2, CustomerName = "Лена Ч." },
            new Sale { Date = "2026-11-08", ProductName = "Классика", Quantity = 15, CustomerName = "Alex (обезж.)" },
            new Sale { Date = "2026-11-17", ProductName = "Классика", Quantity = 6, CustomerName = "Лена Я." },
            new Sale { Date = "2026-11-19", ProductName = "Классика", Quantity = 2, CustomerName = "ариша (тг)", Messenger = "Telegram" },
            new Sale { Date = "2026-11-20", ProductName = "Классика", Quantity = 3, CustomerName = "Татьяна (мах)", Messenger = "Max" },
            new Sale { Date = "2026-11-21", ProductName = "Классика", Quantity = 20, CustomerName = "Юлия (мах)", Messenger = "Max" },
            new Sale { Date = "2026-11-24", ProductName = "Классика", Quantity = 15, CustomerName = "Alex (обезж.)" },
            new Sale { Date = "2026-11-03", ProductName = "Тыква и апельсин", Quantity = 1, CustomerName = "Маша Н." },
            new Sale { Date = "2026-11-05", ProductName = "Тыква и апельсин", Quantity = 2, CustomerName = "Лена Ч." },
            new Sale { Date = "2026-11-16", ProductName = "Тыква и апельсин", Quantity = 18, CustomerName = "Маша Н." },
            new Sale { Date = "2026-11-03", ProductName = "Мак и лимон", Quantity = 12, CustomerName = "Лена Я., Маша Н." },
            new Sale { Date = "2026-11-05", ProductName = "Мак и лимон", Quantity = 1, CustomerName = "Лена Ч." },
            new Sale { Date = "2026-11-04", ProductName = "Молочный шоколад", Quantity = 4, CustomerName = "М (ТГ)", Messenger = "Telegram" },
            new Sale { Date = "2026-11-08", ProductName = "Молочный шоколад", Quantity = 15, CustomerName = "Alex (обезж.)" },
            new Sale { Date = "2026-11-19", ProductName = "Молочный шоколад", Quantity = 2, CustomerName = "ариша (тг)", Messenger = "Telegram" },
            new Sale { Date = "2026-11-20", ProductName = "Молочный шоколад", Quantity = 3, CustomerName = "Татьяна (мах)", Messenger = "Max" },
            new Sale { Date = "2026-11-21", ProductName = "Молочный шоколад", Quantity = 20, CustomerName = "Юлия (мах)", Messenger = "Max" },
            new Sale { Date = "2026-11-24", ProductName = "Молочный шоколад", Quantity = 15, CustomerName = "Alex (обезж.)" },
            new Sale { Date = "2026-11-04", ProductName = "Вишня", Quantity = 2, CustomerName = "М (ТГ)", Messenger = "Telegram" },
            new Sale { Date = "2026-11-19", ProductName = "Вишня", Quantity = 2, CustomerName = "ариша (тг)", Messenger = "Telegram" },
            new Sale { Date = "2026-11-20", ProductName = "Вишня", Quantity = 3, CustomerName = "Татьяна (мах)", Messenger = "Max" },
            new Sale { Date = "2026-11-04", ProductName = "Малина", Quantity = 2, CustomerName = "М (ТГ)", Messenger = "Telegram" },
            new Sale { Date = "2026-11-05", ProductName = "Малина", Quantity = 1, CustomerName = "Лена Ч." },
            new Sale { Date = "2026-11-17", ProductName = "Малина", Quantity = 5, CustomerName = "Лена Я." },
            new Sale { Date = "2026-11-20", ProductName = "Малина", Quantity = 3, CustomerName = "Татьяна (мах)", Messenger = "Max" },
            new Sale { Date = "2026-11-21", ProductName = "Малина", Quantity = 4, CustomerName = "Юлия (мах)", Messenger = "Max" }
        };

        public static readonly Stock[] StockItems =
        {
            new Stock { ProductName = "Классика", Quantity = 13, ProductionDate = "2026-11-05", ExpirationDate = "2027-02-05" },
            new Stock { ProductName = "Тыква и апельсин", Quantity = 4, ProductionDate = "2026-11-02", ExpirationDate = "2027-02-02" },
            new Stock { ProductName = "Мак и лимон", Quantity = 22, ProductionDate = "2026-11-05", ExpirationDate = "2027-02-05" },
            new Stock { ProductName = "Молочный шоколад", Quantity = 10, ProductionDate = "2026-11-19", ExpirationDate = "2027-02-19" },
            new Stock { ProductName = "Вишня", Quantity = 1, ProductionDate = "2026-11-02", ExpirationDate = "2027-02-02" },
            new Stock { ProductName = "Малина", Quantity = 5, ProductionDate = "2026-11-18", ExpirationDate = "2027-02-18" }
        };

        public const string PriceDate = "2026-01-01";
    }
}
