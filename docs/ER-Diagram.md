# Apex Sports — ER Diagram

```mermaid
erDiagram
    ApplicationUser ||--o{ Address : owns
    ApplicationUser ||--o{ CartItem : has
    ApplicationUser ||--o{ Order : places
    ApplicationUser ||--o{ Review : writes
    Category ||--o{ Product : contains
    Product ||--o{ ProductVariant : "size/weight options"
    Product ||--o{ CartItem : "added as"
    ProductVariant ||--o{ CartItem : "chosen option"
    Order ||--o{ OrderItem : contains
    Product ||--o{ Review : receives

    ApplicationUser { string Id PK; string FullName; string Email; string PasswordHash }
    Category { int Id PK; string Name; string Description; string ImagePath }
    Product { int Id PK; string Name; string Brand; string Sport; int SkillLevel; decimal Price; decimal CompareAtPrice; string ImagePath; int CategoryId FK }
    ProductVariant { int Id PK; int ProductId FK; string SizeLabel; string Colour; int Stock; decimal PriceAdjustment }
    Address { int Id PK; string UserId FK; string FullName; string Phone; string Line1; string City; bool IsDefault }
    CartItem { int Id PK; string UserId FK; int ProductId FK; int VariantId FK; int Quantity }
    Order { int Id PK; string OrderNumber UK; string UserId FK; int Status; decimal Subtotal; decimal DeliveryFee; decimal Total; string PaymentMethod; string PaymentStatus }
    OrderItem { int Id PK; int OrderId FK; int ProductId; int VariantId; string ProductName; string VariantLabel; decimal UnitPrice; int Quantity }
    Review { int Id PK; int ProductId FK; string UserId FK; int Rating; string Title; string Comment; bool IsApproved }
```

Notes:
- Identity tables (AspNetUsers, AspNetRoles, AspNetUserRoles, …) come from ASP.NET Core Identity.
- `OrderItem` stores name/option/price snapshots so order history survives product edits.
- Unique indexes: `Order.OrderNumber`, `CartItem(UserId, VariantId)`, `Review(ProductId, UserId)`.
- Category delete is restricted while products exist; product delete deactivates when order history exists.
