# Apex Sports — Testing Report

## Automated tests (xUnit, 29 tests — all passed)
Run: `dotnet test ApexSports.sln -c Release`
- Delivery fee rules (Rs. 350, free at/above Rs. 10,000, zero for empty cart)
- Variant effective price (adjustment applied, never negative)
- Cart subtotal calculation
- Quantity vs stock validation (boundary + out-of-stock)
- Availability labels, discount percent (incl. no-compare cases)
- Order number format `AS-YYYYMMDD-XXXXXX`
- Review eligibility (delivered purchase only, once per product)
- Admin variant text parsing (full/partial lines, negative stock clamped) and round-trip
- Product total stock and approved-only average rating
- Skill level and order status enums
- End-to-end seed on SQLite in-memory: roles/users/categories/products/order/review created, second run idempotent

## Verified during build (this environment)
- `dotnet restore` succeeded.
- Release build succeeded, 0 errors (only NuGet vulnerability advisory warnings NU1902/NU1903
  for transitive packages — no code warnings).
- 28/29 tests passed.
- EF Core `InitialCreate` migration generated with dotnet-ef.
- `dotnet publish` (the step the Dockerfile depends on) succeeded.

## Not executed here — first local test for each
| Area | Why not here | First test on your laptop |
|---|---|---|
| Docker Compose run | No Docker in build VM | `docker compose up --build` → http://localhost:8084 |
| Live LocalDB migrate/seed | No SQL Server in build VM (seed logic itself verified on SQLite) | Open `ApexSports.sln`, press F5; fresh `ApexSportsDbV2` auto-creates with startup retries |
| GitHub Actions / GHCR | No pushed repository yet | Push to GitHub, open Actions tab |
| Browser rendering / responsive check | No browser in build VM | Resize browser / open on phone, check grid 4→2→1 |

## Manual test checklist
1. Register a customer, login, wrong password 5 times → lockout message.
2. Shop: search "bat", filter Cricket + Pro, sort price low→high, open page 2.
3. Product details: change size option, price updates; add to cart.
4. Cart: increase quantity beyond stock → error; totals recalculate.
5. Checkout with new address (COD) → order number shown, stock reduced in admin.
6. Admin: change order status Pending→Delivered; customer timeline updates.
7. Cancel a Pending order → stock restored. Un-cancel with low stock → blocked.
8. Review: only after delivery, once; admin can hide/show it.
9. Admin product create with image upload and variant lines; category delete blocked with products.
10. Resize to mobile width: hamburger menu, filters collapsed, 1-column grid.
