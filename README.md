# StoreManagement — Store & Inventory Management System (V1)

نظام **Backend REST API** لإدارة متجر ومخزن واحد (**Single Store & Single Warehouse**)، مبني بـ **C# / ASP.NET Core Web API (.NET 10)** و **SQL Server (LocalDB)** و **Entity Framework Core**.

يهدف المشروع إلى حل مشكلة تتبّع المخزون وحساب التكلفة الحقيقية للبضاعة في المتاجر الصغيرة والمتوسطة بدون تعقيدات أنظمة الـ ERP الكبيرة؛ حيث يوفر نقطة مركزية دقيقة لإدارة:
- التصنيفات والمنتجات ومستويات الحد الأدنى للمخزون (`MinimumStockLevel`).
- رصيد أول المدة (`OpeningStock`) كوثيقة رسمية قابلة للتدقيق.
- فواتير المشتريات (`Purchases`) مع إعادة حساب التكلفة تلقائياً بطريقة **المتوسط المرجح المتحرك (Moving Weighted Average)**.
- فواتير المبيعات (`Sales`) مع تثبيت سعر البيع وتكلفة البضاعة المباعة وقت البيع (`UnitCostAtSale` / `LineCOGS`).
- مرتجعات المبيعات والمشتريات (`SalesReturns` / `PurchaseReturns`) وإلغاء الفواتير بحركات عكسية آمنة.
- سجل حركات المخزون (`StockMovements`) والتقارير الأساسية (الرصيد الحالي، النواقص، ملخصات البيع والشراء).

> المرجع الرسمي الكامل للمتطلبات والـ ERD وقواعد العمل: [project_plan.md](project_plan.md)

---

## 🏆 حالة المشروع وخارطة الطريق (Project Status & Roadmap)

النظام حالياً في **مرحلة التأسيس وتجهيز بيئة العمل (Phase 0 / Setup)** قبل بدء التنفيذ التدريجي لوحدات V1:

| المرحلة | الوصف | الحالة |
|---|---|---|
| **0. Setup & Repo Governance** | تجهيز السوليوشن، الـ GitHub Flow، قواعد الحماية، والـ CI | 🔄 جاري التنفيذ |
| **1. Core & Database Foundation** | إعداد EF Core + SQL Server LocalDB + Identity + JWT + First Migration | ⏳ قادم |
| **2. Master Data** | إدارة التصنيفات (`Categories`) والمنتجات (`Products`) | ⏳ قادم |
| **3. Opening Stock & Movements** | وثيقة رصيد أول المدة وأساسيات `StockMovements` | ⏳ قادم |
| **4. Purchases & Costing** | فواتير الشراء وحساب `Moving Weighted Average` | ⏳ قادم |
| **5. Sales & Concurrency** | فواتير البيع، حماية المخزون من السالب، وتثبيت `COGS` | ⏳ قادم |
| **6. Returns & Cancellation** | مرتجعات البيع والشراء وإلغاء فواتير البيع/الشراء | ⏳ قادم |
| **7. Reports & Handover** | تقارير المخزون والنواقص والمبيعات + اختبارات التكامل + OpenAPI | ⏳ قادم |

---

## 📜 قواعد العمل والقرارات المعتمدة (V1 Business Rules)

تم اعتماد القواعد التالية لتكون ثابتة لكل الفريق:

1. **نطاق V1:** متجر واحد ومخزن واحد فقط — لا يوجد في V1 جداول `Customers` أو `Suppliers` مستقلة (اسم العميل والمورد يُخزّن كـ Snapshot داخل الفاتورة)، ولا توجد Purchase Orders أو Partial Receiving.
2. **هيكلة المشروع:** مشروع API واحد (`StoreManagement`) منظم داخلياً بمجلدات معمارية نظيفة (`Domain`, `Data`, `Features`, `DTOs`, `Common`) بدون تعقيد مشاريع متعددة أو Over-engineering في البداية.
3. **الكميات والدقة الحسابية:**
   - جميع الكميات (`Quantity`, `CurrentStock`, `MinimumStockLevel`) **أرقام صحيحة (`int`)**.
   - الأسعار والإجماليات: `decimal(18,2)`.
   - متوسط التكلفة (`AverageCost`): `decimal(18,4)` لتقليل أخطاء التقريب.
4. **سير عمل المستندات:** لا توجد مرحلة `Draft`؛ الفاتورة تُنشأ وتُؤكد مباشرة في نفس العملية (`Confirmed`)، والإلغاء متاح لفواتير **المبيعات والمشتريات فقط**.
5. **أمان الحسابات والمخزون:**
   - الـ Backend لا يثق في الأسعار أو التكاليف أو الإجماليات المرسلة من الـ Frontend؛ يتم جلبها وحسابها من قاعدة البيانات.
   - يمنع تماماً وصول المخزون لقيمة سالبة (حماية على مستوى الـ Transaction وقاعدة البيانات).
   - جميع العمليات المؤثرة على المخزون (تأكيد/إلغاء + تحديث رصيد + `StockMovements`) تتم داخل **Database Transaction واحدة (Atomic)**.
6. **ترقيم المستندات:** ترقيم تلقائي موحد بصيغة سنوية مثل: `SAL-2026-00001` للمبيعات و `PUR-2026-00001` للمشتريات.
7. **الصلاحيات (`Admin` vs `Manager`):**
   - **Admin:** صلاحيات كاملة على النظام (إدارة المستخدمين، المنتجات والتصنيفات، رصيد أول المدة، البيع والشراء والمرتجعات، إلغاء الفواتير، وكافة التقارير والسجلات).
   - **Manager:** مسؤول عن التشغيل اليومي فقط (إنشاء عمليات البيع والشراء والمرتجعات وعرض القوائم المسموحة)، بدون صلاحية إلغاء أو تعديل فواتير أو العبث بالسجلات والمنتجات.

---

## 💻 التقنيات المستخدمة (Tech Stack)

| الجزء | التقنية | الغرض |
|---|---|---|
| **Runtime & Framework** | C# / ASP.NET Core Web API (`.NET 10`) | بناء الـ REST API |
| **Database** | SQL Server LocalDB | قاعدة البيانات المحلية في التطوير |
| **ORM & Migrations** | Entity Framework Core *(يُضاف في المرحلة 1)* | التعامل مع SQL Server والـ Constraints |
| **Auth & Security** | ASP.NET Core Identity + JWT Bearer *(المرحلة 1)* | تسجيل الدخول وإدارة صلاحيات `Admin` و `Manager` |
| **API Docs** | Microsoft.AspNetCore.OpenApi | توثيق الـ Endpoints للتكامل مع الـ Frontend |
| **CI & Governance** | GitHub Actions + Rulesets + CODEOWNERS | التحقق التلقائي من البناء وحماية `main` و `develop` |

---

## 🚀 التشغيل السريع للمطور الجديد (Quick Start)

### المتطلبات الأساسية (Prerequisites)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (أو Visual Studio 2022/2026 يدعم `.NET 10`)
- SQL Server LocalDB (يأتي مثبتاً مع Visual Studio)
- Git

### 1. استنساخ المشروع والبدء من فرع `develop`
```bash
git clone https://github.com/monther90/StoreManagement.git
cd StoreManagement
git checkout develop
```

### 2. استعادة الحزم والبناء والتشغيل
```powershell
dotnet restore StoreManagement.slnx
dotnet build StoreManagement.slnx
dotnet run --project StoreManagement/StoreManagement.csproj
```
> بعد التشغيل في بيئة `Development`، ملفات OpenAPI متاحة على:
> - `http://localhost:5121/openapi/v1.json` (أو `https://localhost:7063/openapi/v1.json`)

> **ملاحظة أمنية:** عند إضافة `ConnectionStrings` أو `JWT Secret` لاحقاً، استخدم `dotnet user-secrets` أو `appsettings.Development.json` المحلي فقط، **وممنوع نهائياً** رفع أي كلمات مرور أو مفاتيح في `appsettings.json` أو داخل الكود.

---

## 📁 هيكل المشروع (Project Architecture)

### الهيكل الحالي (Phase 0)
```text
StoreManagement/
├── .github/
│   ├── ISSUE_TEMPLATE/         # قوالب المهام والأخطاء (task.yml, bug.yml)
│   ├── rulesets/               # قواعد حماية الفروع (protect-main.json, protect-develop.json)
│   ├── workflows/ci.yml        # GitHub Actions للتحقق التلقائي من Build & Test
│   ├── CODEOWNERS              # حصر الموافقة النهائية على @monther90
│   └── pull_request_template.md# قالب إلزامي لأي Pull Request
├── StoreManagement/            # مشروع الـ ASP.NET Core Web API
│   ├── Controllers/
│   ├── Properties/
│   ├── Program.cs
│   ├── StoreManagement.csproj
│   ├── appsettings.json
│   └── appsettings.Development.json
├── StoreManagement.slnx        # ملف السوليوشن
├── project_plan.md             # عقد المشروع الكامل والـ ERD (V1.0)
├── .gitignore
└── README.md
```

### الهيكل المخطط مع تنفيذ الموديولات (Single Project Modular Folders)
```text
StoreManagement/
├── Common/                     # Exceptions, Results, Pagination, InvoiceNumbering
├── Data/                       # AppDbContext, Configurations, Migrations, Seed
├── Domain/                     # Entities & Enums
├── DTOs/                       # Request / Response DTOs لكل موديول
├── Features/                   # منطق العمل والخدمات (Auth, Categories, Products, Purchases, Sales, Returns, Reports)
└── Controllers/                # REST API Controllers (/api/...)
```

---

## 🔀 قواعد العمل على Git و GitHub (إلزامي لجميع أعضاء الفريق)

1. **فروع محمية:** فرعا `main` و `develop` محميان بـ GitHub Rulesets — **ممنوع تماماً عمل Push مباشر** على أي منهما.
2. **دورة عمل أي تاسك:**
   ```bash
   # 1. تأكد أنك على أحدث نسخة من develop
   git checkout develop
   git pull origin develop

   # 2. أنشئ فرع جديد باسم التاسك
   git checkout -b feat/T01-setup-ef-core

   # 3. نفّذ التاسك، تأكد من dotnet build و dotnet test، ثم اعمل Commit و Push
   git push -u origin feat/T01-setup-ef-core
   ```
3. **فتح Pull Request:**
   - افتح PR من فرعك إلى **`develop`** (وليس `main` أبداً).
   - املأ كل أقسام قالب الـ PR (بيانات التاسك، الشرح، `Input & Output`، الملفات المعدلة، نتائج الاختبارات، والـ Checklist).
4. **المراجعة والدمج:**
   - الـ **Project Manager / Tech Lead (`@monther90`)** فقط هو المخوّل بمراجعة الـ Pull Requests والموافقة عليها أو رفضها (عبر `CODEOWNERS` + Rulesets).
   - الدمج من `develop` إلى `main` يتم حصرياً بواسطة **`@monther90`**.

---

## 👥 الفريق والمسؤوليات (Team Members & Roles)

| العضو | GitHub | الدور | المسؤولية |
|---|---|---|---|
| **Monther Hassan** | `@monther90` | **Project Manager & Tech Lead** | معمارية النظام، مراجعة واعتماد كل الـ PRs، إدارة `main` و `develop`، وحسم عقود البيانات والـ API |
| **علي (Ali)** | *(سيُضاف عند التفعيل)* | **Backend Developer** | تنفيذ الـ Features والـ Endpoints والاختبارات حسب خطة السبرينت |
| **محمد (Mohamed)** | *(سيُضاف عند التفعيل)* | **Backend Developer** | تنفيذ الـ Features والـ Endpoints والاختبارات حسب خطة السبرينت |
