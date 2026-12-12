## Task
<!-- رقم واسم التاسك (مثال: T01 - Setup EF Core, Identity & Initial Migration) -->
- **Task ID / Title:** 
- **Target Branch:** `develop`

---

## ملخص اللي اتعمل (Summary & Details)
<!-- اشرح بوضوح إيه المشكلة أو المطلوب وإيه اللي اتنفذ في التاسك دي -->


---

## Input & Output (مدخلات ومخرجات التاسك)
<!-- لو التاسك فيها API Endpoints / Services / Methods وضّح المدخلات والمخرجات وحالات الخطأ -->
- **Endpoint(s) / Component:** 
- **Input (Request DTO / Parameters / Preconditions):**
  ```json
  {
  }
  ```
- **Output (Response DTO / Status Codes / DB State Changes):**
  ```json
  {
  }
  ```

---

## الملفات اللي اتعملت أو اتعدلت (Files Added / Modified)
<!-- اذكر كل ملف جديد أو معدل ودوره باختصار -->
- `path/to/file.cs` — 

---

## الاختبارات اللي اتعملت ونتيجتها (Tests & Verification)
<!-- اذكر الاختبارات اللي شغلتها (Unit / Integration / Swagger / .http) ونتيجتها -->
- [ ] `dotnet build` بيعدي بدون Errors
- [ ] `dotnet test` بيعدي بالكامل (اذكر عدد الاختبارات أو "لا يوجد Unit Tests بعد")
- [ ] تم اختبار الـ Happy Path (Normal cases)
- [ ] تم اختبار الـ Invalid Inputs & Validation Errors (400 / 401 / 403 / 404 / 409)
- [ ] تم اختبار الـ Edge Cases (مثل: مخزون غير كافي، كمية صفر أو سالبة، تكرار SKU/InvoiceNumber، إلخ)

**نتيجة التشغيل / لقطة من الـ Output:**
```text
```

---

## StoreManagement V1 Checklist (مراجعة إجبارية قبل الـ Merge)

### 1. الالتزام بنطاق المشروع والهيكلة (Scope & Architecture)
- [ ] التعديل ملتزم بنطاق V1 في `project_plan.md` (بدون إضافة جداول Customers/Suppliers أو POs أو Partial Receiving أو Multi-warehouse).
- [ ] مفيش EF Core Entities مكشوفة مباشرة في الـ API (استخدام DTOs فقط للـ Request و Response).
- [ ] الأسعار والتكاليف والإجماليات والأرصدة بتتحسب من الداتابيز في الـ Backend (لا نثق بقيم الـ Client).
- [ ] مفيش منطق مكرر أو Over-engineering؛ الكود منظم ومناسب لـ Single Project Modular Folders.

### 2. قواعد البيانات، العمليات الذرية، ومنع المخزون السالب (Data Integrity & Transactions)
- [ ] أي عملية مؤثرة على المخزون (Purchase / Sale / Return / OpeningStock / Cancellation) بتتم داخل **Database Transaction واحدة** (Atomic).
- [ ] `Products.CurrentStock` و `Products.AverageCost` و `StockMovements` بيتحدثوا مع بعض في نفس الـ Transaction.
- [ ] قاعدة **عدم وجود مخزون سالب** محمية على مستوى الداتابيز/التزامن (Concurrency-safe)، مش مجرد Check في الذاكرة.
- [ ] الدقة الحسابية مطبقة صح: الكميات أرقام صحيحة (`int`)، الأسعار والإجماليات `decimal(18,2)`، ومتوسط التكلفة `decimal(18,4)`.
- [ ] ترقيم الفواتير والمستندات مطابق للصيغة المعتمدة (`SAL-YYYY-NNNNN`, `PUR-YYYY-NNNNN`, إلخ) وفريد (Unique Index).
- [ ] مفيش أي حذف فعلي للفواتير المؤكدة أو تعديل لأسعار/تكاليف تاريخية (`UnitCostAtSale`, `LineCOGS`, Snapshots).

### 3. الأمان والصلاحيات والتوثيق (Security & API Rules)
- [ ] صلاحيات الـ Endpoint مضبوطة بدقة (`Admin` vs `Manager` — مثلاً الإلغاء وOpeningStock وإدارة المنتجات واليوزرز للـ Admin فقط).
- [ ] الـ Validation والـ Error Responses موحدة وواضحة.
- [ ] مفيش أي Secrets أو Passwords أو Connection Strings حقيقية مرفوعة في الكود أو الـ Migrations أو `appsettings.json`.
- [ ] الـ PR صغير ومرتبط بتاسك واحدة فقط، وأنا فاهم كل سطر كتبته وأقدر أشرحه في المراجعة.

---

## مشاكل أو ملاحظات مفتوحة (Open Questions / Notes)
<!-- لو في أي حاجة محتاجة قرار أو متابعة اكتبها هنا، أو اكتب "لا يوجد" -->
