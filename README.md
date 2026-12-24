# Online Store

A small online shop. Customers search for products, fill a cart, order and see their past
orders. Admins manage the products.

- **API:** ASP.NET Core on .NET 10, Entity Framework Core, SQL Server
- **Client:** Angular 22 with Angular Material
- **Tests:** xUnit against a real SQL Server, and Vitest for the client

## Run it

You need the .NET 10 SDK, Node 24 or newer, and Docker.

**1. Start the database.** Copy `.env.example` to `.env`, read the note about SQL Server's
licence, choose a password, and run this in the project folder:

```powershell
docker compose up -d --wait
```

**2. Give the API its settings.** They are kept outside the project, so they can't end up on
GitHub. Replace the parts in capitals:

```powershell
cd api/src/OnlineStore.Api
dotnet user-secrets set "ConnectionStrings:Store" "Server=tcp:127.0.0.1,1433;Database=OnlineStore;User Id=sa;Password=DB_PASSWORD_FROM_ENV;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:SigningKey" "ANY_LONG_RANDOM_TEXT_OF_32_CHARACTERS_OR_MORE"
dotnet user-secrets set "Setup:AdminEmail" "admin@example.com"
dotnet user-secrets set "Setup:AdminPassword" "YOUR_ADMIN_PASSWORD"
```

**3. Start the API.** The first start creates the database, the admin and some sample products.

```powershell
dotnet run
```

**4. Start the client** in a second terminal, from the project folder, and open
http://localhost:4200.

```powershell
cd client
npm ci
npm start
```

Sign in as the admin to manage products, or create an account to shop. The API describes itself
at http://localhost:5277/swagger.

## Test it

```powershell
cd api
dotnet test --solution OnlineStore.slnx
```

```powershell
cd client
npm test
```

The API tests start their own SQL Server in Docker and throw it away afterwards.

## How it works

**Two customers can't buy the last item.** Stock goes down with a single
`UPDATE … WHERE Stock >= quantity`, so the database decides who gets it. The whole order is one
transaction: every line succeeds or none does. Products are taken in id order, so two orders
for the same things can't lock each other out.

**The price you saw is the price you pay.** Prices always come from the database, never from
the browser. The browser sends the total it showed, and the order is refused if that is no
longer right. Totals are added in whole paise, because `10.3 * 3` in JavaScript is
`30.900000000000002`.

**Old orders don't change.** Each order line has its own copy of the product's name and price.

**Admins can't overwrite each other.** Saving a product sends back the version that was opened.
If someone saved in between, the second save is refused.

**The API doesn't trust the client.** Signing up always creates a customer. The role is checked
on every request, whatever the browser shows. Passwords are stored as hashes, and signing in
gives the same message for an unknown email and a wrong password.

**The search lives in the address bar,** so Back, refresh and shared links work. The cart keeps
only product ids and quantities; names, prices and stock are loaded fresh.

**The API tests use a real SQL Server,** because the rules above depend on how it locks rows and
checks constraints. An in-memory stand-in would pass without proving them.

## Not included

- Online payment. Orders are paid for on delivery.
- Delivery status, and a list of all orders for admins.
- Emails and password reset.
- A limit on sign-in attempts, and protection against the same order being sent again after a
  lost connection.
- The sign-in token is kept in `localStorage`. That is simple and survives a refresh, but a
  script injected into the page could read it. A real shop should use an HttpOnly cookie.
- Locally, the API signs in to SQL Server as `sa`. A real one needs its own login with fewer
  rights.

## Credit

This grew out of two projects by [Anand-wase](https://github.com/Anand-wase):
[OnlineShopping](https://github.com/Anand-wase/OnlineShopping), the first version of the API, and
[AngularShoppingCart](https://github.com/Anand-wase/AngularShoppingCart), the first version of the
client. The first two commits are those projects as they were.
