# Store & Inventory Management System

## Project Contract --- Requirements, Scope, Architecture & Final ERD

**Document version:** 1.0\
**Status:** Baseline contract for implementation\
**Project type:** Store Management & Inventory Management REST API\
**Backend:** C# / ASP.NET Core Web API\
**Database:** SQL Server\
**ORM:** Entity Framework Core\
**Authentication:** ASP.NET Core Identity + JWT\
**Team:** 3 Backend Developers\
**Estimated duration:** 4--6 weeks\
**Frontend:** Separate project; consumes this backend through REST APIs.

------------------------------------------------------------------------

# 1. Purpose

The system manages the daily operations of a single general store. It
provides a central place to manage products, categories, purchases,
sales, stock quantities, returns, and basic stock reports.

The project is intentionally limited to a practical first version (V1).
The goal is to deliver a reliable, understandable backend without adding
modules or abstractions that are not required by the store's workflow.

This document is the shared project contract. Implementation, database
design, API behavior, and frontend integration should follow the
decisions recorded here. Any change to scope or business rules should be
agreed by the team and reflected in this document.

# 2. Confirmed project decisions

  -----------------------------------------------------------------------
  Area                                Decision
  ----------------------------------- -----------------------------------
  Store model                         One store and one warehouse in V1

  Backend interface                   RESTful ASP.NET Core Web API

  Frontend                            Separate application; not part of
                                      the backend project

  Database                            SQL Server

  ORM                                 Entity Framework Core

  Authentication                      ASP.NET Core Identity

  Token                               JWT Bearer

  Allowed system users                Admin and Manager only

  Authorization                       Role-based; no custom Permissions
                                      module

  Customers                           No Customers table; customer name
                                      is stored on the sales invoice

  Suppliers                           No Suppliers table; supplier name
                                      is stored on the purchase invoice

  Purchase receiving                  A purchase invoice represents a
                                      fully received batch

  Partial receiving                   Not supported within one purchase
                                      invoice

  Multiple deliveries                 Each fully received delivery batch
                                      is recorded as a separate purchase
                                      invoice

  Stock update                        Stock changes when the relevant
                                      document is successfully confirmed

  Inventory costing                   Moving Weighted Average

  Architecture                        Modular Monolith with clean
                                      separation of layers

  Design principles                   Apply SOLID pragmatically; avoid
                                      unnecessary complexity
  -----------------------------------------------------------------------

# 3. Users, authentication, and authorization

Only two roles can access the system:

-   **Admin**
-   **Manager**

There is no Employee role in V1, and there is no custom Permissions
module, `Permissions` table, or `RolePermissions` table.

ASP.NET Core Identity manages users, password hashing, login validation,
and roles. The project may define an `ApplicationUser` class derived
from `IdentityUser` to add required user fields, such as a display name
or active flag.

Identity's standard tables are used rather than creating a separate
manual Users/Passwords design. The relevant tables include:

-   `AspNetUsers`
-   `AspNetRoles`
-   `AspNetUserRoles`
-   `AspNetUserClaims`
-   `AspNetRoleClaims`
-   `AspNetUserLogins`
-   `AspNetUserTokens`

The application issues JWT access tokens after successful
authentication. Identity does not automatically configure the complete
JWT issuing flow; the API must implement and configure it.

Authorization is role-based, for example:

-   Admin-only endpoints use the Admin role.
-   Manager-only endpoints use the Manager role.
-   Endpoints available to both roles accept either Admin or Manager.

The exact endpoint-to-role matrix must be agreed before implementation.
There is no need to introduce fine-grained permissions unless the
project scope changes.

# 4. Functional scope

## 4.1 Included in V1

1.  Authentication and role management for Admin and Manager.
2.  Category management.
3.  Product management.
4.  Opening stock entry.
5.  Purchase invoices and purchase items.
6.  Sales invoices and sales items.
7.  Sales returns.
8.  Purchase returns.
9.  Stock quantity and stock movement tracking.
10. Low-stock information based on each product's minimum stock level.
11. Basic reports, such as current stock, low-stock products, sales
    summaries, and purchase summaries.
12. Document creation metadata and cancellation metadata.

## 4.2 Explicitly excluded from V1

-   Separate Customers and Suppliers master-data modules.
-   Purchase Orders and supplier order workflows.
-   Partial receiving against one purchase invoice.
-   Multiple warehouses or branches.
-   Multiple currencies.
-   Multiple units of measure per product.
-   Credit sales / customer accounts / accounts receivable.
-   Supplier payment management / accounts payable.
-   Full accounting, general ledger, or financial statements.
-   Complex discounts, tax engine, or configurable promotions.
-   Custom permission management.
-   Microservices.
-   Frontend implementation inside the backend repository.

These exclusions are deliberate scope controls, not accidental
omissions.

# 5. Business rules

## 5.1 Products and categories

-   Each product belongs to one category.
-   A product has a name, optional code/SKU, selling price, minimum
    stock level, active state, current stock quantity, and current
    average cost.
-   Product codes, when supplied, must be unique.
-   Products referenced by historical documents should not be physically
    deleted. Deactivate them instead.
-   Category deletion must not break products or historical documents.
    Prefer deactivation or reject deletion when the category is in use.

## 5.2 Customer and supplier names

There are no `Customers` or `Suppliers` tables in V1.

-   A sales invoice stores `CustomerName` directly. It may be optional
    when the sale is a walk-in sale.
-   A purchase invoice stores `SupplierName` directly and should be
    required for a purchase.
-   These names are invoice snapshots. Changing the name on a later
    invoice does not change previous invoices.
-   Do not store customer/supplier phone numbers, addresses, balances,
    or profiles in V1.

## 5.3 Purchases and receiving

A `Purchase` is the invoice for a batch of goods that has already been
fully received.

-   The user records the purchase only after the complete batch has
    physically arrived and been checked.
-   A purchase invoice is not a purchase order.
-   One purchase invoice cannot be partially received.
-   If a supplier delivers 60 units and later delivers 40 units, create
    two separate purchase invoices: one for 60 and another for 40.
-   Each confirmed purchase invoice increases stock by its item
    quantities.
-   The purchase item records the purchase unit cost used for inventory
    valuation.
-   Purchase creation, purchase items, stock update, and stock movements
    must succeed or fail together in one database transaction.

## 5.4 Sales

-   A sale is confirmed only after the system validates the requested
    quantities and available stock.
-   The API obtains product prices and costs from the database. It must
    not trust client-submitted product prices or totals.
-   The sale stores the selling price snapshot for each item.
-   The sale decreases stock.
-   The cost of goods sold (COGS) at the time of sale must be saved on
    each sale item so historical profit calculations do not change when
    the product's average cost changes later.
-   Sale creation, sale items, stock update, and stock movements must be
    atomic.

## 5.5 Inventory and costing

V1 uses the Moving Weighted Average method.

For a purchase, the new average cost is calculated using the previous
stock value and the received quantity/value:

`New Average Cost = ((Old Quantity × Old Average Cost) + (Received Quantity × Purchase Unit Cost)) / (Old Quantity + Received Quantity)`

The calculation must handle an initial quantity of zero safely.

For a sale: - Decrease the product's current stock. - Use the current
average cost to calculate and store the sale item's COGS. - Do not
recalculate the average cost merely because a sale occurred.

The product's current stock and average cost are maintained for
efficient reads. `StockMovements` provides the movement history.

Stock must never become negative. The backend must enforce this safely
at the database/transaction level, not only by checking stock in
application memory before saving.

## 5.6 Returns

-   A sales return references the original sale item and increases stock
    for the accepted returned quantity.
-   A purchase return references the original purchase item and
    decreases stock for the returned quantity.
-   A return quantity cannot exceed the remaining returnable quantity of
    its original invoice item.
-   A return must preserve the original document relationship and must
    create corresponding stock movements.
-   Return processing and stock updates must be atomic.
-   The team must define the physical inspection policy for returned
    goods before implementation: V1 assumes accepted sales returns are
    returned to sellable stock. If damaged/non-sellable stock is
    required, that is a scope change.

## 5.7 Opening stock

Opening stock is the initial quantity and cost entered when the system
is first set up.

V1 models this as an explicit `OpeningStock` document with
`OpeningStockItems`, rather than silently assigning arbitrary quantities
to products. This provides a traceable source for the initial stock
movements.

-   Opening stock is entered once during initial setup.
-   Each item identifies a product, quantity, and opening unit cost.
-   Confirming opening stock updates product stock and average cost and
    creates stock movements in the same transaction.
-   Do not seed real store balances as permanent sample values in a
    shared schema migration.
-   EF Core migrations should primarily create/update schema. If the
    academic/demo environment requires fixed sample data, keep that seed
    data clearly separated and documented; actual store opening balances
    should be entered as operational data.

## 5.8 Cancellation and historical records

-   Confirmed invoices and returns must not be physically deleted.
-   If cancellation is allowed, it must create compensating stock
    movements and update stock in a transaction.
-   A document must not be cancelled if doing so would violate stock or
    return constraints.
-   Store who created and who cancelled a document, plus timestamps,
    using Identity user references.
-   Never edit historical item prices/cost snapshots as a side effect of
    later product price changes.

# 6. Final ERD

The diagram below represents the V1 relational model. ASP.NET Core
Identity tables are included as external framework-managed tables. The
diagram intentionally has no Customers, Suppliers, Permissions,
RolePermissions, PurchaseOrders, PurchaseReceipts, or
PurchaseReceiptItems tables.

``` mermaid
erDiagram
    AspNetUsers ||--o{ Sales : creates
    AspNetUsers ||--o{ Purchases : creates
    AspNetUsers ||--o{ OpeningStocks : creates
    AspNetUsers ||--o{ SalesReturns : creates
    AspNetUsers ||--o{ PurchaseReturns : creates

    Categories ||--o{ Products : contains

    Sales ||--|{ SaleItems : contains
    Products ||--o{ SaleItems : sold_as

    Purchases ||--|{ PurchaseItems : contains
    Products ||--o{ PurchaseItems : purchased_as

    OpeningStocks ||--|{ OpeningStockItems : contains
    Products ||--o{ OpeningStockItems : initialized_by

    Sales ||--o{ SalesReturns : may_have
    SalesReturns ||--|{ SalesReturnItems : contains
    SaleItems ||--o{ SalesReturnItems : returned_from
    Products ||--o{ SalesReturnItems : returned_product

    Purchases ||--o{ PurchaseReturns : may_have
    PurchaseReturns ||--|{ PurchaseReturnItems : contains
    PurchaseItems ||--o{ PurchaseReturnItems : returned_from
    Products ||--o{ PurchaseReturnItems : returned_product

    Products ||--o{ StockMovements : has_history
    SaleItems o|--o{ StockMovements : sale_source
    PurchaseItems o|--o{ StockMovements : purchase_source
    OpeningStockItems o|--o{ StockMovements : opening_source
    SalesReturnItems o|--o{ StockMovements : sales_return_source
    PurchaseReturnItems o|--o{ StockMovements : purchase_return_source

    Categories {
        int CategoryId PK
        nvarchar Name
        nvarchar Description
        bit IsActive
        datetime2 CreatedAt
    }

    Products {
        int ProductId PK
        int CategoryId FK
        nvarchar Name
        nvarchar SKU UK
        nvarchar Description
        decimal SellingPrice
        decimal MinimumStockLevel
        decimal CurrentStock
        decimal AverageCost
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Sales {
        int SaleId PK
        nvarchar InvoiceNumber UK
        nvarchar CustomerName
        datetime2 SaleDate
        decimal Subtotal
        decimal Total
        nvarchar Status
        nvarchar Notes
        nvarchar CreatedByUserId FK
        datetime2 CreatedAt
        nvarchar CancelledByUserId FK
        datetime2 CancelledAt
    }

    SaleItems {
        int SaleItemId PK
        int SaleId FK
        int ProductId FK
        decimal Quantity
        decimal UnitSellingPrice
        decimal UnitCostAtSale
        decimal LineTotal
        decimal LineCOGS
    }

    Purchases {
        int PurchaseId PK
        nvarchar InvoiceNumber UK
        nvarchar SupplierName
        datetime2 PurchaseDate
        decimal Subtotal
        decimal Total
        nvarchar Status
        nvarchar Notes
        nvarchar CreatedByUserId FK
        datetime2 CreatedAt
        nvarchar CancelledByUserId FK
        datetime2 CancelledAt
    }

    PurchaseItems {
        int PurchaseItemId PK
        int PurchaseId FK
        int ProductId FK
        decimal Quantity
        decimal UnitCost
        decimal LineTotal
    }

    OpeningStocks {
        int OpeningStockId PK
        nvarchar ReferenceNumber UK
        datetime2 OpeningDate
        nvarchar Status
        nvarchar Notes
        nvarchar CreatedByUserId FK
        datetime2 CreatedAt
    }

    OpeningStockItems {
        int OpeningStockItemId PK
        int OpeningStockId FK
        int ProductId FK
        decimal Quantity
        decimal UnitCost
        decimal LineTotal
    }

    SalesReturns {
        int SalesReturnId PK
        nvarchar ReturnNumber UK
        int SaleId FK
        datetime2 ReturnDate
        decimal Total
        nvarchar Status
        nvarchar Notes
        nvarchar CreatedByUserId FK
        datetime2 CreatedAt
    }

    SalesReturnItems {
        int SalesReturnItemId PK
        int SalesReturnId FK
        int SaleItemId FK
        int ProductId FK
        decimal Quantity
        decimal UnitSellingPrice
        decimal LineTotal
    }

    PurchaseReturns {
        int PurchaseReturnId PK
        nvarchar ReturnNumber UK
        int PurchaseId FK
        datetime2 ReturnDate
        decimal Total
        nvarchar Status
        nvarchar Notes
        nvarchar CreatedByUserId FK
        datetime2 CreatedAt
    }

    PurchaseReturnItems {
        int PurchaseReturnItemId PK
        int PurchaseReturnId FK
        int PurchaseItemId FK
        int ProductId FK
        decimal Quantity
        decimal UnitCost
        decimal LineTotal
    }

    StockMovements {
        bigint StockMovementId PK
        int ProductId FK
        nvarchar MovementType
        decimal QuantityIn
        decimal QuantityOut
        decimal UnitCost
        decimal BalanceAfter
        int SaleItemId FK
        int PurchaseItemId FK
        int OpeningStockItemId FK
        int SalesReturnItemId FK
        int PurchaseReturnItemId FK
        datetime2 MovementDate
        nvarchar CreatedByUserId FK
    }
```

## 6.1 ERD implementation notes

1.  `AspNetUsers` and the related Identity tables are created/managed by
    ASP.NET Core Identity migrations. Do not create a second manual
    Users table.
2.  `CreatedByUserId` and `CancelledByUserId` reference
    `AspNetUsers.Id`. The exact SQL type must match the configured
    Identity key type (the default Identity key is commonly
    `nvarchar(450)`).
3.  `StockMovements` uses explicit nullable foreign keys to source item
    rows. Do not use only a generic `ReferenceType` + `ReferenceId` pair
    as the sole relationship, because SQL Server cannot enforce a normal
    foreign key to several different tables through that pair.
4.  Enforce that exactly one source FK is populated for each stock
    movement. This can be implemented with a SQL `CHECK` constraint and
    validated in the application.
5.  `MovementType` should be a controlled set, such as `OpeningStock`,
    `Purchase`, `Sale`, `SalesReturn`, `PurchaseReturn`, and
    `CancellationReversal`.
6.  Use `decimal` with deliberate precision/scale for quantities and
    money. Agree on precision consistently before creating migrations;
    do not use floating-point types for money.
7.  Add unique indexes for invoice/reference numbers and SKU where
    applicable.
8.  Add indexes on foreign keys and common report filters such as
    document dates, product IDs, and status.
9.  The ERD is a logical baseline. Exact nullability, lengths,
    precision, delete behaviors, and check constraints must be specified
    in EF Core configuration/migrations.
10. `Products.CurrentStock` and `Products.AverageCost` are current-state
    values; `StockMovements` is the auditable movement history. Both
    must be updated together in the same transaction.

# 7. API contract

The backend exposes REST endpoints under `/api`.

Suggested route groups:

  -----------------------------------------------------------------------
  Module                              Example routes
  ----------------------------------- -----------------------------------
  Authentication                      `POST /api/auth/login`,
                                      `POST /api/auth/refresh` (only if
                                      refresh tokens are implemented)

  Categories                          `GET/POST /api/categories`,
                                      `GET/PUT /api/categories/{id}`

  Products                            `GET/POST /api/products`,
                                      `GET/PUT /api/products/{id}`

  Opening stock                       `POST /api/opening-stocks`,
                                      `GET /api/opening-stocks/{id}`

  Purchases                           `POST /api/purchases`,
                                      `GET /api/purchases`,
                                      `GET /api/purchases/{id}`

  Sales                               `POST /api/sales`,
                                      `GET /api/sales`,
                                      `GET /api/sales/{id}`

  Sales returns                       `POST /api/sales-returns`,
                                      `GET /api/sales-returns/{id}`

  Purchase returns                    `POST /api/purchase-returns`,
                                      `GET /api/purchase-returns/{id}`

  Inventory                           `GET /api/inventory`,
                                      `GET /api/inventory/movements`

  Reports                             `GET /api/reports/stock`,
                                      `GET /api/reports/low-stock`,
                                      `GET /api/reports/sales`
  -----------------------------------------------------------------------

These are proposed route conventions, not a promise that every optional
endpoint must be implemented. The team should publish the final OpenAPI
specification and agree on request/response DTOs with the frontend
developer/team.

## 7.1 API rules

-   Use DTOs; do not expose EF Core entities directly.
-   Use request validation and clear validation errors.
-   Use pagination for list endpoints.
-   Use consistent HTTP status codes and a consistent error response
    format.
-   Use global exception handling.
-   Protect endpoints with JWT authentication and role authorization.
-   Configure CORS for the known frontend origin(s), not unrestricted
    production access.
-   The frontend must never connect directly to SQL Server.
-   The frontend must not be trusted to submit authoritative prices,
    costs, totals, or stock balances.
-   Document endpoints and schemas using OpenAPI/Swagger.

# 8. Architecture and SOLID

Use a Modular Monolith with a clean separation of responsibilities. A
practical solution structure is:

``` text
StoreManagement.sln
│
├── StoreManagement.Domain
│   ├── Entities
│   ├── Enums
│   └── Exceptions
│
├── StoreManagement.Application
│   ├── Abstractions
│   ├── DTOs
│   ├── Features
│   │   ├── Products
│   │   ├── Categories
│   │   ├── Purchases
│   │   ├── Sales
│   │   ├── Returns
│   │   └── Inventory
│   └── Validators
│
├── StoreManagement.Infrastructure
│   ├── Persistence
│   │   ├── Configurations
│   │   └── Migrations
│   └── Identity
│
├── StoreManagement.API
│   ├── Controllers
│   ├── Middleware
│   └── Configuration
│
├── StoreManagement.UnitTests
└── StoreManagement.IntegrationTests
```

Dependency direction:

-   Domain does not depend on Application, Infrastructure, or API.
-   Application depends on Domain and defines abstractions it needs.
-   Infrastructure implements persistence and external technical
    concerns.
-   API is the entry point and wires dependencies using dependency
    injection.

Apply SOLID as a practical design guide:

-   **SRP:** each class has one clear responsibility.
-   **OCP:** extend behavior through suitable abstractions where
    variation is expected.
-   **LSP:** implementations must honor the contracts of their
    interfaces/base types.
-   **ISP:** keep interfaces focused; do not create one oversized
    service interface.
-   **DIP:** high-level business logic depends on abstractions, while
    Infrastructure provides implementations.

Do not create an interface for every class. For V1 team alignment, the project
uses a focused `IGenericRepository<T>` + `IUnitOfWork` abstraction over EF Core
(`AppDbContext`) with explicit transaction management (`BeginTransactionAsync`,
`CommitTransactionAsync`, `RollbackTransactionAsync`) and SQL-level concurrency
and `CHECK` constraints so atomic stock updates remain strictly enforced. Avoid
introducing MediatR, microservices, or extra patterns unless the team can
explain the concrete problem they solve.

# 9. Data integrity and transaction requirements

The following operations must be atomic:

-   Confirm purchase + save items + update stock/average cost + add
    stock movements.
-   Confirm sale + save items + decrease stock + add stock movements.
-   Confirm opening stock + update stock/average cost + add stock
    movements.
-   Confirm sales return + validate remaining returnable quantity +
    increase stock + add stock movements.
-   Confirm purchase return + validate remaining returnable quantity +
    decrease stock + add stock movements.
-   Cancel a confirmed stock-affecting document + create reversal
    movements + update stock.

If any step fails, the whole operation must roll back.

For concurrent sales of the same product, enforce the no-negative-stock
rule at the database level. A simple read-then-write check without
concurrency protection is not sufficient.

Use database constraints and foreign keys in addition to application
validation. Application validation improves user feedback; database
constraints protect data integrity.

# 10. Non-functional requirements

-   Maintainable, readable C# code.
-   Clear separation of concerns.
-   Secure password storage through Identity.
-   JWT-protected API endpoints.
-   Role-based authorization for Admin and Manager.
-   Consistent validation and error handling.
-   Database transactions for stock-affecting operations.
-   No negative inventory.
-   Historical invoice values remain stable.
-   Basic automated tests for core business rules.
-   OpenAPI documentation for frontend integration.
-   Configuration and secrets must not be committed to source control.

# 11. Testing expectations

At minimum, test:

1.  Login succeeds with valid credentials and fails with invalid
    credentials.
2.  Unauthenticated users cannot access protected endpoints.
3.  Only the allowed roles can access protected operations.
4.  A product cannot be sold beyond available stock.
5.  A sale reduces stock and stores the cost at sale time.
6.  A purchase increases stock and recalculates weighted average cost
    correctly.
7.  A failed purchase/sale does not leave partial stock changes.
8.  A sales return cannot exceed the remaining sold quantity.
9.  A purchase return cannot exceed the remaining purchased quantity.
10. Opening stock initializes quantity and average cost correctly.
11. Cancellation creates reversal movements and does not delete
    historical records.
12. Invoice numbers and product SKUs are unique where required.

# 12. Team workflow and implementation order

Recommended implementation sequence:

1.  Agree on this contract, ERD, naming, decimal precision, and role
    access matrix.
2.  Create the solution and project references.
3.  Configure SQL Server, EF Core, Identity, and the first migration.
4.  Implement categories and products.
5.  Implement opening stock and stock movement foundation.
6.  Implement purchases and Moving Weighted Average.
7.  Implement sales, stock validation, and COGS snapshots.
8.  Implement sales and purchase returns.
9.  Implement reports and low-stock queries.
10. Complete integration tests, OpenAPI documentation, and frontend
    contract handoff.

Each module should have clear ownership, but database and API contracts
must be reviewed together to avoid incompatible assumptions.

# 13. Decisions finalized before database migrations (V1.1 Confirmed)

The team finalized the following implementation details for V1:

-   **Project & Solution Naming:** `StoreManagement` (`StoreManagement.slnx`,
    single ASP.NET Core Web API project organized into modular folders
    `Domain`, `Data`, `DTOs`, `Features`, `Controllers`, `Common`).
-   **Database:** SQL Server LocalDB (`(localdb)\mssqllocaldb`).
-   **Data Access Pattern:** `IGenericRepository<T>` + `IUnitOfWork` over EF
    Core `AppDbContext` with explicit DB transactions and
    `Products.RowVersion` concurrency token.
-   **Quantities & Precision:** All quantities (`Quantity`, `CurrentStock`,
    `MinimumStockLevel`, `QuantityIn/Out`, `BalanceAfter`) are whole integers
    (`int`); prices/totals/COGS use `decimal(18,2)`; unit costs and
    `AverageCost` use `decimal(18,4)`.
-   **Document Workflow & Numbering:** No `Draft` state; documents confirm
    immediately (`Confirmed`). Yearly reset numbering format:
    `SAL-YYYY-NNNNN`, `PUR-YYYY-NNNNN`, `OPN-YYYY-NNNNN`, `SRT-YYYY-NNNNN`,
    `PRT-YYYY-NNNNN`.
-   **Cancellation Policy:** Allowed for `Sales` and `Purchases` only
    (Admin-only). Purchase cancellation verifies `CurrentStock >= PurchaseQty`
    and reverses Moving Weighted Average safely.
-   **Authentication & Roles:** ASP.NET Core Identity + JWT Bearer REST
    endpoints (no Razor Identity Views). `Admin` has full access; `Manager`
    handles daily Sales, Purchases, and Returns operations only.
-   **Returns Policy:** Sales returns assume returned goods are sellable.
-   **Visual ERD Reference:** Frozen schema diagram stored in
    `docs/ERD_V1.png`.

These decisions are reflected in entity configuration, validation,
migrations, tests, and OpenAPI DTOs.

# 14. Change control

This contract is the baseline for V1. A proposed change should state:

1.  The business problem it solves.
2.  The affected modules, entities, relationships, and API endpoints.
3.  Whether it changes stock or historical document behavior.
4.  The implementation and testing impact.
5.  Whether it fits the agreed 4--6 week schedule.

Do not add a feature merely because it is common in larger inventory
systems. Add it only when the store workflow requires it and the team
agrees to the scope impact.

------------------------------------------------------------------------

**End of Project Contract --- Version 1.0**
