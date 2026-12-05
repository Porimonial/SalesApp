SELECT COALESCE(SUM(Amount), 0) FROM IngredientExpenses WHERE Date <= @p0;
