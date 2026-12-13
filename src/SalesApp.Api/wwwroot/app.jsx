const { useState, useEffect, useCallback, useMemo } = React;

const TABLES = ["ProductTypes", "ProductItems", "Sales", "WriteOffs", "Customers", "Prices", "RecipeOptions", "IngredientExpenses"];

const NAV = [
  {
    title: "Навигация",
    items: [{ id: "dashboard", icon: "🏠", label: "Главная" }]
  },
  {
    title: "Формы ввода",
    items: [
      { id: "production", icon: "🧁", label: "Производство" },
      { id: "sales", icon: "📝", label: "Заказы" },
      { id: "writeOffs", icon: "🗑️", label: "Списание без продаж" },
      { id: "productTypes", icon: "📖", label: "Виды изделий" },
      { id: "customers", icon: "👥", label: "Клиенты" },
      { id: "prices", icon: "🏷️", label: "Цены" },
      { id: "expenses", icon: "🧾", label: "Расходы" }
    ]
  },
  {
    title: "Отчёты",
    items: [
      { id: "reportSales", icon: "📊", label: "Отчёт по продажам" },
      { id: "reportStock", icon: "📦", label: "Отчёт по остаткам" }
    ]
  }
];

const PAGE_TITLES = {
  dashboard: ["Учёт продаж и остатков", "Кондитерские изделия · сводка на сегодня"],
  production: ["Произведённые изделия", "Новая партия готовой продукции"],
  sales: ["Заказы", "Черновики и проданные позиции; продажа и доход появляются после «Выполнить заказ»"],
  writeOffs: ["Списание без продаж", "Уменьшение остатков без учёта выручки"],
  productTypes: ["Виды изделий", "Каталог, КБЖУ, состав и фото"],
  customers: ["База клиентов", "Имена и мессенджеры"],
  prices: ["Цены на изделия", "Цена за штуку действует с указанной даты"],
  expenses: ["Расходы на ингредиенты", "Учитываются при расчёте прибыли в отчётах"],
  reportSales: ["Отчёт по продажам", "Выручка, расходы и прибыль на дату"],
  reportStock: ["Отчёт по остаткам", "Остатки по партиям и датам производства"]
};

function localToday() {
  const now = new Date();
  const offset = now.getTimezoneOffset() * 60000;
  return new Date(now.getTime() - offset).toISOString().slice(0, 10);
}

function fmtDate(value) {
  if (!value) return "—";
  const parts = String(value).split("-");
  if (parts.length !== 3) return value;
  return `${parts[2]}.${parts[1]}.${parts[0]}`;
}

// Срок годности сырников: 3 месяца с даты изготовления.
function addMonths(dateText, months) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(dateText || "")) return "";
  const [year, month, day] = dateText.split("-").map(Number);
  const target = new Date(Date.UTC(year, month - 1 + months, 1));
  const lastDay = new Date(Date.UTC(target.getUTCFullYear(), target.getUTCMonth() + 1, 0)).getUTCDate();
  target.setUTCDate(Math.min(day, lastDay));
  return target.toISOString().slice(0, 10);
}

function money(value) {
  const num = Number(value || 0);
  return num.toLocaleString("ru-RU", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " ₽";
}

function num(value) {
  return Number(value || 0).toLocaleString("ru-RU");
}

async function api(path, options = {}) {
  const response = await fetch(path, {
    ...options,
    headers: { "Content-Type": "application/json", ...(options.headers || {}) }
  });
  const text = await response.text();
  let body;
  try { body = text ? JSON.parse(text) : null; } catch (e) { body = null; }
  if (!response.ok) {
    throw new Error((body && body.error) || `Ошибка сервера (${response.status})`);
  }
  return body;
}

async function mutate(tableName, operation, values, where) {
  return api("/api/data", {
    method: "POST",
    body: JSON.stringify({ tableName, operation, values, where: where || {} })
  });
}

function downloadCsv(filename, rows) {
  if (!rows || !rows.length) return;
  const columns = Object.keys(rows[0]);
  const escape = (value) => '"' + String(value === null || value === undefined ? "" : value).replace(/"/g, '""') + '"';
  const lines = [columns.join(";"), ...rows.map((row) => columns.map((c) => escape(row[c])).join(";"))];
  const blob = new Blob(["\uFEFF" + lines.join("\r\n")], { type: "text/csv;charset=utf-8" });
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = filename;
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}

function Section({ title, subtitle, right, children }) {
  return (
    <div className="card">
      <div className="card-head">
        <div>
          <h2 className="card-title">{title}</h2>
          {subtitle && <div className="card-sub">{subtitle}</div>}
        </div>
        {right}
      </div>
      {children}
    </div>
  );
}

function Kpi({ icon, label, value, tone }) {
  return (
    <div className="card kpi">
      <div className={"kpi-icon " + (tone || "")}>{icon}</div>
      <div>
        <div className="kpi-label">{label}</div>
        <div className="kpi-value">{value}</div>
      </div>
    </div>
  );
}

function Empty({ text }) {
  return <div className="empty"><span className="empty-icon">📭</span>{text}</div>;
}

function Loading() {
  return <div className="empty">Загрузка данных…</div>;
}

function Photo({ path, name }) {
  if (path) return <img className="thumb" src={path} alt={name || ""} />;
  return <div className="thumb-placeholder">🧁</div>;
}

function Dashboard({ version, onNavigate }) {
  const [data, setData] = useState(null);
  const [error, setError] = useState("");
  const [date, setDate] = useState(localToday());

  const load = useCallback(() => {
    api("/api/dashboard?date=" + date)
      .then(setData)
      .catch((e) => setError(e.message));
  }, [date]);

  useEffect(() => { load(); }, [load, version]);

  return (
    <>
      <div className="toolbar" style={{ marginBottom: 16 }}>
        <label className="field" style={{ flexDirection: "row", alignItems: "center", gap: 8 }}>
          <span className="muted" style={{ fontSize: 13 }}>Остатки на дату:</span>
          <input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        </label>
        <button className="btn ghost small" onClick={load}>Обновить</button>
      </div>

      {error && <div className="alert error">{error}</div>}
      {!data ? <Loading /> : (
        <>
          <div className="grid kpi-grid">
            <Kpi icon="📦" label="Единиц в наличии" value={num(data.totalUnits)} />
            <Kpi icon="🔓" label="Свободно для продажи" value={num(data.totalFreeUnits)} tone="green" />
            <Kpi icon="🔒" label="Забронировано в заказах" value={num(data.reservedUnits)} tone="amber" />
            <Kpi icon="💰" label="Стоимость остатков" value={money(data.stockValue)} tone="green" />
            <Kpi icon="💰" label={`Выручка до ${fmtDate(data.date)}`} value={money(data.todayRevenue)} tone="green" />
            <Kpi icon="🧾" label={`Расходы до ${fmtDate(data.date)}`} value={money(data.todayExpenses)} tone="amber" />
            <Kpi icon="📈" label={`Прибыль до ${fmtDate(data.date)}`} value={money(data.todayProfit)} tone={data.todayProfit >= 0 ? "green" : "red"} />
          </div>

          <Section
            title="Остатки товаров"
            subtitle="Самая ранняя дата производства по каждому товару"
            right={<div className="quick-links">
              <button className="quick-link" onClick={() => onNavigate("production")}>+ Произвести</button>
              <button className="quick-link" onClick={() => onNavigate("sales")}>+ Продать</button>
            </div>}
          >
            {data.items.length === 0 ? <Empty text="На выбранную дату остатков нет" /> : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th></th>
                      <th>Изделие</th>
                      <th className="num">Свободно</th>
                      <th className="num">В заказах</th>
                      <th className="num">На складе</th>
                      <th className="num">Цена</th>
                      <th className="num">Стоимость</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.items.map((item) => (
                      <tr key={item.productTypeId}>
                        <td><Photo path={item.photoPath} name={item.productName} /></td>
                        <td><div className="cell-product"><strong>{item.productName}</strong><span className="chip">{item.unit}</span></div></td>
                        <td className="num"><strong>{num(item.freeQuantity ?? item.quantity)}</strong></td>
                        <td className="num">{num(item.reservedQuantity || 0)}</td>
                        <td className="num">{num(item.quantity)}</td>
                        <td className="num">{item.latestPrice == null ? "—" : money(item.latestPrice)}</td>
                        <td className="num">{money(item.estimatedValue)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Section>
        </>
      )}
    </>
  );
}

function ProductionForm({ lookups, notify, reload }) {
  const [productTypeId, setProductTypeId] = useState("");
  const [quantity, setQuantity] = useState("");
  const today = localToday();
  const [productionDate, setProductionDate] = useState(today);
  const [expirationDate, setExpirationDate] = useState(addMonths(today, 3));
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!productTypeId && lookups.ProductTypes.length) setProductTypeId(String(lookups.ProductTypes[0].Id));
  }, [lookups.ProductTypes, productTypeId]);

  const submit = async (event) => {
    event.preventDefault();
    if (!productTypeId || !quantity || Number(quantity) <= 0) {
      notify("Выберите изделие и укажите количество больше нуля", "error");
      return;
    }
    setSaving(true);
    try {
      const result = await mutate("ProductItems", "insert", {
        ProductTypeId: Number(productTypeId),
        Unit: "штуки",
        Quantity: Number(quantity),
        ProductionDate: productionDate,
        ExpirationDate: addMonths(productionDate, 3)
      });
      notify(`Партия №${result.insertedId} добавлена в таблицу ProductItems`);
      setQuantity("");
      reload();
    } catch (e) {
      notify(e.message, "error");
    } finally {
      setSaving(false);
    }
  };

  // Продажи ссылаются на партию через BatchId — те же записи, что попадают в отчёт по продажам.
  const soldFor = (batchId) => (lookups.Sales || [])
    .filter((s) => s.BatchId === batchId)
    .reduce((sum, s) => sum + Number(s.Quantity || 0), 0);
  const writtenOffFor = (batchId) => (lookups.WriteOffs || [])
    .filter((w) => w.BatchId === batchId)
    .reduce((sum, w) => sum + Number(w.Quantity || 0), 0);

  const remove = async (row) => {
    const sold = soldFor(row.Id);
    const message = sold
      ? `Удалить партию №${row.Id}? По ней оформлено продаж на ${sold} шт. — в отчёте по продажам пропадёт дата производства.`
      : `Удалить партию №${row.Id} (${row.Quantity} шт.)?`;
    if (!window.confirm(message)) return;
    try {
      await mutate("ProductItems", "delete", { Id: row.Id });
      notify("Партия удалена");
      reload();
    } catch (e) { notify(e.message, "error"); }
  };

  return (
    <div className="grid two-col">
      <div>
        <Section title="Новая партия" subtitle="Данные попадут в таблицу конкретных изделий">
          <form onSubmit={submit} className="form-grid">
            <div className="field">
              <label className="required">Вид товара</label>
              <select value={productTypeId} onChange={(e) => setProductTypeId(e.target.value)}>
                {lookups.ProductTypes.map((p) => <option key={p.Id} value={p.Id}>{p.Name}</option>)}
              </select>
            </div>
            <div className="field">
              <label className="required">Количество единиц, шт.</label>
              <input type="number" min="1" step="1" value={quantity} onChange={(e) => setQuantity(e.target.value)} placeholder="Например, 20" />
            </div>
            <div className="field">
              <label className="required">Дата производства</label>
              <input type="date" value={productionDate} onChange={(e) => {
                const date = e.target.value;
                setProductionDate(date);
                setExpirationDate(addMonths(date, 3));
              }} />
            </div>
            <div className="field">
              <label>Срок годности</label>
              <input type="date" value={expirationDate} readOnly />
              <span className="field-hint">Рассчитывается автоматически: дата производства + 3 месяца.</span>
            </div>
            <div className="form-actions">
              <button className="btn primary" type="submit" disabled={saving}>{saving ? "Сохранение…" : "Сохранить партию"}</button>
            </div>
          </form>
        </Section>
      </div>

      <Section
        title="Последние партии"
        subtitle="Количество и даты производства синхронизированы с отчётом по продажам: продажи списываются по партии"
      >
        {!lookups.ProductItems.length ? <Empty text="Партий пока нет" /> : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Изделие</th>
                  <th>Дата производства</th>
                  <th className="num">Произведено</th>
                  <th className="num">Продано</th>
                  <th className="num">Списано</th>
                  <th className="num">Остаток</th>
                  <th>Срок годности</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {lookups.ProductItems.slice(0, 30).map((row) => {
                  const product = lookups.ProductTypes.find((p) => p.Id === row.ProductTypeId);
                  const sold = soldFor(row.Id);
                  const writtenOff = writtenOffFor(row.Id);
                  const remaining = Math.max(0, Number(row.Quantity || 0) - sold - writtenOff);
                  return (
                    <tr key={row.Id}>
                      <td>{product ? product.Name : "—"}</td>
                      <td className="nowrap">{fmtDate(row.ProductionDate)}</td>
                      <td className="num">{num(row.Quantity)}</td>
                      <td className="num">{num(sold)}</td>
                      <td className="num">{num(writtenOff)}</td>
                      <td className="num"><strong>{num(remaining)}</strong></td>
                      <td className="nowrap">{fmtDate(row.ExpirationDate)}</td>
                      <td className="text-right"><button className="btn danger small" onClick={() => remove(row)}>Удалить</button></td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </Section>
    </div>
  );
}

function OrdersForm({ lookups, notify, reload, version }) {
  const [orderDate, setOrderDate] = useState(localToday());
  const [customerId, setCustomerId] = useState("");
  const [newMode, setNewMode] = useState(false);
  const [newCustomer, setNewCustomer] = useState({ fullName: "", messenger: "" });
  const [items, setItems] = useState([]);
  const [comment, setComment] = useState("");
  const [stock, setStock] = useState([]);
  const [orders, setOrders] = useState([]);
  const [sales, setSales] = useState([]);
  const [salesError, setSalesError] = useState("");
  const [saving, setSaving] = useState(false);
  const [busyId, setBusyId] = useState(null);
  const [editingId, setEditingId] = useState(null);

  const loadOrders = useCallback(() => {
    api("/api/orders").then(setOrders).catch(() => setOrders([]));
  }, []);

  const loadSales = useCallback(() => {
    setSalesError("");
    api("/api/reports/sales?date=" + localToday())
      .then((data) => setSales(data.rows || []))
      .catch((e) => { setSalesError(e.message); setSales([]); });
  }, []);

  useEffect(() => { loadOrders(); }, [loadOrders, version]);
  useEffect(() => { loadSales(); }, [loadSales, version]);

  useEffect(() => {
    if (!lookups.ProductTypes.length) return;
    setItems((current) => {
      const existing = new Map(current.map((item) => [Number(item.productTypeId), item]));
      return lookups.ProductTypes.map((p) => {
        const id = Number(p.Id);
        return existing.get(id) || { productTypeId: id, quantity: 0, comment: "" };
      });
    });
  }, [lookups.ProductTypes]);

  useEffect(() => {
    let alive = true;
    const exclude = editingId ? `&excludeOrderId=${editingId}` : "";
    api("/api/dashboard?date=" + orderDate + exclude)
      .then((data) => { if (alive) setStock(data.items || []); })
      .catch(() => { if (alive) setStock([]); });
    return () => { alive = false; };
  }, [orderDate, version, editingId]);

  const availableFor = (productTypeId) => {
    const item = stock.find((s) => s.productTypeId === Number(productTypeId));
    if (!item) return 0;
    return Math.max(0, Number(item.freeQuantity ?? item.quantity ?? 0));
  };

  const freeFor = (item) => availableFor(item.productTypeId);

  const shortageFor = (item) => Math.max(0, Number(item.quantity || 0) - freeFor(item));

  const priceFor = (productTypeId) => {
    const candidates = lookups.Prices.filter((p) => p.ProductTypeId === Number(productTypeId) && p.Date <= orderDate);
    candidates.sort((a, b) => String(b.Date).localeCompare(String(a.Date)) || b.Id - a.Id);
    return candidates.length ? Number(candidates[0].PricePerUnit) : null;
  };

  const emptyItems = () => lookups.ProductTypes.map((product) => ({
    productTypeId: Number(product.Id),
    quantity: 0,
    comment: ""
  }));

  const setQuantity = (productTypeId, value) => {
    const quantity = Math.max(0, Math.floor(Number(value) || 0));
    setItems((current) => current.map((item) => (
      item.productTypeId === Number(productTypeId) ? { ...item, quantity } : item
    )));
  };

  const adjustQuantity = (productTypeId, delta) => {
    setItems((current) => current.map((item) => (
      item.productTypeId === Number(productTypeId)
        ? { ...item, quantity: Math.max(0, Math.floor(Number(item.quantity || 0)) + delta) }
        : item
    )));
  };

  const setItemComment = (productTypeId, value) => {
    setItems((current) => current.map((item) => (
      item.productTypeId === Number(productTypeId) ? { ...item, comment: value } : item
    )));
  };

  const estimatedTotal = items.reduce((sum, item) => {
    const price = priceFor(item.productTypeId);
    return sum + (price == null ? 0 : price * Number(item.quantity || 0));
  }, 0);

  const resetForm = () => {
    setEditingId(null);
    setOrderDate(localToday());
    setCustomerId("");
    setNewMode(false);
    setNewCustomer({ fullName: "", messenger: "" });
    setItems(emptyItems());
    setComment("");
  };

  const startEdit = (order) => {
    setEditingId(order.id);
    setOrderDate(order.orderDate || localToday());
    setNewMode(false);
    setCustomerId(String(order.customerId));
    setComment(order.comment || "");

    const selected = new Map();
    (order.lines || []).forEach((line) => {
      const id = Number(line.productTypeId);
      if (!selected.has(id)) selected.set(id, { quantity: 0, comments: [] });
      const entry = selected.get(id);
      entry.quantity += Number(line.quantity || 0);
      if (line.comment) entry.comments.push(line.comment);
    });

    setItems(lookups.ProductTypes.map((product) => {
      const id = Number(product.Id);
      const entry = selected.get(id);
      return {
        productTypeId: id,
        quantity: entry ? entry.quantity : 0,
        comment: entry ? entry.comments.join("; ") : ""
      };
    }));
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const submit = async (event) => {
    event.preventDefault();
    if (!newMode && !customerId) { notify("Выберите клиента или включите ввод нового клиента", "error"); return; }
    if (newMode && !newCustomer.fullName.trim()) { notify("Введите ФИО нового клиента", "error"); return; }
    const payloadItems = items
      .filter((item) => Number(item.quantity) > 0)
      .map((item) => ({
        productTypeId: Number(item.productTypeId),
        quantity: Math.max(1, Math.floor(Number(item.quantity))),
        comment: item.comment || ""
      }));
    if (!payloadItems.length) {
      notify("Добавьте хотя бы один товар в заказ — нажмите «+» у нужного изделия", "error");
      return;
    }

    const isEditing = editingId != null;
    setSaving(true);
    try {
      const response = await api(isEditing ? `/api/orders/${editingId}` : "/api/orders", {
        method: isEditing ? "PUT" : "POST",
        body: JSON.stringify({
          orderDate,
          customerId: newMode ? 0 : Number(customerId),
          newCustomer: newMode ? newCustomer : null,
          comment,
          items: payloadItems
        })
      });
      if (isEditing) {
        notify(`Черновик заказа №${response.id} изменён: ${money(response.totalAmount)}`);
        resetForm();
      } else {
        notify(`Черновик заказа №${response.id} на ${money(response.totalAmount)} сохранён`);
        setItems(emptyItems());
        setComment("");
        if (newMode) setNewCustomer({ fullName: "", messenger: "" });
      }
      loadOrders();
      reload();
    } catch (e) {
      notify(e.message, "error");
    } finally {
      setSaving(false);
    }
  };

  const complete = async (order) => {
    setBusyId(order.id);
    try {
      const result = await api(`/api/orders/${order.id}/complete`, { method: "POST" });
      notify(`Заказ №${order.id} выполнен: ${money(result.totalRevenue)} записано в доход`);
      if (editingId === order.id) resetForm();
      loadOrders();
      loadSales();
      reload();
    } catch (e) { notify(e.message, "error"); }
    finally { setBusyId(null); }
  };

  const cancel = async (order) => {
    if (!window.confirm(`Удалить черновик заказа №${order.id}? Бронь будет снята.`)) return;
    try {
      await api(`/api/orders/${order.id}`, { method: "DELETE" });
      notify(`Черновик заказа №${order.id} удалён, остатки освобождены`);
      if (editingId === order.id) resetForm();
      loadOrders();
      reload();
    } catch (e) { notify(e.message, "error"); }
  };

  const removeSale = async (sale) => {
    if (!window.confirm(`Удалить продажу «${sale.productName}» на ${money(sale.totalAmount)}? Товар вернётся в остатки, выручка уменьшится.`)) return;
    try {
      await api(`/api/sales/${sale.id}`, { method: "DELETE" });
      notify(`Продажа «${sale.productName}» удалена, товар возвращён в остатки`);
      loadSales();
      loadOrders();
      reload();
    } catch (e) { notify(e.message, "error"); }
  };

  const activeOrders = orders.filter((o) => o.status === "reserved");
  const completedOrders = orders.filter((o) => o.status === "completed");
  const itemById = new Map(items.map((item) => [Number(item.productTypeId), item]));

  return (
    <>
    <div className="grid two-col">
      <div>
        <Section
          title={editingId ? `Изменение заказа №${editingId}` : "Новый заказ"}
          subtitle={editingId
            ? "Измените дату, клиента, позиции или комментарий и сохраните изменения"
            : "Черновик можно сохранить с любым количеством — даже если товара пока нет"}
        >
          <form onSubmit={submit} className="form-grid">
            <div className="field">
              <label className="required">Дата заказа</label>
              <input type="date" value={orderDate} onChange={(e) => setOrderDate(e.target.value)} />
            </div>

            <div className="field">
              <label className="required">Клиент (ФИО и мессенджер)</label>
              <select value={newMode ? "__new" : customerId} onChange={(e) => {
                if (e.target.value === "__new") { setNewMode(true); setCustomerId(""); }
                else { setNewMode(false); setCustomerId(e.target.value); }
              }}>
                <option value="">— Выберите клиента —</option>
                {lookups.Customers.map((c) => (
                  <option key={c.Id} value={c.Id}>{c.FullName} ({c.Messenger || "без мессенджера"})</option>
                ))}
                <option value="__new">+ Новый клиент</option>
              </select>
            </div>

            {newMode && (
              <div className="grid two-col">
                <div className="field">
                  <label className="required">ФИО нового клиента</label>
                  <input value={newCustomer.fullName} onChange={(e) => setNewCustomer({ ...newCustomer, fullName: e.target.value })} placeholder="Иванов Иван Иванович" />
                </div>
                <div className="field">
                  <label>Мессенджер</label>
                  <input value={newCustomer.messenger} onChange={(e) => setNewCustomer({ ...newCustomer, messenger: e.target.value })} placeholder="Telegram / WhatsApp" />
                </div>
              </div>
            )}

            <div className="field">
              <label className="required">Изделия и количество</label>
              <span className="field-hint">Весь каталог перед вами: добавляйте количество кнопками «+» и «−». Комментарий можно указать у выбранных позиций.</span>
            </div>

            <div className="product-list">
              {!lookups.ProductTypes.length ? <Empty text="Каталог изделий пуст" /> : lookups.ProductTypes.map((product) => {
                const item = itemById.get(Number(product.Id)) || {
                  productTypeId: Number(product.Id),
                  quantity: 0,
                  comment: ""
                };
                const price = priceFor(product.Id);
                const quantity = Number(item.quantity || 0);
                const missing = quantity > 0 && shortageFor(item) > 0;
                const unit = product.Unit || "шт.";
                return (
                  <div className={"product-item" + (quantity > 0 ? " selected" : "") + (missing ? " missing" : "")} key={product.Id}>
                    <div className="product-row">
                      <div className="product-info">
                        <div className="product-name">{product.Name}</div>
                        <div className={"stock-hint" + (missing ? " danger" : "")}>
                          {`Свободно: ${num(freeFor(item))} ${unit}`}
                          {missing ? ` · нужно произвести: ${num(shortageFor(item))} ${unit}` : ""}
                          {price == null ? " · нет цены на дату" : ""}
                        </div>
                      </div>
                      <div className="product-price">
                        {price != null ? (
                          <>
                            <span>{money(price)} / {unit}</span>
                            {quantity > 0 && <strong>{money(price * quantity)}</strong>}
                          </>
                        ) : <span className="product-no-price">Нет цены</span>}
                      </div>
                      <div className="qty-control">
                        <button className="qty-btn" type="button" title="Убавить" aria-label={`Убавить ${product.Name}`} onClick={() => adjustQuantity(item.productTypeId, -1)} disabled={quantity <= 0}>−</button>
                        <input className="qty-input" type="number" min="0" step="1" inputMode="numeric" aria-label={`Количество: ${product.Name}`} value={quantity} onFocus={(e) => e.target.select()} onChange={(e) => setQuantity(item.productTypeId, e.target.value)} />
                        <button className="qty-btn" type="button" title="Добавить" aria-label={`Добавить ${product.Name}`} onClick={() => adjustQuantity(item.productTypeId, 1)} disabled={price == null}>+</button>
                      </div>
                    </div>
                    {quantity > 0 && (
                      <input className="product-comment" value={item.comment} onChange={(e) => setItemComment(item.productTypeId, e.target.value)} placeholder="Комментарий к позиции (например, без сахара)" />
                    )}
                  </div>
                );
              })}
            </div>

            <div className="field">
              <label>Комментарий к заказу (список заказанного)</label>
              <textarea value={comment} onChange={(e) => setComment(e.target.value)} placeholder="Например: 2 классики, 1 малина — всё без сахара; передать после 18:00" />
            </div>

            <div className="total-line"><span>Сумма заказа</span><span><strong>{money(estimatedTotal)}</strong></span></div>
            <div className="form-actions">
              <button className="btn primary" type="submit" disabled={saving}>
                {saving ? "Сохраняем…" : (editingId ? "Сохранить изменения" : "Сохранить черновик")}
              </button>
              {editingId && (
                <button className="btn ghost" type="button" onClick={resetForm} disabled={saving}>
                  Отменить редактирование
                </button>
              )}
            </div>
          </form>
        </Section>
      </div>

      <div>
        <Section title="Черновики заказов" subtitle={`${activeOrders.length} черновиков · отсутствующие товары выделены красным`}>
          {!activeOrders.length ? <Empty text="Черновиков заказов нет" /> : (
            <div className="order-list">
              {activeOrders.map((order) => {
                const hasShortage = (order.lines || []).some((line) => Number(line.shortage || 0) > 0);
                return (
                <div className={"order-card" + (hasShortage ? " missing" : "")} key={order.id}>
                  <div className="order-head">
                    <strong>Заказ №{order.id} · {fmtDate(order.orderDate)}</strong>
                    <strong className="order-sum">{money(order.totalAmount)}</strong>
                  </div>
                  <div className="order-customer">
                    {order.customerName} {order.messenger ? `· ${order.messenger}` : ""}
                  </div>
                  {order.comment && <div className="order-comment">Комментарий: {order.comment}</div>}
                  <ul className="order-items">
                    {(order.lines || []).map((line) => (
                      <li key={line.id} className={Number(line.shortage || 0) > 0 ? "missing" : ""}>
                        {line.productName} — {line.quantity} {line.unit} × {money(line.pricePerUnit)} = {money(line.totalAmount)}
                        {Number(line.shortage || 0) > 0 && <span className="shortage"> · нужно произвести: {num(line.shortage)} {line.unit}</span>}
                        {line.comment && <span className="muted"> · {line.comment}</span>}
                      </li>
                    ))}
                  </ul>
                  <div className="order-actions">
                    <button className="btn primary small" disabled={busyId === order.id} onClick={() => complete(order)}>
                      {busyId === order.id ? "Выполняем…" : "Выполнить заказ"}
                    </button>
                    <button className="btn ghost small" onClick={() => startEdit(order)} disabled={busyId === order.id}>
                      Изменить
                    </button>
                    <button className="btn ghost small" onClick={() => cancel(order)} disabled={busyId === order.id}>Удалить черновик</button>
                  </div>
                </div>
                );
              })}
            </div>
          )}
        </Section>

        {completedOrders.length > 0 && (
          <div style={{ marginTop: 16 }}>
            <Section title="Выполненные заказы" subtitle="Перенесены в продажу и больше не бронируют остатки">
              <div className="table-wrap"><table>
                <thead><tr><th>№</th><th>Дата</th><th>Клиент</th><th className="num">Сумма</th><th>Комментарий</th></tr></thead>
                <tbody>{completedOrders.map((order) => (
                  <tr key={order.id}>
                    <td>{order.id}</td>
                    <td className="nowrap">{fmtDate(order.orderDate)}</td>
                    <td>{order.customerName}</td>
                    <td className="num">{money(order.totalAmount)}</td>
                    <td className="muted">{order.comment || "—"}</td>
                  </tr>
                ))}</tbody>
              </table></div>
            </Section>
          </div>
        )}
      </div>
    </div>

    <div style={{ marginTop: 16 }}>
      <Section title="Проданные позиции" subtitle="Удаление продажи вернёт товар в остатки и уменьшит выручку">
        {salesError && <div className="alert error">{salesError}</div>}
        {!sales.length ? <Empty text="Продаж пока нет" /> : (
          <div className="table-wrap"><table>
            <thead><tr><th>Дата</th><th>Изделие</th><th>Клиент</th><th className="num">Кол-во</th><th className="num">Сумма</th><th>Комментарий</th><th></th></tr></thead>
            <tbody>{sales.map((sale) => (
              <tr key={sale.id}>
                <td className="nowrap">{fmtDate(sale.saleDate)}</td>
                <td><strong>{sale.productName}</strong></td>
                <td>{sale.customerName}</td>
                <td className="num">{sale.quantity} {sale.unit}</td>
                <td className="num"><strong>{money(sale.totalAmount)}</strong></td>
                <td className="muted">{sale.comment || "—"}</td>
                <td className="text-right"><button className="btn danger small" onClick={() => removeSale(sale)}>Удалить</button></td>
              </tr>
            ))}</tbody>
          </table></div>
        )}
      </Section>
    </div>
    </>
  );
}

function WriteOffsForm({ lookups, notify, reload, version }) {
  const [date, setDate] = useState(localToday());
  const [productTypeId, setProductTypeId] = useState("");
  const [quantity, setQuantity] = useState("");
  const [comment, setComment] = useState("");
  const [stock, setStock] = useState([]);
  const [history, setHistory] = useState([]);
  const [result, setResult] = useState(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!productTypeId && lookups.ProductTypes.length) setProductTypeId(String(lookups.ProductTypes[0].Id));
  }, [lookups.ProductTypes, productTypeId]);

  useEffect(() => {
    let alive = true;
    api("/api/dashboard?date=" + date)
      .then((data) => { if (alive) setStock(data.items || []); })
      .catch(() => { if (alive) setStock([]); });
    return () => { alive = false; };
  }, [date, version]);

  useEffect(() => {
    let alive = true;
    api("/api/writeoffs")
      .then((rows) => {
        if (!alive) return;
        const list = (rows || []).map((row) => ({
          id: row.id ?? row.Id,
          date: row.date ?? row.Date,
          productTypeId: row.productTypeId ?? row.ProductTypeId,
          productName: row.productName ?? row.ProductName,
          batchId: row.batchId ?? row.BatchId,
          productionDate: row.productionDate ?? row.ProductionDate,
          quantity: row.quantity ?? row.Quantity,
          unit: row.unit ?? row.Unit,
          comment: row.comment ?? row.Comment
        }));
        list.sort((a, b) => String(b.date || "").localeCompare(String(a.date || "")) || (b.id || 0) - (a.id || 0));
        setHistory(list);
      })
      .catch(() => { if (alive) setHistory([]); });
    return () => { alive = false; };
  }, [version]);

  const nameOf = (id) => (lookups.ProductTypes.find((p) => p.Id === id) || {}).Name || "—";
  const stockItem = stock.find((s) => s.productTypeId === Number(productTypeId));
  const onHand = Number((stockItem || {}).quantity || 0);
  const reserved = Number((stockItem || {}).reservedQuantity || 0);
  const available = Math.max(0, Number((stockItem || {}).freeQuantity ?? onHand - reserved));

  const submit = async (event) => {
    event.preventDefault();
    if (!productTypeId || !quantity || Number(quantity) <= 0) {
      notify("Выберите изделие и укажите количество больше нуля", "error");
      return;
    }
    setSaving(true);
    try {
      const response = await api("/api/writeoffs", {
        method: "POST",
        body: JSON.stringify({
          date,
          productTypeId: Number(productTypeId),
          quantity: Number(quantity),
          comment
        })
      });
      setResult(response);
      notify(`Списано ${response.quantity} шт. без учёта выручки`);
      setQuantity("");
      setComment("");
      reload();
    } catch (e) { notify(e.message, "error"); }
    finally { setSaving(false); }
  };

  const remove = async (row) => {
    if (!window.confirm("Удалить запись о списании? Остаток будет восстановлен.")) return;
    try {
      await api(`/api/writeoffs/${row.id}`, { method: "DELETE" });
      notify("Списание отменено, остаток восстановлен");
      reload();
    } catch (e) { notify(e.message, "error"); }
  };

  return (
    <div className="grid two-col">
      <div>
        <Section title="Списание товара" subtitle="Уменьшает остаток партии, но не попадает в доход и отчёт по продажам">
          {result && (
            <div className="alert success">
              <strong>Списано {result.quantity} шт.</strong> Партий: {result.lines.length}. Выручка не изменена.
            </div>
          )}
          <form onSubmit={submit} className="form-grid">
            <div className="field">
              <label className="required">Дата списания</label>
              <input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
            </div>
            <div className="field">
              <label className="required">Вид товара</label>
              <select value={productTypeId} onChange={(e) => setProductTypeId(e.target.value)}>
                {lookups.ProductTypes.map((p) => <option key={p.Id} value={p.Id}>{p.Name}</option>)}
              </select>
              <span className="stock-hint">Свободно на дату: {num(available)} шт. (в наличии {num(onHand)}, в заказах {num(reserved)})</span>
            </div>
            <div className="field">
              <label className="required">Количество, шт.</label>
              <input type="number" min="1" step="1" value={quantity} onChange={(e) => setQuantity(e.target.value)} placeholder="Например, 2" />
            </div>
            <div className="field">
              <label>Комментарий (причина списания)</label>
              <textarea value={comment} onChange={(e) => setComment(e.target.value)} placeholder="Порчено, просрочено, пересорт…" />
            </div>
            <div className="form-actions">
              <button className="btn primary" type="submit" disabled={saving}>{saving ? "Списание…" : "Списать без продажи"}</button>
            </div>
          </form>
        </Section>
      </div>

      <Section title="История списаний" subtitle="Списанное количество исключено из остатков, но не из выручки">
        {!history.length ? <Empty text="Списаний пока нет" /> : (
          <div className="table-wrap"><table>
            <thead><tr><th>Дата</th><th>Изделие</th><th>Партия от</th><th className="num">Кол-во</th><th>Комментарий</th><th></th></tr></thead>
            <tbody>{history.map((row) => (
              <tr key={row.id}>
                <td className="nowrap">{fmtDate(row.date)}</td>
                <td>{nameOf(row.productTypeId)}</td>
                <td className="nowrap">{fmtDate(row.productionDate)}</td>
                <td className="num">{num(row.quantity)}</td>
                <td className="muted">{row.comment || "—"}</td>
                <td><button className="btn danger small" onClick={() => remove(row)}>×</button></td>
              </tr>
            ))}</tbody>
          </table></div>
        )}
      </Section>
    </div>
  );
}

function ProductTypeForm({ lookups, notify, reload }) {
  const emptyForm = { name: "", unit: "штуки", kbju: "", recipe: "" };
  const [form, setForm] = useState(emptyForm);
  const [editingId, setEditingId] = useState(null);
  const [photo, setPhoto] = useState(null);
  const [photoPreview, setPhotoPreview] = useState("");
  const [saving, setSaving] = useState(false);

  const pickPhoto = (event) => {
    const file = event.target.files && event.target.files[0];
    if (!file) return;
    if (file.size > 8 * 1024 * 1024) { notify("Фото больше 8 МБ", "error"); return; }
    const reader = new FileReader();
    reader.onload = () => {
      setPhoto({ base64: reader.result, name: file.name });
      setPhotoPreview(reader.result);
    };
    reader.readAsDataURL(file);
  };

  const reset = () => { setForm(emptyForm); setEditingId(null); setPhoto(null); setPhotoPreview(""); };

  const submit = async (event) => {
    event.preventDefault();
    if (!form.name.trim()) { notify("Введите вид изделия", "error"); return; }
    setSaving(true);
    try {
      const values = {
        Name: form.name.trim(),
        Unit: form.unit || "штуки",
        Kbju: form.kbju,
        Recipe: form.recipe
      };
      if (editingId) values.Id = editingId;
      if (photo) { values.PhotoBase64 = photo.base64; values.PhotoFileName = photo.name; }
      await mutate("ProductTypes", editingId ? "update" : "insert", values);
      notify(editingId ? "Вид изделия обновлён" : "Вид изделия добавлен в каталог");
      reset();
      reload();
    } catch (e) { notify(e.message, "error"); } finally { setSaving(false); }
  };

  const edit = (row) => {
    setEditingId(row.Id);
    setForm({ name: row.Name, unit: row.Unit || "штуки", kbju: row.Kbju || "", recipe: row.Recipe || "" });
    setPhoto(null);
    setPhotoPreview(row.PhotoPath || "");
  };

  const remove = async (row) => {
    if (!window.confirm(`Удалить вид «${row.Name}»? Связанные записи могут помешать удалению.`)) return;
    try { await mutate("ProductTypes", "delete", { Id: row.Id }); notify("Вид удалён"); reset(); reload(); }
    catch (e) { notify(e.message, "error"); }
  };

  return (
    <div className="grid two-col">
      <Section title="Каталог изделий" subtitle={`${lookups.ProductTypes.length} видов в базе`}>
        {!lookups.ProductTypes.length ? <Empty text="Каталог пуст" /> : (
          <div className="table-wrap">
            <table>
              <thead><tr><th></th><th>Вид изделия</th><th>КБЖУ</th><th>Состав</th><th></th></tr></thead>
              <tbody>
                {lookups.ProductTypes.map((row) => (
                  <tr key={row.Id}>
                    <td><Photo path={row.PhotoPath} name={row.Name} /></td>
                    <td><strong>{row.Name}</strong></td>
                    <td className="muted" style={{ maxWidth: 200, whiteSpace: "pre-wrap" }}>{row.Kbju || "—"}</td>
                    <td className="muted" style={{ maxWidth: 320, whiteSpace: "pre-wrap" }}>{row.Recipe || "—"}</td>
                    <td className="nowrap text-right">
                      <button className="btn ghost small" onClick={() => edit(row)}>Изменить</button>{" "}
                      <button className="btn danger small" onClick={() => remove(row)}>×</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Section>

      <div>
        <Section title={editingId ? "Редактирование изделия" : "Новый вид изделия"} subtitle="INSERT / UPDATE в таблицу ProductTypes">
          <form onSubmit={submit} className="form-grid">
            <div className="field">
              <label className="required">Вид товара</label>
              <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} placeholder="Сырники классические" />
            </div>
            <div className="field">
              <label>Единица измерения</label>
              <input value={form.unit} onChange={(e) => setForm({ ...form, unit: e.target.value })} placeholder="штуки" />
            </div>
            <div className="field">
              <label>КБЖУ (текст)</label>
              <textarea value={form.kbju} onChange={(e) => setForm({ ...form, kbju: e.target.value })} placeholder="Калории, белки, жиры, углеводы на 1 шт." />
            </div>
            <div className="field">
              <label>Состав / рецепт (текст)</label>
              <textarea value={form.recipe} onChange={(e) => setForm({ ...form, recipe: e.target.value })} placeholder="Состав, ингредиенты и способ приготовления" />
            </div>
            <div className="field">
              <label>Фото изделия</label>
              <input type="file" accept="image/*" onChange={pickPhoto} />
              {photoPreview && <img className="thumb" src={photoPreview} alt="Предпросмотр" style={{ width: 72, height: 72, marginTop: 6 }} />}
            </div>
            <div className="form-actions">
              <button className="btn primary" type="submit" disabled={saving}>{saving ? "Сохранение…" : editingId ? "Сохранить изменения" : "Добавить вид"}</button>
              {editingId && <button className="btn ghost" type="button" onClick={reset}>Отмена</button>}
            </div>
          </form>
        </Section>
      </div>
    </div>
  );
}

function CustomersForm({ lookups, notify, reload }) {
  const [form, setForm] = useState({ fullName: "", messenger: "" });
  const [editingId, setEditingId] = useState(null);

  const reset = () => { setForm({ fullName: "", messenger: "" }); setEditingId(null); };
  const submit = async (event) => {
    event.preventDefault();
    if (!form.fullName.trim()) { notify("Введите ФИО клиента", "error"); return; }
    try {
      const values = { FullName: form.fullName.trim(), Messenger: form.messenger };
      if (editingId) values.Id = editingId;
      await mutate("Customers", editingId ? "update" : "insert", values);
      notify(editingId ? "Клиент обновлён" : "Клиент добавлен");
      reset(); reload();
    } catch (e) { notify(e.message, "error"); }
  };
  const remove = async (row) => {
    if (!window.confirm(`Удалить клиента «${row.FullName}»?`)) return;
    try { await mutate("Customers", "delete", { Id: row.Id }); notify("Клиент удалён"); reload(); }
    catch (e) { notify(e.message, "error"); }
  };

  return (
    <div className="grid two-col">
      <Section title={editingId ? "Редактирование клиента" : "Новый клиент"} subtitle="INSERT / UPDATE в таблицу Customers">
        <form onSubmit={submit} className="form-grid">
          <div className="field"><label className="required">Имя клиента (ФИО)</label>
            <input value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} placeholder="Иванов Иван Иванович" /></div>
          <div className="field"><label>Мессенджер</label>
            <input value={form.messenger} onChange={(e) => setForm({ ...form, messenger: e.target.value })} placeholder="Telegram, WhatsApp…" /></div>
          <div className="form-actions">
            <button className="btn primary" type="submit">{editingId ? "Сохранить изменения" : "Добавить клиента"}</button>
            {editingId && <button className="btn ghost" type="button" onClick={reset}>Отмена</button>}
          </div>
        </form>
      </Section>
      <Section title="База клиентов" subtitle={`${lookups.Customers.length} записей`}>
        {!lookups.Customers.length ? <Empty text="Клиентов пока нет" /> : (
          <div className="table-wrap"><table>
            <thead><tr><th>ФИО</th><th>Мессенджер</th><th></th></tr></thead>
            <tbody>{lookups.Customers.map((row) => (
              <tr key={row.Id}><td><strong>{row.FullName}</strong></td><td>{row.Messenger || "—"}</td><td className="text-right nowrap">
                <button className="btn ghost small" onClick={() => { setEditingId(row.Id); setForm({ fullName: row.FullName, messenger: row.Messenger || "" }); }}>Изменить</button>{" "}
                <button className="btn danger small" onClick={() => remove(row)}>×</button>
              </td></tr>
            ))}</tbody>
          </table></div>
        )}
      </Section>
    </div>
  );
}

function PricesForm({ lookups, notify, reload }) {
  const [form, setForm] = useState({ productTypeId: "", price: "", date: localToday() });
  const [editingId, setEditingId] = useState(null);

  useEffect(() => {
    if (!form.productTypeId && lookups.ProductTypes.length) setForm((f) => ({ ...f, productTypeId: String(lookups.ProductTypes[0].Id) }));
  }, [lookups.ProductTypes, form.productTypeId]);

  const reset = () => { setForm({ productTypeId: lookups.ProductTypes[0] ? String(lookups.ProductTypes[0].Id) : "", price: "", date: localToday() }); setEditingId(null); };
  const nameOf = (id) => (lookups.ProductTypes.find((p) => p.Id === id) || {}).Name || "—";

  const submit = async (event) => {
    event.preventDefault();
    if (!form.productTypeId || !form.price || Number(form.price) < 0) { notify("Выберите изделие и укажите цену", "error"); return; }
    try {
      const values = { ProductTypeId: Number(form.productTypeId), PricePerUnit: Number(String(form.price).replace(",", ".")), Date: form.date };
      if (editingId) values.Id = editingId;
      await mutate("Prices", editingId ? "update" : "insert", values);
      notify(editingId ? "Цена обновлена" : "Цена добавлена");
      reset(); reload();
    } catch (e) { notify(e.message, "error"); }
  };
  const remove = async (row) => {
    if (!window.confirm("Удалить эту цену? Продажи, которые её используют, останутся в истории.")) return;
    try { await mutate("Prices", "delete", { Id: row.Id }); notify("Цена удалена"); reload(); }
    catch (e) { notify(e.message, "error"); }
  };

  return (
    <div className="grid two-col">
      <Section title={editingId ? "Редактирование цены" : "Новая цена"} subtitle="Цена действует с выбранной даты">
        <form onSubmit={submit} className="form-grid">
          <div className="field"><label className="required">Вид товара</label>
            <select value={form.productTypeId} onChange={(e) => setForm({ ...form, productTypeId: e.target.value })}>
              {lookups.ProductTypes.map((p) => <option key={p.Id} value={p.Id}>{p.Name}</option>)}
            </select></div>
          <div className="field"><label className="required">Цена за штуку, ₽</label>
            <input type="number" min="0" step="0.01" value={form.price} onChange={(e) => setForm({ ...form, price: e.target.value })} placeholder="50" /></div>
          <div className="field"><label className="required">Дата действия цены</label>
            <input type="date" value={form.date} onChange={(e) => setForm({ ...form, date: e.target.value })} /></div>
          <div className="form-actions">
            <button className="btn primary" type="submit">{editingId ? "Сохранить изменения" : "Добавить цену"}</button>
            {editingId && <button className="btn ghost" type="button" onClick={reset}>Отмена</button>}
          </div>
        </form>
      </Section>
      <Section title="История цен" subtitle="Используется для автоматического расчёта продаж">
        <div className="table-wrap"><table>
          <thead><tr><th>Изделие</th><th className="num">Цена</th><th>С даты</th><th></th></tr></thead>
          <tbody>{[...lookups.Prices].sort((a, b) => String(b.Date).localeCompare(String(a.Date)) || b.Id - a.Id).map((row) => (
            <tr key={row.Id}><td>{nameOf(row.ProductTypeId)}</td><td className="num">{money(row.PricePerUnit)}</td><td className="nowrap">{fmtDate(row.Date)}</td><td className="text-right nowrap">
              <button className="btn ghost small" onClick={() => { setEditingId(row.Id); setForm({ productTypeId: String(row.ProductTypeId), price: String(row.PricePerUnit), date: row.Date }); }}>Изменить</button>{" "}
              <button className="btn danger small" onClick={() => remove(row)}>×</button>
            </td></tr>
          ))}</tbody>
        </table></div>
      </Section>
    </div>
  );
}

function ExpensesForm({ lookups, notify, reload }) {
  const [form, setForm] = useState({ date: localToday(), name: "", quantity: "", unit: "шт.", amount: "" });
  const [receipt, setReceipt] = useState(null);
  const [receiptPreview, setReceiptPreview] = useState("");
  const [recognizing, setRecognizing] = useState(false);
  const [recognized, setRecognized] = useState([]);
  const [rawText, setRawText] = useState("");
  const [receiptPath, setReceiptPath] = useState("");
  const [bulkText, setBulkText] = useState("");

  const pickReceipt = (event) => {
    const file = event.target.files && event.target.files[0];
    if (!file) return;
    if (file.size > 8 * 1024 * 1024) { notify("Фото слишком большое (максимум 8 МБ)", "error"); return; }
    const reader = new FileReader();
    reader.onload = () => {
      setReceipt({ file, name: file.name });
      setReceiptPreview(String(reader.result || ""));
      setRecognized([]);
      setRawText("");
      setReceiptPath("");
    };
    reader.readAsDataURL(file);
  };

  const recognizeReceipt = async () => {
    if (!receipt?.file) { notify("Сначала выберите фото чека", "error"); return; }
    setRecognizing(true);
    try {
      const fd = new FormData();
      fd.append("file", receipt.file, receipt.name || "receipt.jpg");
      const res = await fetch("/api/expenses/recognize", { method: "POST", body: fd });
      const text = await res.text();
      let data = null;
      try { data = text ? JSON.parse(text) : null; } catch { data = { error: text }; }
      if (!res.ok) throw new Error((data && data.error) || "Ошибка распознавания");
      setRecognized((data.lines || []).map((line, index) => ({ ...line, key: index + 1, include: true })));
      setRawText(data.rawText || "");
      setReceiptPath(data.photoPath || "");
      if (!(data.lines || []).length) notify("Текст распознан, но позиции не найдены. Проверьте фото или добавьте строки вручную.", "error");
      else notify(`Распознано позиций: ${data.lines.length}. Проверьте и сохраните.`);
    } catch (e) { notify(e.message, "error"); }
    finally { setRecognizing(false); }
  };

  const parseExpenseText = () => {
    const source = String(bulkText || "").replace(/\r/g, "\n").split("\n");
    const result = [];
    for (const raw of source) {
      let line = raw.trim();
      if (!line) continue;
      line = line.replace(/^[\s·•*\-–—]+/, "").trim();
      line = line.replace(/^\d+[\.)]\s*/, "").trim();
      if (!line) continue;

      let m = line.match(/^(.*?)[\s\u00A0]*[—\-–:=][\s\u00A0]*(\d[\d\s\u00A0]*[.,]\d{2})\s*(?:₽|руб(?:\.|лей)?|р\.?)?\s*$/i);
      if (!m) m = line.match(/^(.*?)[\s\u00A0]+(\d[\d\s\u00A0]*[.,]\d{2})\s*(?:₽|руб(?:\.|лей)?|р\.?)?\s*$/i);
      if (!m) m = line.match(/^(.*?)[\s\u00A0]*[—\-–:=][\s\u00A0]*(\d[\d\s\u00A0]*)\s*(?:₽|руб(?:\.|лей)?|р\.?)\s*$/i);
      if (!m) continue;

      let name = String(m[1] || "").trim().replace(/[\s\u00A0]*[—\-–:=]\s*$/, "").trim();
      const amount = Number(String(m[2] || "").replace(/[\s\u00A0]/g, "").replace(",", "."));
      if (!name || !(amount > 0)) continue;

      result.push({
        key: result.length + 1 + Math.random(),
        include: true,
        name,
        quantity: 1,
        unit: "шт.",
        amount: Math.round(amount * 100) / 100,
        rawText: raw
      });
    }

    if (!result.length) {
      notify("Не удалось найти позиции в тексте. Формат строки: название — сумма", "error");
      return;
    }
    setRecognized(result);
    setReceiptPath("");
    setRawText(bulkText);
    notify(`Распознано позиций из текста: ${result.length}. Проверьте и сохраните.`);
  };

  const updateRecognized = (key, field, value) => {
    setRecognized((current) => current.map((line) => line.key === key ? { ...line, [field]: value } : line));
  };
  const removeRecognized = (key) => setRecognized((current) => current.filter((line) => line.key !== key));
  const addRecognizedRow = () => setRecognized((current) => [...current, { key: Date.now() + Math.random(), include: true, name: "", quantity: 1, unit: "шт.", amount: "" }]);

  const saveRecognized = async () => {
    const lines = recognized.filter((l) => l.include && String(l.name || "").trim() && Number(l.amount) > 0);
    if (!lines.length) { notify("Нет валидных распознанных позиций для сохранения", "error"); return; }
    try {
      for (const line of lines) {
        await mutate("IngredientExpenses", "insert", {
          Date: form.date,
          Name: String(line.name).trim(),
          Quantity: line.quantity === "" || line.quantity == null ? null : Number(String(line.quantity).replace(",", ".")),
          Unit: line.unit || "шт.",
          Amount: Number(String(line.amount).replace(",", ".")),
          PhotoPath: receiptPath || ""
        });
      }
      notify(`Добавлено расходов: ${lines.length}`);
      setRecognized([]);
      reload();
    } catch (e) { notify(e.message, "error"); }
  };

  const submit = async (event) => {
    event.preventDefault();
    if (!form.name.trim() || !form.amount) { notify("Укажите ингредиент и сумму расхода", "error"); return; }
    try {
      await mutate("IngredientExpenses", "insert", {
        Date: form.date,
        Name: form.name.trim(),
        Quantity: form.quantity ? Number(String(form.quantity).replace(",", ".")) : null,
        Unit: form.unit,
        Amount: Number(String(form.amount).replace(",", ".")),
        PhotoPath: receiptPath || ""
      });
      notify("Расход на ингредиенты добавлен");
      setForm({ ...form, name: "", quantity: "", amount: "" });
      reload();
    } catch (e) { notify(e.message, "error"); }
  };

  const remove = async (row) => {
    if (!window.confirm("Удалить запись о расходе?")) return;
    try { await mutate("IngredientExpenses", "delete", { Id: row.Id }); notify("Расход удалён"); reload(); }
    catch (e) { notify(e.message, "error"); }
  };

  const sumForDate = lookups.IngredientExpenses.filter((e) => e.Date === form.date)
    .reduce((total, e) => total + Number(e.Amount || 0), 0);

  return (
    <div className="grid two-col">
      <div>
        <Section title="Распознавание расходов из текста" subtitle="Вставьте большой список покупок — каждая строка станет отдельным расходом">
          <div className="form-grid">
            <div className="field">
              <label>Текст с расходами</label>
              <textarea rows={10} style={{ minHeight: 180 }} value={bulkText} onChange={(e) => setBulkText(e.target.value)} placeholder={"Например:\n· Творог Нижняя Тавда обезжи [М+] 2279 — 99.99 ₽\n· Яйцо куриное С1 упак. 10шт — 84.99 ₽"} />
              <span className="field-hint">Формат: «название — сумма». Количество по умолчанию 1 шт., дата — выбранная дата выше. После распознавания проверьте строки и сохраните выбранные.</span>
            </div>
            <div className="form-actions">
              <button className="btn primary" type="button" onClick={parseExpenseText} disabled={!bulkText.trim()}>Распознать расходы из текста</button>
              {recognized.length > 0 && <button className="btn ghost" type="button" onClick={addRecognizedRow}>+ Строка</button>}
            </div>
          </div>
        </Section>

        <Section title="Фото чека (автораспознавание)" subtitle="Загрузите фото чека — позиции распознаются и сохранятся как отдельные строки расходов">
          <div className="form-grid">
            <div className="field">
              <label>Фото чека</label>
              <input type="file" accept="image/*" onChange={pickReceipt} />
              {receiptPreview && <img className="thumb" src={receiptPreview} alt="Чек" style={{ width: 140, height: 140 }} />}
              <span className="field-hint">После распознавания проверьте название, количество и сумму перед сохранением.</span>
            </div>
            <div className="form-actions">
              <button className="btn primary" type="button" onClick={recognizeReceipt} disabled={recognizing || !receipt}>
                {recognizing ? "Распознаём…" : "Распознать чек"}
              </button>
              {recognized.length > 0 && <button className="btn ghost" type="button" onClick={addRecognizedRow}>+ Строка</button>}
            </div>

            {recognized.length > 0 && (
              <>
                <div className="alert info"><strong>Проверьте позиции.</strong> Каждая отмеченная строка будет добавлена как отдельный расход.</div>
                <div className="table-wrap">
                  <table>
                    <thead><tr><th></th><th>Наименование</th><th className="num">Кол-во</th><th>Ед.</th><th className="num">Сумма</th><th></th></tr></thead>
                    <tbody>
                      {recognized.map((line) => (
                        <tr key={line.key}>
                          <td><input type="checkbox" checked={!!line.include} onChange={(e) => updateRecognized(line.key, "include", e.target.checked)} /></td>
                          <td><input value={line.name || ""} onChange={(e) => updateRecognized(line.key, "name", e.target.value)} /></td>
                          <td className="num"><input type="number" min="0" step="0.01" value={line.quantity ?? ""} onChange={(e) => updateRecognized(line.key, "quantity", e.target.value)} style={{ width: 90 }} /></td>
                          <td><input value={line.unit || ""} onChange={(e) => updateRecognized(line.key, "unit", e.target.value)} style={{ width: 80 }} /></td>
                          <td className="num"><input type="number" min="0" step="0.01" value={line.amount ?? ""} onChange={(e) => updateRecognized(line.key, "amount", e.target.value)} style={{ width: 110 }} /></td>
                          <td><button className="btn small danger" type="button" onClick={() => removeRecognized(line.key)}>×</button></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <div className="form-actions">
                  <button className="btn primary" type="button" onClick={saveRecognized}>Сохранить позиции в расходы</button>
                </div>
              </>
            )}

            {rawText && (
              <details>
                <summary className="muted" style={{ cursor: "pointer", fontSize: 12 }}>Распознанный текст чека</summary>
                <pre style={{ whiteSpace: "pre-wrap", fontSize: 12, background: "#f8fafc", padding: 10, borderRadius: 8, border: "1px solid var(--line)" }}>{rawText}</pre>
              </details>
            )}
          </div>
        </Section>

        <Section title="Новый расход вручную" subtitle="Учитывается в отчёте по продажам за дату">
          <form onSubmit={submit} className="form-grid">
            <div className="field"><label className="required">Дата</label><input type="date" value={form.date} onChange={(e) => setForm({ ...form, date: e.target.value })} /></div>
            <div className="field"><label className="required">Ингредиент / статья расхода</label>
              <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} placeholder="Творог, яйца, сахар…" /></div>
            <div className="field"><label>Количество</label><input type="number" min="0" step="0.01" value={form.quantity} onChange={(e) => setForm({ ...form, quantity: e.target.value })} /></div>
            <div className="field"><label>Единица измерения</label><input value={form.unit} onChange={(e) => setForm({ ...form, unit: e.target.value })} /></div>
            <div className="field"><label className="required">Сумма, ₽</label><input type="number" min="0" step="0.01" value={form.amount} onChange={(e) => setForm({ ...form, amount: e.target.value })} /></div>
            <div className="alert info" style={{ margin: 0 }}>Расходы за {fmtDate(form.date)}: <strong>{money(sumForDate)}</strong></div>
            <div className="form-actions"><button className="btn primary" type="submit">Сохранить расход</button></div>
          </form>
        </Section>
      </div>

      <Section title="Последние расходы" subtitle="Доходы вычитаются из выручки в отчёте">
        {!lookups.IngredientExpenses.length ? <Empty text="Расходов пока нет" /> : (
          <div className="table-wrap"><table>
            <thead><tr><th>Дата</th><th>Чек</th><th>Ингредиент</th><th className="num">Кол-во</th><th className="num">Сумма</th><th></th></tr></thead>
            <tbody>{lookups.IngredientExpenses.slice(0, 40).map((row) => (
              <tr key={row.Id}>
                <td className="nowrap">{fmtDate(row.Date)}</td>
                <td>{row.PhotoPath ? <a href={row.PhotoPath} target="_blank" rel="noreferrer"><img className="thumb" src={row.PhotoPath} alt="чек" style={{ width: 36, height: 36 }} /></a> : "—"}</td>
                <td>{row.Name}</td>
                <td className="num">{row.Quantity ? `${row.Quantity} ${row.Unit || ""}` : "—"}</td>
                <td className="num">{money(row.Amount)}</td>
                <td><button className="btn danger small" onClick={() => remove(row)}>×</button></td>
              </tr>
            ))}</tbody>
          </table></div>
        )}
      </Section>
    </div>
  );
}

function RecipeOptionsForm({ lookups, notify, reload }) {
  const [form, setForm] = useState({ productTypeId: "", name: "", description: "" });
  const [editingId, setEditingId] = useState(null);

  useEffect(() => {
    if (!form.productTypeId && lookups.ProductTypes.length) setForm((f) => ({ ...f, productTypeId: String(lookups.ProductTypes[0].Id) }));
  }, [lookups.ProductTypes, form.productTypeId]);

  const nameOf = (id) => (lookups.ProductTypes.find((p) => p.Id === id) || {}).Name || "—";
  const reset = () => { setForm({ productTypeId: lookups.ProductTypes[0] ? String(lookups.ProductTypes[0].Id) : "", name: "", description: "" }); setEditingId(null); };

  const submit = async (event) => {
    event.preventDefault();
    if (!form.productTypeId || !form.name.trim()) { notify("Выберите изделие и введите название опции", "error"); return; }
    try {
      const values = { ProductTypeId: Number(form.productTypeId), Name: form.name.trim(), Description: form.description };
      if (editingId) values.Id = editingId;
      await mutate("RecipeOptions", editingId ? "update" : "insert", values);
      notify(editingId ? "Опция обновлена" : "Опция рецепта добавлена");
      reset(); reload();
    } catch (e) { notify(e.message, "error"); }
  };
  const remove = async (row) => {
    if (!window.confirm("Удалить опцию рецепта?")) return;
    try { await mutate("RecipeOptions", "delete", { Id: row.Id }); notify("Опция удалена"); reload(); }
    catch (e) { notify(e.message, "error"); }
  };

  return (
    <>
      <div className="grid two-col">
        <Section title={editingId ? "Редактирование опции" : "Опция рецепта"} subtitle="Например: без сахара, с миндалём, без глютена">
          <form onSubmit={submit} className="form-grid">
            <div className="field"><label className="required">Вид изделия</label>
              <select value={form.productTypeId} onChange={(e) => setForm({ ...form, productTypeId: e.target.value })}>
                {lookups.ProductTypes.map((p) => <option key={p.Id} value={p.Id}>{p.Name}</option>)}
              </select></div>
            <div className="field"><label className="required">Название опции</label>
              <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} placeholder="Без сахара" /></div>
            <div className="field"><label>Описание</label>
              <textarea value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} placeholder="Как меняется рецепт и КБЖУ" /></div>
            <div className="form-actions">
              <button className="btn primary" type="submit">{editingId ? "Сохранить изменения" : "Добавить опцию"}</button>
              {editingId && <button className="btn ghost" type="button" onClick={reset}>Отмена</button>}
            </div>
          </form>
        </Section>
        <Section title="Опции по изделиям" subtitle={`${lookups.RecipeOptions.length} записей`}>
          {!lookups.RecipeOptions.length ? <Empty text="Опций пока нет" /> : (
            <div className="table-wrap"><table>
              <thead><tr><th>Изделие</th><th>Опция</th><th>Описание</th><th></th></tr></thead>
              <tbody>{lookups.RecipeOptions.map((row) => (
                <tr key={row.Id}><td>{nameOf(row.ProductTypeId)}</td><td><span className="chip">{row.Name}</span></td><td className="muted">{row.Description || "—"}</td><td className="text-right nowrap">
                  <button className="btn ghost small" onClick={() => { setEditingId(row.Id); setForm({ productTypeId: String(row.ProductTypeId), name: row.Name, description: row.Description || "" }); }}>Изменить</button>{" "}
                  <button className="btn danger small" onClick={() => remove(row)}>×</button>
                </td></tr>
              ))}</tbody>
            </table></div>
          )}
        </Section>
      </div>

      <Section title="Рецепты изделий" subtitle="Текст рецепта и КБЖУ из каталога">
        <div className="grid kpi-grid" style={{ gridTemplateColumns: "repeat(auto-fit, minmax(280px, 1fr))" }}>
          {lookups.ProductTypes.map((p) => (
            <div key={p.Id} style={{ border: "1px solid var(--line)", borderRadius: 12, padding: 14 }}>
              <div style={{ fontWeight: 700, marginBottom: 6 }}>{p.Name}</div>
              <div className="muted" style={{ fontSize: 12.5 }}>{p.Recipe || "Рецепт не заполнен"}</div>
              <div style={{ marginTop: 8 }}><span className="chip green">{p.Kbju || "КБЖУ не заполнено"}</span></div>
            </div>
          ))}
        </div>
      </Section>
    </>
  );
}

function SalesReport({ version }) {
  const [date, setDate] = useState(localToday());
  const [data, setData] = useState(null);
  const [error, setError] = useState("");

  const load = useCallback(() => {
    setError("");
    api("/api/reports/sales?date=" + date).then(setData).catch((e) => setError(e.message));
  }, [date]);

  useEffect(() => { load(); }, [load, version]);

  const csvRows = (data ? data.rows : []).map((r) => ({
    "Дата реализации": r.saleDate, "Изделие": r.productName, "Количество": r.quantity, "Ед.": r.unit,
    "Цена за шт.": r.pricePerUnit, "Сумма": r.totalAmount, "Клиент": r.customerName,
    "Мессенджер": r.messenger, "Дата производства": r.productionDate,
    "Комментарий": r.comment
  }));

  return (
    <>
      <div className="toolbar" style={{ marginBottom: 16 }}>
        <label className="field" style={{ flexDirection: "row", alignItems: "center", gap: 8 }}>
          <span className="muted" style={{ fontSize: 13 }}>Дата отчёта:</span>
          <input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        </label>
        <button className="btn ghost small" onClick={load}>Обновить</button>
        <button className="btn ghost small" onClick={() => downloadCsv("sales-" + date + ".csv", csvRows)}>Экспорт CSV</button>
        <button className="btn ghost small" onClick={() => window.print()}>Печать</button>
      </div>
      {error && <div className="alert error">{error}</div>}
      {!data ? <Loading /> : (
        <>
          <div className="grid kpi-grid">
            <Kpi icon="💳" label={`Выручка до ${fmtDate(data.date)}`} value={money(data.revenue)} tone="green" />
            <Kpi icon="🧁" label={`Продано единиц до ${fmtDate(data.date)}`} value={num(data.unitsSold)} />
            <Kpi icon="🧾" label={`Расходы до ${fmtDate(data.date)}`} value={money(data.expenses)} tone="amber" />
            <Kpi icon="📈" label={`Прибыль до ${fmtDate(data.date)}`} value={money(data.profit)} tone={data.profit >= 0 ? "green" : "red"} />
          </div>
          <Section title={`Продажи до ${fmtDate(data.date)}`} subtitle="Все продажи до выбранной даты включительно; цена фиксируется в продаже">
            {!data.rows.length ? <Empty text="До выбранной даты продаж нет" /> : (
              <div className="table-wrap"><table>
                <thead><tr><th>Дата реализации</th><th>Изделие</th><th>Клиент</th><th>Мессенджер</th><th>Партия</th><th className="num">Кол-во</th><th className="num">Цена</th><th className="num">Сумма</th><th>Комментарий</th></tr></thead>
                <tbody>{data.rows.map((r) => (
                  <tr key={r.id}><td className="nowrap">{fmtDate(r.saleDate)}</td><td><strong>{r.productName}</strong></td><td>{r.customerName}</td><td>{r.messenger || "—"}</td><td className="nowrap">{fmtDate(r.productionDate)}</td><td className="num">{r.quantity} {r.unit}</td><td className="num">{money(r.pricePerUnit)}</td><td className="num"><strong>{money(r.totalAmount)}</strong></td><td className="muted">{r.comment || "—"}</td></tr>
                ))}</tbody>
              </table></div>
            )}
          </Section>
        </>
      )}
    </>
  );
}

function StockReport({ version }) {
  const [date, setDate] = useState(localToday());
  const [data, setData] = useState(null);
  const [error, setError] = useState("");

  const load = useCallback(() => {
    setError("");
    api("/api/reports/stock?date=" + date).then(setData).catch((e) => setError(e.message));
  }, [date]);

  useEffect(() => { load(); }, [load, version]);

  const csvRows = (data ? data.rows : []).map((r) => ({
    "Изделие": r.productName, "Дата производства": r.productionDate, "Срок годности": r.expirationDate,
    "Произведено": r.produced, "Продано": r.sold, "Списано": r.writtenOff, "Остаток": r.remaining, "Ед.": r.unit
  }));

  return (
    <>
      <div className="toolbar" style={{ marginBottom: 16 }}>
        <label className="field" style={{ flexDirection: "row", alignItems: "center", gap: 8 }}>
          <span className="muted" style={{ fontSize: 13 }}>Дата отчёта:</span>
          <input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        </label>
        <button className="btn ghost small" onClick={load}>Обновить</button>
        <button className="btn ghost small" onClick={() => downloadCsv("stock-" + date + ".csv", csvRows)}>Экспорт CSV</button>
        <button className="btn ghost small" onClick={() => window.print()}>Печать</button>
      </div>
      {error && <div className="alert error">{error}</div>}
      {!data ? <Loading /> : (
        <>
          <div className="grid kpi-grid">
            <Kpi icon="📦" label="Всего в наличии" value={num(data.totalRemaining)} />
            <Kpi icon="🧁" label="Партий в остатке" value={num(data.rows.length)} tone="green" />
            <Kpi icon="📅" label="Дата отчёта" value={fmtDate(data.date)} tone="amber" />
          </div>
          <Section title={`Остатки на ${fmtDate(data.date)}`} subtitle="Продажи и списания до даты отчёта, группировка по дате производства">
            {!data.rows.length ? <Empty text="На выбранную дату остатков нет" /> : (
              <div className="table-wrap"><table>
                <thead><tr><th>Изделие</th><th>Дата производства</th><th>Срок годности</th><th className="num">Произведено</th><th className="num">Продано</th><th className="num">Списано</th><th className="num">Остаток</th><th>Ед.</th></tr></thead>
                <tbody>{data.rows.map((r, index) => (
                  <tr key={index}><td><strong>{r.productName}</strong></td><td className="nowrap">{fmtDate(r.productionDate)}</td><td className="nowrap">{fmtDate(r.expirationDate)}</td><td className="num">{num(r.produced)}</td><td className="num">{num(r.sold)}</td><td className="num">{num(r.writtenOff)}</td><td className="num"><strong>{num(r.remaining)}</strong></td><td>{r.unit}</td></tr>
                ))}</tbody>
              </table></div>
            )}
          </Section>
        </>
      )}
    </>
  );
}

function App() {
  const [page, setPage] = useState("dashboard");
  const [version, setVersion] = useState(0);
  const [toast, setToast] = useState(null);
  const [lookups, setLookups] = useState({ ProductTypes: [], ProductItems: [], Sales: [], WriteOffs: [], Customers: [], Prices: [], RecipeOptions: [], IngredientExpenses: [] });

  const reload = useCallback(() => setVersion((v) => v + 1), []);
  const notify = useCallback((message, type = "success") => setToast({ message, type }), []);

  useEffect(() => {
    if (!toast) return;
    const timer = setTimeout(() => setToast(null), 4500);
    return () => clearTimeout(timer);
  }, [toast]);

  useEffect(() => {
    let alive = true;
    Promise.all(TABLES.map((table) => api("/api/data/" + table).catch(() => [])))
      .then((results) => {
        if (!alive) return;
        const next = {};
        TABLES.forEach((table, index) => { next[table] = results[index] || []; });
        setLookups(next);
      });
    return () => { alive = false; };
  }, [version]);

  const title = PAGE_TITLES[page] || ["", ""];

  const renderPage = () => {
    switch (page) {
      case "dashboard": return <Dashboard version={version} onNavigate={setPage} />;
      case "production": return <ProductionForm lookups={lookups} notify={notify} reload={reload} />;
      case "sales": return <OrdersForm lookups={lookups} notify={notify} reload={reload} version={version} />;
      case "writeOffs": return <WriteOffsForm lookups={lookups} notify={notify} reload={reload} version={version} />;
      case "productTypes": return <ProductTypeForm lookups={lookups} notify={notify} reload={reload} />;
      case "customers": return <CustomersForm lookups={lookups} notify={notify} reload={reload} />;
      case "prices": return <PricesForm lookups={lookups} notify={notify} reload={reload} />;
      case "expenses": return <ExpensesForm lookups={lookups} notify={notify} reload={reload} />;
      case "reportSales": return <SalesReport version={version} />;
      case "reportStock": return <StockReport version={version} />;
      default: return null;
    }
  };

  return (
    <div className="app">
      <aside className="sidebar">
        <div className="brand brand-button" role="button" tabIndex={0} title="На главную" onClick={() => setPage("dashboard")} onKeyDown={(e) => { if (e.key === "Enter" || e.key === " ") setPage("dashboard"); }}>
          <div className="brand-icon">🧁</div>
          <div>
            <div className="brand-title">Кондитерский учёт</div>
            <div className="brand-sub">SALESAPP · LOCALHOST:5228</div>
          </div>
        </div>
        <div className="nav-groups">
          {NAV.map((group) => (
            <div className={"nav-group" + (group.title === "Навигация" ? " nav-group-home" : "")} key={group.title}>
              <div className="nav-group-title">{group.title}</div>
              {group.items.map((item) => (
                <button key={item.id} className={"nav-item" + (item.id === "dashboard" ? " nav-home" : "") + (page === item.id ? " active" : "")} onClick={() => setPage(item.id)}>
                  <span className="nav-icon">{item.icon}</span>{item.label}
                </button>
              ))}
            </div>
          ))}
        </div>
        <div className="sidebar-footer">Данные хранятся в SQLite.<br />Сервис: .NET · Интерфейс: React</div>
      </aside>

      <main className="main">
        <div className="topbar">
          <div><h1>{title[0]}</h1><p>{title[1]}</p></div>
          <div className="date-badge">Сегодня: <strong>{fmtDate(localToday())}</strong></div>
        </div>
        {renderPage()}
      </main>

      {toast && <div className={"toast " + toast.type}>{toast.message}</div>}
    </div>
  );
}

ReactDOM.createRoot(document.getElementById("root")).render(<App />);
