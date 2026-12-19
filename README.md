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

## 🗄️ مخطط قاعدة البيانات النهائي (Final V1 ERD)

![StoreManagement V1 Final ERD](docs/ERD_V1.png)

> صورة المخطط الكامل بدقة عالية: [docs/ERD_V1.png](docs/ERD_V1.png)

---

## 🏆 حالة المشروع وخارطة الطريق (Project Status & Roadmap)

النظام حالياً في **مرحلة التأسيس وتجهيز بيئة العمل (Phase 0 / Setup)** قبل بدء التنفيذ التدريجي لوحدات V1:

| المرحلة | الوصف | الحالة |
|---|---|---|
| **0. Setup & Repo Governance** | تجهيز السوليوشن، الـ GitHub Flow، قواعد الحماية، والـ CI | ✅ مكتمل |
| **1. Core, Auth & User Management** | EF Core LocalDB + Identity + JWT + تأكيد الإيميل + إدارة المستخدمين والأدوار والقفل | ✅ مكتمل |
| **2. Master Data** | CRUD كامل للتصنيفات (`Categories`) والمنتجات (`Products`) وفلتر النواقص | ✅ مكتمل |
| **3. Opening Stock, Purchases & Ledger** | رصيد أول المدة + المشتريات + `Moving Weighted Average` + `StockMovements` | ✅ مكتمل |
| **4. Sales, COGS & Cancellation** | فواتير البيع + حماية المخزون السالب + `COGS` + إلغاء البيع والشراء | ✅ مكتمل |
| **5. Sales & Purchase Returns** | مرتجعات المبيعات والمشتريات مع التحقق من الكميات المتبقية | ✅ مكتمل |
| **6. Admin Dashboard, Charts & Tests** | إحصائيات الداشبورد + رسوم بيانية للمخزون والنواقص + التقارير + `StoreManagement.Tests` | ✅ مكتمل |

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
| **ORM & Data Access** | Entity Framework Core + `IGenericRepository<T>` + `IUnitOfWork` | التعامل مع SQL Server والـ Transactions والـ Constraints |
| **Auth & Security** | ASP.NET Core Identity + JWT Bearer | تسجيل الدخول وإدارة صلاحيات `Admin` و `Manager` |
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

### 2. إعداد المفاتيح السرية محلياً وتحديث قاعدة البيانات (LocalDB)
من مجلد `StoreManagement`:
```powershell
cd StoreManagement
dotnet user-secrets set "Jwt:Key" "ReplaceWithASecureDevelopmentSecretKeyAtLeast32Chars!"
dotnet user-secrets set "SeedAdmin:Password" "Admin@12345"

# إعدادات إرسال إيميلات التأكيد عبر Gmail SMTP (App Password)
dotnet user-secrets set "Email:Username" "your-gmail@gmail.com"
dotnet user-secrets set "Email:FromEmail" "your-gmail@gmail.com"
dotnet user-secrets set "Email:Password" "your-16-char-gmail-app-password"

dotnet ef database update
```

### 3. استعادة الحزم والبناء والتشغيل
```powershell
dotnet restore StoreManagement.slnx
dotnet build StoreManagement.slnx
dotnet run --project StoreManagement/StoreManagement.csproj
```
> بعد التشغيل في بيئة `Development`:
> - واجهة تجربة الدخول والتسجيل: `http://localhost:5121/login.html`
> - ملف OpenAPI: `http://localhost:5121/openapi/v1.json` (أو `https://localhost:7063/openapi/v1.json`)

> **ملاحظة أمنية:** لا تضع أبداً `Jwt:Key` أو أي كلمات مرور حقيقية في `appsettings.json` أو داخل الكود؛ استخدم `dotnet user-secrets` محلياً و Environment Variables في الإنتاج.

---

## 📁 هيكل المشروع (Project Architecture)

```text
StoreManagement/
├── .github/
│   ├── ISSUE_TEMPLATE/         # قوالب المهام والأخطاء (task.yml, bug.yml)
│   ├── rulesets/               # قواعد حماية الفروع (protect-main.json, protect-develop.json)
│   ├── workflows/ci.yml        # GitHub Actions للتحقق التلقائي من Build & Test
│   ├── CODEOWNERS              # حصر الموافقة النهائية على @monther90
│   └── pull_request_template.md# قالب إلزامي لأي Pull Request
├── docs/
│   └── ERD_V1.png              # مخطط قاعدة البيانات النهائي المعتمد
├── frontend/                   # واجهة Admin & Manager متكاملة (Auth, Catalog, Sales/Purchases, Returns, Reports & Chart.js)
│   ├── css/style.css
│   ├── js/api.js
│   ├── js/operations.js
│   ├── js/analyticsAndReturns.js
│   ├── login.html
│   ├── register.html
│   ├── confirm-email.html
│   └── dashboard.html
├── StoreManagement/            # مشروع الـ ASP.NET Core Web API
│   ├── Common/                 # Constants, Exceptions, Helpers, Middleware, Options, Pagination
│   ├── Controllers/            # Auth, Categories, Products, OpeningStocks, Purchases, Sales, Returns, Inventory, Dashboard, Reports
│   ├── Data/                   # AppDbContext, Migrations, Seed (IdentitySeeder)
│   ├── DTOs/                   # Request / Response DTOs لكل موديول
│   ├── Enums/                  # DocumentStatus, MovementType
│   ├── Models/                 # 14 Entity بالـ Data Annotations
│   ├── Repository/             # IGenericRepository<T>, GenericRepository<T>, IUnitOfWork, UnitOfWork
│   ├── Services/               # Auth, Email, Categories, Products, OpeningStocks, Purchases, Sales, Returns, Inventory, Dashboard, Reports
│   ├── Properties/
│   ├── Program.cs
│   ├── StoreManagement.csproj
│   ├── appsettings.json
│   └── appsettings.Development.json
├── StoreManagement.Tests/      # اختبارات xUnit (SQLite in-memory) لقواعد العمل والمخزون والإحصائيات
├── StoreManagement.slnx        # ملف السوليوشن
├── project_plan.md             # عقد المشروع الكامل والـ ERD (V1.0 / V1.1)
├── .gitignore
└── README.md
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
