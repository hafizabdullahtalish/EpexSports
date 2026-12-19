# Apex Sports — Viva Guide (apne alfaaz mein samjhein)

## Project ek line mein
Sports equipment ki online dukaan hai: customer gear dekhta hai, size/weight choose karke cart mein
dalta hai, Cash on Delivery par order karta hai; admin products, orders, customers aur reports
manage karta hai.

## Architecture
- **MVC**: Models (data), Views (Razor pages), Controllers (logic). Admin ke liye alag **Area** hai
  taake admin pages storefront se alag rahen.
- **EF Core Code-First**: C# classes se database banta hai; `InitialCreate` migration schema banati
  hai. App start par `MigrateAsync()` + seed chalta hai, is liye F5 par sab tayyar milta hai.
- **Identity**: passwords hash hote hain, Admin/Customer roles hain, 5 ghalat attempts par lockout.

## Ahem business rules (mam pooch sakti hain)
- **Price/stock browser par trust nahi hota**: cart, checkout aur order mein har price database se
  dobara calculate hoti hai (`StoreLogic.EffectivePrice` = base price + variant adjustment).
- **Inventory**: order place hotay hi transaction mein stock kam hota hai; stock kam ho to order
  ruk jata hai. Cancel par stock wapas; un-cancel par dobara check.
- **Delivery fee**: Rs. 350, Rs. 10,000 ya zyada par free.
- **Reviews**: sirf woh customer review de sakta hai jis ka order **Delivered** ho, aur ek product
  par sirf ek dafa (database unique index bhi hai).
- **Order snapshot**: OrderItem mein product ka naam/price copy ho jata hai, taake baad mein product
  change/delete ho to purani history kharab na ho.

## Responsive UI kese hai?
CSS breakpoints 1100/900/760/480px: product grid 4 → 3 → 2 → 1 column, mobile par hamburger menu,
shop filters collapse ho jate hain, admin sidebar slide-in hota hai, tables scroll hoti hain,
buttons kam az kam 44px (touch friendly).

## Docker / CI-CD
- `Dockerfile` multi-stage hai: SDK image se build/publish, phir choti ASP.NET runtime image,
  non-root user, port 8080 container ke andar.
- `docker-compose.yml` web (host 8084) + SQL Server 2022 (host 14337) healthcheck ke saath chalata
  hai; data named volumes mein rehta hai.
- GitHub Actions har push/PR par restore → build → test → Docker image banata hai; main par image
  GHCR par publish hoti hai. Azure istemal nahi hua kyunke account nahi hai — deployment kisi bhi
  Docker host par `docker compose` se ho sakti hai.

## Agar mam change karne ko kahein
- Delivery fee badalna: `Services/StoreLogic.cs` mein `StandardDeliveryFee` / threshold.
- Naya product field: `Models/Entities.cs` → nayi migration `dotnet ef migrations add ...` →
  admin form + details view.
- Rang badalna: `wwwroot/css/site.css` ke `:root` variables (`--accent`, `--navy`).
