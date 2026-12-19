import { apiRequest } from "./api.js";

export function initAnalyticsAndReturns({ isAdmin, showGlobalAlert, clearGlobalAlert, openModal, closeModal }) {
  let salesReturnsPage = 1;
  let salesReturnsTotalPages = 1;
  let purchaseReturnsPage = 1;
  let purchaseReturnsTotalPages = 1;

  let lowStockChartInstance = null;
  let topStockChartInstance = null;
  let categoryChartInstance = null;

  function formatDate(iso) {
    if (!iso) return "-";
    return new Date(iso).toLocaleString("ar-EG", { dateStyle: "short", timeStyle: "short" });
  }

  function renderChartFallback(canvasId, message) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    const parent = canvas.parentElement;
    let emptyEl = parent.querySelector(".chart-empty");
    if (!emptyEl) {
      emptyEl = document.createElement("p");
      emptyEl.className = "chart-empty";
      parent.appendChild(emptyEl);
    }
    emptyEl.textContent = message;
    canvas.style.display = "none";
  }

  function clearChartFallback(canvasId) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    canvas.style.display = "block";
    const emptyEl = canvas.parentElement.querySelector(".chart-empty");
    if (emptyEl) emptyEl.remove();
  }

  // ==================== DASHBOARD STATS & CHARTS ====================
  async function loadDashboardOverview() {
    if (!isAdmin) return;

    const summary = await apiRequest("/api/dashboard/summary");
    document.getElementById("adminOverviewAnalytics").style.display = "block";

    document.getElementById("ovTotalUsers").textContent = String(summary.users.totalUsers);
    document.getElementById("ovLowStockCount").textContent = String(summary.entityCounts.lowStockProducts);
    document.getElementById("ovTotalUnits").textContent = String(summary.totalStockUnits);
    document.getElementById("ovInventoryValue").textContent = Number(summary.totalInventoryValue).toFixed(2);

    const ec = summary.entityCounts;
    const entityTiles = [
      ["التصنيفات", ec.categories],
      ["المنتجات", ec.products],
      ["منتجات نفدت (0)", ec.outOfStockProducts],
      ["رصيد أول المدة", ec.openingStocks],
      ["فواتير الشراء", ec.purchases],
      ["فواتير البيع", ec.sales],
      ["مرتجعات الشراء", ec.purchaseReturns],
      ["مرتجعات البيع", ec.salesReturns],
      ["حركات المخزون", ec.stockMovements],
    ];
    const countsGrid = document.getElementById("entityCountsGrid");
    countsGrid.replaceChildren();
    entityTiles.forEach(([label, val]) => {
      const div = document.createElement("div");
      div.className = "info-tile";
      const l = document.createElement("div");
      l.className = "label";
      l.textContent = label;
      const v = document.createElement("div");
      v.className = "value";
      v.textContent = String(val);
      div.append(l, v);
      countsGrid.appendChild(div);
    });

    // Low stock alerts table
    const alertsBody = document.getElementById("lowStockAlertsBody");
    alertsBody.replaceChildren();
    if ((summary.lowStockAlerts || []).length === 0) {
      const tr = document.createElement("tr");
      const td = document.createElement("td");
      td.colSpan = 6;
      td.textContent = "ممتاز! لا توجد منتجات ناقصة أو أقل من الحد الأدنى حالياً.";
      tr.appendChild(td);
      alertsBody.appendChild(tr);
    } else {
      summary.lowStockAlerts.forEach(item => {
        const tr = document.createElement("tr");
        const tdName = document.createElement("td");
        tdName.textContent = item.productName;
        const tdCat = document.createElement("td");
        tdCat.textContent = item.categoryName;
        const tdCur = document.createElement("td");
        tdCur.textContent = String(item.currentStock);
        const tdMin = document.createElement("td");
        tdMin.textContent = String(item.minimumStockLevel);
        const tdDef = document.createElement("td");
        const badge = document.createElement("span");
        badge.className = `badge ${item.currentStock === 0 ? "badge-inactive" : "badge-warning"}`;
        badge.textContent = item.currentStock === 0 ? `نفد تماماً (مطلوب ${item.deficit})` : `ناقص (${item.deficit})`;
        tdDef.appendChild(badge);
        const tdCost = document.createElement("td");
        tdCost.textContent = Number(item.averageCost).toFixed(2);
        tr.append(tdName, tdCat, tdCur, tdMin, tdDef, tdCost);
        alertsBody.appendChild(tr);
      });
    }

    // Charts using Chart.js
    if (typeof window.Chart !== "function") {
      renderChartFallback("lowStockChart", "مكتبة Chart.js غير محملة.");
      renderChartFallback("topStockChart", "مكتبة Chart.js غير محملة.");
      renderChartFallback("categoryStockChart", "مكتبة Chart.js غير محملة.");
      return;
    }

    // 1. Low Stock Comparison Chart (Bar)
    if (lowStockChartInstance) lowStockChartInstance.destroy();
    const lowItems = summary.lowStockComparisonChart || [];
    if (lowItems.length === 0) {
      renderChartFallback("lowStockChart", "لا توجد منتجات ناقصة لعرضها.");
    } else {
      clearChartFallback("lowStockChart");
      lowStockChartInstance = new window.Chart(document.getElementById("lowStockChart"), {
        type: "bar",
        data: {
          labels: lowItems.map(x => x.productName),
          datasets: [
            {
              label: "الرصيد الحالي",
              data: lowItems.map(x => x.currentStock),
              backgroundColor: "#ef4444"
            },
            {
              label: "الحد الأدنى المطلوب",
              data: lowItems.map(x => x.minimumStockLevel),
              backgroundColor: "#f59e0b"
            }
          ]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          scales: { y: { beginAtZero: true, ticks: { precision: 0 } } }
        }
      });
    }

    // 2. Top Stock Levels Chart (Bar)
    if (topStockChartInstance) topStockChartInstance.destroy();
    const topItems = summary.topStockLevelsChart || [];
    if (topItems.length === 0) {
      renderChartFallback("topStockChart", "لا توجد منتجات نشطة لعرضها.");
    } else {
      clearChartFallback("topStockChart");
      topStockChartInstance = new window.Chart(document.getElementById("topStockChart"), {
        type: "bar",
        data: {
          labels: topItems.map(x => x.productName),
          datasets: [
            {
              label: "كمية المخزون المتاحة",
              data: topItems.map(x => x.currentStock),
              backgroundColor: "#2563eb"
            },
            {
              label: "الحد الأدنى",
              data: topItems.map(x => x.minimumStockLevel),
              backgroundColor: "#94a3b8"
            }
          ]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          scales: { y: { beginAtZero: true, ticks: { precision: 0 } } }
        }
      });
    }

    // 3. Stock by Category Chart (Doughnut)
    if (categoryChartInstance) categoryChartInstance.destroy();
    const catItems = summary.stockByCategoryChart || [];
    if (catItems.length === 0) {
      renderChartFallback("categoryStockChart", "لا توجد تصنيفات بها منتجات لعرضها.");
    } else {
      clearChartFallback("categoryStockChart");
      categoryChartInstance = new window.Chart(document.getElementById("categoryStockChart"), {
        type: "doughnut",
        data: {
          labels: catItems.map(c => `${c.categoryName} (${c.totalStockQuantity})`),
          datasets: [{
            data: catItems.map(c => c.totalStockQuantity),
            backgroundColor: ["#2563eb", "#059669", "#f59e0b", "#7c3aed", "#ec4899", "#0891b2", "#64748b"]
          }]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false
        }
      });
    }
  }

  // ==================== RETURNS ====================
  async function loadSalesReturns() {
    const res = await apiRequest(`/api/sales-returns?pageNumber=${salesReturnsPage}&pageSize=10`);
    salesReturnsTotalPages = Math.max(1, res.totalPages || 1);
    document.getElementById("salesReturnsPaginationInfo").textContent =
      `صفحة ${res.pageNumber} من ${salesReturnsTotalPages} (الإجمالي: ${res.totalCount})`;
    document.getElementById("salesReturnsPrevBtn").disabled = res.pageNumber <= 1;
    document.getElementById("salesReturnsNextBtn").disabled = res.pageNumber >= salesReturnsTotalPages;

    const tbody = document.getElementById("salesReturnsTableBody");
    tbody.replaceChildren();
    (res.items || []).forEach(r => {
      const tr = document.createElement("tr");
      const tdNum = document.createElement("td");
      const c1 = document.createElement("code"); c1.textContent = r.returnNumber; tdNum.appendChild(c1);
      const tdOrig = document.createElement("td");
      const c2 = document.createElement("code"); c2.textContent = r.saleInvoiceNumber; tdOrig.appendChild(c2);
      const tdDate = document.createElement("td"); tdDate.textContent = formatDate(r.returnDate);
      const tdTotal = document.createElement("td"); tdTotal.textContent = Number(r.total).toFixed(2);
      const tdUser = document.createElement("td"); tdUser.textContent = r.createdByUserName;
      const tdItems = document.createElement("td");
      tdItems.textContent = (r.items || []).map(i => `${i.productName} (×${i.quantity})`).join("، ");
      tr.append(tdNum, tdOrig, tdDate, tdTotal, tdUser, tdItems);
      tbody.appendChild(tr);
    });
  }

  async function loadPurchaseReturns() {
    const res = await apiRequest(`/api/purchase-returns?pageNumber=${purchaseReturnsPage}&pageSize=10`);
    purchaseReturnsTotalPages = Math.max(1, res.totalPages || 1);
    document.getElementById("purchaseReturnsPaginationInfo").textContent =
      `صفحة ${res.pageNumber} من ${purchaseReturnsTotalPages} (الإجمالي: ${res.totalCount})`;
    document.getElementById("purchaseReturnsPrevBtn").disabled = res.pageNumber <= 1;
    document.getElementById("purchaseReturnsNextBtn").disabled = res.pageNumber >= purchaseReturnsTotalPages;

    const tbody = document.getElementById("purchaseReturnsTableBody");
    tbody.replaceChildren();
    (res.items || []).forEach(r => {
      const tr = document.createElement("tr");
      const tdNum = document.createElement("td");
      const c1 = document.createElement("code"); c1.textContent = r.returnNumber; tdNum.appendChild(c1);
      const tdOrig = document.createElement("td");
      const c2 = document.createElement("code"); c2.textContent = r.purchaseInvoiceNumber; tdOrig.appendChild(c2);
      const tdDate = document.createElement("td"); tdDate.textContent = formatDate(r.returnDate);
      const tdTotal = document.createElement("td"); tdTotal.textContent = Number(r.total).toFixed(2);
      const tdUser = document.createElement("td"); tdUser.textContent = r.createdByUserName;
      const tdItems = document.createElement("td");
      tdItems.textContent = (r.items || []).map(i => `${i.productName} (×${i.quantity})`).join("، ");
      tr.append(tdNum, tdOrig, tdDate, tdTotal, tdUser, tdItems);
      tbody.appendChild(tr);
    });
  }

  function renderReturnItems(containerId, items, itemIdKey, priceKey) {
    const container = document.getElementById(containerId);
    container.replaceChildren();
    items.forEach(item => {
      const row = document.createElement("div");
      row.style.cssText = "display:grid; grid-template-columns: 2fr 1fr; gap:8px; margin-bottom:8px; align-items:center;";
      const lbl = document.createElement("span");
      lbl.style.fontSize = "0.88rem";
      lbl.textContent = `${item.productName} (الأصلي: ${item.quantity} | السعر/التكلفة: ${Number(item[priceKey]).toFixed(2)})`;

      const qty = document.createElement("input");
      qty.type = "number";
      qty.min = "0";
      qty.max = String(item.quantity);
      qty.step = "1";
      qty.value = "0";
      qty.dataset.itemId = String(item[itemIdKey]);
      qty.className = "return-qty-input";

      row.append(lbl, qty);
      container.appendChild(row);
    });
  }

  let confirmedSalesCache = [];
  let confirmedPurchasesCache = [];

  document.getElementById("openCreateSalesReturnBtn").addEventListener("click", async () => {
    document.getElementById("salesReturnModalAlert").className = "alert";
    document.getElementById("salesReturnNotesInput").value = "";
    const res = await apiRequest("/api/sales?status=Confirmed&pageNumber=1&pageSize=50");
    confirmedSalesCache = res.items || [];
    const select = document.getElementById("returnSaleSelect");
    select.replaceChildren();
    confirmedSalesCache.forEach(s => {
      const opt = document.createElement("option");
      opt.value = String(s.saleId);
      opt.textContent = `${s.invoiceNumber} — ${s.customerName || "عميل نقدي"} (${Number(s.total).toFixed(2)})`;
      select.appendChild(opt);
    });
    if (confirmedSalesCache.length > 0) {
      renderReturnItems("salesReturnItemsContainer", confirmedSalesCache[0].items || [], "saleItemId", "unitSellingPrice");
    } else {
      document.getElementById("salesReturnItemsContainer").textContent = "لا توجد فواتير بيع مؤكدة.";
    }
    openModal("salesReturnModal");
  });

  document.getElementById("returnSaleSelect").addEventListener("change", (e) => {
    const sale = confirmedSalesCache.find(s => String(s.saleId) === e.target.value);
    if (sale) renderReturnItems("salesReturnItemsContainer", sale.items || [], "saleItemId", "unitSellingPrice");
  });

  document.getElementById("salesReturnForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const modalAlert = document.getElementById("salesReturnModalAlert");
    modalAlert.className = "alert";
    const items = Array.from(document.querySelectorAll("#salesReturnItemsContainer .return-qty-input"))
      .map(inp => ({ saleItemId: Number(inp.dataset.itemId), quantity: Number(inp.value) }))
      .filter(x => x.quantity > 0);
    if (items.length === 0) {
      modalAlert.className = "alert alert-error show";
      modalAlert.textContent = "أدخل كمية أكبر من 0 لبند واحد على الأقل.";
      return;
    }

    const btn = document.getElementById("salesReturnSubmitBtn");
    btn.disabled = true;
    try {
      const created = await apiRequest("/api/sales-returns", {
        method: "POST",
        body: JSON.stringify({
          saleId: Number(document.getElementById("returnSaleSelect").value),
          notes: document.getElementById("salesReturnNotesInput").value.trim() || null,
          items
        })
      });
      closeModal("salesReturnModal");
      showGlobalAlert("success", `تم تسجيل مرتجع المبيعات ${created.returnNumber} وإرجاع الكميات للمخزون.`);
      await loadSalesReturns();
    } catch (err) {
      modalAlert.className = "alert alert-error show";
      modalAlert.textContent = err.message || "تعذر تسجيل مرتجع المبيعات.";
    } finally {
      btn.disabled = false;
    }
  });

  document.getElementById("openCreatePurchaseReturnBtn").addEventListener("click", async () => {
    document.getElementById("purchaseReturnModalAlert").className = "alert";
    document.getElementById("purchaseReturnNotesInput").value = "";
    const res = await apiRequest("/api/purchases?status=Confirmed&pageNumber=1&pageSize=50");
    confirmedPurchasesCache = res.items || [];
    const select = document.getElementById("returnPurchaseSelect");
    select.replaceChildren();
    confirmedPurchasesCache.forEach(p => {
      const opt = document.createElement("option");
      opt.value = String(p.purchaseId);
      opt.textContent = `${p.invoiceNumber} — ${p.supplierName} (${Number(p.total).toFixed(2)})`;
      select.appendChild(opt);
    });
    if (confirmedPurchasesCache.length > 0) {
      renderReturnItems("purchaseReturnItemsContainer", confirmedPurchasesCache[0].items || [], "purchaseItemId", "unitCost");
    } else {
      document.getElementById("purchaseReturnItemsContainer").textContent = "لا توجد فواتير شراء مؤكدة.";
    }
    openModal("purchaseReturnModal");
  });

  document.getElementById("returnPurchaseSelect").addEventListener("change", (e) => {
    const pur = confirmedPurchasesCache.find(p => String(p.purchaseId) === e.target.value);
    if (pur) renderReturnItems("purchaseReturnItemsContainer", pur.items || [], "purchaseItemId", "unitCost");
  });

  document.getElementById("purchaseReturnForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const modalAlert = document.getElementById("purchaseReturnModalAlert");
    modalAlert.className = "alert";
    const items = Array.from(document.querySelectorAll("#purchaseReturnItemsContainer .return-qty-input"))
      .map(inp => ({ purchaseItemId: Number(inp.dataset.itemId), quantity: Number(inp.value) }))
      .filter(x => x.quantity > 0);
    if (items.length === 0) {
      modalAlert.className = "alert alert-error show";
      modalAlert.textContent = "أدخل كمية أكبر من 0 لبند واحد على الأقل.";
      return;
    }

    const btn = document.getElementById("purchaseReturnSubmitBtn");
    btn.disabled = true;
    try {
      const created = await apiRequest("/api/purchase-returns", {
        method: "POST",
        body: JSON.stringify({
          purchaseId: Number(document.getElementById("returnPurchaseSelect").value),
          notes: document.getElementById("purchaseReturnNotesInput").value.trim() || null,
          items
        })
      });
      closeModal("purchaseReturnModal");
      showGlobalAlert("success", `تم تسجيل مرتجع المشتريات ${created.returnNumber} وخصم الكميات من المخزون.`);
      await loadPurchaseReturns();
    } catch (err) {
      modalAlert.className = "alert alert-error show";
      modalAlert.textContent = err.message || "تعذر تسجيل مرتجع المشتريات.";
    } finally {
      btn.disabled = false;
    }
  });

  // ==================== REPORTS ====================
  async function loadReports() {
    const lowOnly = document.getElementById("reportLowStockOnly").checked;
    const stockRep = await apiRequest(lowOnly ? "/api/reports/low-stock" : "/api/reports/stock");

    document.getElementById("repTotalProducts").textContent = String(stockRep.totalProducts);
    document.getElementById("repTotalUnits").textContent = String(stockRep.totalUnits);
    document.getElementById("repLowCount").textContent = String(stockRep.lowStockCount);
    document.getElementById("repInventoryVal").textContent = Number(stockRep.totalInventoryValue).toFixed(2);

    const tbody = document.getElementById("reportStockBody");
    tbody.replaceChildren();
    (stockRep.items || []).forEach(i => {
      const tr = document.createElement("tr");
      const tdName = document.createElement("td"); tdName.textContent = i.productName;
      const tdCat = document.createElement("td"); tdCat.textContent = i.categoryName;
      const tdCur = document.createElement("td"); tdCur.textContent = String(i.currentStock);
      const tdMin = document.createElement("td"); tdMin.textContent = String(i.minimumStockLevel);
      const tdCost = document.createElement("td"); tdCost.textContent = Number(i.averageCost).toFixed(4);
      const tdVal = document.createElement("td"); tdVal.textContent = Number(i.stockValue).toFixed(2);
      tr.append(tdName, tdCat, tdCur, tdMin, tdCost, tdVal);
      tbody.appendChild(tr);
    });

    if (isAdmin) {
      document.getElementById("adminFinancialReports").style.display = "grid";
      const [salesSum, purSum] = await Promise.all([
        apiRequest("/api/reports/sales"),
        apiRequest("/api/reports/purchases")
      ]);
      document.getElementById("repNetSales").textContent = Number(salesSum.netSalesRevenue).toFixed(2);
      document.getElementById("repGrossProfit").textContent = Number(salesSum.estimatedGrossProfit).toFixed(2);
      document.getElementById("repNetPurchases").textContent = Number(purSum.netPurchasesTotal).toFixed(2);
    }
  }

  document.getElementById("refreshSalesReturnsBtn").addEventListener("click", loadSalesReturns);
  document.getElementById("salesReturnsPrevBtn").addEventListener("click", () => { if (salesReturnsPage > 1) { salesReturnsPage--; loadSalesReturns(); } });
  document.getElementById("salesReturnsNextBtn").addEventListener("click", () => { if (salesReturnsPage < salesReturnsTotalPages) { salesReturnsPage++; loadSalesReturns(); } });

  document.getElementById("refreshPurchaseReturnsBtn").addEventListener("click", loadPurchaseReturns);
  document.getElementById("purchaseReturnsPrevBtn").addEventListener("click", () => { if (purchaseReturnsPage > 1) { purchaseReturnsPage--; loadPurchaseReturns(); } });
  document.getElementById("purchaseReturnsNextBtn").addEventListener("click", () => { if (purchaseReturnsPage < purchaseReturnsTotalPages) { purchaseReturnsPage++; loadPurchaseReturns(); } });

  document.getElementById("reportLowStockOnly").addEventListener("change", loadReports);
  document.getElementById("refreshReportsBtn").addEventListener("click", loadReports);
  document.getElementById("refreshOverviewBtn")?.addEventListener("click", loadDashboardOverview);

  return {
    loadDashboardOverview,
    onSectionOpened: async (sectionId) => {
      if (sectionId === "overviewSection") {
        await loadDashboardOverview();
      } else if (sectionId === "returnsSection") {
        await loadSalesReturns();
        await loadPurchaseReturns();
      } else if (sectionId === "reportsSection") {
        await loadReports();
      }
    }
  };
}
