# Apex Sports — Sports Equipment Store

**Gear Up. Play Hard.** A complete ASP.NET Core MVC 10 e-commerce semester project for a sports
equipment store: cricket, football, gym & fitness, running, racquet sports, outdoor & cycling and
accessories — with product images, size/weight options, skill-level filters and a fully responsive UI
(mobile, tablet and desktop).

## Tech stack
- ASP.NET Core MVC 10 (.NET 10), Razor views, custom responsive CSS (no heavy framework)
- SQL Server + Entity Framework Core 10 (Code-First, `InitialCreate` migration included)
- ASP.NET Core Identity (Admin + Customer roles, lockout after 5 failed logins)
- Docker + Docker Compose (app + SQL Server 2022), GitHub Actions CI/CD → GHCR
- xUnit tests (29 tests, including an end-to-end seed test)

## Run in Visual Studio Community 2026 (easiest)
1. Extract the ZIP.
2. Open **`ApexSports.sln`** in Visual Studio Community 2026.
3. Press **F5**. The site opens at `https://localhost:7084`.
   - LocalDB is used by default (`ApexSportsDbV2`); the database is created, migrated and seeded
     automatically on first run. Nothing else to install if the ASP.NET workload is present.
   - First run can take a few extra seconds while LocalDB starts; startup retries the
     migrate/seed step automatically (watch the Visual Studio **Output** window).

### Troubleshooting: "Invalid object name 'Categories'"
This meant an earlier run left a broken/empty database behind. You do **not** need to
delete anything: this version uses a fresh database name (`ApexSportsDbV2`), so the old
`ApexSportsDb` is simply ignored and a new database is created and seeded on F5.
If an error still appears, check the Visual Studio **Output** window for
"Database migrate/seed" messages and share that screenshot.

## Demo logins (change these passwords before any real use!)
| Role | Email | Password |
|---|---|---|
| Admin | `admin@apexsports.local` | `Admin@123` |
| Customer | `customer@demo.local` | `Customer@123` |

The demo customer already has a delivered order and a review, so order history and
purchase-only reviews can be demonstrated immediately.

## Run with Docker
From the folder containing `docker-compose.yml`:
```
docker compose up --build
```
Then open **http://localhost:8084**. Stop with `Ctrl+C`, then `docker compose down`.
- Containers: `apex-web` (8084) and `apex-db` SQL Server (14337) — separate ports/volumes from the
  other semester projects, so they can run side by side (test one at a time on a modest laptop).
- The SA password default in `docker-compose.yml` is for local development only; override it via a
  `.env` file (see `.env.example`).

## GitHub + CI/CD (no Azure)
1. Create an **empty private** repository named `ApexSports` on GitHub
   (do **not** tick README/.gitignore/license — they already exist here).
2. In this folder:
   ```
   git init
   git add .
   git commit -m "Initial commit: Apex Sports semester project"
   git branch -M main
   git remote add origin https://github.com/YOUR-USERNAME/ApexSports.git
   git push -u origin main
   ```
3. Open the repository **Actions** tab: restore → build → test → Docker image build run
   automatically; on `main` the image is also published to GHCR. No Azure account is needed.

## Features (12 modules)
1. **Auth** — register/login/logout, Admin+Customer roles, lockout, validation.
2. **Profile** — edit profile, change password, address book with default address.
3. **Products** — admin CRUD, validated image upload (jpg/png/webp/svg ≤ 3 MB), compare-at price,
   brand/sport/skill level, size/weight variants with per-variant stock and price adjustment.
4. **Categories** — admin CRUD (delete blocked while products exist), 7 seeded categories.
5. **Browse** — search, category/sport/skill filters, price/name/newest sort, pagination,
   details with ratings, related products, availability badges, Shop-by-Sport home sections.
6. **Cart** — per-variant lines, quantity steppers, stock validation, server-side totals.
7. **Orders** — unique `AS-YYYYMMDD-XXXXXX` numbers, history, status timeline, admin status updates.
8. **Checkout** — saved/new address, delivery fee Rs. 350 (free ≥ Rs. 10,000), Cash on Delivery.
9. **Admin** — dashboard (customers/products/orders/sales/pending/low stock), manage
   products/categories/customers (lock/unlock)/orders.
10. **Inventory** — transactional stock deduction, over-order prevention, cancel restores stock,
    un-cancel re-checks stock.
11. **Reviews** — purchase-only (delivered order), one per product, admin moderation.
12. **Reports** — sales total, average order value, by status/product/category, customer history.

Signature extras: Shop-by-Sport tiles, skill-level (Beginner/Intermediate/Pro) filtering,
size & weight guide page, discount badges, quick-add from product cards.

## Responsive UI
Breakpoints at 1100px / 900px / 760px / 480px: product grid 4 → 3 → 2 → 1 columns, hamburger
mobile nav, collapsible shop filters on mobile, slide-in admin sidebar, horizontally scrolling
tables, touch-friendly 44px buttons, `prefers-reduced-motion` respected.

## Project structure
```
src/ApexSports/        Web app (Controllers, Areas/Admin, Models, Data, Services, Views, wwwroot)
tests/ApexSports.Tests xUnit tests for pricing/cart/stock/review/variant rules
docs/                  ER diagram, testing report, viva guide
Dockerfile, docker-compose.yml, .github/workflows/ci-cd.yml
```

## Roman Urdu summary
Ye Apex Sports ka complete project hai. ZIP extract karke Visual Studio Community 2026 mein
`ApexSports.sln` open karein aur F5 dabayein — database aur demo products khud ban jayenge.
Admin login `admin@apexsports.local` / `Admin@123` hai. Docker ke liye folder mein
`docker compose up --build` chalayein aur browser mein `http://localhost:8084` kholein.
UI mobile aur computer dono par theek chalti hai, aur har product ki image bhi lagi hui hai.


## Docker

Run the whole app (web + SQL Server) with one command:

    docker compose up --build

Then open http://localhost:8084 (use the port shown by `docker ps`).

Stop everything:

    docker compose down

## CI/CD (GitHub Actions)

The workflow `.github/workflows/ci-cd.yml` runs on every push to `main`:

1. Restore and build the .NET project
2. Run unit tests
3. Build the Docker image

## DevOps Stack

- Version control: Git and GitHub
- Containerization: Docker and Docker Compose
- CI/CD: GitHub Actions
- Cloud deployment (Azure): excluded as per university instructions
Updated for viva demo.