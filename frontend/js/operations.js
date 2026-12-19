import { apiRequest } from "./api.js";

export function initOperationsModule({ isAdmin, showGlobalAlert, clearGlobalAlert, openModal, closeModal }) {
  let activeProducts = [];
  let purchasesPage = 1;
  let purchasesTotalPages = 1;
  let openingPage = 1;
  let openingTotalPages = 1;
  let salesPage = 1;
  let salesTotalPages = 1;
  let movementsPage = 1;
  let movementsTotalPages = 1;

  async function refreshActiveProducts() {
    const res = await apiRequest("/api/products?isActive=true&pageNumber=1&pageSize=100");
    activeProducts = res.items || [];
    const movProdSelect = document.getElementById("movementProductFilter");
    if (movProdSelect) {
      const current = movProdSelect.value;
      movProdSelect.replaceChildren();
      const allOpt = document.createElement("option");
      allOpt.value = "";
      allOpt.textContent = "كل المنتجات";
      movProdSelect.appendChild(allOpt);
      activeProducts.forEach(p => {
        const opt = document.createElement("option");
        opt.value = String(p.productId);
        opt.textContent = `${p.name} (الرصيد: ${p.currentStock})`;
        movProdSelect.appendChild(opt);
      });
      movProdSelect.value = current;
    }
  }

  function createProductSelect(includePriceOrCost) {
    const select = document.createElement("select");
    select.className = "line-product";
    select.required = true;
    activeProducts.forEach(p => {
      const opt = document.createElement("option");
      opt.value = String(p.productId);
      opt.textContent =
        includePriceOrCost === "sale"
          ? `${p.name} | المتاح: ${p.currentStock} | السعر: ${Number(p.sellingPrice).toFixed(2)}`
          : `${p.name} | الرصيد: ${p.currentStock} | متوسط التكلفة: ${Number(p.averageCost).toFixed(2)}`;
      select.appendChild(opt);
    });
    return select;
  }

  function addLineRow(containerId, mode) {
    const container = document.getElementById(containerId);
    const row = document.createElement("div");
    row.className = "line-item-row";
    row.style.cssText = "display:grid; grid-template-columns: 2fr 1fr " + (mode === "sale" ? "auto" : "1fr auto") + "; gap:8px; margin-bottom:8px; align-items:center;";

    const select = createProductSelect(mode);

    const qtyInput = document.createElement("input");
    qtyInput.type = "number";
    qtyInput.className = "line-qty";
    qtyInput.min = "1";
    qtyInput.step = "1";
    qtyInput.value = "1";
    qtyInput.placeholder = "الكمية";
    qtyInput.required = true;

    row.appendChild(select);
    row.appendChild(qtyInput);

    if (mode !== "sale") {
      const costInput = document.createElement("input");
      costInput.type = "number";
      costInput.className = "line-cost";
      costInput.min = "0";
      costInput.step = "0.0001";
      costInput.placeholder = "تكلفة الوحدة";
      costInput.required = true;
      row.appendChild(costInput);
    }

    const removeBtn = document.createElement("button");
    removeBtn.type = "button";
    removeBtn.className = "btn btn-danger btn-sm";
    removeBtn.textContent = "حذف";
    removeBtn.addEventListener("click", () => {
      if (container.children.length > 1) {
        row.remove();
      }
    });
    row.appendChild(removeBtn);

    container.appendChild(row);
  }

  function collectLines(containerId, includeCost) {
    const rows = Array.from(document.querySelectorAll(`#${containerId} .line-item-row`));
    return rows.map(row => {
      const item = {
        productId: Number(row.querySelector(".line-product").value),
        quantity: Number(row.querySelector(".line-qty").value),
      };
      if (includeCost) {
        item.unitCost = Number(row.querySelector(".line-cost").value);
      }
      return item;
    });
  }

  function formatDate(iso) {
    if (!iso) return "-";
    return new Date(iso).toLocaleString("ar-EG", { dateStyle: "short", timeStyle: "short" });
  }

  function showDocDetailsModal(title, lines) {
    document.getElementById("docDetailsTitle").textContent = title;
    const body = document.getElementById("docDetailsBody");
    body.replaceChildren();

    const table = document.createElement("table");
    const thead = document.createElement("thead");
    const htr = document.createElement("tr");
    ["المنتج", "الكمية", "السعر/التكلفة", "الإجمالي"].forEach(h => {
      const th = document.createElement("th");
      th.textContent = h;
      htr.appendChild(th);
    });
    thead.appendChild(htr);

    const tbody = document.createElement("tbody");
    lines.forEach(item => {
      const tr = document.createElement("tr");
      const tdName = document.createElement("td");
      tdName.textContent = item.productName;
      const tdQty = document.createElement("td");
      tdQty.textContent = String(item.quantity);
      const tdUnit = document.createElement("td");
      tdUnit.textContent = item.unitSellingPrice !== undefined
        ? Number(item.unitSellingPrice).toFixed(2)
        : Number(item.unitCost).toFixed(4);
      const tdTotal = document.createElement("td");
      tdTotal.textContent = Number(item.lineTotal).toFixed(2);
      tr.append(tdName, tdQty, tdUnit, tdTotal);
      tbody.appendChild(tr);
    });

    table.append(thead, tbody);
    body.appendChild(table);
    openModal("docDetailsModal");
  }

  // ==================== PURCHASES ====================
  async function loadPurchases() {
    const search = document.getElementById("purchaseSearchInput").value.trim();
    const status = document.getElementById("purchaseStatusFilter").value;
    const params = new URLSearchParams({ pageNumber: String(purchasesPage), pageSize: "10" });
    if (search) params.set("search", search);
    if (status) params.set("status", status);

    const res = await apiRequest(`/api/purchases?${params.toString()}`);
    purchasesTotalPages = Math.max(1, res.totalPages || 1);
    document.getElementById("purchasesPaginationInfo").textContent =
      `صفحة ${res.pageNumber} من ${purchasesTotalPages} (الإجمالي: ${res.totalCount})`;
    document.getElementById("purchasesPrevBtn").disabled = res.pageNumber <= 1;
    document.getElementById("purchasesNextBtn").disabled = res.pageNumber >= purchasesTotalPages;

    const tbody = document.getElementById("purchasesTableBody");
    tbody.replaceChildren();

    (res.items || []).forEach(p => {
      const tr = document.createElement("tr");

      const tdNum = document.createElement("td");
      const code = document.createElement("code");
      code.textContent = p.invoiceNumber;
      tdNum.appendChild(code);

      const tdSup = document.createElement("td");
      tdSup.textContent = p.supplierName;

      const tdDate = document.createElement("td");
      tdDate.textContent = formatDate(p.purchaseDate);

      const tdTotal = document.createElement("td");
      tdTotal.textContent = Number(p.total).toFixed(2);

      const tdStatus = document.createElement("td");
      const badge = document.createElement("span");
      badge.className = `badge ${p.status === "Confirmed" ? "badge-active" : "badge-inactive"}`;
      badge.textContent = p.status === "Confirmed" ? "مؤكدة" : "ملغاة";
      tdStatus.appendChild(badge);

      const tdUser = document.createElement("td");
      tdUser.textContent = p.createdByUserName;

      const tdActions = document.createElement("td");
      const actions = document.createElement("div");
      actions.className = "actions-cell";

      const viewBtn = document.createElement("button");
      viewBtn.type = "button";
      viewBtn.className = "btn btn-secondary btn-sm";
      viewBtn.textContent = "البنود";
      viewBtn.addEventListener("click", () => showDocDetailsModal(`بنود فاتورة شراء ${p.invoiceNumber}`, p.items));
      actions.appendChild(viewBtn);

      if (isAdmin && p.status === "Confirmed") {
        const cancelBtn = document.createElement("button");
        cancelBtn.type = "button";
        cancelBtn.className = "btn btn-danger btn-sm";
        cancelBtn.textContent = "إلغاء الفاتورة";
        cancelBtn.addEventListener("click", async () => {
          clearGlobalAlert();
          if (!confirm(`هل أنت متأكد من إلغاء فاتورة الشراء ${p.invoiceNumber}؟`)) return;
          try {
            await apiRequest(`/api/purchases/${p.purchaseId}/cancel`, { method: "POST" });
            showGlobalAlert("success", `تم إلغاء فاتورة الشراء ${p.invoiceNumber} وإضافة حركات العكس.`);
            await loadPurchases();
            await refreshActiveProducts();
          } catch (err) {
            showGlobalAlert("error", err.message);
          }
        });
        actions.appendChild(cancelBtn);
      }

      tdActions.appendChild(actions);
      tr.append(tdNum, tdSup, tdDate, tdTotal, tdStatus, tdUser, tdActions);
      tbody.appendChild(tr);
    });
  }

  // ==================== OPENING STOCK ====================
  async function loadOpeningStocks() {
    if (!isAdmin) return;
    const res = await apiRequest(`/api/opening-stocks?pageNumber=${openingPage}&pageSize=10`);
    openingTotalPages = Math.max(1, res.totalPages || 1);
    document.getElementById("openingPaginationInfo").textContent =
      `صفحة ${res.pageNumber} من ${openingTotalPages} (الإجمالي: ${res.totalCount})`;
    document.getElementById("openingPrevBtn").disabled = res.pageNumber <= 1;
    document.getElementById("openingNextBtn").disabled = res.pageNumber >= openingTotalPages;

    const tbody = document.getElementById("openingTableBody");
    tbody.replaceChildren();

    (res.items || []).forEach(o => {
      const tr = document.createElement("tr");

      const tdRef = document.createElement("td");
      const code = document.createElement("code");
      code.textContent = o.referenceNumber;
      tdRef.appendChild(code);

      const tdDate = document.createElement("td");
      tdDate.textContent = formatDate(o.openingDate);

      const tdVal = document.createElement("td");
      tdVal.textContent = Number(o.totalValue).toFixed(2);

      const tdUser = document.createElement("td");
      tdUser.textContent = o.createdByUserName;

      const tdActions = document.createElement("td");
      const viewBtn = document.createElement("button");
      viewBtn.type = "button";
      viewBtn.className = "btn btn-secondary btn-sm";
      viewBtn.textContent = "البنود";
      viewBtn.addEventListener("click", () => showDocDetailsModal(`بنود رصيد أول المدة ${o.referenceNumber}`, o.items));
      tdActions.appendChild(viewBtn);

      tr.append(tdRef, tdDate, tdVal, tdUser, tdActions);
      tbody.appendChild(tr);
    });
  }

  // ==================== SALES ====================
  async function loadSales() {
    const search = document.getElementById("saleSearchInput").value.trim();
    const status = document.getElementById("saleStatusFilter").value;
    const params = new URLSearchParams({ pageNumber: String(salesPage), pageSize: "10" });
    if (search) params.set("search", search);
    if (status) params.set("status", status);

    const res = await apiRequest(`/api/sales?${params.toString()}`);
    salesTotalPages = Math.max(1, res.totalPages || 1);
    document.getElementById("salesPaginationInfo").textContent =
      `صفحة ${res.pageNumber} من ${salesTotalPages} (الإجمالي: ${res.totalCount})`;
    document.getElementById("salesPrevBtn").disabled = res.pageNumber <= 1;
    document.getElementById("salesNextBtn").disabled = res.pageNumber >= salesTotalPages;

    const tbody = document.getElementById("salesTableBody");
    tbody.replaceChildren();

    (res.items || []).forEach(s => {
      const tr = document.createElement("tr");

      const tdNum = document.createElement("td");
      const code = document.createElement("code");
      code.textContent = s.invoiceNumber;
      tdNum.appendChild(code);

      const tdCust = document.createElement("td");
      tdCust.textContent = s.customerName || "عميل نقدي";

      const tdDate = document.createElement("td");
      tdDate.textContent = formatDate(s.saleDate);

      const tdTotal = document.createElement("td");
      tdTotal.textContent = Number(s.total).toFixed(2);

      const tdStatus = document.createElement("td");
      const badge = document.createElement("span");
      badge.className = `badge ${s.status === "Confirmed" ? "badge-active" : "badge-inactive"}`;
      badge.textContent = s.status === "Confirmed" ? "مؤكدة" : "ملغاة";
      tdStatus.appendChild(badge);

      const tdUser = document.createElement("td");
      tdUser.textContent = s.createdByUserName;

      const tdActions = document.createElement("td");
      const actions = document.createElement("div");
      actions.className = "actions-cell";

      const viewBtn = document.createElement("button");
      viewBtn.type = "button";
      viewBtn.className = "btn btn-secondary btn-sm";
      viewBtn.textContent = "البنود";
      viewBtn.addEventListener("click", () => showDocDetailsModal(`بنود فاتورة بيع ${s.invoiceNumber}`, s.items));
      actions.appendChild(viewBtn);

      if (isAdmin && s.status === "Confirmed") {
        const cancelBtn = document.createElement("button");
        cancelBtn.type = "button";
        cancelBtn.className = "btn btn-danger btn-sm";
        cancelBtn.textContent = "إلغاء الفاتورة";
        cancelBtn.addEventListener("click", async () => {
          clearGlobalAlert();
          if (!confirm(`هل أنت متأكد من إلغاء فاتورة البيع ${s.invoiceNumber}؟`)) return;
          try {
            await apiRequest(`/api/sales/${s.saleId}/cancel`, { method: "POST" });
            showGlobalAlert("success", `تم إلغاء فاتورة البيع ${s.invoiceNumber} وإرجاع الكميات للمخزون.`);
            await loadSales();
            await refreshActiveProducts();
          } catch (err) {
            showGlobalAlert("error", err.message);
          }
        });
        actions.appendChild(cancelBtn);
      }

      tdActions.appendChild(actions);
      tr.append(tdNum, tdCust, tdDate, tdTotal, tdStatus, tdUser, tdActions);
      tbody.appendChild(tr);
    });
  }

  // ==================== STOCK MOVEMENTS ====================
  async function loadMovements() {
    if (!isAdmin) return;
    const prodId = document.getElementById("movementProductFilter").value;
    const type = document.getElementById("movementTypeFilter").value;
    const params = new URLSearchParams({ pageNumber: String(movementsPage), pageSize: "15" });
    if (prodId) params.set("productId", prodId);
    if (type) params.set("movementType", type);

    const res = await apiRequest(`/api/inventory/movements?${params.toString()}`);
    movementsTotalPages = Math.max(1, res.totalPages || 1);
    document.getElementById("movementsPaginationInfo").textContent =
      `صفحة ${res.pageNumber} من ${movementsTotalPages} (الإجمالي: ${res.totalCount})`;
    document.getElementById("movementsPrevBtn").disabled = res.pageNumber <= 1;
    document.getElementById("movementsNextBtn").disabled = res.pageNumber >= movementsTotalPages;

    const tbody = document.getElementById("movementsTableBody");
    tbody.replaceChildren();

    (res.items || []).forEach(m => {
      const tr = document.createElement("tr");

      const tdDate = document.createElement("td");
      tdDate.textContent = formatDate(m.movementDate);

      const tdProd = document.createElement("td");
      tdProd.textContent = m.productName;

      const tdType = document.createElement("td");
      const badge = document.createElement("span");
      badge.className = `badge ${m.quantityIn > 0 ? "badge-active" : "badge-warning"}`;
      badge.textContent = m.movementType;
      tdType.appendChild(badge);

      const tdIn = document.createElement("td");
      tdIn.textContent = m.quantityIn > 0 ? `+${m.quantityIn}` : "0";

      const tdOut = document.createElement("td");
      tdOut.textContent = m.quantityOut > 0 ? `-${m.quantityOut}` : "0";

      const tdCost = document.createElement("td");
      tdCost.textContent = Number(m.unitCost).toFixed(4);

      const tdBal = document.createElement("td");
      tdBal.textContent = String(m.balanceAfter);

      const tdUser = document.createElement("td");
      tdUser.textContent = m.createdByUserName;

      tr.append(tdDate, tdProd, tdType, tdIn, tdOut, tdCost, tdBal, tdUser);
      tbody.appendChild(tr);
    });
  }

  // ==================== MODAL HANDLERS ====================
  document.getElementById("openCreatePurchaseBtn").addEventListener("click", async () => {
    document.getElementById("purchaseModalAlert").className = "alert";
    document.getElementById("purchaseForm").reset();
    await refreshActiveProducts();
    const container = document.getElementById("purchaseLinesContainer");
    container.replaceChildren();
    addLineRow("purchaseLinesContainer", "purchase");
    openModal("purchaseModal");
  });
  document.getElementById("addPurchaseLineBtn").addEventListener("click", () => addLineRow("purchaseLinesContainer", "purchase"));

  document.getElementById("purchaseForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const modalAlert = document.getElementById("purchaseModalAlert");
    modalAlert.className = "alert";
    const btn = document.getElementById("purchaseSubmitBtn");
    btn.disabled = true;
    try {
      const created = await apiRequest("/api/purchases", {
        method: "POST",
        body: JSON.stringify({
          supplierName: document.getElementById("purchaseSupplierInput").value.trim(),
          notes: document.getElementById("purchaseNotesInput").value.trim() || null,
          items: collectLines("purchaseLinesContainer", true),
        }),
      });
      closeModal("purchaseModal");
      showGlobalAlert("success", `تم تأكيد فاتورة الشراء ${created.invoiceNumber} وتحديث المخزون ومتوسط التكلفة.`);
      await loadPurchases();
      await refreshActiveProducts();
    } catch (err) {
      modalAlert.className = "alert alert-error show";
      modalAlert.textContent = err.message || "تعذر حفظ فاتورة الشراء.";
    } finally {
      btn.disabled = false;
    }
  });

  document.getElementById("openCreateOpeningBtn").addEventListener("click", async () => {
    document.getElementById("openingModalAlert").className = "alert";
    document.getElementById("openingForm").reset();
    await refreshActiveProducts();
    const container = document.getElementById("openingLinesContainer");
    container.replaceChildren();
    addLineRow("openingLinesContainer", "opening");
    openModal("openingModal");
  });
  document.getElementById("addOpeningLineBtn").addEventListener("click", () => addLineRow("openingLinesContainer", "opening"));

  document.getElementById("openingForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const modalAlert = document.getElementById("openingModalAlert");
    modalAlert.className = "alert";
    const btn = document.getElementById("openingSubmitBtn");
    btn.disabled = true;
    try {
      const created = await apiRequest("/api/opening-stocks", {
        method: "POST",
        body: JSON.stringify({
          notes: document.getElementById("openingNotesInput").value.trim() || null,
          items: collectLines("openingLinesContainer", true),
        }),
      });
      closeModal("openingModal");
      showGlobalAlert("success", `تم تسجيل رصيد أول المدة ${created.referenceNumber} بنجاح.`);
      await loadOpeningStocks();
      await refreshActiveProducts();
    } catch (err) {
      modalAlert.className = "alert alert-error show";
      modalAlert.textContent = err.message || "تعذر حفظ رصيد أول المدة.";
    } finally {
      btn.disabled = false;
    }
  });

  document.getElementById("openCreateSaleBtn").addEventListener("click", async () => {
    document.getElementById("saleModalAlert").className = "alert";
    document.getElementById("saleForm").reset();
    await refreshActiveProducts();
    const container = document.getElementById("saleLinesContainer");
    container.replaceChildren();
    addLineRow("saleLinesContainer", "sale");
    openModal("saleModal");
  });
  document.getElementById("addSaleLineBtn").addEventListener("click", () => addLineRow("saleLinesContainer", "sale"));

  document.getElementById("saleForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const modalAlert = document.getElementById("saleModalAlert");
    modalAlert.className = "alert";
    const btn = document.getElementById("saleSubmitBtn");
    btn.disabled = true;
    try {
      const created = await apiRequest("/api/sales", {
        method: "POST",
        body: JSON.stringify({
          customerName: document.getElementById("saleCustomerInput").value.trim() || null,
          notes: document.getElementById("saleNotesInput").value.trim() || null,
          items: collectLines("saleLinesContainer", false),
        }),
      });
      closeModal("saleModal");
      showGlobalAlert("success", `تم تأكيد فاتورة البيع ${created.invoiceNumber} وخصم المخزون وحفظ التكلفة.`);
      await loadSales();
      await refreshActiveProducts();
    } catch (err) {
      modalAlert.className = "alert alert-error show";
      modalAlert.textContent = err.message || "تعذر حفظ فاتورة البيع.";
    } finally {
      btn.disabled = false;
    }
  });

  // Filters & Pagination
  document.getElementById("purchaseSearchInput").addEventListener("input", () => { purchasesPage = 1; loadPurchases(); });
  document.getElementById("purchaseStatusFilter").addEventListener("change", () => { purchasesPage = 1; loadPurchases(); });
  document.getElementById("refreshPurchasesBtn").addEventListener("click", loadPurchases);
  document.getElementById("purchasesPrevBtn").addEventListener("click", () => { if (purchasesPage > 1) { purchasesPage--; loadPurchases(); } });
  document.getElementById("purchasesNextBtn").addEventListener("click", () => { if (purchasesPage < purchasesTotalPages) { purchasesPage++; loadPurchases(); } });

  document.getElementById("refreshOpeningBtn").addEventListener("click", loadOpeningStocks);
  document.getElementById("openingPrevBtn").addEventListener("click", () => { if (openingPage > 1) { openingPage--; loadOpeningStocks(); } });
  document.getElementById("openingNextBtn").addEventListener("click", () => { if (openingPage < openingTotalPages) { openingPage++; loadOpeningStocks(); } });

  document.getElementById("saleSearchInput").addEventListener("input", () => { salesPage = 1; loadSales(); });
  document.getElementById("saleStatusFilter").addEventListener("change", () => { salesPage = 1; loadSales(); });
  document.getElementById("refreshSalesBtn").addEventListener("click", loadSales);
  document.getElementById("salesPrevBtn").addEventListener("click", () => { if (salesPage > 1) { salesPage--; loadSales(); } });
  document.getElementById("salesNextBtn").addEventListener("click", () => { if (salesPage < salesTotalPages) { salesPage++; loadSales(); } });

  document.getElementById("movementProductFilter").addEventListener("change", () => { movementsPage = 1; loadMovements(); });
  document.getElementById("movementTypeFilter").addEventListener("change", () => { movementsPage = 1; loadMovements(); });
  document.getElementById("refreshMovementsBtn").addEventListener("click", loadMovements);
  document.getElementById("movementsPrevBtn").addEventListener("click", () => { if (movementsPage > 1) { movementsPage--; loadMovements(); } });
  document.getElementById("movementsNextBtn").addEventListener("click", () => { if (movementsPage < movementsTotalPages) { movementsPage++; loadMovements(); } });

  return {
    onSectionOpened: async (sectionId) => {
      if (sectionId === "purchasingSection") {
        await refreshActiveProducts();
        await loadPurchases();
        await loadOpeningStocks();
      } else if (sectionId === "salesSection") {
        await refreshActiveProducts();
        await loadSales();
      } else if (sectionId === "movementsSection") {
        await refreshActiveProducts();
        await loadMovements();
      }
    }
  };
}
